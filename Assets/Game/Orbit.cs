using System;
using System.IO;

namespace Luna
{
    public sealed class Guest
    {
        public float x, z, yaw, gesture, wait, height, velocity;
        public bool sprinting,seated;
        public int perks,wins,inventory,lastPrize,winChain;
        public int clothesOwned,outfit,dye;
        public bool clothesLoaded,styleLoaded;
        public float beaconBuff,concertBuff,tonicBuff,photoBuff;
        public bool Packed(int item)=>(inventory&(1<<item))!=0;
        public bool Owns(int item)=>(perks&(1<<item))!=0;
        public int pose, table = -1, delta, serial, stake;
        public string result = "", cards = "", dealer = "";
        public float handTime;
        public Guest(int i)
        {
            x = (i % 3 - 1) * 1.3f;
            z = -16 - i / 3 * 1.4f;
        }
    }

    public sealed class Play
    {
        public int owner = -1, turn, a, b, c, bet, gross, added;
        public string cards = "", dealer = "";
        public float age, duration;
        public int[] chips;
        public bool free;
        // The head is the latest wager. Older drops share the cabinet owner and duration.
        public Play older;
        public const int DropLimit=32;
        public int Airborne
        {
            get {int n=0;for(var ball=this;ball!=null && ball.Moving;ball=ball.older)n++;return n;}
        }
        public bool CanDrop(int id)=>!Busy || (owner==id && Airborne<DropLimit);
        public void SetPath(int path,int risk)
        {
            a=path;added=risk;b=0;
            for(int n=path;n>0;n>>=1)b+=n&1;
            c=Orbit.Bins[risk][b];
        }
        internal int secret;
        internal float crashAt; // Host-only. The threshold never enters a live snapshot.
        public bool Busy => owner >= 0 && (age < duration + .42f || gross < 0);
        public bool Moving => owner >= 0 && age < duration;
    }

    public sealed partial class Orbit
    {
        public const int Plinko=12,Crash=13;
        public static readonly float[] X = {0,14,-17,14,-14,0,-17,-17,-17,-17,-17,-17,-17,14,14,-18,-13,-8,-6,5,0,0,0,0,0,0,9,18,-5,-5,6,5,6,12,6,12,6,12,6,12,6,12,-11,-11,-11,10,10,10,-17,-17,-17,-6,-5,-5,10,10,10,-11,-11,-11,-17,-17,-17,-17,-17,-17,-11,-11,-11};
        public static readonly float[] Z = {-4,-5,-5,-15,-15,3,-1,3,7,-5,-1,3,7,1,7,16,16,16,-1,-1,16,16,16,16,16,10,-15,-15,4,10,4,10,16,16,16,16,16,16,16,16,16,16,-5,1,7,-5,1,7,-5,-1,3,-1,4,10,-5,1,7,-5,1,7,-5,-1,3,-5,-1,3,-5,1,7};
        static readonly int[] kinds = {0,1,2,3,4,0,2,2,2,2,2,2,2,1,1,0,1,3,5,6,7,8,9,10,11,0,3,3,5,5,6,6,7,7,8,8,9,9,10,10,11,11,12,12,12,13,13,13,14,14,14,15,15,15,16,16,16,17,17,17,18,18,18,19,19,19,20,20,20};
        public static int Kind(int id) => id < 0 ? -1 : kinds[id];
        public static int Multiplier(int id) => id >= 15 && id<=17 ? 3 : 1;
        public static readonly float[] Radius = Array.ConvertAll(kinds,k => k==4 ? 1f : k==2 || k==3 ? 1.25f : 1.8f);
        public static readonly string[] Names = {"РУЛЕТКА","БЛЭКДЖЕК","СЛОТЫ","КОСТИ","БАР","ФОРТУНА","УТИНЫЕ БЕГА","ВЫШЕ 8","МОНЕТА","НАПЁРСТКИ","ТРИ КОСТИ","ДУЭЛЬ","ПЛИНКО","КРАШ","КЕНО","КОЛЕСО ЦВЕТОВ","ЛЕДЯНОЙ ПЕРЕХОД","БАШНЯ ДРАКОНА","ПОКЕР НА ОДНОГО","САПЁР","БАККАРА"};
        public readonly Play[] tables = new Play[X.Length];
        // One base-six number per column, top symbol in the least significant digit.
        public static int Symbol(int column,int row) => column/(row==0?1:row==1?6:36)%6;
        public static int LineRow(int line,int column) => line<3?line:line==3?column:2-column;
        public static int SlotRate(Play p,int line,int floor)
        {
            int left=Symbol(p.a,LineRow(line,0));
            if(left!=Symbol(p.b,LineRow(line,1)))return 0;
            return left==Symbol(p.c,LineRow(line,2))?(floor>=5?30:22):2;
        }
        public static int LineBet(int bet,int line) => bet/5+(line<bet%5?1:0);
        public int opening, quota;
        public int Balance => bank;
        public const float EndingDuration=10f;
        public float ending;
        bool single;
        public static int NextQuota(int carried,int nextDay)
        {
            // The first jump is gentler. Later days require at least a sixth in profit.
            int increase=nextDay==2?Math.Max(300,carried/15):Math.Max(450,carried/6);
            return carried+increase;
        }
        void CloseDay()
        {
            phase=bank>=quota?2:4;
            ending=0;
        }
        public const int Fields=46;
        public static readonly int[] Prizes={0,2,0,1,0,3,0,1,0,2,0,5,0,1,0,0};
        public static int ReturnRate(int f,int n)
        {
            if(f>=2 && f<=38)return n==f-2?36:0;
            if(n==0)return 0;
            if(f<2)return Red(n)==(f==0)?2:0;
            if(f<=40)return n%2==f-39?2:0;
            if(f<=42)return (n<=18)==(f==41)?2:0;
            return (n-1)/12==f-43?3:0;
        }
        public int tickets = 3, shields, task, progress;
        public readonly Guest[] team = new Guest[6];
        public int beacon = -1, collector = -1;
        public float bonus;
        public int bank = 1000, phase, flux, cell = 0, round = 1;
        public float seconds = 300, shift = 30, charge;
        readonly Random rng;
        public Orbit(int seed = -1)
        {
            for(int i=0;i<tables.Length;i++) tables[i]=new Play();
            rng = seed < 0 ? new Random() : new Random(seed);
        }

