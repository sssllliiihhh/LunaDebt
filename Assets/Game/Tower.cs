using System;
using System.IO;

namespace Luna
{
    public sealed partial class Orbit
    {
        public static readonly string[] Titles={"Бархат","Янтарь","Изумруд","Сапфир","Аметист","Корона"};
        public static readonly string[] Perks={"Основной зал","Старше или младше","Орёл и решка","Напёрстки","Три кости","Дуэль карт"};
        static readonly int[] scales={1,2,5,10,25,50};
        public int level=1, jackpot;
        public int Unlocked => Math.Min(6,1+(round-1)/3);
        public int Scale => scales[level-1];
        public int MinBet(int table) => (round+4)*Scale*Multiplier(table);
        public int MaxBet(int table) => (500+50*(round-1))*Scale*Multiplier(table)*(level>=4 && Kind(table)==0?2:1)*(boostTable==table?2:1);
        // One roster drives rendering, input, server validation and navigation.
        public static readonly int[][] Floors=Layout();
        static int[][] Layout()
        {
            var result=new int[6][];
            for(int f=1;f<=6;f++)
            {
                var ids=new System.Collections.Generic.List<int>{0,5,25,1,13,14,4};
                if(f==2)ids.AddRange(new[]{48,49,50,51,52,53});
                else if(f==4)ids.AddRange(new[]{60,61,62});
                else if(f==5)ids.AddRange(new[]{63,64,65});
                else ids.AddRange(f%2==1?new[]{2,6,7,8}:new[]{9,10,11,12});
                if(f!=2 && f!=4)ids.AddRange(new[]{3,26,27});
                if(f%2==1 || f==6)ids.AddRange(new[]{18,28,29});
                if(f%2==0 || f==5)ids.AddRange(new[]{19,30,31});
                if(f==4)ids.AddRange(new[]{57,58,59});
                else if(f==6)ids.AddRange(new[]{66,67,68});
                else ids.AddRange(new[]{42,43,44});
                if(f==3)ids.AddRange(new[]{54,55,56});
                else ids.AddRange(new[]{45,46,47});
                if(f>=2)ids.AddRange(new[]{18+f,32+2*(f-2),33+2*(f-2)});
                ids.Add(15+(f-1)%3);
                result[f-1]=ids.ToArray();
            }
            return result;
        }
        public static bool OnFloor(int floor,int table)=>floor>=1 && floor<=6 && Array.IndexOf(Floors[floor-1],table)>=0;
        public bool Available(int table)=>OnFloor(level,table);
        public string RoomName(int room)
        {
            if(room==1)return "ЛИФТ";
            string names="";
            foreach(int t in Floors[level-1])
            {
                if(Floor.Room(X[t],Z[t])!=room)continue;
                string name=Names[Kind(t)];
                if(!names.Contains(name))names+=(names.Length==0?"":" / ")+name;
            }
            return names.Length==0?"ЛАУНЖ":room==6?"VIP "+names:names;
        }
        public const int Shield=0,Rewind=1,Coin=2,Profit=3,Insurance=4,Push=5,DoubleWin=6,Series=7;
        public int boostTable=-1;
        public static readonly string[] Goods={"ЩИТ","ОТМОТКА","ФРИБЕТ","ДИВИДЕНДЫ","СТРАХОВКА","НИЧЬЯ","ДУБЛЬ","СЕРИЯ","ШАНС ВОЗВРАТА","МАЯК","ТОНИК","ФОТО","КОНЦЕРТ","ПРЕМИЯ","РИСК ПРИБЫЛЬЮ","ЗОЛОТАЯ ФИШКА","ФОРСАЖ СТОЛА","СЮРПРИЗ","УСИЛИТЕЛЬ"};
        public static readonly string[] Effects={
            "Возврат первой\nпроигранной ставки","Вернуть время\nи банк на 1 мин","Бесплатная ставка\nЛимит от 100",
            "+20% к прибыли\nс каждой победы","На 25% меньше\nпотерь со ставок","Ничья в блэкджеке\n+25% от ставки",
            "Удвоит прибыль\nс первой победы","За 3 победы подряд\nот 100 монет",
            "Шанс вернуть\nследующую потерю","Защита рядом\n18 секунд","Прибыль +35%\n24 секунды",
            "Другу на серии\n+25% на 24 секунды","Прибыль рядом +20%\n24 секунды","Билет за выход\nвыше банка дня",
            "Последняя прибыль\n×3 или потеря","Одна бесплатная\nставка до лимита","Лимит этого стола\nудвоен до смены этажа",
            "Случайный предмет\nв сумку","Ещё +10% с бафом\nна прибыль"};
        public static readonly int[] Prices={2,2,1,2,2,1,1,2,1,3,2,2,2,2,1,3,2,2,2};
        public int bought;
        public int Offer(int slot)=>(3*(round-1)+slot)%Goods.Length;
        public bool Has(int item)=>(bought&(1<<item))!=0;
        public int TokenValue=>35*Scale;
        public int BarTips=>75*Scale;
        public int FreeLimit=>100*Scale;
        public int Funds(Guest g)
        {
            if(g.Owns(GoldChip))
            {
                int table=Near(g.x,g.z,level);
                if(table>=0)return Math.Max(bank,MaxBet(table));
            }
            return g.Owns(Coin)?Math.Max(bank,FreeLimit):bank;
        }
        public bool CanCollect(Guest g)
        {
            if(route!=Stop.Casino || beacon<0 || seconds<=0)return false;
            float dx=g.x-(beacon%2==0?-6:6),dz=g.z-(beacon<2?-7:7);
            return dx*dx+dz*dz<=3.24f;
        }
        public int rewindWait=60;
        public float rewindNotice;
        void Purchase(Guest g,int slot)
        {
            if(!AtShop(g))return;
            int item=Offer(slot);
            if(Has(item) || tickets<Prices[item])return;
            tickets-=Prices[item];
            bought|=1<<item;
            g.inventory|=1<<item;
        }
        void Activate(Guest g,int item)
        {
            if(route!=Stop.Casino || seconds<=0 || !g.Packed(item))return;
            if(item==Rewind)
            {
                if(rewindWait!=0 || ledger==null)return;
                RestoreMinute();
            }
            else if(item==Shield)shields++;
            else if(item==Overclock)
            {
                int table=Near(g.x,g.z,level);
                if(!Available(table) || Kind(table)==4 || boostTable>=0)return;
                boostTable=table;
            }
            else if(!ApplyEquipment(g,item))return;
            g.inventory&=~(1<<item);
        }
        public static bool AtElevator(Guest g) => Math.Abs(g.x)<2.8f && g.z<-17.75f;
        public bool InPlay => Array.Exists(tables,p=>p.Busy);
        public enum Stop { Home, Outbound, Entrance, Lift, Casino, Descent, Pickup, Return }
        public Stop route;
        public float trip,boarding;
        public int destination;
        public const float DriveTime=4.5f,LiftTime=2.2f;
        public bool Transit => route==Stop.Outbound || route==Stop.Lift || route==Stop.Descent || route==Stop.Return;
        public bool AtCar(Guest g) => Math.Abs(g.x)<4.4f && (route==Stop.Home?g.z>3 && g.z<9.3f:route==Stop.Pickup && g.z< -4 && g.z> -10.3f);
        public const float ShopX=-10.55f,ShopZ=-1.1f,ShopFront=1.6f,ShopBack=-4.85f,ShopHalfWidth=3.05f;
        public bool AtShop(Guest g)=>phase==1 && route==Stop.Home && g!=null && !g.seated &&
            Math.Abs(g.x-ShopX)<2.24f && g.z>ShopBack+1.3f && g.z<ShopFront-.4f;

