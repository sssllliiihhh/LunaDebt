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
            for (int i = 0; i < 11; i++)
            {
                clients[0].Input(-.82f, .68f, -40);
                Thread.Sleep(100);
            }

            clients[0].Input(0, 0, 0);
            clients[0].Send(3, new byte[] { 0, 20 });
            for (int i = 0; i < 85; i++)
            {
                o = Orbit.Read(Get(clients[3], 6));
                if (o.team[0].serial == 1 && o.tables[2].Moving)
                    break;
            }

            if (o.tables[2].owner != 0 || o.bank != 580)
                throw new Exception("in-flight state");
            for (int i = 0; i < 50 && o.tables[2].Moving; i++)
                o = Orbit.Read(Get(clients[3], 6));
            if (o.team[0].table != 2 || o.bank != 600 + o.team[0].delta)
                throw new Exception("remote bet");
            int paid = o.bank;
            clients[4].Send(3, new byte[] { 80, 0 });
            for (int i = 0; i < 85; i++)
            {
                o = Orbit.Read(Get(clients[2], 6));
                if (o.bank == 0)
                    break;
            }

            if (o.bank != 0 || o.debt != 1250 - paid)
                throw new Exception("shared payment");
            Console.WriteLine("PASS remote slot bet and shared repayment");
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
