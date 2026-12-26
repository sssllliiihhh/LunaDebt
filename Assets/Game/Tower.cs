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
        public int MaxBet(int table) => (500+50*(round-1))*Scale*Multiplier(table)*(level>=4 && Kind(table)==0?2:1);
        public bool Available(int table) => table>=0 && table<tables.Length && table<19+level;
        public static bool AtElevator(Guest g) => Math.Abs(g.x)<2.8f && g.z<-17.75f;
        public bool InPlay => Array.Exists(tables,p=>p.Busy);
        public enum Stop { Home, Outbound, Entrance, Lift, Casino, Descent, Pickup, Return }
        public Stop route;
        public float trip,boarding;
        public int destination;
        public const float DriveTime=4.5f,LiftTime=2.2f;
        public bool Transit => route==Stop.Outbound || route==Stop.Lift || route==Stop.Descent || route==Stop.Return;
        public bool AtCar(Guest g) => Math.Abs(g.x)<4.4f && (route==Stop.Home?g.z>3 && g.z<9.3f:route==Stop.Pickup && g.z< -4 && g.z> -10.3f);
        public bool AtShop(Guest g) => route==Stop.Home && g.x> -5.6f && g.x< -1.55f && Math.Abs(g.z+2)<1.95f;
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
            if(route==Stop.Casino)return Floor.Blocked(x,z);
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
                    (x< -3.34f && x> -5.8f && Math.Abs(z+2)<1.72f) ||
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
        static class Grid { internal static readonly bool[] open=Walkable(); }
        static bool[] Walkable()
        {
            var ok=new bool[Nodes];
            for(int n=0;n<Nodes;n++)
                ok[n]=Math.Abs(XAt(n))<20 && Math.Abs(ZAt(n))<20 && !Floor.Blocked(XAt(n),ZAt(n));
            return ok;
        }
        int RandomNode()
        {
            int n;
            do n=roaming.Next(Nodes); while(!Grid.open[n]);
            return n;
        }
        void ResetCrowd()
        {
            for(int i=0;i<crowd.Length;i++)
            {
                int n=RandomNode();
                crowd[i]=new Visitor{x=XAt(n),z=ZAt(n),node=n,next=n,goal=RandomNode()};
            }
        }
        // Route on a shared metre grid. Keep the search buffers off the snapshot path.
        int[] queue, parent;
        int Step(int from,int to)
        {
            if(queue==null){queue=new int[Nodes]; parent=new int[Nodes];}
            Array.Clear(parent,0,Nodes);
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
                    if(!Grid.open[k] || parent[k]!=0)continue;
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
                if(!Grid.open[n])continue;
                float d=Squared(XAt(n)-g.x,ZAt(n)-g.z);
                if(d<2.5f || d>10)continue;
                float score=Math.Abs(d-4)+.01f*Squared(XAt(n)-v.x,ZAt(n)-v.z);
                foreach(var other in crowd)
                    if(other!=v && other.goal==n)score+=12;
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
                if(g!=null && Squared(v.x-g.x,v.z-g.z)<6.25f)
                {
                    if(!v.amazed)v.time=4.5f;
                    v.amazed=true;
                    v.yaw=(float)Math.Atan2(g.x-v.x,g.z-v.z)*57.29578f;
                    continue;
                }
                v.amazed=false;
                if(v.node==v.next)
                {
                    if(g!=null)v.goal=Approach(v,g);
                    else if(v.node==v.goal)v.goal=RandomNode();
                    v.next=Step(v.node,v.goal);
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
            // 0 asleep, 1 playing dice, 2 visiting the corner shop.
            public byte plan,roll,rounds;
            public float time,indoor;
            public int seed,purse;
            public const float ToLift=14,ToTable=6;
            public void Tick(float dt,Stop route)
            {
                if(plan==0)return;
                float before=time;
                time+=dt;
                if(plan==2){if(time>=6)purse=0;return;}
                if(route!=Stop.Casino)return;
                indoor+=Math.Max(0,time-Math.Max(before,ToLift));
                while(rounds<5 && indoor>=ToTable+1+3*rounds)
                {
                    roll=(byte)new Random(seed^rounds).Next(1,7);
                    purse+=roll>=4?5:-5;
                    rounds++;
                }
            }
        }
        void WriteFloor(BinaryWriter w)
        {
            foreach(var a in residents)
            {
                w.Write(a.plan);w.Write(a.time);w.Write(a.indoor);w.Write(a.roll);w.Write(a.rounds);w.Write(a.purse);
            }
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
                a.plan=r.ReadByte();a.time=r.ReadSingle();a.indoor=r.ReadSingle();a.roll=r.ReadByte();a.rounds=r.ReadByte();a.purse=r.ReadInt32();
            }
            level=r.ReadInt32();jackpot=r.ReadInt32();route=(Stop)r.ReadByte();trip=r.ReadSingle();boarding=r.ReadSingle();destination=r.ReadInt32();
            for(int i=0;i<crowd.Length;i++)
                if(r.ReadBoolean()) crowd[i]=new Visitor{x=r.ReadSingle(),z=r.ReadSingle(),yaw=r.ReadSingle(),target=r.ReadInt32(),amazed=r.ReadBoolean()};
        }
    }
}
