using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;

namespace Luna
{
    public class Hall
    {
        public struct Face
        {
            public V a, b, c;
            public int rgb;
        }

        public readonly List<Face> faces = new List<Face>();
        public const int Ink = 0x151329, Dark = 0x292039, Gold = 0xf1b66d, Mint = 0x51ffe1, Rose = 0xff447f, Ice = 0xc8faff, Blue = 0x4060cc;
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

        public void Construct()
        {
            var random = new Random(20);
            Box(P(0, 3, 15), 80, 50, .1f, 0x100d2a);
            for (int i = 0; i < 380; i++)
                Box(P(random.Next(-140, 140) * .1f, random.Next(100) * .1f, 14), .024f, .024f, .03f, i % 4 == 0 ? Gold : Ice);
            V moon = P(0, 4.15f, 12);
            Halo(moon, 2.35f, 2.35f, 0xff9276);
            Halo(moon + P(.65f, .45f, -.04f), 2.12f, 2.12f, 0x100d2a);
            Halo(moon - U * .05f - P(0, 0, .09f), 2.62f, .026f, Gold);
            for (int i = -24; i <= 24; i++)
            {
                float h = .3f + random.Next(24) * .1f;
                Box(P(i * .48f, h / 2, 11), .45f, h, .5f, 0x251a45);
                for (int j = 0; j < h * 4; j++)
                    if (random.Next(3) == 0)
                        Box(P(i * .48f, .15f + j * .24f, 10.74f), .21f, .055f, .01f, Blue);
            }

            Box(P(0, 3, -10), 18, 8, .25f, Ink);
            Box(P(0, 1.8f, -9.78f), 4.1f, 3.65f, .25f, Gold);
            Box(P(0, 1.72f, -9.61f), 3.88f, 3.44f, .17f, Dark);
            for (int k = -1; k <= 1; k += 2)
            {
                Box(P(k * .89f, 1.58f, -9.49f), 1.72f, 3.15f, .13f, 0x483355);
                Box(P(k * .078f, 1.58f, -9.41f), .042f, 3.1f, .04f, Mint);
                Box(P(k * 1.63f, 1.42f, -9.36f), .33f, .77f, .15f, Ink);
                for (int j = -1; j <= 1; j++)
                    Box(P(k * 1.63f, 1.42f + j * .2f, -9.27f), .19f, .12f, .05f, j == 0 ? Rose : Gold);
            }

            Box(P(0, .027f, -8.18f), 3.89f, .04f, 2.51f, Ink);
            Box(P(0, .053f, -6.94f), 3.89f, .02f, .07f, Mint);
            Box(P(0, 7, 0), 18, .2f, 20, Ink);
            Box(P(0, .34f, 9.7f), 18, .68f, .3f, Dark);
            Box(P(0, .7f, 9.7f), 18, .035f, .35f, Mint);
            for (int x = -9; x < 9; x++)
                for (int z = -10; z < 10; z++)
                {
                    float f = 1.3f - .06f * Math.Abs(x) - .023f * Math.Abs(z);
                    Box(P(x + .5f, -.06f, z + .5f), .993f, .12f, .993f, Shade((x + z) % 2 == 0 ? 0x241939 : 0x211935, f));
                }

            for (int side = -1; side <= 1; side += 2)
            {
                Box(P(9 * side, 3, 0), .16f, 8, 20, Dark);
                for (int i = -9; i <= 9; i += 3)
                {
                    V p = P(8.8f * side, 3.5f, i);
                    Box(p, .55f, 7, .75f, Ink);
                    Box(p - P(side * .29f, 0, 0), .04f, 6.8f, .07f, i % 2 == 0 ? Gold : Rose);
                    Box(p + P(0, 0, .41f), .5f, 7, .04f, Gold);
                }

                for (int k = 0; k < 3; k++)
                    Box(P(side * (7.7f + k * .35f), 6.8f, 0), .09f, .15f, 20, k == 0 ? Rose : Gold);
                for (int i = 0; i < 8; i++)
                    Box(P(side * (3.5f + i * .71f), 3.5f, 9.6f), .08f, 7, .12f, i % 3 == 0 ? Mint : Dark);
                for (int i = 0; i < 2; i++)
                    Box(P(side * (1.76f + i * .15f), .008f, -6), .034f, .012f, 8, Gold);
                for (int i = 0; i < 9; i++)
                    Box(P(side * (2 + i * .58f), 3, -9.8f), .08f, 6, .06f, i % 2 == 0 ? Gold : Rose);
            }

            Ring(P(0, .012f, 0), 2.86f, 2.81f, 0, Gold, 80);
            Ring(P(0, .013f, 0), 2.7f, 2.63f, 0, Mint, 80);
            for (int i = 0; i < 32; i++)
                Box(Dir(i * Tau / 32) * 2.45f + U * .02f, .23f, .01f, .035f, Gold, i * Tau / 32);
            for (int i = 0; i < 4; i++)
                Ring(P(0, 5.6f + i * .33f, 0), 2.2f + i * .81f, 2.1f + i * .81f, .1f, i % 2 == 0 ? Rose : Gold, 80);
            for (int i = 0; i < 5; i++)
                Station(i);
        }

