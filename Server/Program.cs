using System;
using Luna;

static class Program
{
    public static void Main()
    {
        var h = new Hub();
        Console.WriteLine("LUNA / TCP " + Wire.Port);
        h.Run();
    }
}
