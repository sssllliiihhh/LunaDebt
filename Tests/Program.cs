using System;
using Luna;

class Check
{
    static void Is(bool b, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
    {
        if (!b)
            throw new Exception("Failed assertion in Tests/Program.cs at line " + line);
    }

    static int Main()
    {
        try
        {
            Run();
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    static void SharedRound()
    {
        var room = new Orbit(33);
        room.Add();
        room.Add();
        room.Start(0);
        room.task = 2;
        room.Action(0, 80, 0);
        Is(room.quota == 1200 && room.bank == 1000);
        room.team[0].z = 14;
        room.Action(0, 82, 0);
        Is(room.tickets == 1 && room.shields == 1);
        foreach (Guest guest in room.team)
        {
            if (guest == null) continue;
            guest.x = Orbit.X[2];
            guest.z = Orbit.Z[2] - 2;
        }
        for (int i = 0; i < 3; i++)
        {
            int start = room.bank;
            room.Action(0, 0, 20);
            Play spin = room.tables[2];
            room.Action(1, 0, 100);
            Is(spin.owner == 0 && room.bank == start - 20 && room.tables[2] == spin);
            room.Tick(spin.duration - .1f);
            Is(room.bank == start - 20);
            room.Tick(.2f);
            Is(room.bank == start - 20 + spin.gross);
            room.Tick(.5f);
            Is(room.bank == start - 20 + spin.gross && !spin.Busy);
        }
        Is(room.tickets == 3 && room.progress == 3);
        room.team[0].x = Orbit.X[1];
        room.team[0].z = Orbit.Z[1] - 2;
        room.Action(0, 0, 20);
        room.Leave(0);
        room.Tick(10);
        Is(!room.tables[1].Busy);
        Is(new System.Collections.Generic.HashSet<int>(Props.Wheel).Count == 37);
        Console.WriteLine("PASS table lock, delayed payout, contract, office and disconnect");
    }

    static void Tower()
    {
        var game=new Orbit(92);
        game.Add();game.Add();
        for(int day=1;day<=18;day++)
        {
            game.Start(0);
            Is(game.round==day && game.level==1+(day-1)/3);
            var g=game.team[0];
            g.z=-19;
            game.Action(0,75,0);
            Is(game.level==game.Unlocked);
            if(day==4)
            {
                game.Action(0,70,0);
                Is(game.level==1);
                g.z=-19;
                game.Action(0,71,0);
                Is(game.level==2);
            }
            g.x=0;g.z=-6;
            int bank=game.bank;
            foreach(int n in new[]{-1,0,game.MinBet(0)-1,game.MaxBet(0)+1,int.MaxValue}) game.Action(0,0,n);
            Is(game.bank==bank);
            int sum=Math.Min(bank,337*game.Scale);
            game.Action(0,0,sum);
            Is(game.bank==bank-sum && game.tables[0].bet==sum);
            game.tables[0].gross=sum*2;
            bool saw=false;
            for(int i=0;i<280;i++)
            {
                game.Tick(.05f);
                if(Array.Exists(game.crowd,v=>v.amazed && v.target==0))
                {
                    saw=Array.Exists(Orbit.Read(game.Pack()).crowd,v=>v.amazed && v.target==0);
                    break;
                }
            }
            Is(saw && game.bank==bank+sum);
            game.Tick(.5f);
            g.x=14;g.z=15;game.bank=game.quota;
            game.Action(0,80,0);
            Is(game.phase==2 && game.Balance==game.quota);
        }
        game.Start(0);
        Is(game.round==1 && game.level==1);
        Console.WriteLine("PASS 18 days, elevator, stake bounds, crowd reaction and replay");
    }

    static void CheckSlots()
    {
        for(int bet=5;bet<=500;bet++)
        {
            int sum=0;
            for(int i=0;i<5;i++)sum+=Orbit.LineBet(bet,i);
            Is(sum==bet);
        }
        int[,] rows={{0,0,0},{1,1,1},{2,2,2},{0,1,2},{2,1,0}};
        int[] place={1,6,36};
        for(int line=0;line<5;line++)
        {
            int sum=0,high=0;
            for(int n=0;n<216;n++)
            {
                var p=new Play{a=n%6*place[rows[line,0]],b=n/6%6*place[rows[line,1]],c=n/36*place[rows[line,2]]};
                int rate=Orbit.SlotRate(p,line,1);
                Is(rate==(n%6!=n/6%6?0:n%6==n/36?22:2));
                sum+=rate;
                high+=Orbit.SlotRate(p,line,5);
            }
            Is(sum==192 && high==240);
        }
        Console.WriteLine("PASS 3x3 grid, five paylines, exact stake allocation and base returns");
    }

    static void Run()
    {
        CheckSlots();
        Is(Orbit.Score("AT",0)==0 && Orbit.Score("AT",1)==11 && Orbit.Score("AT",2)==21);
        Is(Orbit.Score("A87",2)==19 && Orbit.Score("A87",3)==16 && Orbit.Score("KQ2",3)==22);
        var days=new Orbit(87);
        days.Add(); days.Start(0,true);
        days.bank=4410;
        days.seconds=.1f;
        days.Tick(.2f);
        Is(days.phase==2);
        days.Start(0,true);
        Is(days.bank==4410 && days.quota==4710);
        days.bank=36900;days.team[0].z=-19;days.Action(0,80,0);
        days.Start(0,true);
        Is(days.bank==36900 && days.quota==43050);
        days.bank=0;days.Tick(.2f);
        Is(days.phase==1);
        days.team[0].z=-19;days.Action(0,84,0);
        days.Tick(3);
        Is(Orbit.Read(days.Pack()).ending==3 && days.phase==4);
        days.Tick(7.1f);Is(days.phase==3);
        days.Tick(6);
        Is(days.phase==1 && days.round==1 && days.level==1 && days.bank==1000 && days.quota==1200 && days.tickets==3);
        Console.WriteLine("PASS carry, increasing quota, voluntary failure, cinematic, game over and restart");
        Tower();
        View.Save();
        Network.Test();
        SharedRound();
        var o = new Orbit(77);
        o.Add();
        o.Start(0);
        Is(o.phase == 0);
        o.Add();
        o.Start(0);
        Is(Orbit.Score("AA9") == 21 && Orbit.Score("KQA") == 21 && !Orbit.Red(0));
        var g = o.team[0];
        o.Action(0, 0, 100);
        Is(o.bank == 1000);
        for (int t = 0; t < Orbit.X.Length; t++)
        {
            g.x = Orbit.X[t];
            g.z = Orbit.Z[t] - 2;
            Is(!Floor.Blocked(g.x,g.z) && Orbit.Near(g.x,g.z)==t);
            if(Orbit.Multiplier(t)>1)
            {
                o.progress=0;
                o.Action(0,0,20);
                Is(o.tables[t].owner==-1);
                o.progress=3;
            }
            for (int i = 0; i < 1000; i++)
            {
                o.shift = o.seconds = 300;
                o.bank = 600;
                g.wait = o.charge = 0;
                int before = g.serial;
                o.Action(0, t == 3 ? i % 3 : 0, 20);
                if (t != 4)
                {
                    var play = o.tables[t];
                    Is(play.Moving && o.bank == 600 - 20);
                    var copy = Orbit.Read(o.Pack()).tables[t];
                    Is(copy.a == play.a && copy.b == play.b && copy.c == play.c && copy.cards == play.cards && copy.turn == play.turn);
                    if(Orbit.Kind(t)==2)
                    {
                        int gross=0;
                        for(int line=0;line<5;line++)gross+=Orbit.LineBet(copy.bet,line)*Orbit.SlotRate(copy,line,o.level);
                        Is(gross==play.gross);
                    }
                    o.shift = 300;
                    o.seconds = 300;
                    o.Tick(play.duration + .01f);
                }

                if (g.stake > 0)
                {
                    o.Action(0, i % 2 + 1, 0);
                    o.Tick(o.tables[t].duration + .01f);
                }

                if (g.stake > 0)
                {
                    o.Action(0, 2, 0);
                    o.Tick(o.tables[t].duration + .01f);
                }

                o.Tick(.5f);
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
        o.bank=0;
        o.Tick(500);
        Is(o.phase==4);
        o.Tick(Orbit.EndingDuration);
        Is(o.phase==3);
        o.Start(0);
        o.bank = 1250;
        o.team[1].x = 14;
        o.team[1].z = 15;
        o.Action(1, 80, 0);
        Is(o.phase == 2);
        Console.WriteLine("PASS 20000 rounds, snapshots, deadline and debt");
    }
}