        public int Count
        {
            get
            {
                int n = 0;
                foreach (var g in team)
                    if (g != null)
                        n++;
                return n;
            }
        }

        public int Leader => Array.FindIndex(team, g => g != null);

        public int Add()
        {
            int i = Array.IndexOf(team, null);
            if (i >= 0)
            {
                team[i] = new Guest(i);
                if(phase==1)Spawn(i);
            }
            return i;
        }

        public void Leave(int id)
        {
            var g = team[id];
            if (g != null && g.stake > 0)
            {
                if(Kind(g.table)==Crash)EndFlight(g,false);
                else if(IsBoard(Kind(g.table)))CloseBoard(g);
                else if(IsStreetDice(g))ResolveBoard(g,100,"Возврат");
                else {tables[g.table].added = 0;Finish(g);}
            }

            foreach (var p in tables)
                if (p.owner == id)
                    for(var ball=p;ball!=null;ball=ball.older)ball.owner=6;
            if(id==Leader && g!=null && g.seated)boarding=0;
            team[id] = null;
            streak[id]=0;
            foreach(var visitor in crowd) if(visitor.target==id) visitor.target=-1;
        }

        public void Start(int id, bool solo = false)
        {
            if (id<0 || id != Leader || phase == 4 || phase == 1 || (!solo && Count < 2))
                return;
            single=solo;
            ending=0;
            int carry=Balance;
            if (phase == 2 && round<18)
            {
                round++;
                tickets += 2;
            }
            else
            {
                round = 1;
                tickets = 3;
            }

            for(int i=0;i<2;i++) residents[i]=new Resident();
            ledger=null;elapsed=0;bought=0;boostTable=-1;rewindWait=60;rewindNotice=0;
            shields = progress = 0;
            task=rng.Next(3);
            for (int i = 0; i < tables.Length; i++)
                tables[i] = new Play();
            beacon = rng.Next(4);
            collector = -1;
            bonus = 0;
            level=1;destination=1;
            ResetCrowd();
            Array.Clear(streak,0,6);
            opening=bank=round==1?1000:carry;
            quota=round==1?1200:NextQuota(bank,round);
            jackpot=500*scales[Unlocked-1];
            seconds = 300;
            charge = flux = cell = 0;
            shift = 30;
            phase = 1;
            for (int i = 0; i < 6; i++)
                if (team[i] != null)
                {
                    var previous=team[i];
                    team[i]=new Guest(i){clothesOwned=previous.clothesOwned,outfit=previous.outfit,dye=previous.dye,
                        clothesLoaded=previous.clothesLoaded,styleLoaded=previous.styleLoaded};
                }
            Stage(Stop.Home);
        }

        public static float Dist(float x, float z, int t)
        {
            x -= X[t];
            z -= Z[t];
            return (float)Math.Sqrt(x * x + z * z);
        }

