using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;

namespace Luna
{
    public partial class Hall
    {
        public struct Face
        {
            public V a, b, c;
            public int rgb;
        }

        public readonly List<Face> faces = new List<Face>();
        public const int Ink = 0x170f19, Dark = 0x452321, Gold = 0xefaf57, Mint = 0x68e7be, Rose = 0xff447f, Ice = 0xc8faff, Blue = 0x4060cc;
        public const float Tau = 6.2831853f;
        public static V P(float x, float y, float z) => new V(x, y, z);
        public static V U = V.UnitY;
        public static V Dir(float a) => P((float)Math.Cos(a), 0, (float)Math.Sin(a));
        public static int Shade(int c, float s)
        {
            int C(int x) => Math.Min(255, (int)((x & 255) * s));
            return C(c >> 16) * 65536 + C(c >> 8) * 256 + C(c);
        }

        public void Tri(V a, V b, V c, int color)
        {
            faces.Add(new Face { a = a, b = b, c = c, rgb = color });
        }

        public void Quad(V a, V b, V c, V d, int color)
        {
            Tri(a, b, c, color);
            Tri(c, d, a, color);
        }

        // Rounded keycap with a darker bevel. The camera faces the negative Z face.
        public void Cap(float width,float height,float radius,float z,float depth,int color)
        {
            V Point(int n,float layer)
            {
                int corner=n/5;
                float angle=(corner+n%5*.25f)*Tau/4;
                return P((corner==0 || corner==3?1:-1)*(width/2-radius)+radius*(float)Math.Cos(angle),
                         (corner<2?1:-1)*(height/2-radius)+radius*(float)Math.Sin(angle),layer);
            }
            V centre=P(0,0,z);
            for(int n=0;n<20;n++)
            {
                int next=(n+1)%20;
                V a=Point(n,z),b=Point(next,z);
                Tri(centre,a,b,color);
                Quad(a,b,Point(next,z+depth),Point(n,z+depth),Shade(color,.56f));
            }
        }

        public void Box(V p, float w, float h, float d, int c, float yaw = 0)
        {
            V x = Dir(yaw) * w * .5f, y = U * h * .5f, z = Dir(yaw + Tau / 4) * d * .5f;
            void Side(V a, V b, V off, float k)
            {
                Quad(p - a - b + off, p + a - b + off, p + a + b + off, p - a + b + off, Shade(c, k));
            }

            Side(x, y, -z, 1);
            Side(x, y, z, .78f);
            Side(x, z, y, 1.25f);
            Side(x, z, -y, .53f);
            Side(z, y, x, .65f);
            Side(z, y, -x, .86f);
        }

        public void Ring(V p, float r, float inner, float h, int color, int n = 48, int alt = 0)
        {
            for (int i = 0; i < n; i++)
            {
                V a = Dir(i * Tau / n), b = Dir((i + 1) * Tau / n), y = U * h;
                int c = i % 2 == 1 && alt != 0 ? alt : color;
                Quad(p + a * r + y, p + b * r + y, p + b * inner + y, p + a * inner + y, c);
                if (h > 0)
                {
                    Quad(p + a * r, p + b * r, p + b * r + y, p + a * r + y, Shade(c, .75f + .22f * a.X));
                    if (inner > 0)
                        Quad(p + a * inner, p + b * inner, p + b * inner + y, p + a * inner + y, c);
                    Quad(p + a * r, p + b * r, p + b * inner, p + a * inner, Shade(c, .66f));
                }
            }
        }

        public void Halo(V p, float r, float w, int c, int n = 64)
        {
            V prev = V.UnitX;
            for (int i = 1; i <= n; i++)
            {
                V v = Dir(i * Tau / n);
                v = P(v.X, v.Z, 0);
                Quad(p + prev * r, p + v * r, p + v * (r - w), p + prev * (r - w), c);
                prev = v;
            }
        }

