using System;
using V = System.Numerics.Vector3;

namespace Luna
{
    public partial class Hall
    {
        const int Brass=0xa46830, Wine=0x571829, Oak=0x34191b, Light=0xffdf9a, Marble=0x967462;
        public void Construct()
        {
            Box(P(0,-.1f,0),42,.2f,42,Wine);
            Box(P(0,7.1f,0),42,.2f,42,0x24151b);
            foreach(var b in Floor.Blocks)
            {
                V p=P(b.x,0,b.z);
                if(b.style==6) continue;
                if(b.style==0) Wall(p,b.w,b.d);
                else if(b.style==5)
                {
                    Box(p+U*.31f,b.w,.62f,b.d,Wine);
                    Box(p+P(-.65f,.9f,0),.31f,.9f,b.d,Oak);
                    for(int i=-2;i<=2;i++) Box(p+P(-.37f,.91f,i),.32f,.72f,.94f,0x992944);
                }
                else
                {
                    Box(p+U*.55f,b.w,1.1f,b.d,Oak);
                    for(int i=0;i<3;i++)Box(p+U*(.15f+i*.44f),b.w+.06f,.04f,b.d+.06f,Brass);
                    Box(p+U*1.15f,b.w+.15f,.14f,b.d+.15f,Marble);
                    if(b.style==3)
                    {
                        for(int j=-3;j<=3;j++)
                        {
                            var a=p+P(j*1.16f,0,-1.12f);
                            Ring(a,.31f,0,.08f,Brass,12);
                            Ring(a,.066f,0,.74f,Gold,10);
                            Ring(a+U*.74f,.36f,0,.16f,Wine,16);
                        }
                        for(int j=-9;j<=9;j++)
                        {
                            var a=p+P(j*.41f,1.23f,.31f);
                            int c=j%3==0?0x1b755b:j%2==0?0xa54b17:0x772039;
                            Ring(a,.11f,0,.39f,c,8);
                            Ring(a+U*.39f,.046f,0,.15f,c,8);
                            Ring(a+U*.16f,.112f,0,.12f,Light,8);
                        }
                    }
                }
            }
            Arch(P(0,0,-20),2.6f,false);
            Box(P(0,2.05f,-20.52f),4.5f,4.1f,.25f,Brass);
            for(int j=-1;j<=1;j+=2)
            {
                Box(P(1.04f*j,1.96f,-20.33f),2,3.92f,.15f,Oak);
                for(int k=1;k<=5;k++) Box(P(.31f*k*j,1.96f,-20.22f),.026f,3.92f,.04f,Gold);
            }
            foreach(int x in new[]{-14,0,14})
                foreach(int z in new[]{-15,0,15})
                    Chandelier(P(x,0,z),x==0 && z==0?2.35f:1.34f);
            foreach(int x in new[]{-14,0,14})
                foreach(int z in new[]{-15,0,15})
                {
                    if(x==0 && z==-15) continue;
                    V sign=P(x,3.88f,z);
                    Box(sign,5.23f,.95f,.16f,Brass);
                    Box(sign,5.11f,.84f,.18f,Ink);
                    for(int side=-1;side<=1;side+=2)
                        Box(sign+P(side*1.86f,1.79f,0),.032f,2.75f,.032f,Gold);
                }
            // Brass vault door, dial and locking bars
            V vault=P(14,2.53f,20.42f);
            Box(vault,5,5,.42f,Ink);
            for(int j=0;j<5;j++)Halo(vault-P(0,0,.24f+j*.02f),2.26f-j*.18f,.175f,j%2==0?Brass:Dark);
            Halo(vault-P(0,0,.35f),.83f,.075f,Gold);
            for(int j=0;j<12;j++)
            {
                var d=Dir(Tau*j/12);
                Box(vault+P(d.X*1.99f,d.Z*1.99f,-.36f),.14f,.14f,.14f,Light);
            }
            Box(vault-P(0,0,.38f),2,.1f,.11f,Brass);
            Box(vault-P(0,0,.39f),.1f,2,.11f,Brass);
            // Skyline behind the director
            Box(P(0,3.3f,20.6f),11,4.8f,.14f,0x352045);
            for(int i=-15;i<=15;i++)
            {
                int n=3+(i*i*73+17)%9;
                Box(P(i*.34f,1+n*.157f,20.45f),.32f,n*.314f,.14f,Ink);
                for(int j=0;j<n;j++) if((i+j)%3!=0) Box(P(i*.34f,1.1f+j*.31f,20.35f),.14f,.086f,.02f,Gold);
            }
            Box(P(0,1.4f,17.85f),1.53f,2.4f,.36f,Wine);
            Box(P(0,.64f,17.3f),1.5f,.35f,1,Dark);
            for(int i=0;i<Orbit.X.Length;i++)Station(i);
        }

