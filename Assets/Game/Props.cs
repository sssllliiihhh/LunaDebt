using System;
using V = System.Numerics.Vector3;
using static Luna.Hall;

namespace Luna
{
    // All markings use local mesh coordinates. They move and turn with their surface.
    public static class Props
    {
        public static readonly int[] Wheel =
        {
            0,
            32,
            15,
            19,
            4,
            21,
            2,
            25,
            17,
            34,
            6,
            27,
            13,
            36,
            11,
            30,
            8,
            23,
            10,
            5,
            24,
            16,
            33,
            1,
            20,
            14,
            31,
            9,
            22,
            18,
            29,
            7,
            28,
            12,
            35,
            3,
            26
        };
        public static readonly V[] Normals =
        {
            U,
            V.UnitX,
            V.UnitZ,
            -V.UnitZ,
            -V.UnitX,
            -U
        };
        const int White = 0xfff3df, Red = 0xd82652;
        static readonly int[][] Font =
        {
            new[]
            {
                14,
                17,
                19,
                21,
                25,
                17,
                14
            },
            new[]
            {
                4,
                12,
                4,
                4,
                4,
                4,
                14
            },
            new[]
            {
                14,
                17,
                1,
                6,
                8,
                16,
                31
            },
            new[]
            {
                30,
                1,
                1,
                14,
                1,
                1,
                30
            },
            new[]
            {
                2,
                6,
                10,
                18,
                31,
                2,
                2
            },
            new[]
            {
                31,
                16,
                30,
                1,
                1,
                17,
                14
            },
            new[]
            {
                6,
                8,
                16,
                30,
                17,
                17,
                14
            },
            new[]
            {
                31,
                1,
                2,
                4,
                8,
                8,
                8
            },
            new[]
            {
                14,
                17,
                17,
                14,
                17,
                17,
                14
            },
            new[]
            {
                14,
                17,
                17,
                15,
                1,
                2,
                12
            },
            new[]
            {
                14,
                17,
                17,
                31,
                17,
                17,
                17
            },
            new[]
            {
                7,
                2,
                2,
                2,
                18,
                18,
                12
            },
            new[]
            {
                14,
                17,
                17,
                17,
                21,
                18,
                13
            },
            new[]
            {
                17,
                18,
                20,
                24,
                20,
                18,
                17
            }
        };
        static void Tile(Hall h, V p, V x, V y, int col)
        {
            h.Quad(p - x - y, p + x - y, p + x + y, p - x + y, col);
        }

        static void Type(Hall h, string text, V p, V x, V y, int col)
        {
            for (int i = 0; i < text.Length; i++)
            {
                int symbol = "0123456789AJQK".IndexOf(text[i]);
                for (int r = 0; r < 7; r++)
                    for (int j = 0; j < 5; j++)
                        if ((Font[symbol][r] & (16 >> j)) != 0)
                            Tile(h, p + x * (j - 2 + 6 * (i - (text.Length - 1) * .5f)) + y * (3 - r), x * .51f, y * .51f, col);
            }
        }

        static void Disc(Hall h, V p, V x, V y, int col, int n = 18)
        {
            V last = p + x;
            for (int i = 1; i <= n; i++)
            {
                V v = p + x * (float)Math.Cos(i * Tau / n) + y * (float)Math.Sin(i * Tau / n);
                h.Tri(p, last, v, col);
                last = v;
            }
        }

        static void Suit(Hall h, int s, V p, V x, V y, int c)
        {
            if (s == 1)
            {
                h.Quad(p - x * .74f, p + y, p + x * .74f, p - y, c);
                return;
            }

            if (s >= 2)
                h.Tri(p + y * .2f, p - y - x * .43f, p - y + x * .43f, c);
            if (s == 3)
            {
                foreach (V offset in new[]
                {
                    y * .46f,
                    -x * .45f - y * .12f,
                    x * .45f - y * .12f
                }

                )
                    Disc(h, p + offset, x * .5f, y * .5f, c);
                return;
            }

            if (s == 2)
                y = -y;
            Disc(h, p - x * .43f + y * .32f, x * .53f, y * .53f, c);
            Disc(h, p + x * .43f + y * .32f, x * .53f, y * .53f, c);
            h.Tri(p - x * .916f + y * .12f, p + x * .916f + y * .12f, p - y, c);
        }