        public void Station(int t)
        {
            V p = P(Orbit.X[t], 0, Orbit.Z[t]);
            int c = t>=15 ? 0xffdf84 : Orbit.Kind(t)==2 ? (t%2==0?Rose:0xb369ff) : 0xbe7834;
            float r = Orbit.Radius[t];
            t=Orbit.Kind(t);
            Ring(p + U * .025f, r + .35f, 0, 0, Ink);
            Ring(p + U * .03f, r + .35f, r + .3f, 0, c);
            Ring(p + U * .034f, r + .21f, r + .18f, 0, Gold);
            if(t>=7 || t==5)return;
            Ring(p + U * .04f, r * .68f, 0, .11f, Gold);
            Ring(p + U * .15f, r * .58f, 0, .64f, Dark, 32, Ink);
            Ring(p + U * .21f, r * .59f, 0, .04f, c);
            if(t>=5)return;
            if (t == 2)
            {
                Box(p+U*2.38f,1.84f,.09f,.94f,c);
                Box(p+U*2.48f,1.48f,.12f,.82f,Gold);
                Box(p+U*2.55f,1.18f,.06f,.76f,c);
                for(int j=-1;j<=1;j+=2) Box(p+P(j*.84f,1.4f,-.43f),.044f,1.82f,.05f,c);
                Box(p + U * 1.21f, 1.73f, 2.32f, .82f, 0x351a3e);
                Box(p + U * 1.6f, 1.63f, 1.15f, .87f, Gold);
                Box(p + U * 1.6f, 1.52f, 1.04f, .91f, Ink);
                Box(p+P(0,1.69f,-.56f),1.55f,1.21f,.26f,0x171b34);
                Box(p+P(0,1.69f,-.7f),1.27f,.97f,.036f,Gold);
                Box(p+P(0,1.69f,-.73f),1.22f,.93f,.03f,Ink);
                Box(p+P(0,1.01f,-.64f),1.74f,.28f,.49f,0x191a2c);
                Box(p+P(0,.89f,-.895f),1.67f,.018f,.019f,Gold);
                for(int j=-1;j<=1;j+=2)
                {
                    Box(p+P(j*.2f,1.69f,-.76f),.017f,.91f,.05f,Gold);
                    Box(p+P(j*.72f,1.69f,-.707f),.014f,1.03f,.045f,c);
                    for(int i=-3;i<=3;i++)
                        Box(p+P(j*.676f,1.69f+i*.15f,-.72f),.034f,.034f,.025f,i%2==0?Gold:Mint);
                    Box(p+P(0,1.69f+j*.489f,-.785f),1.3f,.056f,.08f,Gold);
                    Box(p+P(0,1.69f+j*.462f,-.831f),1.27f,.012f,.01f,Mint);
                }
            }
            else if (t == 4)
            {
                Ring(p+U*.78f,.92f,0,.16f,Dark);
                Ring(p+U*.94f,.93f,0,.036f,Gold);
                Ring(p+U*.98f,.58f,0,.06f,Ink);
                for(int j=0;j<6;j++)
                    Ring(p+U*1.04f+Dir(j*Tau/6)*.33f,.13f,0,.05f*(j+1),Gold,12,Ice);
                Ring(p+U*.97f,.90f,.86f,.018f,Mint,48);
                Ring(p+U*1.04f,.55f,.50f,.025f,Gold,48);
                for(int j=-1;j<=1;j+=2)
                {
                    V q=p+P(j*.647f,.982f,.035f);
                    Ring(q,.105f,0,.038f,Gold,16);
                    Ring(q+U*.038f,.074f,0,.22f,0x22434b,16);
                    Ring(q+U*.258f,.1f,0,.06f,Mint,16);
                    Ring(q+U*.318f,.087f,0,.025f,Gold,16);
                }
            }
            else
            {
                Ring(p + U * .75f, r * .9f, 0, .16f, Dark);
                Ring(p + U * .91f, r * .91f, 0, .044f, c);
                Ring(p + U * .954f, r * .92f, 0, .11f, Gold);
                Ring(p + U * 1.065f, r * .84f, 0, .01f, t == 0 ? 0x68193f : 0x126345);
                if (t == 0)
                {
                    Ring(p + U * 1.08f, 1.035f, 0, .06f, Gold);
                    Ring(p + U * 1.15f, .42f, 0, .03f, Dark);
                    Ring(p + U * 1.18f, .1f, 0, .28f, Gold);
                }
                else if (t == 1)
                {
                    Ring(p + U * 1.082f, 1.14f, 1.121f, 0, Gold, 80);
                    Ring(p + U * 1.083f, 1.09f, 1.084f, 0, Mint, 80);
                    Box(p + P(.843f, 1.147f, .39f), .38f, .142f, .51f, 0xe5c39d);
                    Box(p + P(.843f, 1.223f, .39f), .33f, .014f, .47f, 0x44205c);
                    Ring(p + P(.843f, 1.233f, .39f), .102f, .084f, 0, Gold, 6);
                }
                else
                    Ring(p + U * 1.082f, .824f, .799f, 0, Gold);
                for (int i = 0; i < 9; i++)
                    for (int k = 0; k < 1 + i % 4; k++)
                        Ring(p + Dir(.42f + i * .285f) * r * .754f + U * (1.08f + .045f * k), .095f, 0, .04f, k % 2 == 0 ? c : Ice, 12);
            }


        }
    }
}