        public static int Near(float x, float z,int floor=0)
        {
            int best=-1;
            float gap=1.65f;
            for(int i=0;i<X.Length;i++)
            {
                if(floor!=0 && !OnFloor(floor,i))continue;
                if((Kind(i)==2 || IsBoard(Kind(i))) && z>Z[i]+.2f) continue;
                float d=Dist(x,z,i)-Radius[i];
                if(d<gap){ best=i; gap=d; }
            }
            return best;
        }

        public void Move(Guest g, float dx, float dz, float yaw, float dt)
        {
            if(phase!=1 || Transit || g.seated || (route==Stop.Casino && seconds<=0))return;
            if (float.IsNaN(dx + dz + yaw) || Math.Abs(dx) > 1 || Math.Abs(dz) > 1 || Math.Abs(yaw) > 100000)
                return;
            float s = (g.sprinting?8.25f:4.7f) * Math.Min(dt, .2f) / Math.Max(1, (float)Math.Sqrt(dx * dx + dz * dz));
            int steps=Math.Max(1,(int)Math.Ceiling(s/.12f));
            for(int i=0;i<steps;i++)
            {
                float x=g.x+dx*s/steps,z=g.z+dz*s/steps;
                if(!Solid(x,g.z))g.x=x;
                if(!Solid(g.x,z))g.z=z;
            }
            g.yaw = yaw % 360;
        }

        // Only the host records balance changes. Casino time excludes rides and timer bonuses.
        System.Collections.Generic.Queue<(double at,int value)> ledger;
        double elapsed;
        int lastRecorded;
        void RecordBank()
        {
            if(ledger==null){ledger=new System.Collections.Generic.Queue<(double,int)>();historicalBank=bank;}
            else if(bank==lastRecorded)return;
            ledger.Enqueue((elapsed,bank));
            lastRecorded=bank;
        }
        int historicalBank;
        void TrackBank(float dt)
        {
            RecordBank();
            elapsed+=dt;
            while(ledger.Count>0 && ledger.Peek().at<=elapsed-60+0.00001)
                historicalBank=ledger.Dequeue().value;
            rewindWait=Math.Max(0,(int)Math.Ceiling(60-elapsed-.00001));
        }
        void RestoreMinute()
        {
            bank=historicalBank;
            seconds+=60;rewindNotice=4;ledger=null;
            // Discard unsettled hands and spinning tables so their payouts cannot leak across the rewind.
            for(int t=0;t<tables.Length;t++)
                if(tables[t].Busy)tables[t]=new Play{turn=tables[t].turn+1};
            foreach(var g in team)if(g!=null)
            {
                g.stake=0;g.wait=g.handTime=0;g.table=-1;g.result=g.cards=g.dealer="";
            }
        }

        // Bounded by DropLimit. Resolve oldest first even if one slow frame finishes the whole chain.
        void AdvanceDrops(int t,Play head,float dt)
        {
            var ball=head.older;
            if(ball.older!=null)AdvanceDrops(t,ball,dt);
            bool falling=ball.Moving;
            ball.age+=dt;
            if(falling && !ball.Moving)Settle(t,ball);
            if(!ball.Busy)head.older=null;
        }

        void Settle(int t,Play p)
        {
            bank += p.gross-(p.free?p.bet:0);
            if(p.owner<6 && team[p.owner]!=null)
            {
                var player=team[p.owner];
                if(player.Owns(Dividend) && p.gross>p.bet && bank>opening)
                {
                    tickets++;
                    player.perks&=~(1<<Dividend);
                }
                int gain=p.gross-p.bet;
                if(gain>0){player.lastPrize=gain;player.winChain++;}
                else {player.lastPrize=0;player.winChain=0;}
                if(gain>0)streak[p.owner]+=gain;
                else if(gain<0)streak[p.owner]=0;
                if(gain>=100*Scale || streak[p.owner]>=150*Scale)
                {
                    Celebrate(p.owner);
                    streak[p.owner]=0;
                }
            }
            if (Kind(t) == task && ++progress == 3)
                tickets += 2;
        }

