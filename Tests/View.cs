using System;
using System.IO;
using System.Numerics;
using Luna;

class View
{
    const int W = 960, H = 540;
    static readonly float[] depth = new float[W * H];
    static readonly int[] colors = new int[W * H];
    static Vector3 Project(Vector3 v)
    {
        v.Z += 6;
        v.Y -= 1.65f;
        return new Vector3(480 + v.X * 450 / v.Z, 270 - v.Y * 450 / v.Z, 1 / v.Z);
    }

    static void Render(Hall.Face face)
    {
        var a = Project(face.a);
        var b = Project(face.b);
        var c = Project(face.c);
        if (Math.Min(a.Z, Math.Min(b.Z, c.Z)) <= 0)
            return;
        int l = Math.Max(0, (int)Math.Min(a.X, Math.Min(b.X, c.X))), r = Math.Min(W - 1, (int)Math.Max(a.X, Math.Max(b.X, c.X)));
        int t = Math.Max(0, (int)Math.Min(a.Y, Math.Min(b.Y, c.Y))), d = Math.Min(H - 1, (int)Math.Max(a.Y, Math.Max(b.Y, c.Y)));
        b -= a;
        c -= a;
        float cross = b.X * c.Y - b.Y * c.X;
        if (cross == 0)
            return;
        for (int y = t; y <= d; y++)
            for (int x = l; x <= r; x++)
            {
                float u = ((x - a.X) * c.Y - (y - a.Y) * c.X) / cross, v = ((y - a.Y) * b.X - (x - a.X) * b.Y) / cross;
                if (u < 0 || v < 0 || u + v > 1)
                    continue;
                float z = a.Z + u * b.Z + v * c.Z;
                int i = y * W + x;
                if (z > depth[i])
                {
                    depth[i] = z;
                    colors[i] = face.rgb;
                    if (face.a.Y < .06f && face.b.Y < .06f && face.c.Y < .06f)
                    {
                        float wx = (x - 480) / (450 * z), wz = 1 / z - 6, q = Math.Abs(wx);
                        float Glow(float ax, float az, float k) => 1 / (1 + ((q - ax) * (q - ax) + (wz - az) * (wz - az)) * k);
                        float glow = Glow(4, 3, .42f) + .6f * Glow(6, -2, .6f);
                        float edge = .28f / (1 + Math.Abs(MathF.Sqrt(q * q + wz * wz) - 2.65f) * 8);
                        int Channel(int shift, float factor, float rim) => Math.Min(255, ((face.rgb >> shift) & 255) + (int)(255 * (glow * factor * .55f + edge * rim)));
                        colors[i] = (Channel(16, wx < 0 ? 1 : .01f, .05f) << 16) | (Channel(8, wx < 0 ? .03f : .94f, .48f) << 8) | Channel(0, wx < 0 ? .27f : .87f, .46f);
                    }
                }
            }
    }

    public static void Save()
    {
        Directory.CreateDirectory("Builds");
        var hall = new Hall();
        hall.Construct();
        foreach (var f in hall.faces)
            Render(f);
        using var w = new BinaryWriter(File.Create("Builds/Hall.bmp"));
        w.Write((short)19778);
        w.Write(54 + W * H * 4);
        w.Write(0);
        w.Write(54);
        w.Write(40);
        w.Write(W);
        w.Write(-H);
        w.Write(2097153);
        for (int i = 0; i < 6; i++)
            w.Write(0);
        foreach (int c in colors)
            w.Write(c);
        Console.WriteLine("Hall triangles " + hall.faces.Count);
    }
}

