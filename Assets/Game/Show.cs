#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace Luna
{
    public partial class Club
    {
        sealed class Rig
        {
            public Transform rotor, ball;
            public Transform[] dice=new Transform[2], shadows=new Transform[2], cards=new Transform[32];
            public float wheelOrigin, ballOrigin;
            public readonly MeshFilter[] cells=new MeshFilter[12];
            public readonly Transform[] lines=new Transform[5];
            public readonly int[] previous=new int[3];
            public bool settled;
            public int cardCount;
            public readonly int[] visibleScore=new int[2];
            public readonly Vector3[] scoreAnchor=new Vector3[2];
        }
        readonly Rig[] rigs = System.Array.ConvertAll(Orbit.X, _ => new Rig());
        int active;
        Rig rig => rigs[active];
        Transform rotor => rig.rotor;
        Transform ball => rig.ball;
        readonly Mesh[] symbols=new Mesh[6];
        Transform[] dice => rig.dice;
        Transform[] shadows => rig.shadows;
        Transform[] cards => rig.cards;

        Transform battery;
        Vector3 BatteryLocation => new Vector3(game.beacon % 2 == 0 ? -6 : 6, 1.1f, game.beacon < 2 ? -7 : 7);

        bool InReach => game.CanCollect(Me);

        readonly int[] lastTurn = new int[Orbit.X.Length], paid = new int[Orbit.X.Length];
        readonly float[] clock = new float[Orbit.X.Length];
        readonly System.Collections.Generic.Dictionary<int, Mesh> cardArt = new System.Collections.Generic.Dictionary<int, Mesh>();
        AudioClip click, slide;
        readonly Transform[, ] payout = new Transform[Orbit.X.Length, 7];
        Vector3 Centre(int t) => new Vector3(Orbit.X[t], 1.09f, Orbit.Z[t]);
        readonly Transform[] tableRoots=new Transform[Orbit.X.Length];
        readonly TextMesh[,] zoneSigns=new TextMesh[9,2];
        void GroupStations()
        {
            for(int id=0;id<rigs.Length;id++)
            {
                var r=rigs[id];
                void Attach(Transform t){if(t!=null)t.SetParent(tableRoots[id],true);}
                Attach(r.rotor);Attach(r.ball);
                foreach(var d in r.dice)Attach(d);
                foreach(var shadow in r.shadows)Attach(shadow);
                foreach(var tile in r.cells)if(tile!=null)Attach(tile.transform);
                foreach(var line in r.lines)Attach(line);
                for(int j=0;j<7;j++)Attach(payout[id,j]);
                if(id<20)foreach(var key in pads[id])Attach(key.obj);
                else Attach(stations[id-20]);
            }
            foreach(var runner in runners)runner.SetParent(tableRoots[Derby],true);
        }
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
            for(int i=0;i<6;i++)
            {
                var art=MeshObject("Symbol",Props.SymbolTile(i));
                symbols[i]=art.GetComponent<MeshFilter>().sharedMesh;
                Destroy(art.gameObject);
            }
            for(int i=0;i<2;i++)rigs[3].dice[i]=MeshObject("Die "+i,Props.Die());
            for(int id=0;id<rigs.Length;id++)if(Orbit.Kind(id)==2)BuildReels(id);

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
                if(t==4 || !game.Available(t)) continue;
                active=t;
                int kind=Orbit.Kind(t);

                Play p = game.tables[t];
                bool changed = p.turn != lastTurn[t];
                if (changed)
                {
                    lastTurn[t] = p.turn;
                    if(kind==2)rig.settled=false;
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
                    default:
                        PlaySpecial(t,p,elapsed);
                        break;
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

        void BuildReels(int id)
        {
            var r=rigs[id];
            for(int i=0;i<12;i++)
            {
                var cell=new GameObject("Reel tile");
                cell.AddComponent<MeshRenderer>().sharedMaterial=velvet;
                r.cells[i]=cell.AddComponent<MeshFilter>();
            }
            int[] tones={0x1bcdae,0xfc4171,0x4d86ff,0x932fea,0xff731d};
            for(int i=0;i<5;i++)
            {
                var stripe=new Hall();
                stripe.Box(Hall.P(.5f,0,0),1,.026f,.003f,tones[i]);
                stripe.Box(Hall.P(.5f,0,-.003f),1,.006f,.002f,0xffeed1);
                r.lines[i]=MeshObject("Payline",stripe);
                r.lines[i].gameObject.SetActive(false);
            }
        }

        void Spin(Play p,float t,float old)
        {
            if(rig.settled)return;
            Vector3 origin=Centre(active)+new Vector3(0,.6f,-.8f);
            bool idle=p.owner<0;
            for(int i=0;i<3;i++)
            {
                int target=idle?(i==0?109:i==1?156:23):i==0?p.a:i==1?p.b:p.c;
                float stop=1.34f+i*.44f;
                float u=Mathf.Clamp01(t/stop);
                int steps=14+i*5;
                float scroll=steps*(u<.55f?u/.775f:1-(1-u)*(1-u)/.6975f);
                int whole=Mathf.FloorToInt(scroll);
                for(int j=-1;j<=2;j++)
                {
                    var tile=rig.cells[i*4+j+1];
                    float row=j+scroll-whole;
                    float top=Mathf.Max(0,row),bottom=Mathf.Min(3,row+1);
                    bool visible=bottom>top+.001f;
                    if(tile.gameObject.activeSelf!=visible)tile.gameObject.SetActive(visible);
                    if(!visible)continue;
                    int index=j-whole;
                    int symbol=index>=0?Orbit.Symbol(rig.previous[i],index):
                        index+steps<=2?Orbit.Symbol(target,index+steps):(target+i*7-index*5)%6;
                    tile.sharedMesh=symbols[symbol];
                    tile.transform.localScale=new Vector3(1,bottom-top,1);
                    tile.transform.position=origin+new Vector3((i-1)*.4f,(1.5f-(top+bottom)/2)*.3f,0);
                }
                if(t>=stop)rig.previous[i]=target;
                if(!idle && old<stop && t>=stop)AudioSource.PlayClipAtPoint(click,origin,.83f);
            }
            rig.settled=idle || t>=p.duration;
            for(int l=0;l<5;l++)
            {
                int rate=rig.settled && !idle?Orbit.SlotRate(p,l,game.level):0;
                var line=rig.lines[l];
                line.gameObject.SetActive(rate>0);
                if(rate==0)continue;
                float slope=l<3?0:l==3?-.75f:.75f;
                line.position=origin+new Vector3(-.544f,(1-Orbit.LineRow(l,0))*.3f-.144f*slope,-.02f-l*.009f);
                line.localRotation=Quaternion.Euler(0,0,Mathf.Atan(slope)*Mathf.Rad2Deg);
                line.localScale=new Vector3((rate==2?.688f:1.088f)*Mathf.Sqrt(1+slope*slope),1,1);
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
                shadows[i].position = new Vector3(pos.x, 1.088f, pos.z);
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
                    int faceUp=0;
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
                            tr.SetParent(tableRoots[active],false);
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
                        var target = Centre(active) + new Vector3(x - (house ? .155f : 0), j * .027f+.009f, house ? .32f : -.34f);
                        float f = hole ? (hidden ? 0 : Mathf.SmoothStep(0, 1, (t - reveal) / .42f)) : Mathf.SmoothStep(0, 1, u);
                        if(j==0)rig.scoreAnchor[row]=target+Vector3.left*.18f;
                        if(f>.5f)faceUp=j+1;
                        float arc = .19f * Mathf.Sin(f * Mathf.PI) + .08f * Mathf.Sin(u * Mathf.PI);
                        var dest = Vector3.Lerp(Centre(active) + new Vector3(.843f, .16f, .39f), target, Mathf.SmoothStep(0, 1, u)) + Vector3.up * arc;
                        tr.SetPositionAndRotation(dest, Quaternion.Euler(0, (1 - u) * -23 + x * 6, 180 * (1 - f)));
                        index++;
                    }
                    rig.visibleScore[row]=Orbit.Score(hand,faceUp);
                }
            }

            for (int k = index; k < rig.cardCount; k++)
                cards[k].gameObject.SetActive(false);
            rig.cardCount = index;
        }
    }
}
#endif