        public bool AtShopCounter(Guest g)=>AtShop(g) && g.x>ShopX+.83f && g.z<ShopBack+3.08f;

        static bool ShopBlocked(float x,float z)
        {
            float dx=Math.Abs(x-ShopX);
            if(dx>ShopHalfWidth+.25f || z<ShopBack-.24f || z>ShopFront+.22f)return false;
            if(dx>ShopHalfWidth-.27f || z<ShopBack+.28f)return true;
            if(z>ShopFront-.31f && dx>1.04f)return true;
            if(z<ShopBack+1.48f)return true;
            return dx>2.45f && z<.32f;
        }
        public bool AtLift(Guest g) => route==Stop.Casino?AtElevator(g):route==Stop.Entrance && Math.Abs(g.x)<2.7f && g.z>4 && g.z<6.1f;
        public int Boarded
        {
            get {int n=0;foreach(var g in team)if(g!=null && g.seated)n++;return n;}
        }

        void Spawn(int id)
        {
            var g=team[id];
            g.x=(id%3-1)*1.3f;
            g.z=(route==Stop.Home?-5:route==Stop.Entrance?-3:route==Stop.Pickup?3:-16)-id/3*1.35f;
            g.yaw=route==Stop.Pickup?180:0;
            g.height=g.velocity=0;g.sprinting=g.seated=false;g.table=-1;
        }
        void Stage(Stop next)
        {
            trip=boarding=0;
            route=next;
            for(int i=0;i<6;i++)if(team[i]!=null)Spawn(i);
        }
        void Ride(int id,int floor)
        {
            if((route==Stop.Casino && floor==level) || id!=Leader || floor<1 || floor>Unlocked || !AtLift(team[id]) || InPlay)return;
            destination=floor;
            Stage(Stop.Lift);
        }
        void BoardCar(int id)
        {
            var g=team[id];
            if(!AtCar(g))return;
            g.seated=true;
            if(id==Leader && boarding==0)boarding=5;
            if(Boarded==Count)Stage(route==Stop.Home?Stop.Outbound:Stop.Return);
        }
        void Journey(float dt)
        {
            if((route==Stop.Home || route==Stop.Pickup) && ((boarding>0 && (boarding-=dt)<=0) || (Count>0 && Boarded==Count)))
            {
                Stage(route==Stop.Home?Stop.Outbound:Stop.Return);
                return;
            }
            if(!Transit)return;
            trip+=dt;
            if(route==Stop.Lift && trip>=LiftTime)
            {
                if(Has(Rewind) && ledger==null && rewindWait>0)RecordBank();
                if(level!=destination)boostTable=-1;
                level=destination;
                for(int i=0;i<tables.Length;i++)tables[i]=new Play();
                ResetCrowd();
                Stage(Stop.Casino);
            }
            else if(route==Stop.Descent && trip>=LiftTime){level=1; Stage(Stop.Pickup);}
            else if(route==Stop.Outbound && trip>=DriveTime)Stage(Stop.Entrance);
            else if(route==Stop.Return && trip>=DriveTime)
            {
                CloseDay();
                if(phase==2 && round<18)Start(Leader,single);
            }
        }
        public const float BedX=4.42f,BedZ=-5.2f;
        bool Solid(float x,float z)
        {
            if(route==Stop.Casino)return Floor.Blocked(x,z,level);
            float a=Math.Abs(x);
            if(Math.Max(a,Math.Abs(z))>14.25f)return true;
            bool home=route==Stop.Home;
            float front=home?z:-z;
            if(a<4.4f && Math.Abs(front-(home?6.25f:7.2f))<1.49f)return true;
            if(Math.Abs(a-6)<.58f && front>(home?4.38f:5.9f) && front<8.6f)return true;
            if(a>3.9f && a<6.7f && Math.Abs(front-8.1f)<.65f)return true;
            if(home)
                return (Math.Abs(z-1)<.56f && a>1.52f && a<6.55f) ||
                    (Math.Abs(a-6)<.59f && z> -8.56f && z<1.5f) ||
                    (a<6.55f && Math.Abs(z+8)<.55f) ||
                    ShopBlocked(x,z) ||
                    (x>BedX-1.32f && x<5.8f && z<BedZ+2.62f && z> -7.8f);
            return (a>5.45f && a<6.56f && z> -3.45f && z<7.55f) ||
                (Math.Abs(a-5.48f)<.8f && z> -2.8f && z<6) ||
                (a<7.93f && z>5.95f && z<7.76f) ||
                (a<4.76f && z>=7.76f && z<9.66f);
        }

