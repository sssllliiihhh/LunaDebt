#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace Luna
{
    public partial class Club
    {
        Transform rotor, ball, battery;
        Vector3 BatteryLocation => new Vector3(game.beacon % 2 == 0 ? -6 : 6, 1.1f, game.beacon < 2 ? -7 : 7);

        bool InReach => game.beacon >= 0 && Vector3.Distance(BatteryLocation, new Vector3(Me.x, 1.1f, Me.z)) <= 1.8f;

        readonly Transform[] reels = new Transform[3], dice = new Transform[2];
        readonly float[] spin = new float[4];
        float pocket;
        void SetupShow()
        {
            var pickup = new Hall();
            pickup.Ring(-Hall.U * .34f, .23f, 0, .68f, Hall.Mint, 8);
            pickup.Ring(-Hall.U * .37f, .25f, 0, .09f, Hall.Gold, 8);
            pickup.Ring(Hall.U * .28f, .25f, 0, .09f, Hall.Gold, 8);
            pickup.Halo(System.Numerics.Vector3.Zero, .56f, .03f, Hall.Gold, 6);
            battery = MeshObject("Cell", pickup);
            var wheel = new Hall();
            wheel.Ring(Hall.U * 1.156f, .808f, .445f, 0, Hall.Rose, 36, Hall.Ink);
            wheel.Ring(Hall.U * 1.161f, .59f, .575f, 0, Hall.Gold);
            for (int i = 0; i < 18; i++)
                wheel.Box(Hall.Dir(i * Hall.Tau / 18) * .705f + Hall.U * 1.165f, .105f, .009f, .015f, Hall.Ice, i * Hall.Tau / 18);
            rotor = MeshObject("Roulette", wheel);
            rotor.position = new Vector3(-4, 0, 3);
            var bead = new Hall();
            bead.Ring(System.Numerics.Vector3.Zero, .048f, 0, .078f, Hall.Ice, 10);
            ball = MeshObject("Pearl", bead, rotor);
            for (int i = 0; i < 3; i++)
            {
                var h = new Hall();
                for (int j = 0; j < 6; j++)
                {
                    float a = j * Hall.Tau / 6;
                    h.Box(Hall.Dir(a) * .11f, .085f, .122f, .102f, colors[j], a);
                }

                reels[i] = MeshObject("Reel", h);
                reels[i].position = new Vector3(-6 + (i - 1) * .17f, 1.46f, -2.455f);
                if (i >= 2)
                    continue;
                var die = new Hall();
                die.Box(System.Numerics.Vector3.Zero, .32f, .32f, .32f, Hall.Ice);
                for (int k = -1; k <= 1; k++)
                {
                    die.Box(Hall.P(k * .09f, k * .09f, -.163f), .048f, .048f, .01f, Hall.Ink);
                    die.Box(Hall.P(k * .09f, .163f, 0), .048f, .01f, .048f, Hall.Rose);
                }

                dice[i] = MeshObject("Dice", die);
            }
        }

        void AnimateShow()
        {
            battery.gameObject.SetActive(game.phase == 1 && game.beacon >= 0);
            battery.position = BatteryLocation + Vector3.up * (.12f * Mathf.Sin(Time.time * 3));
            battery.Rotate(0, 60 * Time.deltaTime, 0);
            for (int i = 0; i < 4; i++)
                spin[i] = Mathf.Max(0, spin[i] - Time.deltaTime);
            rotor.Rotate(0, (8 + spin[0] * 510) * Time.deltaTime, 0);
            pocket += spin[0] * Time.deltaTime * 10;
            ball.localPosition = new Vector3(.705f * Mathf.Sin(pocket), 1.176f, .705f * Mathf.Cos(pocket));
            for (int i = 0; i < 3; i++)
            {
                reels[i].Rotate((35 + spin[2] * (730 + i * 232)) * Time.deltaTime, 0, 0, Space.World);
                if (i >= 2)
                    continue;
                float s = spin[3] / 1.4f;
                dice[i].position = new Vector3(6 + (i == 0 ? -.25f : .25f), 1.25f + Mathf.Abs(Mathf.Sin(s * 9.425f)) * .7f * s, -2.26f);
                dice[i].rotation = Quaternion.Euler(720 * s, 360 * s * (1 + i), 720 * s);
            }
        }

        void Reveal(float mid, Guest g)
        {
            if (g.table < 0 || g.table > 3 || g.serial == 0 || g.stake > 0 || g.wait <= 0)
                return;
            float reveal = Mathf.Clamp01((1.45f - g.wait) * 1.65f);
            Panel(mid - 182, 168, 364, 93, g.delta < 0 ? pink : teal);
            string result = g.result;
            if (reveal < 1)
            {
                int tick = (int)(Time.time * 22);
                result = g.table == 0 ? (tick % 37).ToString() : g.table == 1 ? "A   K   ?" : g.table == 2 ? (tick % 6) + "    " + (tick * 7 % 5) + "    " + (tick * 3 % 7) : 1 + tick % 6 + "   +   " + (1 + tick * 3 % 5);
            }

            Text(mid - 176, 178, 352, 42, result, 27);
            Text(mid - 176, 217, 352, 36, reveal < 1 ? "•   •   •" : g.delta == 0 ? "ВОЗВРАТ" : (g.delta > 0 ? "+" : "") + g.delta, 18, g.delta < 0 ? pink : teal);
        }
    }
}
#endif