        public void Tick(float dt)
        {
            if(phase==4 || phase==3)
            {
                ending+=dt;
                if(ending>=EndingDuration)phase=3;
                if(ending>=EndingDuration+6 && Leader>=0 && (single || Count>=2))Start(Leader,single);
                return;
            }
            if (phase != 1)return;
            foreach(var g in team)if(g!=null)
            {
                g.gesture-=dt;
                g.photoBuff=Math.Max(0,g.photoBuff-dt);
                g.beaconBuff=Math.Max(0,g.beaconBuff-dt);
                g.concertBuff=Math.Max(0,g.concertBuff-dt);
                g.tonicBuff=Math.Max(0,g.tonicBuff-dt);
                if(g.beaconBuff==0)g.perks&=~(1<<Beacon);
                if(g.concertBuff==0)g.perks&=~(1<<Concert);
                if(g.tonicBuff==0)g.perks&=~(1<<Tonic);
                if(g.height>0 || g.velocity>0)
                {
                    g.height+=g.velocity*dt-9*dt*dt;
                    g.velocity-=18*dt;
                    if(g.height<=0)g.height=g.velocity=0;
                }
            }
            for(int i=0;i<2;i++)residents[i].Tick(dt,this,i);
            if(route!=Stop.Casino){Journey(dt);return;}
            TickCrowd(dt);
            bonus -= dt;
            seconds -= dt;
            rewindNotice=Math.Max(0,rewindNotice-dt);
            if(ledger!=null)TrackBank(dt);
            shift -= dt;
            charge = Math.Max(0, charge - dt);
            if (shift <= 0 && seconds>0)
            {
                shift = 30;
                beacon = rng.Next(4);
                flux = rng.Next(1, 5);
                if (flux == 3)
                    seconds += 10;
                if (flux == 4)
                    bank += 60*Scale;
            }

            for (int t = 0; t < tables.Length; t++)
            {
                var p = tables[t];
                if (p.owner < 0)
                    continue;
                bool moving = p.Moving;
                if(Kind(t)==Crash && p.gross<0 && (p.age+dt>=p.crashAt || seconds<=0))
                {
                    float endAge=p.age+dt;
                    p.age=Math.Min(endAge,p.crashAt);
                    EndFlight(team[p.owner],p.age>=FlightTime);
                    p.age=endAge;
                }
                else p.age += dt;
                if(p.older!=null)AdvanceDrops(t,p,dt);
                if(moving && !p.Moving && p.gross>=0)Settle(t,p);
            }

            foreach (var g in team)
                if (g != null)
                {
                    g.wait -= dt;

                    if (g.stake > 0 && Kind(g.table)!=Crash && ((g.handTime -= dt) <= 0 || seconds <= 0))
                    {
                        if(IsBoard(Kind(g.table)))CloseBoard(g);
                        else if(IsStreetDice(g))ResolveBoard(g,100,"Возврат");
                        else {tables[g.table].added = 0;Finish(g);}
                    }
                }

            if(seconds<=0 && !InPlay)Stage(Stop.Descent);
        }

        public static bool Red(int n) => n > 0 && Array.IndexOf(new[] { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 }, n) >= 0;
        public static int Score(string cards,int visible=int.MaxValue)
        {
            int v = 0, a = 0;
            foreach (char c in cards)
            {
                if(visible--<=0)break;
                if (c == 'A')
                    a++;
                v += c == 'A' ? 11 : c >= '2' && c <= '9' ? c - '0' : 10;
            }

            while (v > 21 && a-- > 0)
                v -= 10;
            return v;
        }

        char Draw() => "A23456789TJQK"[rng.Next(13)];
        void Pay(Guest g, int gross, string msg)
        {
            int bet = g.stake;
            if (gross > bet && flux == 1)
                gross += (gross - bet) / 2;
            if (gross == 0 && flux == 2)
                gross = bet / 2;
            if (g.table != 4)
            {
                var p = tables[g.table];
                // Gross includes the stake. For a sponsored wager only net winnings are credited.
                int profit=gross-bet;
                if(profit>0)
                {
                    gross+=BonusProfit(g,profit);
                    if(g.Owns(DoubleWin)){gross+=profit;g.perks&=~(1<<DoubleWin);}
                    if(g.Owns(Series) && ++g.wins==3){gross+=100*Scale;g.wins=0;}
                }
                else
                {
                    g.wins=0;
                    if(profit==0 && Kind(g.table)==1 && g.Owns(Push))gross+=Math.Max(1,bet/4);
                    if(profit<0)
                    {
                        if(p.free)gross=bet;
                        else if(InAura(g,Beacon))gross=bet;
                        else if(g.Owns(Relief))
                        {
                            g.perks&=~(1<<Relief);
                            if(rng.Next(2)==0)gross=bet;
                            else if(g.Owns(Insurance))gross+=(-profit+3)/4;
                        }
                        else if(shields>0){gross=bet;shields--;}
                        else if(g.Owns(Insurance))gross+=(-profit+3)/4;
                    }
                }
                p.gross = gross;
                if (Kind(g.table) == 1)
                {
                    p.cards = g.cards;
                    p.dealer = g.dealer;
                    p.duration = (p.added == 2 ? 1.24f : p.added == 1 ? .5f : 0) + .52f + Math.Max(0, p.dealer.Length - 2) * .34f;
                    p.age = 0;
                }

                g.wait = p.duration + .42f;
            }
            else
            {
                bank += gross;
                g.wait = 1.45f;
            }

            g.delta = gross - bet;
            g.stake = 0;
            g.serial++;
            g.result = msg;
        }

