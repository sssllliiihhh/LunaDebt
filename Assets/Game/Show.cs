#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace Luna
{
    public partial class Club
    {
        sealed class Rig
        {
            public Transform rotor, ball;
            public Transform[] reels=new Transform[3], dice=new Transform[2], shadows=new Transform[2], cards=new Transform[32];
            public float wheelOrigin, ballOrigin;
            public float[] origins=new float[3];
            public int cardCount;
        }
        readonly Rig[] rigs = System.Array.ConvertAll(Orbit.X, _ => new Rig());
        int active;
        Rig rig => rigs[active];
        Transform rotor => rig.rotor;
        Transform ball => rig.ball;
        Transform[] reels => rig.reels;
        Transform[] dice => rig.dice;
        Transform[] shadows => rig.shadows;
        Transform[] cards => rig.cards;
        float[] origins => rig.origins;
        Transform battery;
        Vector3 BatteryLocation => new Vector3(game.beacon % 2 == 0 ? -6 : 6, 1.1f, game.beacon < 2 ? -7 : 7);

        bool InReach => game.beacon >= 0 && Vector3.Distance(BatteryLocation, new Vector3(Me.x, 1.1f, Me.z)) <= 1.8f;

        readonly int[] lastTurn = new int[Orbit.X.Length], paid = new int[Orbit.X.Length];
        readonly float[] clock = new float[Orbit.X.Length];
        readonly System.Collections.Generic.Dictionary<int, Mesh> cardArt = new System.Collections.Generic.Dictionary<int, Mesh>();
        AudioClip click, slide;
        readonly Transform[, ] payout = new Transform[Orbit.X.Length, 7];
        Vector3 Centre(int t) => new Vector3(Orbit.X[t], 1.09f, Orbit.Z[t]);
        void SetupShow()
        {
            var pickup = new Hall();
            pickup.Ring(-Hall.U * .34f, .23f, 0, .68f, Hall.Mint, 8);
            pickup.Ring(-Hall.U * .37f, .25f, 0, .09f, Hall.Gold, 8);
            pickup.Ring(Hall.U * .28f, .25f, 0, .09f, Hall.Gold, 8);
            pickup.Halo(System.Numerics.Vector3.Zero, .56f, .03f, Hall.Gold, 6);
            battery = MeshObject("Cell", pickup);
            rig.rotor = MeshObject("37 pockets", Props.WheelMesh());
            rotor.position = Centre(0) + Vector3.up * .066f;
            var bead = new GameObject("Ivory");
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            var mesh = Instantiate(sphere.GetComponent<MeshFilter>().sharedMesh);
            var tint = new Color32[mesh.vertexCount];
            for (int k = 0; k < tint.Length; k++)
                tint[k] = Tone(Hall.Shade(0xffebc3, .8f + .34f * mesh.normals[k].y));
            mesh.colors32 = tint;
            bead.AddComponent<MeshFilter>().sharedMesh = mesh;
            bead.AddComponent<MeshRenderer>().sharedMaterial = velvet;
            Destroy(sphere);
            rig.ball = bead.transform;
            ball.localScale = Vector3.one * .094f;
            active=2;
            for (int i = 0; i < 3; i++)
            {
                reels[i] = MeshObject("Drum " + i, Props.Drum());
                reels[i].position = Centre(2) + new Vector3((i - 1) * .405f, .51f, -.48f);
                reels[i].localRotation = Quaternion.Euler(-60 * (i + 1), 0, 0);
                if (i < 2)
                    rigs[3].dice[i] = MeshObject("Die " + i, Props.Die());
            }

            var token = new Hall();
            token.Ring(System.Numerics.Vector3.Zero, .085f, 0, .025f, Hall.Gold, 24, Hall.Ice);
            token.Ring(Hall.U * .026f, .071f, 0, .004f, 0xef9950, 24);
            token.Ring(Hall.U * .031f, .052f, .042f, 0, Hall.Ice, 12);
            var coin = MeshObject("Payout", token);
            for (int t = 0; t < rigs.Length; t++)
                for (int j = 0; j < 7; j++)
                {
                    payout[t, j] = t == 0 && j == 0 ? coin : Instantiate(coin);
                    payout[t, j].gameObject.SetActive(false);
                }

            for (int i = 0; i < 2; i++)
            {
                var shadow = new Hall();
                shadow.Ring(System.Numerics.Vector3.Zero, .212f, 0, 0, 0x0c393d, 24);
                rigs[3].shadows[i] = MeshObject("Contact", shadow);
            }

            for(int id=5;id<rigs.Length;id++)
            {
                active=id;
                int kind=Orbit.Kind(id);
                if(kind==0)
                {
                    rig.rotor=Instantiate(rigs[0].rotor);
                    rotor.position=Centre(id)+Vector3.up*.066f;
                    rig.ball=Instantiate(rigs[0].ball);
                }
                if(kind==2)
                    for(int i=0;i<3;i++)
                    {
                        reels[i]=Instantiate(rigs[2].reels[i]);
                        reels[i].position+=Centre(id)-Centre(2);
                    }
                if(kind==3)
                    for(int i=0;i<2;i++)
                    {
                        dice[i]=Instantiate(rigs[3].dice[i]);
                        shadows[i]=Instantiate(rigs[3].shadows[i]);
                    }
            }
            click = Impact(false);
            slide = Impact(true);
        }

        AudioClip Impact(bool paper)
        {
            var samples = new float[paper ? 3200 : 1650];
            var rand = new System.Random(2);
            float previous = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / 24000f, noise = (float)rand.NextDouble() - .5f;
                samples[i] = paper ? (noise - previous) * Mathf.Sin(Mathf.PI * i / samples.Length) * .23f : (.54f * Mathf.Sin(4500 * t) + noise) * Mathf.Exp(-t * 74);
                previous = noise;
            }

            var clip = AudioClip.Create("Mechanism", samples.Length, 1, 24000, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void AnimateShow()
        {
            battery.gameObject.SetActive(game.phase == 1 && game.beacon >= 0);
            battery.position = BatteryLocation + Vector3.up * (.12f * Mathf.Sin(Time.time * 3));
            battery.Rotate(0, 60 * Time.deltaTime, 0);
            for (int t = 0; t < rigs.Length; t++)
            {
                if(t==4) continue;
                active=t;
                int kind=Orbit.Kind(t);
                Play p = game.tables[t];
                bool changed = p.turn != lastTurn[t];
                if (changed)
                {
                    lastTurn[t] = p.turn;
                    if (kind == 2)
                        for (int j = 0; j < 3; j++)
                            origins[j] = Mathf.DeltaAngle(0, reels[j].localEulerAngles.x);
                    if (kind == 0)
                    {
                        rig.wheelOrigin = rotor.eulerAngles.y;
                        var d = ball.position - rotor.position;
                        rig.ballOrigin = Mathf.Atan2(d.x, -d.z) * Mathf.Rad2Deg;
                    }
                }

                float old = clock[t];
                if (changed || p.age < old - .16f || (kind == 1 && p.Moving && old > p.age + .08f))
                    old = 0;
                float elapsed = wire == null ? p.age : Mathf.Clamp(old + Time.deltaTime, p.age, p.age + .074f);
                clock[t] = elapsed;
                if (p.owner < 0)
                {
                    paid[t] = 0;
                    elapsed = 10;
                }

                switch (kind)
                {
                    case 5:
                        SpinPrize(p,elapsed,old,changed);
                        break;
                    case 6:
                        Race(p,elapsed);
                        break;
                    case 0:
                        Wheel(p, elapsed, old);
                        break;
                    case 1:
                        Deal(p, elapsed);
                        break;
                    case 2:
                        Spin(p, elapsed, old);
                        break;
                    case 3:
                        Throw(p, elapsed, old);
                        break;
                }

                for (int j = 0; j < 7; j++)
                {
                    var coin = payout[t, j];
                    float age = elapsed - p.duration - j * .049f;
                    bool live = p.owner >= 0 && p.gross > p.bet && age >= 0 && age < .73f;
                    if (coin.gameObject.activeSelf != live)
                        coin.gameObject.SetActive(live);
                    if (!live)
                        continue;
                    float u = age / .73f;
                    float side = (j - 3) * .083f;
                    Vector3 from = Centre(t) + (kind == 2 ? new Vector3(0, .23f, -.84f) : new Vector3(.55f, .1f, .1f));
                    Vector3 to = Centre(t) + (kind == 2 ? new Vector3(side, .06f, -1.05f) : new Vector3(side, .03f, kind == 0 ? -1.19f : -.79f));
                    Vector3 pos = Vector3.Lerp(from, to, u) + Vector3.up * (4 * u * (1 - u) * (.39f + .045f * j));
                    coin.SetPositionAndRotation(pos, Quaternion.Euler(720 * u, 0, 45 * Mathf.Sin(Mathf.PI * u)));
                    coin.localScale = Vector3.one * (1 - Mathf.SmoothStep(0, 1, (u - .78f) / .22f));
                }

                if (p.owner >= 0 && paid[t] != p.turn && p.gross >= 0 && !p.Moving)
                {
                    paid[t] = p.turn;
                    if (p.age - p.duration < .35f)
                        Feedback(new Guest(0) { table = t, delta = p.gross - p.bet }, p.owner);
                }
            }
        }

        void Spin(Play p, float t, float old)
        {
            if (p.owner < 0)
                return;
            for (int i = 0; i < 3; i++)
            {
                int value = i == 0 ? p.a : i == 1 ? p.b : p.c;
                float stop = 1.34f + i * .44f;
                float u = Mathf.Clamp01(t / stop);
                float travel = 360 * (3 + i) + Mathf.Repeat(-value * 60 - origins[i], 360);
                float eased = u < .55f ? u / .775f : 1 - (1 - u) * (1 - u) / .6975f;
                float wobble = t < stop ? 0 : Mathf.Sin((t - stop) * 42) * Mathf.Exp(-(t - stop) * 19) * 6;
                reels[i].localRotation = Quaternion.Euler(origins[i] + travel * eased + wobble, 0, 0);
                if (old < stop && t >= stop)
                    AudioSource.PlayClipAtPoint(click, reels[i].position, .83f);
            }
        }

        void Wheel(Play p, float t, float old)
        {
            float target = System.Array.IndexOf(Props.Wheel, p.a) * 360f / 37;
            float u = Mathf.Clamp01(t / 3.25f), v = Mathf.Clamp01(t / 2.96f);
            float yaw = rig.wheelOrigin + (720 + Mathf.Repeat(target - rig.wheelOrigin, 360)) * (1 - (1 - u) * (1 - u));
            rotor.rotation = Quaternion.Euler(0, yaw, 0);
            float angle = rig.ballOrigin + (1440 + Mathf.Repeat(-rig.ballOrigin, 360)) * (1 - (1 - v) * (1 - v));
            float drop = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.27f, 2.96f, t));
            float r = Mathf.Lerp(.936f, .596f, drop);
            float bounce = .059f * Mathf.Abs(Mathf.Sin(drop * 9.425f));
            angle = Mathf.LerpAngle(angle, target - yaw, drop) * Mathf.Deg2Rad;
            ball.position = rotor.position + new Vector3(Mathf.Sin(angle) * r, .055f + bounce, -Mathf.Cos(angle) * r);
            if (p.owner >= 0 && t < 2.97f && (int)(old * 12) != (int)(t * 12))
                AudioSource.PlayClipAtPoint(click, ball.position, .2f);
        }

        void Throw(Play p, float t, float old)
        {
            for (int i = 0; i < 2; i++)
            {
                int n = p.owner < 0 ? i + 2 : i == 0 ? p.a : p.b;
                float tau = t - i * .086f;
                float u = Mathf.Clamp01(tau / 1.44f);
                float travel = 1 - (1 - u) * (1 - u);
                float height = 0;
                foreach (float start in bounceTimes)
                {
                    float span = start == 0 ? .76f : start == .76f ? .4f : .28f;
                    float dt = tau - start;
                    if (dt >= 0 && dt < span)
                        height = 4.905f * dt * (span - dt);
                    if (p.owner >= 0 && dt >= span && old - i * .086f < start + span)
                        AudioSource.PlayClipAtPoint(click, dice[i].position, .85f - start * .38f);
                }

                Quaternion end = Quaternion.FromToRotation(To(Props.Normals[n - 1]), Vector3.up);
                Quaternion q = Quaternion.Euler((1 - travel) * 720, (i == 0 ? 19 : -24) + (1 - travel) * 360, (1 - travel) * (i == 0 ? 360 : -720)) * end;
                var up = Quaternion.Inverse(q) * Vector3.up;
                float support = .163f * (Mathf.Abs(up.x) + Mathf.Abs(up.y) + Mathf.Abs(up.z));
                dice[i].SetPositionAndRotation(Centre(active) + new Vector3((i == 0 ? -1 : 1) * (.24f + .13f * travel), height + support, -.61f + travel * (i == 0 ? .81f : .55f)), q);
                Vector3 pos = dice[i].position;
                shadows[i].position = new Vector3(pos.x, 1.077f, pos.z);
                shadows[i].localScale = Vector3.one * (1 - .55f * height);
            }
        }

        static readonly float[] bounceTimes =
        {
            0,
            .76f,
            1.16f
        };
        Mesh Art(char rank, int suit)
        {
            int key = rank * 4 + suit;
            if (!cardArt.TryGetValue(key, out var m))
            {
                var sample = MeshObject("Print", Props.Card(rank, suit));
                m = sample.GetComponent<MeshFilter>().sharedMesh;
                cardArt[key] = m;
                Destroy(sample.gameObject);
            }

            return m;
        }

        void Deal(Play p, float t)
        {
            int index = 0;
            if (p.owner >= 0)
            {
                float reveal = p.added == 2 ? 1.24f : p.added == 1 ? .5f : 0;
                for (int row = 0; row < 2; row++)
                {
                    bool house = row == 1;
                    string hand = house ? p.dealer : p.cards;
                    int count = house ? Mathf.Max(2, hand.Length) : hand.Length;
                    for (int j = 0; j < count; j++)
                    {
                        bool hole = house && j == 1;
                        bool initial = p.added == 2 && j < 2;
                        float start = initial ? (j * 2 + row) * .25f : house && j >= 2 ? reveal + .46f + (j - 2) * .34f : !house && p.added == 1 && j == count - 1 ? 0 : -5;
                        float u = Mathf.Clamp01((t - start) / .45f);
                        if (u <= 0)
                            continue;
                        bool hidden = hole && p.gross < 0;
                        char rank = hidden ? '?' : hand[j];
                        int suit = (p.turn * 7 + j * 3 + row + rank) % 4;
                        var tr = cards[index];
                        if (tr == null)
                        {
                            tr = cards[index] = new GameObject("Card").transform;
                            tr.gameObject.AddComponent<MeshFilter>();
                            tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial = velvet;
                        }

                        var mf = tr.GetComponent<MeshFilter>();
                        var art = Art(rank, suit);
                        if ((mf.sharedMesh != art || !tr.gameObject.activeSelf) && u < .95f)
                            AudioSource.PlayClipAtPoint(slide, Centre(active), .95f);
                        mf.sharedMesh = art;
                        tr.gameObject.SetActive(true);
                        float gap = Mathf.Min(.369f, (house ? 1.14f : 1.45f) / Mathf.Max(1, count - 1));
                        float x = (j - (count - 1) * .5f) * gap;
                        var target = Centre(active) + new Vector3(x - (house ? .155f : 0), j * .012f, house ? .32f : -.34f);
                        float f = hole ? (hidden ? 0 : Mathf.SmoothStep(0, 1, (t - reveal) / .42f)) : Mathf.SmoothStep(0, 1, u);
                        float arc = .19f * Mathf.Sin(f * Mathf.PI) + .08f * Mathf.Sin(u * Mathf.PI);
                        var dest = Vector3.Lerp(Centre(active) + new Vector3(.843f, .16f, .39f), target, Mathf.SmoothStep(0, 1, u)) + Vector3.up * arc;
                        tr.SetPositionAndRotation(dest, Quaternion.Euler(0, (1 - u) * -23 + x * 6, 180 * (1 - f)));
                        index++;
                    }
                }
            }

            for (int k = index; k < rig.cardCount; k++)
                cards[k].gameObject.SetActive(false);
            rig.cardCount = index;
        }
    }
}
#endif
