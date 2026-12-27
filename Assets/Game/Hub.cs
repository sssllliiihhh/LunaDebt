using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
namespace Luna
{

public sealed class Hub
{
    sealed class Room
    {
        public Orbit game = new Orbit();
        public string code;
    }

    sealed class Peer
    {
        public Wire link;
        public Room room;
        public int id;
        public bool rejected;
        public float x, z, yaw, age, quiet;
    }

    readonly Dictionary<string, Room> rooms = new Dictionary<string, Room>();
    readonly List<Peer> peers = new List<Peer>();
    readonly Random rng = new Random();
    readonly TcpListener listener = new TcpListener(IPAddress.Any, Wire.Port);
    public volatile bool stop;
    readonly bool singleRoom;
    public Hub(bool singleRoom=false)
    {
        this.singleRoom=singleRoom;
        listener.Start();
    }

    void Refuse(Peer p,Wire.Refusal reason)
    {
        p.rejected=true;
        p.link.Reject(reason);
    }

    void Join(Peer p, string key)
    {
        if (key == "")
        {
            if(singleRoom && rooms.Count!=0)
            {
                Refuse(p,Wire.Refusal.AlreadyHosting);
                return;
            }
            do
            {
                key = rng.Next(100000, 1000000).ToString();
            }
            while (rooms.ContainsKey(key));
            rooms[key] = new Room
            {
                code = key
            };
        }

        if (!rooms.TryGetValue(key, out var room)){Refuse(p,Wire.Refusal.UnknownRoom);return;}
        if (room.game.Count>=6){Refuse(p,Wire.Refusal.RoomFull);return;}

        p.id = room.game.Add();
        p.room = room;
        p.link.Send(1, Encoding.ASCII.GetBytes(p.id + key));
    }

    void Process(Peer p, float dt)
    {
        if(p.rejected)return;
        p.age += dt;
        p.quiet += dt;
        int audio = 0;
        while (p.link.incoming.TryDequeue(out var b))
        {
            if (p.room == null)
            {
                if (b[0]!=1 || (b.Length!=2 && b.Length!=8) || b[1]!=Wire.Protocol)
                {
                    Refuse(p,Wire.Refusal.WrongVersion);
                    return;
                }

                Join(p, Encoding.ASCII.GetString(b,2,b.Length-2));
                if(p.room==null) return;
                continue;
            }

            var game = p.room.game;
            switch (b[0])
            {
                case 2 when b.Length == 13:
                    p.x = BitConverter.ToSingle(b, 1);
                    p.z = BitConverter.ToSingle(b, 5);
                    p.yaw = BitConverter.ToSingle(b, 9);
                    p.quiet = 0;
                    break;
                case 7 when b.Length==2+Orbit.Fields*4:
                    var chips=new int[Orbit.Fields];
                    Buffer.BlockCopy(b,2,chips,0,b.Length-2);
                    game.Action(p.id,0,0,chips,b[1]);
                    break;
                case 9 when b.Length==7 && b[2]<64:
                    game.Action(p.id,b[2],BitConverter.ToInt32(b,3),expectedTable:b[1]);
                    break;
                case 3 when b.Length == 6:
                    game.Action(p.id,b[1],BitConverter.ToInt32(b,2));
                    break;
                case 3 when b.Length == 3:
                    game.Action(p.id, b[1], b[2]);
                    break;
                case 4:
                    game.Start(p.id);
                    break;
                case 5 when b.Length == 641 && audio++ < 3:
                    foreach (var q in peers)
                        if (q != p && q.room == p.room)
                            q.link.Send((byte)(10 + p.id), Wire.Body(b));
                    break;
            }
        }

        if (p.room == null)
        {
            if (p.age > 6)
                p.link.Dispose();
            return;
        }

        if (p.quiet < .35f && p.room.game.phase == 1)
            p.room.game.Move(p.room.game.team[p.id], p.x, p.z, p.yaw, dt);
    }

    public void Run()
    {
        var sw = Stopwatch.StartNew();
        float sync = 0;
        try
        {
            while (!stop)
            {
                float dt = (float)sw.Elapsed.TotalSeconds;
                sw.Restart();
                if (listener.Pending() && peers.Count < 128)
                    peers.Add(new Peer { link = new Wire(listener.AcceptTcpClient()) });
                for (int i = peers.Count - 1; i >= 0; i--)
                {
                    var p = peers[i];
                    if (!p.link.closed)
                        Process(p, dt);
                    if (p.link.closed)
                    {
                        peers.RemoveAt(i);
                        if (p.room != null)
                        {
                            p.room.game.Leave(p.id);
                            if (p.room.game.Count == 0)
                                rooms.Remove(p.room.code);
                        }
                    }
                }

                sync -= dt;
                foreach (var r in rooms.Values)
                {
                    r.game.Tick(dt);
                    if (sync <= 0)
                    {
                        var data = r.game.Pack();
                        foreach (var p in peers)
                            if (p.room == r)
                                p.link.Send(6, data);
                    }
                }

                if (sync <= 0)
                    sync = .06f;
                Thread.Sleep(10);
            }
        }
        finally
        {
            listener.Stop();
            foreach (var p in peers)
                p.link.Dispose();
        }
    }

}

    public sealed class LocalHost : IDisposable
    {
        readonly Hub hub;
        readonly Thread thread;
        public volatile string error;
        public LocalHost()
        {
            hub=new Hub(true);
            thread=new Thread(() =>
            {
                try { hub.Run(); }
                catch(Exception ex) { error=ex.Message; }
            }) { IsBackground=true, Name="Luna LAN" };
            thread.Start();
        }

        public void Dispose()
        {
            hub.stop=true;
            thread.Join(1000);
        }
    }
}