        void Wall(V p,float w,float d)
        {
            bool side=d>w;
            void Slab(float y,float h,float offset,int c)
                =>Box(p+U*y,w+(side?offset:0),h,d+(side?0:offset),c);
            Slab(3.5f,7,0,0x541d2b);
            Slab(.7f,1.4f,.09f,Oak);
            Slab(.16f,.12f,.18f,Brass);
            Slab(1.38f,.07f,.2f,Gold);
            Slab(1.49f,.1f,.26f,Dark);
            Slab(5.4f,1.75f,.07f,Oak);
            Slab(4.54f,.062f,.16f,Brass);
            Slab(6.4f,.29f,.33f,Brass);
            Slab(6.61f,.08f,.54f,Light);
            float span=Math.Max(w,d);
            int n=(int)(span/1.35f);
            for(int j=0;j<n;j++)
            {
                V a=p+(side?V.UnitZ:V.UnitX)*((j+.5f)*span/n-span*.5f);
                void Stripe(float y,float h,float width,float off,int c)
                    => Box(a+U*y,side?w+off:width,h,side?width:d+off,c);
                Stripe(3,2.63f,1.09f,.045f,Brass);
                Stripe(3,2.54f,1,.062f,0x401523);
                Stripe(2.92f,1.24f,.09f,.13f,Gold);
                Stripe(3,.7f,.19f,.17f,Light);
                Stripe(3.42f,.09f,.29f,.21f,Brass);
                Stripe(2.58f,.09f,.29f,.21f,Brass);
            }
        }
        void Arch(V p,float radius,bool side)
        {
            V axis=side?V.UnitZ:V.UnitX, normal=side?V.UnitX:V.UnitZ;
            foreach(int sign in new[]{-1,1})
            {
                V col=p+axis*(radius*sign);
                Ring(col,.36f,0,4.64f,Marble,16);
                foreach(float y in new[]{0,.33f,3.07f,3.36f,4.44f})
                    Ring(col+U*y,.49f,0,.17f,Brass,16,Gold);
                for(int j=0;j<20;j++)
                {
                    V Arc(int i,float r)
                    {
                        double a=i*Math.PI/20;
                        return p+axis*(float)(Math.Cos(a)*(radius+r))+U*(3.2f+(float)(Math.Sin(a)*(1.53f+r)))+normal*(.28f*sign);
                    }
                    V Top(int i)=>Arc(i,0)+U*(7-Arc(i,0).Y);
                    Quad(Arc(j,0),Arc(j+1,0),Top(j+1),Top(j),Oak);
                    Quad(Arc(j,0),Arc(j+1,0),Arc(j+1,-.19f),Arc(j,-.19f),j%2==0?Gold:Brass);
                    Quad(Arc(j,-.19f),Arc(j+1,-.19f),Arc(j+1,-.25f),Arc(j,-.25f),Light);
                    Quad(Arc(j,-.25f),Arc(j+1,-.25f),Arc(j+1,-.25f)-normal*(sign*.56f),Arc(j,-.25f)-normal*(sign*.56f),Brass);
                }
            }
        }
        void Chandelier(V p,float r)
        {
            Ring(p+U*6.82f,r*2.32f,r*2.24f,.12f,Gold);
            Ring(p+U*6.8f,r*1.97f,r*1.94f,.09f,Light);
            Ring(p+U*4.5f,.07f,0,2.5f,Brass,10);
            for(int i=0;i<3;i++)
            {
                float radius=r*(1-.29f*i);
                V a=p+U*(5.66f-.49f*i);
                Ring(a,radius+.04f,radius-.04f,.15f,Gold);
                Ring(a-U*.07f,radius+.05f,radius-.06f,.07f,Light);
                int count=32-8*i;
                for(int k=0;k<count;k++)
                {
                    var d=Dir(Tau*k/count);
                    float h=k%2==0?.61f:.37f;
                    V top=a+d*radius;
                    V bottom=top-U*h;
                    var tangent=P(-d.Z,0,d.X)*.067f;
                    Tri(top+tangent,top-tangent,bottom,k%2==0?Light:Gold);
                    Tri(top+d*.06f,top-d*.06f,bottom,Light);
                    if(k%4==0)Box(top+U*.22f,.085f,.41f,.085f,Light);
                }
            }
        }
    }
}