        public const float FlightTime=9f;
        public static int FlightRate(float age)=>age>=FlightTime?1000:(int)(100*Math.Pow(10,age/FlightTime));
        public static readonly int[][] Bins={new[]{100,30,12,8,2,8,12,30,100},new[]{240,50,12,5,1,5,12,50,240}};
        void EndFlight(Guest g,bool collect)
        {
            var p=tables[g.table];
            p.a=FlightRate(p.age);
            p.b=collect?1:0;
            // A short landing phase lets the common payout path credit the bank exactly once.
            p.duration=p.age+.32f;
            p.cards=collect?"Выплата":"Взрыв";
            Pay(g,collect?(int)((long)p.bet*p.a/100):0,p.cards);
        }

        void Finish(Guest g)
        {
            int me = Score(g.cards);
            if (g.dealer.Length == 1)
                g.dealer += Draw();
            while (me <= 21 && Score(g.dealer) < 17)
                g.dealer += Draw();
            int d = Score(g.dealer);
            bool nat = me == 21 && g.cards.Length == 2, house = d == 21 && g.dealer.Length == 2;
            int pay = me > 21 ? 0 : house ? (nat ? g.stake : 0) : nat ? g.stake * 5 / 2 : d > 21 || me > d ? 2 * g.stake : me == d ? g.stake : 0;
            Pay(g, pay, g.cards + "  /  " + g.dealer);
        }

