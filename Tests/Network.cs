using System;
using System.Text;
using System.Threading;
using Luna;

static class Network
{
    static byte[] Get(Wire w, int type)
    {
        for (int i = 0; i < 400; i++)
        {
            while (w.incoming.TryDequeue(out var p))
                if (p[0] == type)
                    return Wire.Body(p);
            Thread.Sleep(5);
        }

        throw new Exception("Missing " + type + " " + w.error);
    }

    public static void Test()
    {
        for(int attempt=0;attempt<3;attempt++)
        using(var local=new LocalHost())
        using(var owner=new Wire("127.0.0.1",""))
        {
            var codeText=Encoding.ASCII.GetString(Get(owner,1)).Substring(1);
            if(codeText.Length!=6)throw new Exception("bad room code");
            using(var invalid=new Wire("127.0.0.1","000000"))
            {
                if(Get(invalid,Wire.JoinRejected)[0]!=(byte)Wire.Refusal.UnknownRoom)throw new Exception("wrong refusal");
                for(int k=0;k<100 && !invalid.closed;k++)Thread.Sleep(10);
                if(!invalid.closed)throw new Exception("invalid room");
            }
            using(var stale=new Wire("127.0.0.1",codeText,0))
                if(Get(stale,Wire.JoinRejected)[0]!=(byte)Wire.Refusal.WrongVersion)throw new Exception("version refusal");
            using(var friend=new Wire("127.0.0.1",codeText))
            {
                if(Encoding.ASCII.GetString(Get(friend,1))!="1"+codeText)throw new Exception("join");
                owner.Send(4,Array.Empty<byte>());
                Orbit state=null;
                for(int k=0;k<20;k++)
                {
                    state=Orbit.Read(Get(friend,6));
                    if(state.phase==1)break;
                }
                if(state.phase!=1 || state.Count!=2)throw new Exception("host start");
            }
        }
        Console.WriteLine("PASS embedded host, invalid code, 2-player start, dispose and rehost x3");
        var hub = new Hub();
        var runner = new Thread(hub.Run)
        {
            IsBackground = true
        };
        runner.Start();
        var clients = new Wire[7];
        string code = "";
        try
        {
            for (int i = 0; i < 7; i++)
            {
                var w = clients[i] = new Wire("127.0.0.1", code);
                if (i == 6)
                {
                    if(Get(w,Wire.JoinRejected)[0]!=(byte)Wire.Refusal.RoomFull)throw new Exception("capacity refusal");
                    Thread.Sleep(250);
                    if (!w.closed)
                        throw new Exception("capacity");
                    break;
                }

                string key = Encoding.ASCII.GetString(Get(w, 1));
                if (key[0] - 48 != i)
                    throw new Exception("seat");
                code = key.Substring(1);
            }

            clients[0].Send(4, Array.Empty<byte>());
            clients[1].Input(1, 0, 40);
            var voice = new byte[640];
            voice[0] = 99;
            clients[2].Send(5, voice);
            if (Get(clients[5], 12)[0] != 99)
                throw new Exception("audio");
            Thread.Sleep(350);
            Orbit o = null;
            for (int i = 0; i < 12; i++)
            {
                o = Orbit.Read(Get(clients[3], 6));
                if (o.Count == 6 && o.team[1].x > .3f)
                    break;
            }

            if (o.phase != 1 || o.Count != 6 || o.team[1].x <= .3f)
                throw new Exception("sync");
            int frames=0;
            Orbit Next()
            {
                if(++frames%40==0)for(int k=0;k<6;k++) clients[k].Input(0,0,0);
                for(int j=0;j<6;j++)
                    if(j!=3) while(clients[j].incoming.TryDequeue(out _)) {}
                return Orbit.Read(Get(clients[3],6));
            }
            void Walk(int id,float x,float z)
            {
                for(int i=0;i<150;i++)
                {
                    o=Next();
                    var guest=o.team[id];
                    float dx=x-guest.x,dz=z-guest.z;
                    if(dx*dx+dz*dz<.12f)
                    {
                        clients[id].Input(0,0,0);
                        return;
                    }
                    clients[id].Input(Math.Clamp(dx,-1,1),Math.Clamp(dz,-1,1),0);
                }
                throw new Exception("Path blocked at "+o.team[id].x+", "+o.team[id].z);
            }
            void WaitFor(Orbit.Stop stop)
            {
                for(int frame=0;frame<300;frame++){o=Next();if(o.route==stop)return;}
                throw new Exception("Travel failed "+o.route);
            }
            int tuxedo=Orbit.ClothingId(Orbit.SuitCategory,6);
            clients[1].Action(200,1<<tuxedo);
            clients[1].Action(201,Orbit.TryOn(0,tuxedo));
            for(int i=0;i<30 && !o.team[1].styleLoaded;i++)o=Next();
            if(o.team[1].clothesOwned!=(1<<tuxedo) || Orbit.WornStyle(o.team[1].outfit,Orbit.SuitCategory)!=6 ||
                o.team[2].clothesOwned!=0 || o.tickets!=3)throw new Exception("Permanent wardrobe replication");
            Console.WriteLine("PASS personal tuxedo restored over TCP without spending team tickets");
            clients[1].Action(Orbit.EmoteAction,0);
            clients[2].Action(Orbit.EmoteAction+2,0);
            for(int i=0;i<30;i++)
            {
                o=Next();
                if(o.team[1].gesture>0 && o.team[2].gesture>0)break;
            }
            if(o.team[1].pose!=0 || o.team[2].pose!=2 || o.team[1].gesture<=0 ||
               o.team[2].gesture<=0 || o.team[3].gesture>0)
                throw new Exception("Gesture replication");
            Console.WriteLine("PASS concurrent wave and dance received by a third client");
            Walk(0,0,4);
            clients[0].Send(3,new byte[]{80,0});
            WaitFor(Orbit.Stop.Outbound);WaitFor(Orbit.Stop.Entrance);
            Walk(0,0,5);
            clients[0].Send(3,new byte[]{70,0});
            WaitFor(Orbit.Stop.Casino);
            Walk(0,0,-6.3f);
            var chips=new int[Orbit.Fields];
            chips[0]=217; chips[45]=120;
            clients[0].TableAction(1,0,50);
            clients[0].Roulette(0,chips);
            for(int i=0;i<15 && o.tables[0].owner<0;i++) o=Next();
            if(!o.tables[0].Moving || o.bank!=663 || o.tables[0].chips[45]!=120) throw new Exception("in-flight state");
            for(int i=0;i<80 && o.tables[0].Moving;i++) o=Next();
            if(o.team[0].table!=0 || o.bank!=1000+o.team[0].delta)throw new Exception("remote bet");
            int paid=o.bank;
            Walk(0,0,-19);
            clients[0].Send(3,new byte[]{84,0});
            WaitFor(Orbit.Stop.Pickup);
            if(o.bank!=paid || o.quota!=1200)throw new Exception("shared balance");
            Console.WriteLine("PASS home, drive, elevator, remote roulette and descent");
            clients[0].Dispose();
            for (int i = 0; i < 12 && o.Leader == 0; i++)
                o = Orbit.Read(Get(clients[3], 6));
            if (o.Leader != 1)
                throw new Exception("leader");
            Console.WriteLine("PASS six TCP clients, capacity, movement, audio relay, host transfer");
        }
        finally
        {
            hub.stop = true;
            runner.Join();
            foreach (var w in clients)
                w?.Dispose();
        }
    }
}