        public sealed class Visitor
        {
            public float x,z,yaw,time;
            public int target=-1, node, next, goal;
            public bool amazed;
        }
        public readonly Visitor[] crowd=new Visitor[14];
        readonly int[] streak=new int[6];
        readonly Random roaming=new Random(174);
        const int Side=41, Nodes=Side*Side;
        static int XAt(int n)=>n%Side-20;
        static int ZAt(int n)=>n/Side-20;
        static readonly int[] steps={1,-1,Side,-Side};
        static class Grid { internal static readonly bool[][] maps=Array.ConvertAll(new[]{1,2,3,4,5,6},Walkable); }
        bool[] Open=>Grid.maps[level-1];
        static bool[] Walkable(int floor)
        {
            var ok=new bool[Nodes];
            for(int n=0;n<Nodes;n++)
                ok[n]=Math.Abs(XAt(n))<20 && Math.Abs(ZAt(n))<20 && !Floor.Blocked(XAt(n),ZAt(n),floor);
            return ok;
        }
        int RandomNode()
        {
            int n;
            do n=roaming.Next(Nodes); while(!Open[n]);
            return n;
        }
        void ResetCrowd()
        {
            Array.Clear(crowd,0,crowd.Length);
            for(int i=0;i<crowd.Length;i++)
            {
                int n;
                do n=RandomNode();while(Occupied(null,n));
                crowd[i]=new Visitor{x=XAt(n),z=ZAt(n),node=n,next=n,goal=RandomNode()};
            }
        }
        // Route on a shared metre grid. Keep the search buffers off the snapshot path.
        int[] queue, parent;
        bool Occupied(Visitor self,int node)
        {
            foreach(var v in crowd)
                if(v!=null && self!=v && (v.node==node || v.next==node ||
                    (v.amazed && Squared(XAt(node)-v.x,ZAt(node)-v.z)<2.1f)))return true;
            foreach(var resident in residents)
                if(resident.table>=0 && (resident.node==node || resident.next==node))return true;
            return false;
        }
        int Step(int from,int to,Visitor self=null)
        {
            if(queue==null){queue=new int[Nodes]; parent=new int[Nodes];}
            Array.Clear(parent,0,Nodes);
            // Mark the entire reserved route segment so a detour does not oscillate.
            if(self!=null)
            {
                foreach(var v in crowd)
                {
                    if(v==null || v==self)continue;
                    parent[v.node]=parent[v.next]=-1;
                    if(v.amazed)
                        for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++)
                            parent[v.node+dx+dz*Side]=-1;
                }
                foreach(var r in residents)
                    if(r.table>=0)parent[r.node]=parent[r.next]=-1;
            }
            parent[from]=from;
            queue[0]=from;
            int count=1;
            for(int head=0;head<count;head++)
            {
                int n=queue[head];
                if(n==to)
                {
                    while(parent[n]!=from)n=parent[n];
                    return n;
                }
                foreach(int d in steps)
                {
                    int k=n+d;
                    if(!Open[k] || parent[k]!=0)continue;
                    parent[k]=n;
                    queue[count++]=k;
                }
            }
            return from;
        }
        static float Squared(float x,float z)=>x*x+z*z;
        void Celebrate(int winner)
        {
            var g=team[winner];
            for(int j=0;j<3;j++)
            {
                Visitor best=null;
                float dist=float.MaxValue;
                foreach(var v in crowd)
                {
                    if(v==null || v.target>=0)continue;
                    float d=Squared(v.x-g.x,v.z-g.z);
                    if(d<dist){dist=d;best=v;}
                }
                if(best==null)break;
                best.target=winner;
                best.time=12;
            }
        }
        int Approach(Visitor v,Guest g)
        {
            float best=float.MaxValue;
            int dest=v.node;
            for(int n=0;n<Nodes;n++)
            {
                if(!Open[n])continue;
                float d=Squared(XAt(n)-g.x,ZAt(n)-g.z);
                if(d<3.6f || d>12 || Occupied(v,n))continue;
                float score=Math.Abs(d-4)+.01f*Squared(XAt(n)-v.x,ZAt(n)-v.z);
                foreach(var other in crowd)
                    if(other!=v && other.target==v.target && Squared(XAt(n)-XAt(other.goal),ZAt(n)-ZAt(other.goal))<3.9f)score+=30;
                if(score<best){best=score;dest=n;}
            }
            return dest;
        }
        void TickCrowd(float dt)
        {
            foreach(var v in crowd)
            {
                if(v==null)continue;
                v.time-=dt;
                if(v.target>=0 && v.time<=0)
                {
                    v.target=-1;
                    v.amazed=false;
                    v.goal=RandomNode();
                }
                var g=v.target<0?null:team[v.target];
                if(g!=null && v.node==v.next && v.node==v.goal && Squared(v.x-g.x,v.z-g.z)<12.1f)
                {
                    if(!v.amazed)v.time=6;
                    v.amazed=true;
                    v.yaw=(float)Math.Atan2(g.x-v.x,g.z-v.z)*57.29578f;
                    continue;
                }
                v.amazed=false;
                if(v.node==v.next)
                {
                    if(g!=null)v.goal=Approach(v,g);
                    else if(v.node==v.goal)v.goal=RandomNode();
                    v.next=Step(v.node,v.goal,v);
                    if(v.next==v.node && g==null)v.goal=RandomNode();
                }
                float dx=XAt(v.next)-v.x,dz=ZAt(v.next)-v.z;
                float length=(float)Math.Sqrt(dx*dx+dz*dz);
                float speed=(g==null?1.32f:3.85f)*dt;
                v.yaw=(float)Math.Atan2(dx,dz)*57.29578f;
                if(length<=speed){v.node=v.next;v.x=XAt(v.node);v.z=ZAt(v.node);}
                else {v.x+=speed*dx/length;v.z+=speed*dz/length;}
            }
        }
        public const int Gift=25;
        public readonly Resident[] residents={new Resident(),new Resident()};
        public int NearResident(Guest g)
        {
            if(route!=Stop.Entrance && route!=Stop.Pickup)return -1;
            float dx=Math.Max(0,Math.Abs(Math.Abs(g.x)-3)-1.12f),dz=g.z-8.56f;
            return g.z>7.76f && Math.Abs(g.x)>1 && dx*dx+dz*dz<7.84f?(g.x<0?0:1):-1;
        }
        public sealed class Resident
        {
            // 0 asleep, 1 heading to a game, 2 visiting the corner shop.
            public byte plan,roll,rounds;
            public int table=-1, floor, node, next, goal;
            public float x,z,yaw,playTime;
            public int first,second;
            public bool won;
            public float time;
            public int seed,purse;
            public const float ToLift=14;
            public void Tick(float dt,Orbit world,int side)
            {
                if(plan==0)return;
                float before=time;
                time+=dt;
                if(plan==2){if(time>=6)purse=0;return;}
                if(world.route!=Stop.Casino || time<ToLift)return;
                if(world.level!=floor)
                {
                    if(floor!=0 && rounds==5){table=-1;floor=world.level;return;}
                    floor=world.level;
                    int count=0;
                    foreach(int id in Floors[floor-1])
                    {
                        int kind=Kind(id);
                        if(kind<1 || kind>3 || Multiplier(id)>1 || world.residents[1-side].table==id)continue;
                        if(world.rng.Next(++count)==0)table=id;
                    }
                    node=next=(20-18)*Side+19+2*side;
                    x=XAt(node);z=ZAt(node);
                    goal=((int)Z[table]+18)*Side+20+(int)X[table];
                }
                if(table<0)return;
                float remaining=Math.Max(0,time-Math.Max(before,ToLift));
                while(remaining>0 && node!=goal)
                {
                    if(node==next)next=world.Step(node,goal);
                    if(node==next)return;
                    float dx=XAt(next)-x,dz=ZAt(next)-z;
                    float distance=(float)Math.Sqrt(dx*dx+dz*dz);
                    yaw=(float)Math.Atan2(dx,dz)*57.29578f;
                    if(distance>remaining*3.6f){x+=dx*remaining*3.6f/distance;z+=dz*remaining*3.6f/distance;return;}
                    node=next;x=XAt(node);z=ZAt(node);remaining-=distance/3.6f;
                }
                yaw=0;
                playTime+=remaining;
                while(rounds<5 && playTime>=1+3*rounds)
                {
                    var random=new Random(seed^rounds);
                    roll=(byte)random.Next(1,7);
                    if(Kind(table)==1)
                    {
                        int Hand()
                        {
                            string cards="";
                            while(Score(cards)<17)cards+="A23456789TJQK"[random.Next(13)];
                            return Score(cards);
                        }
                        first=Hand();second=Hand();
                        won=first<=21 && (second>21 || first>second);
                        if(first!=second || first>21)purse+=won?5:-5;
                    }
                    else if(Kind(table)==2)
                    {
                        first=random.Next(6);second=random.Next(6);
                        won=first==second || first==roll-1 || second==roll-1;
                        purse+=won?5:-5;
                    }
                    else {won=roll>=4;purse+=won?5:-5;}
                    rounds++;
                }
            }
        }
        void WriteFloor(BinaryWriter w)
        {
            foreach(var a in residents)
            {
                w.Write(a.plan);w.Write(a.time);w.Write(a.roll);w.Write(a.rounds);w.Write(a.purse);
                w.Write(a.table);w.Write(a.x);w.Write(a.z);w.Write(a.yaw);w.Write(a.playTime);w.Write(a.first);w.Write(a.second);w.Write(a.won);
            }
            w.Write(boostTable);w.Write(bought);w.Write(rewindWait);w.Write(rewindNotice);
            w.Write(level); w.Write(jackpot);w.Write((byte)route);w.Write(trip);w.Write(boarding);w.Write(destination);
            foreach(var v in crowd)
            {
                w.Write(v!=null);
                if(v==null)continue;
                w.Write(v.x);w.Write(v.z);w.Write(v.yaw);w.Write(v.target);w.Write(v.amazed);
            }
        }
        void ReadFloor(BinaryReader r)
        {
            foreach(var a in residents)
            {
                a.plan=r.ReadByte();a.time=r.ReadSingle();a.roll=r.ReadByte();a.rounds=r.ReadByte();a.purse=r.ReadInt32();
                a.table=r.ReadInt32();a.x=r.ReadSingle();a.z=r.ReadSingle();a.yaw=r.ReadSingle();a.playTime=r.ReadSingle();a.first=r.ReadInt32();a.second=r.ReadInt32();a.won=r.ReadBoolean();
            }
            boostTable=r.ReadInt32();bought=r.ReadInt32();rewindWait=r.ReadInt32();rewindNotice=r.ReadSingle();
            level=r.ReadInt32();jackpot=r.ReadInt32();route=(Stop)r.ReadByte();trip=r.ReadSingle();boarding=r.ReadSingle();destination=r.ReadInt32();
            for(int i=0;i<crowd.Length;i++)
                if(r.ReadBoolean()) crowd[i]=new Visitor{x=r.ReadSingle(),z=r.ReadSingle(),yaw=r.ReadSingle(),target=r.ReadInt32(),amazed=r.ReadBoolean()};
        }
    }
}