        public static Hall Card(char rank, int suit)
        {
            var h = new Hall();
            V x = V.UnitX, y = V.UnitZ;
            h.Box(V.Zero, .335f, .009f, .466f, 0xccc1ad);
            Tile(h, U * .005f, x * .168f, y * .234f, White);
            int ink = suit < 2 ? Red : Ink;
            if (rank != '?')
            {
                string value = rank == 'T' ? "10" : rank.ToString();
                for (int k = -1; k <= 1; k += 2)
                {
                    V corner = (-x * .114f + y * .167f) * k;
                    float size = rank == 'T' ? .008f : .013f;
                    Type(h, value, corner + U * .006f, x * size * k, y * .013f * k, ink);
                    Suit(h, suit, corner - y * .085f * k + U * .006f, x * .027f * k, y * .027f * k, ink);
                }

                Suit(h, suit, U * .006f, x * .084f, y * .09f, ink);
            }

            Tile(h, -U * .005f, x * .155f, y * .22f, Gold);
            Tile(h, -U * .006f, x * .145f, y * .21f, 0x44205c);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Tau / 8;
                V d = Dir(a), r = Dir(a + Tau / 4);
                h.Tri(-U * .007f + d * .135f, -U * .007f + r * .041f, -U * .007f - r * .041f, i % 2 == 0 ? Gold : Rose);
            }

            Disc(h, -U * .008f, x * .041f, y * .041f, Ink);
            Disc(h, -U * .009f, x * .023f, y * .023f, Mint);
            return h;
        }

        public static Hall Drum()
        {
            var h = new Hall();
            for (int i = 0; i < 6; i++)
            {
                float a = i * Tau / 6;
                V x = V.UnitX, y = P(0, (float)Math.Cos(a), (float)Math.Sin(a));
                V d = P(0, y.Z, -y.Y);
                Tile(h, d * .30f, x * .17f, y * .174f, 0xc99d72);
                Tile(h, d * .301f, x * .16f, y * .163f, White);
                V p = d * .304f;
                if (i == 0)
                    Suit(h, 0, p, x * .116f, y * .118f, Red);
                if (i == 1)
                {
                    Suit(h, 1, p, x * .135f, y * .127f, 0x007b90);
                    Suit(h, 1, p + d * .001f, x * .082f, y * .079f, 0x23d6cb);
                }

                if (i == 2)
                    Suit(h, 3, p, x * .12f, y * .12f, Ink);
                if (i == 3)
                    Type(h, "7", p, x * .034f, y * .033f, Red);
                if (i == 4)
                {
                    for (int j = 0; j < 10; j++)
                    {
                        float b = Tau * j / 10;
                        V Star(float v, float r) => p + (x * (float)Math.Sin(v) + y * (float)Math.Cos(v)) * r;
                        h.Tri(p, Star(b, j % 2 == 0 ? .143f : .065f), Star(b + Tau / 10, j % 2 == 0 ? .065f : .143f), 0xf28c12);
                    }
                }

                if (i == 5)
                    Suit(h, 2, p, x * .12f, y * .12f, 0x563194);
            }

            return h;
        }

        public static Hall WheelMesh()
        {
            var h = new Hall();
            for (int i = 0; i < 37; i++)
            {
                float a = Tau * i / 37;
                V d = P((float)Math.Sin(a), 0, -(float)Math.Cos(a)), x = P(-d.Z, 0, d.X);
                V left = d * .9964f - x * .0848f, right = d * .9964f + x * .0848f;
                int n = Wheel[i];
                h.Quad(left * .42f, left * .98f, right * .98f, right * .42f, n == 0 ? 0x008668 : Orbit.Red(n) ? Red : Ink);
                Type(h, n.ToString(), d * .842f + U * .005f, x * .0105f, -d * .014f, White);
                V edge = P(-left.Z, 0, left.X) * .004f;
                Tile(h, left * .697f + U * .003f, edge, left * .28f, Gold);
                h.Quad(left * .48f, left * .71f, left * .71f + U * .039f, left * .48f + U * .039f, Gold);
            }

            h.Ring(U * .007f, .737f, .721f, .016f, Gold, 80);
            h.Ring(V.Zero, 1, .98f, .025f, Gold, 80);
            h.Ring(V.Zero, .46f, 0, .03f, Dark);
            for (int j = 0; j < 4; j++)
                h.Box(Dir(j * Tau / 4) * .17f + U * .15f, .34f, .04f, .04f, Gold, j * Tau / 4);
            return h;
        }

        public static Hall Die()
        {
            var h = new Hall();
            h.Box(V.Zero, .32f, .32f, .32f, 0xd1ad81);
            for (int i = 0; i < 6; i++)
            {
                V n = Normals[i], y = n.Y != 0 ? V.UnitZ : U, x = V.Cross(n, y);
                Tile(h, n * .161f, x * .15f, y * .15f, White);
                void Pip(int a, int b) => Disc(h, n * .162f + x * (a * .087f) + y * (b * .087f), x * .031f, y * .031f, i == 0 ? Red : Ink, 12);
                if (i % 2 == 0)
                    Pip(0, 0);
                if (i >= 1)
                {
                    Pip(1, 1);
                    Pip(-1, -1);
                }

                if (i >= 3)
                {
                    Pip(-1, 1);
                    Pip(1, -1);
                }

                if (i == 5)
                {
                    Pip(1, 0);
                    Pip(-1, 0);
                }
            }

            return h;
        }
    }
}