        public const int EmoteAction=210, EmoteCount=8;
        public void Action(int id,int choice,int bet,int[] chips=null,int expectedTable=-1)
        {
            var g=team[id];
            if(g==null)return;
            if(choice==200){RestoreClothes(g,bet);return;}
            if(choice==201){RestoreOutfit(g,bet);return;}
            if(phase!=1 || Transit)return;
            if(choice>=140 && choice<140+WardrobePieces){Wear(g,choice-140);return;}
            if(choice>=170 && choice<178){if(CanDress(g))g.dye=choice-170;return;}
            if(choice==85 && g.seated)
            {
                g.seated=false;
                if(id==Leader)boarding=0;
                return;
            }
            if(g.seated)return;
            if(choice==95 || choice==96)
            {
                int i=choice-95;
                if(NearResident(g)==i && bank>=Gift && residents[i].plan==0)
                {
                    bank-=Gift;
                    var r=residents[i];
                    r.seed=rng.Next();
                    r.plan=(byte)(route==Stop.Pickup?2:1+(r.seed&1));
                    r.purse=Gift;
                }
                return;
            }
            if(choice==91)
            {
                if(g.height==0 && g.velocity==0)g.velocity=6.4f;
                return;
            }
            if(choice==93 || choice==94){g.sprinting=choice==93;return;}
            if(choice==90 || choice==92)choice+=EmoteAction-90;
            if(choice>=EmoteAction && choice<EmoteAction+EmoteCount)
            {
                g.pose=choice-EmoteAction;
                g.gesture=2;
                return;
            }
            if(choice==80){BoardCar(id);return;}
            if(choice>=100 && choice<=102){Purchase(g,choice-100);return;}
            if(seconds<=0)return;
            if(choice>=70 && choice<=75){Ride(id,choice-69);return;}
            if(route!=Stop.Casino)return;
            if(choice>=110 && choice<110+Goods.Length){Activate(g,choice-110);return;}
            if(choice==84)
            {
                if(id==Leader && AtElevator(g) && !InPlay)Stage(Stop.Descent);
                return;
            }
            if(choice==81)
            {
                if(!CanCollect(g))return;
                bank+=TokenValue;collector=id;beacon=-1;bonus=3;
                return;
            }
            int t = Near(g.x, g.z,level);
            if ((expectedTable>=0 && expectedTable!=t) || !Available(t) || (t == 4 && g.wait > 0))
                return;
            if (g.stake > 0)
            {
                if(IsStreetDice(g))
                {
                    if(t==g.table && choice==4 && !tables[t].Moving)RollStreetDice(g);
                    return;
                }
                if(IsBoard(Kind(g.table)))
                {
                    if(t==g.table && tables[t].owner==id)BoardAction(g,Kind(t),choice);
                    return;
                }
                if(Kind(g.table)==Crash)
                {
                    if(t==g.table && choice==1 && tables[t].owner==id && tables[t].age>0 && tables[t].gross<0)EndFlight(g,true);
                    return;
                }
                if (t != g.table || tables[g.table].Moving || tables[g.table].owner != id)
                    return;
                var hand = tables[g.table];
                hand.added = 0;
                if(choice==3 && !hand.free && level>=3 && g.cards.Length==2 && bank>=g.stake)
                {
                    bank-=g.stake;
                    g.stake*=2;
                    hand.bet=g.stake;
                    g.cards+=Draw();
                    hand.added=1;
                    Finish(g);
                }
                else if (choice == 1)
                {
                    g.cards += Draw();
                    hand.added = 1;
                    hand.cards = g.cards;
                    hand.age = 0;
                    hand.duration = .46f;
                    if (Score(g.cards) >= 21)
                        Finish(g);
                }
                else if (choice == 2)
                    Finish(g);
                return;
            }

            if (t == 4)
            {
                if (charge > 0)
                    return;
                g.table = t;
                charge = 22;
                cell++;
                Pay(g, BarTips, "ЧАЕВЫЕ  " + cell);
                return;
            }

            if (Multiplier(t)>1 && progress<3) return;
            int kind=Kind(t);
            if(chips!=null)
            {
                if(kind!=0 || chips.Length!=Fields)return;
                bet=0;
                foreach(int amount in chips)
                {
                    if(amount<0 || amount>MaxBet(t)-bet || (amount>0 && amount<MinBet(t)))return;
                    bet+=amount;
                }
            }
            int lastChoice=IsBoard(kind)?kind==Mines?23:kind==Baccarat?2:kind==ColorWheel?3:0:kind==7?19:kind==Crash?0:kind>=7?(kind==9?2:1):kind==0 ? Fields-1 : kind==6 ? 3 : kind==3 ? 4 : 0;
            if (bet<MinBet(t) || bet>MaxBet(t) || bet>Funds(g) || choice<0 || choice>lastChoice || (kind==3 && choice==3 && level<2))
                return;
            var previous=tables[t];
            if(kind==Plinko?!previous.CanDrop(id):previous.Busy)return;
            var play = new Play
            {
                owner = id,
                turn = tables[t].turn + 1,
                bet = bet,
                gross = -1,
                duration = kind>=7?2.25f:kind==5?4.3f:kind==6?5.5f:kind == 0 ? 3.25f : kind == 1 ? 1.24f : kind == 2 ? 2.28f : 1.56f
            };
            tables[t] = play;
            g.table = t;
            if(g.Owns(GoldChip)){play.free=true;g.perks&=~(1<<GoldChip);}
            else if(g.Owns(Coin) && bet<=FreeLimit){play.free=true;g.perks&=~(1<<Coin);}
            if(!play.free)bank-=bet;
            g.stake = bet;
            if(kind==3 && choice==4)
            {
                play.added=4;
                RollStreetDice(g);
            }
            else if(IsBoard(kind))
            {
                play.duration=0;
                OpenBoard(g,kind,choice);
            }
            else if(kind==Crash)
            {
                play.duration=FlightTime;
                double peak=Math.Min(10,Math.Max(1,.96/(1-rng.NextDouble())));
                play.crashAt=peak>=10?FlightTime:(float)(Math.Log10(peak)*FlightTime);
            }
            else if(kind==Plinko)
            {
                play.duration=3.15f;
                play.SetPath(rng.Next(256),choice);
                if(previous.owner==id && previous.Busy)
                {
                    play.older=previous;
                    var tail=play;
                    for(int n=1;n<Play.DropLimit && tail.older!=null;n++)tail=tail.older;
                    tail.older=null; // Trim only settled markers when all slots are occupied.
                }
                play.cards="×"+(play.c/10f).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture);
                Pay(g,(int)((long)bet*play.c/10),play.cards);
            }
            else if(kind>=7)
            {
                play.added=choice;
                int result;
                if(kind==7)
                {
                    play.a=rng.Next(13);
                    int threshold=2+choice/2;
                    play.b=threshold;
                    int hits=(choice&1)==0?threshold:12-threshold;
                    int payoff=play.a==threshold?bet:(choice%2==0?play.a<threshold:play.a>threshold)?(int)((long)bet*115/(10*hits)):0;
                    play.cards="Карта "+Ranks[play.a]+"   •   Порог "+Ranks[threshold];
                    Pay(g,payoff,play.cards);
                    return;
                }
                else if(kind==8 || kind==9)result=play.a=rng.Next(kind==8?2:3);
                else if(kind==10)
                {
                    play.a=rng.Next(1,7);play.b=rng.Next(1,7);play.c=rng.Next(1,7);
                    result=play.a==play.b && play.b==play.c?2:play.a+play.b+play.c<=10?0:1;
                }
                else
                {
                    play.a=rng.Next(13);play.b=rng.Next(13);
                    result=play.a==play.b?-1:play.a>play.b?0:1;
                }
                play.cards=SpecialResult(kind,play);
                Pay(g,result<0?bet:result==choice?bet*(kind==9?3:2):0,play.cards);
            }
            else if (kind == 0)
            {
                int n = rng.Next(37);
                play.a = n;
                bool red = Red(n);
                play.chips=chips==null?new int[Fields]:(int[])chips.Clone();
                if(chips==null)play.chips[choice]=bet;
                int gross=0;
                for(int field=0;field<Fields;field++)gross+=play.chips[field]*ReturnRate(field,n);
                Pay(g,gross,n+(n==0?" ZERO":red?" RED":" BLACK"));
            }
            else if(kind==5)
            {
                play.a=rng.Next(Prizes.Length);
                int mult=Prizes[play.a];
                Pay(g,mult==0?bet/5:bet*mult,mult==0?"Возврат ×0.2":"×"+mult);
            }
            else if(kind==6)
            {
                play.a=rng.Next(4);
                play.b=choice;
                play.c=rng.Next(1000);
                Pay(g,play.a==choice?bet*4:0,"ФИНИШ  "+(play.a+1));
            }
            else if (kind == 1)
            {
                g.cards = "" + Draw() + Draw();
                g.dealer = "" + Draw();
                play.cards = g.cards;
                play.dealer = g.dealer;
                play.added = 2;
                g.handTime = 18;
                g.result = "";
                if (Score(g.cards) == 21)
                    Finish(g);
            }
            else if (kind == 2)
            {
                play.a=rng.Next(216);
                play.b=rng.Next(216);
                play.c=rng.Next(216);
                int reward=0,hits=0;
                for(int line=0;line<5;line++)
                {
                    int rate=SlotRate(play,line,level);
                    reward+=LineBet(bet,line)*rate;
                    if(rate>0)hits++;
                }
                if(level==6)
                {
                    jackpot+=bet/10;
                    if(SlotRate(play,1,level)>2){reward+=jackpot; jackpot=500*Scale;}
                }
                Pay(g,reward,"ЛИНИЙ  "+hits+" / 5");
            }
            else
            {
                int a = rng.Next(1, 7), b = rng.Next(1, 7), n = a + b;
                play.a = a;
                play.b = b;
                Pay(g, choice==3 ? (a==b?6*bet:0) : choice == 2 ? (n == 7 ? 6 * bet : 0) : n != 7 && (choice == 0) == (n < 7) ? 2 * bet : 0, a + " + " + b + " = " + n);
            }
        }

