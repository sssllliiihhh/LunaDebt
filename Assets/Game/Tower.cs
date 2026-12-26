using System;
using System.IO;

namespace Luna
{
    public sealed partial class Orbit
    {
        public static readonly string[] Titles={"Бархат","Янтарь","Изумруд","Сапфир","Аметист","Корона"};
        public static readonly string[] Perks={"Базовые игры","Дубль в костях ×6","Удвоение в блэкджеке","Двойной лимит рулетки","Три символа ×20","Общий джекпот слотов"};
        static readonly int[] scales={1,2,5,10,25,50};
        public int level=1, jackpot;
        public int Unlocked => Math.Min(6,1+(round-1)/3);
        public int Scale => scales[level-1];
        public int MinBet(int table) => 5*Scale*Multiplier(table);
        public int MaxBet(int table) => 500*Scale*Multiplier(table)*(level>=4 && Kind(table)==0?2:1);
        public static bool AtElevator(Guest g) => Math.Abs(g.x)<2.8f && g.z<-17.75f;
        public bool InPlay => Array.Exists(tables,p=>p.Busy);

        void Ride(int id,int destination)
        {
            if(id!=Leader || destination>Unlocked || destination==level || !AtElevator(team[id]) || InPlay)return;
            level=destination;
            for(int i=0;i<team.Length;i++)
            {
                var g=team[i];
                if(g==null)continue;
                var spawn=new Guest(i);
                g.x=spawn.x; g.z=spawn.z; g.yaw=0; g.table=-1;
            }
            for(int i=0;i<tables.Length;i++) tables[i]=new Play();
            ResetCrowd();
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
        void WriteFloor(BinaryWriter w)
        {
            w.Write(level); w.Write(jackpot);
            foreach(var v in crowd)
            {
                w.Write(v!=null);
                if(v==null)continue;
                w.Write(v.x);w.Write(v.z);w.Write(v.yaw);w.Write(v.target);w.Write(v.amazed);
            }
        }
        void ReadFloor(BinaryReader r)
        {
            level=r.ReadInt32();jackpot=r.ReadInt32();
            for(int i=0;i<crowd.Length;i++)
                if(r.ReadBoolean()) crowd[i]=new Visitor{x=r.ReadSingle(),z=r.ReadSingle(),yaw=r.ReadSingle(),target=r.ReadInt32(),amazed=r.ReadBoolean()};
        }
    }
}
