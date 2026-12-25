using System;
using Luna;

class Check
{
    static void Is(bool b)
    {
        if (!b)
            throw new Exception("check failed");
    }

    static void Main()
    {
        View.Save();
        Network.Test();
        var o = new Orbit(77);
        o.Add();
        o.Start(0);
        Is(o.phase == 0);
        o.Add();
        o.Start(0);
        Is(Orbit.Score("AA9") == 21 && Orbit.Score("KQA") == 21 && !Orbit.Red(0));
        var g = o.team[0];
        o.Action(0, 0, 100);
        Is(o.bank == 600);
        for (int t = 0; t < 5; t++)
        {
            g.x = Orbit.X[t];
            g.z = Orbit.Z[t] - 2;
            for (int i = 0; i < 1000; i++)
            {
                o.bank = 600;
                g.wait = o.charge = 0;
                int before = g.serial;
                o.Action(0, t == 3 ? i % 3 : 0, 20);
                if (g.stake > 0)
                    o.Action(0, i % 2 + 1, 0);
                if (g.stake > 0)
                    o.Action(0, 2, 0);
                Is(g.serial == before + 1 && o.bank == 600 + g.delta && g.stake == 0);
                Is(Orbit.Read(o.Pack()).team[0].result == g.result);
            }
        }

        int original = o.bank;
        o.Action(0, 81, 0);
        Is(o.bank == original);
        g.x = o.beacon % 2 == 0 ? -6 : 6;
        g.z = o.beacon < 2 ? -7 : 7;
        o.Action(0, 81, 0);
        o.Action(0, 81, 0);
        Is(o.bank == original + 35 && Orbit.Read(o.Pack()).beacon == -1);
        o.Tick(500);
        Is(o.phase == 3);
        o.Start(0);
        o.bank = 1250;
        o.Action(1, 80, 0);
        Is(o.phase == 2);
        Console.WriteLine("PASS 5000 rounds, snapshots, deadline and debt");
    }
}