        public const string Ranks="23456789TJQKA";
        static string SpecialResult(int kind,Play p)
        {
            if(kind==7)return p.a==6?"8 • ВОЗВРАТ":"КАРТА  "+Ranks[p.a];
            if(kind==8)return p.a==0?"ОРЁЛ":"РЕШКА";
            if(kind==9)return "ШАР ПОД № "+(p.a+1);
            if(kind==10)return p.a==p.b && p.a==p.c?"ТРИПЛ • ПРОИГРЫШ":"СУММА  "+(p.a+p.b+p.c);
            return Ranks[p.a]+"   /   "+Ranks[p.b]+(p.a==p.b?" • НИЧЬЯ":"");
        }

        public byte[] Pack()
        {
            using (var m = new MemoryStream())
            using (var w = new BinaryWriter(m))
            {
                w.Write(Wire.Protocol);
                WriteFloor(w);
                w.Write(opening);w.Write(quota);
                w.Write(tickets);
                w.Write(shields);
                w.Write(task);
                w.Write(progress);
                foreach (var p in tables)
                {
                    w.Write(p.owner);
                    if(p.owner<0)continue;
                    w.Write(p.turn);
                    w.Write(p.chips!=null);
                    if(p.chips!=null)foreach(int chip in p.chips)w.Write(chip);
                    w.Write(p.a);
                    w.Write(p.b);
                    w.Write(p.c);
                    w.Write(p.bet);w.Write(p.free);
                    w.Write(p.gross);
                    w.Write(p.added);
                    w.Write(p.cards);
                    w.Write(p.dealer);
                    w.Write(p.age);
                    w.Write(p.duration);
                    for(var ball=p.older;ball!=null;ball=ball.older)
                    {
                        w.Write(true);w.Write((byte)ball.a);w.Write((byte)ball.added);
                        w.Write(ball.age);w.Write(ball.bet);w.Write(ball.gross);w.Write(ball.free);
                    }
                    w.Write(false);
                }

                w.Write(beacon);
                w.Write(collector);
                w.Write(bonus);
                w.Write(bank);
                w.Write(ending);
                w.Write(phase);
                w.Write(flux);
                w.Write(cell);
                w.Write(round);
                w.Write(seconds);
                w.Write(shift);
                w.Write(charge);
                foreach (var g in team)
                {
                    w.Write(g != null);
                    if (g == null)
                        continue;
                    w.Write(g.x);
                    w.Write(g.z);
                    w.Write(g.yaw);
                    w.Write(g.gesture);
                    w.Write(g.wait);
                    w.Write(g.pose);
                    w.Write(g.table);
                    w.Write(g.delta);
                    w.Write(g.serial);
                    w.Write(g.stake);w.Write(g.perks);w.Write(g.inventory);w.Write(g.wins);
                    w.Write(g.clothesLoaded);w.Write(g.styleLoaded);w.Write(g.clothesOwned);w.Write(g.outfit);w.Write(g.dye);
                    w.Write(g.lastPrize);w.Write(g.winChain);w.Write(g.beaconBuff);w.Write(g.concertBuff);w.Write(g.tonicBuff);w.Write(g.photoBuff);
                    w.Write(g.result);
                    w.Write(g.cards);
                    w.Write(g.dealer);
                    w.Write(g.handTime);w.Write(g.height);w.Write(g.sprinting);w.Write(g.seated);
                }

                return m.ToArray();
            }
        }

