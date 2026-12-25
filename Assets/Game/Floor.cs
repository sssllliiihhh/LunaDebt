using System;
using System.Collections.Generic;

namespace Luna
{
    public static class Floor
    {
        public struct Block
        {
            public float x,z,w,d;
            public int style;
            public Block(float x,float z,float w,float d,int style=0)
            {
                this.x=x; this.z=z; this.w=w; this.d=d; this.style=style;
            }
        }
        public static readonly string[] Rooms={"БАР","ВЕСТИБЮЛЬ","КОСТИ","АВТОМАТЫ","РУЛЕТКА","БЛЭКДЖЕК","VIP","ДИРЕКТОР","КАССА"};
        public static int Room(float x,float z) => (x < -7 ? 0 : x > 7 ? 2 : 1)+(z < -9 ? 0 : z > 9 ? 6 : 3);
        public static readonly List<Block> Blocks=Layout();
        static List<Block> Layout()
        {
            var walls=new List<Block>();
            foreach(int side in new[]{-1,1})
            {
                walls.Add(new Block(21*side,0,.4f,42));
                walls.Add(new Block(0,21*side,42,.4f));
                foreach(int col in new[]{-14,0,14})
                    foreach(int dir in new[]{-1,1})
                        walls.Add(new Block(col+dir*4.8f,9*side,4.4f,.44f));
                foreach(int dir in new[]{-1,1})
                {
                    walls.Add(new Block(side*7,dir*5.6f,.44f,6.8f));
                    walls.Add(new Block(side*7,dir*11,.44f,4));
                    walls.Add(new Block(side*7,dir*19,.44f,4));
                }
            }
            walls.Add(new Block(14,17,8,1.3f,1));
            walls.Add(new Block(0,16,5,1.8f,2));
            walls.Add(new Block(-14,-12,9,1.25f,3));
            walls.Add(new Block(4.8f,-13,2,5,4));
            walls.Add(new Block(-5,-16,1.6f,5,5));
            return walls;
        }
        public static bool Blocked(float x,float z)
        {
            foreach(var b in Blocks)
                if(Math.Abs(x-b.x)<b.w*.5f+.52f && Math.Abs(z-b.z)<b.d*.5f+.52f)return true;
            for(int i=0;i<Orbit.X.Length;i++)
                if(Orbit.Dist(x,z,i)<Orbit.Radius[i])return true;
            return false;
        }
    }
}
