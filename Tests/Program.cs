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

    static void Enter(Orbit room,int floor=1)
    {
        Is(room.route==Orbit.Stop.Home);
        var g=room.team[0];
        g.x=0;g.z=4;
        room.Action(0,80,0);if(room.boarding>0)room.Tick(5.1f);
        Is(room.route==Orbit.Stop.Outbound);
        room.Tick(5);
        Is(room.route==Orbit.Stop.Entrance);
        g.z=5;room.Action(0,69+floor,0);room.Tick(2.3f);
        Is(room.route==Orbit.Stop.Casino && room.level==floor);
    }
    static void Return(Orbit room)
    {
        if(room.route==Orbit.Stop.Casino)
        {
            room.team[0].x=0;room.team[0].z=-19;room.Action(0,84,0);
        }
        Is(room.route==Orbit.Stop.Descent);
        room.Tick(2.3f);
        Is(room.route==Orbit.Stop.Pickup && room.level==1);
        room.team[0].z=-5;room.Action(0,80,0);if(room.boarding>0)room.Tick(5.1f);
        Is(room.route==Orbit.Stop.Return && room.phase==1);
        room.Tick(5);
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
        room.team[0].x=Orbit.ShopX;room.team[0].z=Orbit.ShopZ;
        room.Action(0, 100, 0);
        Is(room.tickets == 1 && room.shields==0 && room.team[0].Packed(Orbit.Shield));
        var leader=room.team[0];
        leader.x=0;leader.z=4;
        room.Action(0,80,0);
        Is(Orbit.Read(room.Pack()).team[0].seated && room.boarding>0);
        room.Action(0,85,0);Is(!leader.seated && room.boarding==0);
        Enter(room);
        room.Action(1,110,0);Is(room.shields==0);room.Action(0,110,0);room.Action(0,110,0);Is(room.shields==1);
        leader.x=-3;leader.z=-2;room.tickets=3;
        room.Action(0,101,0);Is(room.seconds==300 && room.tickets==3);
        room.tickets=1;
        leader.x=Orbit.X[20];leader.z=Orbit.Z[20]-2;
        room.Action(0,0,50);Is(room.tables[20].owner==-1 && room.bank==1000);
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
        Console.WriteLine("PASS table lock, delayed payout, contract, home shop and disconnect");
    }

    static void Tower()
    {
        var game=new Orbit(92);
        game.Add();game.Add();
        for(int day=1;day<=18;day++)
        {
            if(day==1)game.Start(0);
            Is(game.round==day && game.level==1);
            Is(game.MinBet(0)==day+4 && game.MaxBet(0)==450+50*day);
            Enter(game,game.Unlocked);
            var g=game.team[0];
            Is(game.level==1+(day-1)/3 && game.Available(game.level==1?18:18+game.level) && (game.level==6 || !game.Available(19+game.level)));
            if(day==4)
            {
                g.z=-19;game.Action(0,70,0);game.Tick(2.3f);Is(game.level==1);
                g.z=-19;game.Action(0,71,0);game.Tick(2.3f);Is(game.level==2);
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
                foreach(var one in game.crowd)foreach(var two in game.crowd)
                    if(one!=two)Is(Math.Abs(one.x-two.x)+Math.Abs(one.z-two.z)>.94f);
                if(Array.Exists(game.crowd,v=>v.amazed && v.target==0))
                {
                    saw=Array.Exists(Orbit.Read(game.Pack()).crowd,v=>v.amazed && v.target==0);
                    break;
                }
            }
            Is(saw && game.bank==bank+sum);
            game.Tick(.5f);
            int carried=game.bank=game.quota;
            Return(game);
            Is(game.phase==(day==18?2:1) && game.bank==carried);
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
        var street=new Orbit(17);
        street.Add();street.Start(0,true);
        var runner=street.team[0];
        runner.x=Orbit.ShopX;runner.z=Orbit.ShopBack-1;Is(!street.AtShop(runner));
        runner.x=0;runner.z=4;street.Action(0,80,0);street.Tick(5);
        Is(street.route==Orbit.Stop.Entrance);
        street.Action(0,93,0);
        foreach(int side in new[]{-1,1})
        {
            runner.x=0;runner.z=-5;
            for(int i=0;i<6;i++)street.Move(runner,side,0,0,.2f);
            Is(side*runner.x>9);
            for(int i=0;i<10;i++)street.Move(runner,0,1,0,.2f);
            Is(runner.z>11);
            for(int i=0;i<6;i++)street.Move(runner,-side,0,0,.2f);
            Is(Math.Abs(runner.x)<.1f && !street.AtLift(runner));
            for(int i=0;i<4;i++)street.Move(runner,0,-1,0,.2f);
            Is(runner.z>9.5f && runner.z<9.8f);
        }
        Console.WriteLine("PASS sprint around both sides, rear collision and interaction limits");
        int scenarios=0,pairs=0;
        for(int seed=0;seed<100 && pairs!=15;seed++)
        {
            var group=new Orbit(seed);group.Add();group.Add();group.Start(0);
            var donor=group.team[0];
            donor.x=0;donor.z=4;group.Action(0,80,0);group.Tick(6);group.Tick(5);
            group.Action(0,96,0);Is(group.bank==1000);
            donor.x=3;donor.z=10;group.team[1].x=3;group.team[1].z=10;
            group.bank=24;group.Action(0,96,0);Is(group.bank==24);
            group.bank=1000;group.Action(0,96,0);group.Action(1,96,0);
            Is(group.bank==975);
            var a=group.residents[1];Is(a.plan==1 || a.plan==2);
            scenarios|=a.plan;
            donor.x=-3;group.Action(0,95,0);
            int other=group.residents[0].plan;
            Is(other==1 || other==2);
            pairs|=1<<((other-1)*2+a.plan-1);
            group.Tick(15);donor.x=0;donor.z=5;group.Action(0,70,0);group.Tick(3);
            for(int k=0;k<400;k++)group.Tick(.1f);
            var clone=Orbit.Read(group.Pack()).residents[1];
            Is(clone.plan==a.plan && clone.purse==a.purse && clone.time==a.time && clone.roll==a.roll);
            if(a.plan==1)Is(a.rounds==5 && a.roll>=1 && a.roll<=6 && a.purse<=50);
            else Is(a.purse==0 && a.rounds==0);
        }
        Is(scenarios==3 && pairs==15);
        Console.WriteLine("PASS gifts, proximity, double spending, both NPC paths and snapshots");
        var market=new Orbit(88);market.Add();market.Start(0,true);
        var buyer=market.team[0];buyer.x=Orbit.ShopX;buyer.z=Orbit.ShopZ;
        int offered=0;
        for(int day=1;day<=Orbit.Goods.Length;day++)
        {
            market.round=day;market.bought=0;market.tickets=10;
            for(int slot=0;slot<3;slot++)
            {
                int item=market.Offer(slot);offered|=1<<item;
                int oldTickets=market.tickets;
                market.Action(0,100+slot,0);market.Action(0,100+slot,0);
                Is(market.tickets==oldTickets-Orbit.Prices[item] && Orbit.Read(market.Pack()).Has(item));
            }
        }
        Is(offered==(1<<Orbit.Goods.Length)-1);
        market.round=1;market.bought=0;market.beacon=0;Enter(market);
        buyer.x=-6;buyer.z=-8.5f;
        int startingBank=market.bank;
        Is(market.CanCollect(buyer));market.Action(0,81,0);
        Is(market.bank==startingBank+35 && !market.CanCollect(buyer));
        var buffs=new Orbit(123);buffs.Add();buffs.Add();buffs.Start(0);
        var member=buffs.team[0];member.x=Orbit.ShopX;member.z=Orbit.ShopZ;buffs.tickets=20;
        buffs.Action(0,102,0);buffs.Action(0,101,0);
        Is(!member.Owns(Orbit.Coin) && member.Packed(Orbit.Coin) && member.Packed(Orbit.Rewind));
        Enter(buffs);buffs.Action(0,111,0);Is(member.Packed(Orbit.Rewind));
        buffs.Action(0,112,0);Is(member.Owns(Orbit.Coin) && !member.Packed(Orbit.Coin));member.x=0;member.z=-6;buffs.bank=0;buffs.Action(0,0,20);
        var paid=buffs.tables[0];
        Is(paid.free && paid.gross>=20 && !member.Owns(Orbit.Coin) && buffs.bank==0);
        buffs.Tick(5);Is(buffs.bank==paid.gross-20);
        buffs.bank=731;buffs.Tick(.75f);
        buffs.bank=1540;buffs.shift=200;buffs.Tick(58);
        buffs.Action(0,0,20);Is(buffs.tables[0].Busy);
        buffs.seconds=11;buffs.Tick(1.5f);
        Is(buffs.seconds==9.5f && buffs.bank==1520);buffs.Action(0,111,0);
        Is(!member.Packed(Orbit.Rewind) && buffs.seconds==69.5f && buffs.bank==731 && !buffs.tables[0].Busy);
        Is(Orbit.Read(buffs.Pack()).bank==731);
        buffs.Tick(5);Is(buffs.bank==731);
        buffs.seconds=11;buffs.Tick(2);Is(buffs.seconds==9);
        member.perks=(1<<Orbit.Profit)|(1<<Orbit.Insurance);
        for(int k=0;k<24;k++){
            int who=k%2;
            buffs.team[who].x=0;buffs.team[who].z=-6;
            buffs.seconds=100;buffs.bank=500;buffs.flux=0;
            buffs.Action(who,0,20);
            var spin=buffs.tables[0];
            Is(spin.owner==who && spin.gross==(Orbit.Red(spin.a)?(who==0?44:40):(who==0?5:0)));
            buffs.Tick(5);
        }
        member.x=14;member.z=-6;
        member.perks=(1<<Orbit.DoubleWin)|(1<<Orbit.Series)|(1<<Orbit.Push);
        int hands=0;
        for(int attempt=0;hands<4 && attempt<12;attempt++){
            buffs.bank=500;buffs.flux=0;buffs.seconds=100;buffs.shift=30;
            buffs.Action(0,0,20);buffs.Tick(2);
            if(buffs.tables[1].gross>=0){buffs.Tick(5);continue;}
            member.cards="TT";member.dealer=hands==3?"TT":"T8";
            buffs.Action(0,2,0);
            Is(buffs.tables[1].gross==new[]{60,40,140,25}[hands]);
            hands++;buffs.Tick(5);
        }
        Is(hands==4 && member.wins==0 && !member.Owns(Orbit.DoubleWin));
        Console.WriteLine("PASS free wager, rewind, personal payouts, insurance, double, streak and blackjack push");
        var arcade=new Orbit(173);
        for(int id=0;id<6;id++)arcade.Add();
        arcade.Start(0);Enter(arcade);
        for(int id=0;id<6;id++)
        {
            int table=42+id;
            var player=arcade.team[id];
            player.x=Orbit.X[table];player.z=Orbit.Z[table]-2;
            arcade.Action(id,id==1?1:0,20);
            Is(arcade.tables[table].Moving && arcade.tables[table].owner==id);
        }
        Is(arcade.bank==880);
        var packed=arcade.Pack();
        var replay=Orbit.Read(packed);
        Is(packed.Length<8192);
        for(int id=0;id<6;id++)
        {
            var snapshot=replay.tables[42+id];
            Is(snapshot.owner==id && snapshot.Moving);
            if(id>=3)Is(snapshot.gross<0 && snapshot.a==0 && snapshot.duration==Orbit.FlightTime);
        }
        arcade.Tick(.25f);
        for(int id=3;id<6;id++)
        {
            arcade.Action(id,1,0);
            int payout=arcade.tables[42+id].gross;
            arcade.Action(id,1,0);
            Is(payout>=0 && arcade.tables[42+id].gross==payout);
        }
        arcade.Tick(5);
        int expectedBank=880;
        for(int id=0;id<6;id++)expectedBank+=arcade.tables[42+id].gross;
        Is(!arcade.InPlay && arcade.bank==expectedBank);
        Console.WriteLine("PASS six simultaneous cabinets, private thresholds, cashout and shared settlement");
        var styleRoom=new Orbit(42);styleRoom.Add();styleRoom.Add();styleRoom.Start(0);
        var dressed=styleRoom.team[0];
        dressed.x=Orbit.ShopX;dressed.z=Orbit.ShopZ;
        styleRoom.Action(0,200,2);styleRoom.Action(0,201,2);
        Is(dressed.outfit==2 && dressed.clothesOwned==2);
        for(int emote=0;emote<Orbit.EmoteCount;emote++)
        {
            styleRoom.Action(0,Orbit.EmoteAction+emote,0);
            var viewer=Orbit.Read(styleRoom.Pack());
            Is(viewer.team[0].pose==emote && viewer.team[0].gesture==2 && viewer.team[1].gesture<=0);
        }
        styleRoom.Tick(2.1f);styleRoom.Action(0,Orbit.EmoteAction+Orbit.EmoteCount,0);
        Is(dressed.gesture<=0);
        var appearance=dressed.outfit;
        int fitting=Orbit.TryOn(appearance,0);
        Is(fitting==1 && dressed.outfit==appearance && styleRoom.tickets==3 && dressed.clothesOwned==2);
        for(int hatStyle=1;hatStyle<=4;hatStyle++)
            for(int hairStyle=1;hairStyle<=4;hairStyle++)
            {
                int hat=Orbit.ClothingId(0,hatStyle),hair=Orbit.ClothingId(1,hairStyle);
                int combined=Orbit.TryOn(Orbit.TryOn(0,hair),hat);
                Is(Orbit.OutfitVisible(combined,0,hat) && !Orbit.OutfitVisible(combined,0,hair));
                Is(Orbit.OutfitVisible(combined,0,Orbit.CompactHair+hairStyle-1));
                Is(Orbit.OutfitVisible(Orbit.TryOn(0,hair),0,hair));
            }
        var boutique=new Orbit(8);boutique.Add();boutique.Start(0,true);
        var shopper=boutique.team[0];shopper.x=Orbit.ShopX;shopper.z=Orbit.ShopZ;
        boutique.Action(0,200,0);boutique.Action(0,201,0);
        boutique.tickets=150;
        for(int piece=0;piece<Orbit.WardrobePieces;piece++)
        {
            int category=Orbit.ClothingCategory(piece),style=Orbit.ClothingStyle(piece);
            Is(Orbit.ClothingId(category,style)==piece);
            int previous=shopper.outfit,cost=Orbit.ClothingPrice(piece),allowance=boutique.tickets;
            boutique.Action(0,140+piece,0);
            Is(shopper.outfit==Orbit.TryOn(previous,piece) && boutique.tickets==allowance-cost);
            boutique.Action(0,140+piece,0);
            Is(Orbit.WornStyle(shopper.outfit,category)==0);
            boutique.Action(0,140+piece,0);
            Is(Orbit.WornStyle(shopper.outfit,category)==style && boutique.tickets==allowance-cost);
        }
        boutique.Action(0,177,0);
        var saved=Orbit.Read(boutique.Pack()).team[0];
        Is(saved.clothesOwned==(1<<30)-1 && saved.dye==7 && saved.outfit==shopper.outfit);
        var reload=new Orbit(9);reload.Add();reload.Add();
        reload.Action(0,200,saved.clothesOwned);reload.Action(0,201,saved.outfit|(saved.dye<<14));
        reload.Action(1,200,0);reload.Action(1,201,saved.outfit|(saved.dye<<14));
        Is(reload.team[0].outfit==shopper.outfit && reload.team[0].dye==7 && reload.team[1].outfit==0);
        reload.Start(0);
        reload.phase=2;reload.Start(0);
        Is(reload.round==2 && reload.team[0].clothesOwned==Orbit.WardrobeMask);
        reload.phase=3;reload.Start(0);
        Is(reload.round==1 && reload.team[0].clothesOwned==Orbit.WardrobeMask && reload.team[1].clothesOwned==0);
        reload.round=18;reload.phase=2;reload.Start(0);
        Is(reload.round==1 && reload.team[0].clothesOwned==Orbit.WardrobeMask);
        reload.tickets=0;
        reload.team[0].x=Orbit.ShopX;reload.team[0].z=Orbit.ShopZ;
        for(int style=1;style<=6;style++)
        {
            int piece=Orbit.ClothingId(Orbit.SuitCategory,style);
            reload.Action(0,140+piece,0);
            Is(Orbit.WornStyle(reload.team[0].outfit,Orbit.SuitCategory)==style && reload.tickets==0);
        }
        Console.WriteLine("PASS all six suits after day change, failure and full campaign restart at zero tickets");
        Console.WriteLine("PASS 30 garments, mixed styles, hat fit, dye, network snapshot and profile restore");
        Is(!styleRoom.AtShopCounter(dressed));
        dressed.x=Orbit.ShopX+1.6f;dressed.z=-2.6f;
        Is(styleRoom.AtShopCounter(dressed));
        dressed.x=-3;dressed.z=-2;
        styleRoom.Action(0,140,0);styleRoom.Action(0,100,0);
        Is(styleRoom.tickets==3 && dressed.outfit==appearance && dressed.inventory==0);
        dressed.x=0;dressed.z=-5;
        for(int frame=0;frame<20 && dressed.z<3;frame++)styleRoom.Move(dressed,0,1,0,.1f);
        Is(dressed.z>=3);
        for(int frame=0;frame<26 && dressed.x>Orbit.ShopX;frame++)styleRoom.Move(dressed,-1,0,-90,.1f);
        Is(Math.Abs(dressed.x-Orbit.ShopX)<.5f);
        for(int frame=0;frame<12 && !styleRoom.AtShop(dressed);frame++)styleRoom.Move(dressed,0,-1,180,.1f);
        Is(styleRoom.AtShop(dressed));
        styleRoom.Action(0,140,0);Is(styleRoom.tickets==1 && dressed.outfit==1 && dressed.clothesOwned==3);
        styleRoom.Action(0,140,0);Is(styleRoom.tickets==1 && dressed.outfit==0);
        styleRoom.Action(0,141,0);styleRoom.Action(0,177,0);
        var styleSnapshot=Orbit.Read(styleRoom.Pack()).team[0];
        Is(styleSnapshot.dye==7 && styleSnapshot.outfit==2 && styleSnapshot.styleLoaded);
        Enter(styleRoom);dressed.x=0;dressed.z=-6;
        var ally=styleRoom.team[1];ally.x=1;ally.z=-6;ally.winChain=2;
        dressed.inventory=(1<<Orbit.Camera)|(1<<Orbit.Beacon)|(1<<Orbit.Overclock)|(1<<Orbit.GoldChip)|(1<<Orbit.Mystery);
        styleRoom.Action(0,121,0);Is(ally.photoBuff==24 && !dressed.Packed(Orbit.Camera));
        styleRoom.Action(0,119,0);Is(dressed.beaconBuff==18);
        int normalMax=styleRoom.MaxBet(0);
        styleRoom.Action(0,126,0);Is(styleRoom.MaxBet(0)==normalMax*2);
        styleRoom.Action(0,125,0);styleRoom.bank=0;
        styleRoom.Action(0,0,normalMax*2);Is(styleRoom.tables[0].free && styleRoom.bank==0);
        styleRoom.Action(0,127,0);Is(!dressed.Packed(Orbit.Mystery) && Orbit.CountBits(dressed.inventory)==1);
        styleRoom.Tick(25);Is(!dressed.Owns(Orbit.Beacon) && ally.photoBuff==0);
        styleRoom.phase=2;styleRoom.Start(0);
        Is(styleRoom.team[0].outfit==2 && styleRoom.team[0].dye==7 && styleRoom.team[0].inventory==0);
        Console.WriteLine("PASS walk from home to store, fitting without checkout, wardrobe purchases, persistence and equipment");
        var batch=new Orbit(212);batch.Add();batch.Add();batch.Start(0);Enter(batch);
        for(int i=0;i<2;i++){batch.team[i].x=Orbit.X[42];batch.team[i].z=Orbit.Z[42]-2;}
        batch.bank=10000;
        batch.team[0].perks=1<<Orbit.Coin;
        int balance=batch.bank,returns=0;
        for(int n=0;n<Play.DropLimit;n++)
        {
            int cost=n+10;
            batch.Action(0,n%2,cost);
            var drop=batch.tables[42];
            Is(drop.free==(n==0) && drop.bet==cost && drop.added==n%2);
            if(!drop.free)balance-=cost;
            returns+=drop.gross-(drop.free?cost:0);
            batch.Tick(.08f);
            Is(drop.Airborne==n+1 && batch.bank==balance);
            batch.Action(1,0,50);
            Is(batch.bank==balance && drop==batch.tables[42]);
        }
        batch.Action(0,0,30);Is(batch.bank==balance && batch.tables[42].Airborne==32);
        var syncDrops=Orbit.Read(batch.Pack()).tables[42];
        for(var drop=batch.tables[42];drop!=null;drop=drop.older)
        {
            Is(syncDrops!=null && drop.turn==syncDrops.turn && drop.a==syncDrops.a && drop.b==syncDrops.b &&
                drop.added==syncDrops.added && drop.age==syncDrops.age && drop.bet==syncDrops.bet && drop.gross==syncDrops.gross);
            syncDrops=syncDrops.older;
        }
        Is(syncDrops==null);
        batch.Tick(.62f);Is(batch.tables[42].Airborne==31);
        batch.Action(0,1,17);Is(batch.tables[42].Airborne==32);
        returns+=batch.tables[42].gross-17;
        batch.Leave(0);batch.Add();
        batch.seconds=.1f;batch.Tick(.2f);Is(batch.InPlay);
        batch.Tick(4);
        Is(!batch.InPlay && batch.bank==balance+returns && batch.tables[42].older==null);
        Console.WriteLine("PASS overlapping Plinko bets, mixed risks, cap, snapshots, disconnect and closing payouts");
        var rush=new Orbit(39);
        for(int i=0;i<6;i++)rush.Add();
        rush.Start(0);rush.team[0].x=Orbit.ShopX;rush.team[0].z=Orbit.ShopZ;rush.Action(0,101,0);
        Enter(rush);rush.shift=200;rush.bank=5000;rush.Tick(61);
        for(int player=0;player<3;player++)
        {
            var user=rush.team[player];
            user.x=Orbit.X[42+player];user.z=Orbit.Z[42+player]-2;
            for(int n=0;n<32;n++)rush.Action(player,n%2,10);
        }
        var message=rush.Pack();
        Is(message.Length<8192 && rush.bank==4040);
        var remote=Orbit.Read(message);
        for(int table=42;table<=44;table++)Is(remote.tables[table].Airborne==32);
        rush.Action(0,111,0);
        Is(!rush.InPlay && rush.bank==5000);
        rush.Tick(5);Is(rush.bank==5000);
        Console.WriteLine("PASS 96 simultaneous drops, six-player snapshot "+message.Length+" bytes, rewind cancels all");
        var party=new Orbit(94);party.Add();party.Start(0,true);Enter(party);
        var winner=party.team[0];winner.x=0;winner.z=-6;
        party.Action(0,0,120);party.tables[0].gross=300;
        int peak=0;
        for(int frame=0;frame<450;frame++)
        {
            party.Tick(.04f);
            int cheers=0;
            foreach(var a in party.crowd)
            {
                if(a.amazed)cheers++;
                foreach(var b in party.crowd)if(a!=b)
                {
                    float dx=a.x-b.x,dz=a.z-b.z;
                    Is(dx*dx+dz*dz>.98f);
                    if(a.amazed && b.amazed)Is(dx*dx+dz*dz>=3.9f);
                }
            }
            peak=Math.Max(peak,cheers);
        }
        Is(peak==3);
        Console.WriteLine("PASS 450 crowd frames, three simultaneous spectators and manual pickup");
        for(int floor=1;floor<=6;floor++)
        {
            // Catch isolated tables as furniture and cabinet positions change.
            var queue=new System.Collections.Generic.Queue<(int x,int z)>();
            var reached=new bool[81,81];
            queue.Enqueue((40,2));reached[40,2]=true;
            var directions=new[]{(-1,0),(1,0),(0,-1),(0,1)};
            while(queue.Count>0)
            {
                var cell=queue.Dequeue();
                foreach(var direction in directions)
                {
                    int x=cell.x+direction.Item1,z=cell.z+direction.Item2;
                    if(x<0 || x>=81 || z<0 || z>=81 || reached[x,z] || Floor.Blocked(x*.5f-20,z*.5f-20,floor))continue;
                    reached[x,z]=true;
                    queue.Enqueue((x,z));
                }
            }
            foreach(int table in Orbit.Floors[floor-1])
                if(!reached[(int)((Orbit.X[table]+20)*2),(int)((Orbit.Z[table]+18)*2)])
                    throw new Exception($"No route to table {table} on floor {floor}");
        }
        Console.WriteLine("PASS walkable routes from the elevator to every active table on all six floors");
        int kindsSeen=0;
        for(int run=0;run<30;run++)
        {
            var world=new Orbit(run);world.Add();world.Start(0,true);Enter(world);
            world.level=1+run%6;
            var guest=world.residents[0];guest.plan=1;guest.time=15;guest.purse=25;
            for(int frame=0;frame<45;frame++)guest.Tick(1,world,0);
            Is(world.Available(guest.table) && guest.rounds==5);
            kindsSeen|=1<<Orbit.Kind(guest.table);
            foreach(int table in Orbit.Floors[world.level-1])
            {
                float x=Orbit.X[table],z=Orbit.Z[table]-2;
                if(Floor.Blocked(x,z,world.level) || Orbit.Near(x,z,world.level)!=table)throw new Exception($"Floor {world.level}, table {table}, nearest {Orbit.Near(x,z,world.level)}");
                if(table!=4)Is(Array.FindAll(Orbit.Floors[world.level-1],i=>Orbit.Kind(i)==Orbit.Kind(table)).Length>=3);
            }
        }
        Is(kindsSeen==14);
        Console.WriteLine("PASS rotating shop, purchases, hidden collisions, three resident games");
        var days=new Orbit(87);
        days.Add(); days.Start(0,true);
        var walker=days.team[0];
        float startX=walker.x,startZ=walker.z;
        walker.x=2.9f;walker.z=Orbit.BedZ;
        days.Move(walker,1,0,90,.2f);
        Is(walker.x<Orbit.BedX-.9f);
        walker.x=startX;walker.z=startZ;
        days.Action(0,93,0);days.Move(days.team[0],0,1,0,.1f);
        Is(days.team[0].z> -4.2f);
        days.Action(0,91,0);days.Tick(.32f);Is(Orbit.Read(days.Pack()).team[0].height>1);
        days.Action(0,91,0);days.Tick(.45f);Is(days.team[0].height==0);
        Enter(days);
        days.bank=4410;
        days.seconds=.1f;
        days.Tick(.2f);
        Return(days);
        Is(days.bank==4410 && days.quota==4710);
        Enter(days);days.bank=36900;Return(days);
        Is(days.bank==36900 && days.quota==43050);
        days.bank=0;days.Tick(.2f);
        Is(days.phase==1);
        Enter(days);Return(days);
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
        Enter(o);
        var g = o.team[0];
        o.Action(0, 0, 100);
        Is(o.bank == 1000);
        for(int t=48;t<Orbit.X.Length;t++)
        {
            int kind=Orbit.Kind(t);
            o.level=1;while(o.level<=6 && !o.Available(t))o.level++;
            Is(o.level<=6);
            g.x=Orbit.X[t];g.z=Orbit.Z[t]-2;
            Is(Orbit.Near(g.x,g.z,o.level)==t);
            o.bank=50000;o.seconds=300;o.shift=400;
            int bet=o.MinBet(t);
            o.Action(0,kind==Orbit.Mines?23:0,bet);
            var board=o.tables[t];
            Is(board.owner==0 && o.bank==50000-bet);
            if(kind==Orbit.Baccarat)
            {
                var baccaratHands=board.cards.Split('/');
                int Total(string hand)
                {
                    Is(hand.Length==2 || hand.Length==3);
                    int total=0;
                    foreach(char mark in hand)
                    {
                        int rank="A23456789TJQK".IndexOf(mark)+1;
                        Is(rank>0);total+=Math.Min(rank,10);
                    }
                    return total%10;
                }
                Is(baccaratHands.Length==2 && Total(baccaratHands[0])==board.a && Total(baccaratHands[1])==board.b);
            }
            if(kind==Orbit.Keno){o.Action(0,0,0);o.Action(0,2,0);o.Action(0,30,0);Is(Orbit.CountBits(board.b)==7 && board.c==Orbit.CountBits(board.a&board.b));}
            if(kind==Orbit.DrawPoker){var before=board.cards;o.Action(0,1,0);o.Action(0,30,0);Is(board.cards[1]==before[1] && board.cards[0]!=before[0]);}
            if(kind==Orbit.IceWalk || kind==Orbit.Dragon || kind==Orbit.Mines)
            {
                o.Action(0,0,0);o.Action(0,30,0);
            }
            var snapshot=Orbit.Read(o.Pack()).tables[t];
            Is(snapshot.a==board.a && snapshot.gross==board.gross && snapshot.cards==board.cards);
            o.Tick(26);o.Tick(4);
            Is(!board.Busy && board.gross>=0 && o.bank==50000-bet+board.gross);
        }
        o.level=1;g.x=Orbit.X[3];g.z=Orbit.Z[3]-2;
        int points=0;
        for(int i=0;i<50;i++)
        {
            o.bank=1000;o.seconds=300;o.shift=300;o.Action(0,4,30);
            var dice=o.tables[3];
            o.Tick(1.57f);
            if(dice.gross<0)
            {
                points++;
                Is(dice.c==dice.a+dice.b && dice.c!=7 && dice.c!=11);
                for(int n=0;n<3 && dice.gross<0;n++)
                {
                    o.Action(0,4,0);
                    o.Tick(1.57f);
                }
            }
            o.Tick(1);
            Is(dice.gross>=0 && !o.InPlay && o.bank==970+dice.gross);
        }
        Is(points>0);
        Console.WriteLine("PASS street craps point rounds and settlement");
        Console.WriteLine("PASS Keno, color wheel, ice walk, dragon tower, draw poker, mines and baccarat");
        for (int t = 0; t < 48; t++)
        {
            o.level=1;while(o.level<=6 && !o.Available(t))o.level++;
            Is(o.level<=6);o.round=1+3*(o.level-1);
            g.x = Orbit.X[t];
            g.z = Orbit.Z[t] - 2;
            Is(!Floor.Blocked(g.x,g.z,o.level) && Orbit.Near(g.x,g.z,o.level)==t);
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
                int funds=o.bank=50000;
                int wager=Math.Max(20,o.MinBet(t));
                g.wait = o.charge = 0;
                int oldPool=o.jackpot;
                int before = g.serial;
                int kind=Orbit.Kind(t);
                int choice=kind>=7 && kind<=12?i%(kind==9?3:2):kind==3?i%3:0;
                o.Action(0,choice,wager);
                if (t != 4)
                {
                    var play = o.tables[t];
                    if(!play.Moving || o.bank!=funds-wager)throw new Exception($"Table {t} round {i}, age {play.age}, busy {play.Busy}, stake {g.stake}");
                    var copy = Orbit.Read(o.Pack()).tables[t];
                    Is(copy.a == play.a && copy.b == play.b && copy.c == play.c && copy.cards == play.cards && copy.turn == play.turn);
                    if(kind==Orbit.Plinko)Is(play.gross==wager*Orbit.Bins[choice][play.b]/10);
                    if(kind>=7 && kind<=11)
                    {
                        int a=copy.a,b=copy.b,c=copy.c;
                        int threshold=2+choice/2;
                        bool push=(kind==7 && a==threshold)||(kind==11 && a==b);
                        bool hit=kind==7?(choice%2==0?a<threshold:a>threshold):
                            kind==11?(choice==0?a>b:b>a):
                            kind==10?!(a==b && b==c) && (choice==0?a+b+c<=10:a+b+c>=11):a==choice;
                        Is(copy.gross==(push?wager:hit?kind==7?wager*115/(10*(choice%2==0?threshold:12-threshold)):wager*(kind==9?3:2):0));
                    }
                    if(Orbit.Kind(t)==2)
                    {
                        int gross=0;
                        for(int line=0;line<5;line++)gross+=Orbit.LineBet(copy.bet,line)*Orbit.SlotRate(copy,line,o.level);
                        if(o.level==6 && Orbit.SlotRate(copy,1,6)>2)gross+=oldPool+wager/10;
                        Is(gross==play.gross);
                    }
                    o.shift = 300;
                    o.seconds = 300;
                    if(kind==Orbit.Crash && i%2==0)
                    {
                        o.Tick(.6f);
                        if(play.gross<0)
                        {
                            o.Action(0,1,0);Is(play.gross==wager*Orbit.FlightRate(.6f)/100);
                            o.Action(0,1,0);
                        }
                    }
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

                o.Tick(kind==Orbit.Crash?.8f:.5f);
                Is(g.serial == before + 1 && o.bank == funds + g.delta && g.stake == 0);
                Is(Orbit.Read(o.Pack()).team[0].result == g.result);
            }
        }

        o.level=o.round=1;
        g.x=Orbit.X[2];g.z=Orbit.Z[2]-2;
        int previousBank=o.bank, previousSerial=g.serial;
        o.Action(0,0,50,expectedTable:0);
        Is(o.bank==previousBank && g.serial==previousSerial);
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
        Return(o);
        Is(o.phase==4);
        o.Tick(Orbit.EndingDuration);
        Is(o.phase==3);
        o.Start(0);
        o.bank = 1250;
        Enter(o);Return(o);
        Is(o.phase==1 && o.round==2 && o.route==Orbit.Stop.Home);
        Console.WriteLine("PASS 48000 rounds, snapshots, deadline and return");
    }
}