        void Station(int t)
        {
            V p = P(Orbit.X[t], 0, Orbit.Z[t]);
            int c = t % 2 == 0 ? Rose : Mint;
            float r = Orbit.Radius[t];
            Ring(p + U * .025f, r + .35f, 0, 0, Ink);
            Ring(p + U * .03f, r + .35f, r + .3f, 0, c);
            Ring(p + U * .034f, r + .21f, r + .18f, 0, Gold);
            Ring(p + U * .04f, r * .68f, 0, .11f, Gold);
            Ring(p + U * .15f, r * .58f, 0, .64f, Dark, 32, Ink);
            Ring(p + U * .21f, r * .59f, 0, .04f, c);
            if (t == 2)
            {
                Box(p + U * 1.21f, 1.73f, 2.32f, .82f, 0x591a42);
                Box(p + U * 1.6f, 1.63f, 1.15f, .87f, Gold);
                Box(p + U * 1.6f, 1.52f, 1.04f, .91f, Ink);
                Box(p + P(0, 1, -.44f), 1.79f, .19f, .58f, Dark);
                Box(p + P(0, 1.11f, -.59f), .61f, .07f, .19f, Rose);
                for (int i = -1; i <= 1; i++)
                {
                    V a = p + P(i * .405f, 1.6f, -.63f);
                    Box(a + P(.199f, 0, 0), .033f, .81f, .28f, Gold);
                    Box(a - P(.199f, 0, 0), .033f, .81f, .28f, Gold);
                }

                for (int k = -1; k <= 1; k += 2)
                {
                    Box(p + P(0, 1.6f + .342f * k, -.68f), 1.25f, .136f, .24f, Dark);
                    Box(p + P(0, 1.6f + .277f * k, -.805f), 1.26f, .016f, .02f, Mint);
                    for (int i = 0; i < 7; i++)
                        Box(p + P(.695f * k, 1.22f + i * .126f, -.47f), .06f, .06f, .04f, Gold);
                    Box(p + P(.66f * k, 1.6f, -.79f), .13f, .036f, .06f, Rose);
                }

                Halo(p + P(0, 2.27f, -.44f), .274f, .055f, Gold);
                Halo(p + P(0, 2.27f, -.46f), .17f, .099f, Mint, 6);
            }
            else if (t == 4)
            {
                for (int i = 0; i < 4; i++)
                    Ring(p + U * (.78f + i * .17f), .61f, 0, .16f, i % 2 == 0 ? Mint : Dark);
                Halo(p + U * 2, .52f, .07f, Mint);
                Halo(p + U * 2, .34f, .32f, Gold, 6);
            }
            else
            {
                Ring(p + U * .75f, r * .9f, 0, .16f, Dark);
                Ring(p + U * .91f, r * .91f, 0, .044f, c);
                Ring(p + U * .954f, r * .92f, 0, .11f, Gold);
                Ring(p + U * 1.065f, r * .84f, 0, .01f, t == 0 ? 0x68193f : 0x115258);
                if (t == 0)
                {
                    Ring(p + U * 1.08f, 1.035f, 0, .06f, Gold);
                    Ring(p + U * 1.15f, .42f, 0, .03f, Dark);
                    Ring(p + U * 1.18f, .1f, 0, .28f, Gold);
                }
                else if (t == 1)
                {
                    Ring(p + U * 1.078f, 1.14f, 1.121f, 0, Gold, 80);
                    Ring(p + U * 1.078f, 1.09f, 1.084f, 0, Mint, 80);
                    Box(p + P(.843f, 1.147f, .39f), .38f, .142f, .51f, 0xe5c39d);
                    Box(p + P(.843f, 1.223f, .39f), .33f, .014f, .47f, 0x44205c);
                    Ring(p + P(.843f, 1.233f, .39f), .102f, .084f, 0, Gold, 6);
                }
                else
                    Ring(p + U * 1.078f, .824f, .799f, 0, Gold);
                for (int i = 0; i < 9; i++)
                    for (int k = 0; k < 1 + i % 4; k++)
                        Ring(p + Dir(.42f + i * .285f) * r * .754f + U * (1.08f + .045f * k), .095f, 0, .04f, k % 2 == 0 ? c : Ice, 12);
            }

            if (t == 4)
                return;
            V pole = p + P(0, 0, t == 4 ? .8f : r * .76f);
            Box(pole + U * 4.95f, .04f, 3.9f, .04f, Gold);
            Box(pole + U * 3, 2.8f, .66f, .1f, Ink);
            Box(pole + U * 2.66f, 2.82f, .035f, .11f, c);
        }
    }
}
