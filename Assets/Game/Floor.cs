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
        public static readonly string[] Rooms={"БАР","ВЕСТИБЮЛЬ","КОСТИ","АВТОМАТЫ","РУЛЕТКА","БЛЭКДЖЕК","VIP","ГАЛЕРЕЯ","САЛОН"};
        public static int Room(float x,float z) => (x < -7 ? 0 : x > 7 ? 2 : 1)+(z < -9 ? 0 : z > 9 ? 6 : 3);
        public static readonly List<Block> Blocks=Layout();
        static List<Block> Layout()
        {
            var walls=new List<Block>();
            foreach(int side in new[]{-1,1})
            {
                walls.Add(new Block(21*side,0,.4f,42));
                walls.Add(new Block(0,21*side,42,.4f));
            }


            walls.Add(new Block(-14,-12,9,1.25f,3));
            walls.Add(new Block(4.8f,-13,2,5,4));
            walls.Add(new Block(-5,-16,1.6f,5,5));
            walls.Add(new Block(-14,-13.12f,7.65f,.7f,6));

            return walls;
        }
        public static bool Blocked(float x,float z,int floor=0)
        {
            foreach(var b in Blocks)
                if(Math.Abs(x-b.x)<b.w*.5f+.52f && Math.Abs(z-b.z)<b.d*.5f+.52f)return true;
            if(floor>=1 && floor<=6)
            {
                foreach(int id in Orbit.Floors[floor-1])
                    if(InsideStation(x,z,id))return true;
            }
            else if(floor==0)
            {
                for(int id=0;id<Orbit.X.Length;id++)
                    if(InsideStation(x,z,id))return true;
            }
            return false;
        }

        static bool InsideStation(float x,float z,int id)
        {
            float dx=x-Orbit.X[id],dz=z-Orbit.Z[id],radius=Orbit.Radius[id];
            return dx*dx+dz*dz<radius*radius;
        }
    }
}