        public static Orbit Read(byte[] b)
        {
            using (var r = new BinaryReader(new MemoryStream(b)))
            {
                if(r.ReadByte()!=Wire.Protocol)throw new InvalidDataException("Different multiplayer version");
                var o = new Orbit();
                o.ReadFloor(r);
                o.opening=r.ReadInt32();o.quota=r.ReadInt32();
                o.tickets=r.ReadInt32();
                o.shields=r.ReadInt32();
                o.task=r.ReadInt32();
                o.progress=r.ReadInt32();
                foreach (var p in o.tables)
                {
                    p.owner = r.ReadInt32();
                    if(p.owner<0)continue;
                    p.turn = r.ReadInt32();
                    if(r.ReadBoolean()){p.chips=new int[Fields];for(int f=0;f<Fields;f++)p.chips[f]=r.ReadInt32();}
                    p.a = r.ReadInt32();
                    p.b = r.ReadInt32();
                    p.c = r.ReadInt32();
                    p.bet = r.ReadInt32();p.free=r.ReadBoolean();
                    p.gross = r.ReadInt32();
                    p.added = r.ReadInt32();
                    p.cards = r.ReadString();
                    p.dealer = r.ReadString();
                    p.age = r.ReadSingle();
                    p.duration = r.ReadSingle();
                    var tail=p;
                    for(int n=1;r.ReadBoolean();n++)
                    {
                        if(n>=Play.DropLimit)throw new InvalidDataException();
                        var ball=new Play{owner=p.owner,turn=p.turn-n,duration=p.duration};
                        ball.SetPath(r.ReadByte(),r.ReadByte());
                        ball.age=r.ReadSingle();ball.bet=r.ReadInt32();ball.gross=r.ReadInt32();ball.free=r.ReadBoolean();
                        tail.older=ball;tail=ball;
                    }
                }

                o.beacon = r.ReadInt32();
                o.collector = r.ReadInt32();
                o.bonus = r.ReadSingle();
                o.bank = r.ReadInt32();
                o.ending = r.ReadSingle();
                o.phase = r.ReadInt32();
                o.flux = r.ReadInt32();
                o.cell = r.ReadInt32();
                o.round = r.ReadInt32();
                o.seconds = r.ReadSingle();
                o.shift = r.ReadSingle();
                o.charge = r.ReadSingle();
                for (int i = 0; i < 6; i++)
                    if (r.ReadBoolean())
                        o.team[i] = new Guest(i)
                        {
                            x = r.ReadSingle(),
                            z = r.ReadSingle(),
                            yaw = r.ReadSingle(),
                            gesture = r.ReadSingle(),
                            wait = r.ReadSingle(),
                            pose = r.ReadInt32(),
                            table = r.ReadInt32(),
                            delta = r.ReadInt32(),
                            serial = r.ReadInt32(),
                            stake = r.ReadInt32(),perks=r.ReadInt32(),inventory=r.ReadInt32(),wins=r.ReadInt32(),
                            clothesLoaded=r.ReadBoolean(),styleLoaded=r.ReadBoolean(),clothesOwned=r.ReadInt32(),outfit=r.ReadInt32(),dye=r.ReadInt32(),
                            lastPrize=r.ReadInt32(),winChain=r.ReadInt32(),beaconBuff=r.ReadSingle(),concertBuff=r.ReadSingle(),tonicBuff=r.ReadSingle(),photoBuff=r.ReadSingle(),
                            result = r.ReadString(),
                            cards = r.ReadString(),
                            dealer = r.ReadString(),
                            handTime = r.ReadSingle(),height=r.ReadSingle(),sprinting=r.ReadBoolean(),seated=r.ReadBoolean()
                        };
                return o;
            }
        }
    }
}
