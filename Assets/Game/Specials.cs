#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;
using V=System.Numerics.Vector3;

namespace Luna
{
    public partial class Club
    {
        static readonly string[] rules={"Выберите порог   •   Равенство — возврат","Выберите сторону монеты   ×2","Найдите шар   ×3","Три одинаковых — проигрыш","Старшая карта   •   Ничья — возврат","Верхний ряд — обычный   •   Нижний — риск","Заберите до взрыва   •   Автовывод ×10"};
        readonly Transform[,] pieces=new Transform[Orbit.X.Length,4];
        sealed class Cabinet
        {
            public Transform token,flame,burst,marker;
            public TextMesh rate;
            public Transform[] trail;
            public int display=-1;
            public Transform[] balls,marks;
            public int[] rows;
            public float nextClick;
        }
        readonly Cabinet[] cabinets=new Cabinet[Orbit.X.Length];
        void BuildCabinet(int id)
        {
            var v=cabinets[id]=new Cabinet();
            bool drop=Orbit.Kind(id)==Orbit.Plinko;
            int accent=drop?Mint:0xff7058;
            var h=new Hall();
            h.Box(P(0,.29f,0),2.4f,.58f,.74f,Dark);
            h.Box(P(0,.21f,0),2.42f,.053f,.91f,Gold);
            h.Box(P(0,1.94f,.14f),3.14f,2.96f,.46f,0x351e42);
            h.Box(P(0,1.94f,-.1f),3.02f,2.86f,.06f,Gold);
            h.Box(P(0,1.94f,-.14f),2.95f,2.79f,.06f,0x110f29);
            h.Box(P(0,1.054f,-.18f),2.92f,.021f,.028f,accent);
            h.Box(P(0,2.97f,-.18f),2.92f,.022f,.025f,accent);
            for(int side=-1;side<=1;side+=2)
            {
                h.Box(P(1.548f*side,1.94f,-.11f),.04f,2.86f,.14f,accent);
                for(int i=0;i<14;i++)h.Halo(P(1.39f*side,1.17f+i*.13f,-.182f),.021f,.021f,i%2==0?Gold:accent,8);
            }
            if(drop)
            {
                for(int row=0;row<8;row++)
                    for(int n=0;n<=row;n++)
                    {
                        var pin=P((n-row*.5f)*.294f,2.687f-row*.165f,-.195f);
                        h.Halo(pin,.038f,.038f,0x996341,12);
                        h.Halo(pin+P(0,.009f,-.008f),.029f,.029f,0xffe4a5,12);
                    }
                for(int i=-4;i<=4;i++)
                {
                    int col=Mathf.Abs(i);
                    h.Box(P(i*.294f,1.236f,-.187f),.279f,.296f,.032f,col==4?0xb02c54:col==3?0xb1552a:col==2?0x3e4694:0x145064);
                }
            }
            else
            {
                for(int i=-4;i<=4;i++)h.Box(P(i*.29f,2,-.177f),.009f,1.8f,.008f,0x302343);
                for(int i=0;i<=6;i++)h.Box(P(0,1.16f+i*.28f,-.183f),2.61f,.009f,.009f,0x35294b);
                for(int i=0;i<33;i++)h.Halo(P(Mathf.Sin(51*i)*1.28f,1.22f+Mathf.Repeat(i*.618f,1)*1.59f,-.19f),.011f,.011f,Ice,6);
            }
            var root=MeshObject("Cabinet "+id,h,tableRoots[id]);
            root.position=Centre(id)-Vector3.up*1.09f;
            Inscription(root,drop?"П Л И Н К О":"К Р А Ш",new Vector3(0,3.132f,-.19f),.202f,accent);
            if(drop)
            {
                for(int i=0;i<9;i++)
                    for(int risk=0;risk<=1;risk++)
                        Inscription(root,(Orbit.Bins[risk][i]/10f).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture),
                            new Vector3((i-4)*.294f,1.305f-risk*.142f,-.211f),.107f,risk==0?Ice:0xffab9a);
                var marker=new Hall();
                for(int side=-1;side<=1;side+=2)
                {
                    marker.Box(P(0,side*.068f,0),.28f,.013f,.01f,Mint);
                    marker.Box(P(side*.137f,0,0),.011f,.143f,.01f,Mint);
                }
                v.marker=MeshObject("Winning pocket",marker,root);
                v.token=Instantiate(rigs[0].ball,root);
                v.token.localScale=Vector3.one*.11f;
                v.balls=new Transform[Play.DropLimit];v.marks=new Transform[Play.DropLimit];v.rows=new int[Play.DropLimit];
                v.balls[0]=v.token;v.marks[0]=v.marker;
                return;
            }
            v.rate=Inscription(root,"",new Vector3(-.65f,2.52f,-.217f),.307f,Mint);
            h=new Hall();
            h.Box(V.Zero,.137f,.28f,.08f,Ice);
            h.Tri(P(-.074f,.14f,0),P(.074f,.14f,0),P(0,.255f,0),Rose);
            h.Halo(P(0,.036f,-.052f),.052f,.052f,Blue,16);
            h.Halo(P(0,.036f,-.06f),.036f,.036f,Mint,16);
            for(int s=-1;s<=1;s+=2)h.Tri(P(.06f*s,-.135f,0),P(.148f*s,-.181f,0),P(.06f*s,.016f,0),Rose);
            v.token=MeshObject("Rocket",h,root);
            h=new Hall();
            h.Tri(P(-.06f,0,0),P(.06f,0,0),P(0,-.22f,0),Gold);
            h.Tri(P(-.04f,0,-.01f),P(.04f,0,-.01f),P(0,-.129f,-.01f),Ice);
            v.flame=MeshObject("Exhaust",h,v.token);
            v.flame.localPosition=Vector3.down*.14f;
            h=new Hall();
            for(int i=0;i<12;i++)
            {
                float a=Tau*i/12;
                h.Tri(V.Zero,P(.145f*Mathf.Cos(a+.27f),.145f*Mathf.Sin(a+.27f),0),
                    P(.35f*Mathf.Cos(a),.35f*Mathf.Sin(a),0),i%2==0?Gold:Rose);
            }
            v.burst=MeshObject("Burst",h,root);
            h=new Hall();h.Halo(V.Zero,.024f,.024f,Mint,8);
            v.trail=new Transform[25];
            for(int j=0;j<v.trail.Length;j++)v.trail[j]=j==0?MeshObject("Path",h,root):Instantiate(v.trail[0],root);
        }

        void PlayCabinet(int id,Play p,float time)
        {
            var v=cabinets[id];
            bool idle=p.owner<0;
            if(Orbit.Kind(id)==Orbit.Plinko)
            {
                uint used=0;
                int newest=paid[id],delta=0;
                if(idle)newest=0;
                for(var ball=p;ball!=null;ball=ball.older)
                {
                    int slot=ball.turn%Play.DropLimit;
                    used|=1u<<slot;
                    if(v.balls[slot]==null)
                    {
                        v.balls[slot]=Instantiate(v.token,v.token.parent);
                        v.marks[slot]=Instantiate(v.marker,v.marker.parent);
                    }
                    var token=v.balls[slot];var mark=v.marks[slot];
                    if(!token.gameObject.activeSelf)token.gameObject.SetActive(true);
                    float elapsed=ball.age+Mathf.Max(0,time-p.age);
                    float step=idle?-1:Mathf.Clamp(elapsed/.35f-1,-1,8);
                    int row=Mathf.FloorToInt(step);
                    float u=step-row;
                    float x=0;
                    for(int n=0;n<8;n++)x+=((ball.a>>n&1)==1?1:-1)*.147f*Mathf.Clamp01(step-n);
                    float y=row<0?2.91f-.138f*u*u:2.772f-.165f*step+.078f*4*u*(1-u);
                    token.localPosition=new Vector3(x,y,-.27f-slot*.002f);
                    if(row!=v.rows[slot] && row>=0 && !idle && ball.age<ball.duration+.1f && Time.time>=v.nextClick)
                    {
                        AudioSource.PlayClipAtPoint(click,token.position,.36f);
                        v.nextClick=Time.time+.065f;
                    }
                    mark.gameObject.SetActive(row==8);
                    if(row==8)mark.localPosition=new Vector3((ball.b-4)*.294f,1.305f-ball.added*.142f,-.225f-slot*.001f);
                    v.rows[slot]=row;
                    if(!idle && !ball.Moving && ball.turn>paid[id])
                    {
                        newest=Mathf.Max(newest,ball.turn);
                        if(ball.age-ball.duration<.35f)delta+=ball.gross-ball.bet;
                    }
                }
                for(int k=0;k<v.balls.Length;k++)
                    if((used&(1u<<k))==0 && v.balls[k]!=null && v.balls[k].gameObject.activeSelf)
                    {
                        v.balls[k].gameObject.SetActive(false);
                        v.marks[k].gameObject.SetActive(false);
                    }
                if(!idle && delta!=0)Feedback(new Guest(0){table=id,delta=delta},p.owner);
                paid[id]=newest;
                return;
            }
            bool live=!idle && p.gross<0,failed=!idle && !live && p.b==0;
            int rate=idle?100:live?Orbit.FlightRate(Mathf.Min(time,Orbit.FlightTime)):p.a;
            int display=failed?-rate:rate;
            if(display!=v.display)
            {
                v.display=display;
                v.rate.text="×"+(rate/100f).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
                v.rate.color=Tone(failed?Rose:Mint);
            }
            float f=Mathf.Log10(rate*.01f);
            Vector3 Curve(float n)=>new Vector3(-1.12f+2.19f*n,1.37f+1.27f*n*n,-.238f);
            v.token.localPosition=Curve(f);
            v.token.localRotation=Quaternion.Euler(0,0,-72+42*f);
            v.token.gameObject.SetActive(!failed);
            v.flame.gameObject.SetActive(live);
            v.flame.localScale=new Vector3(1,.82f+.28f*Mathf.Sin(time*45),1);
            v.burst.gameObject.SetActive(failed);
            v.burst.localPosition=Curve(f);
            v.burst.localScale=Vector3.one*(.54f+.65f*Mathf.Exp(-4*Mathf.Abs(time-p.duration+.15f)));
            for(int i=0;i<25;i++)
            {
                v.trail[i].localPosition=Curve(i/25f);
                v.trail[i].gameObject.SetActive(i/25f<f);
            }
        }

        void BuildSpecials()
        {
            for(int id=0;id<Orbit.X.Length;id++)
            {
                int j=Orbit.Kind(id)-7;
                if(j<0)continue;
                if(Orbit.IsBoard(Orbit.Kind(id))){BuildBoardCabinet(id);continue;}
                if(j>=5){BuildCabinet(id);continue;}
                var h=new Hall();
                h.Ring(V.Zero,1.48f,0,.12f,Gold,40);
                h.Ring(U*.12f,1.39f,0,.88f,0x2b1732,24,0x421c37);
                h.Ring(U*1.0f,1.45f,0,.063f,Gold,40);
                h.Ring(U*1.063f,1.39f,0,.017f,0x0d5850,40);
                h.Ring(U*1.081f,1.29f,1.27f,.002f,Mint,40);
                h.Box(P(0,1.36f,1.09f),2.07f,.48f,.081f,Ink);
                h.Box(P(0,1.62f,1.09f),2.08f,.035f,.09f,Gold);
                var root=MeshObject("Club "+Orbit.Names[7+j],h,tableRoots[id]);
                root.position=Centre(id)-Vector3.up*1.09f;
                Inscription(root,Orbit.Names[7+j],new Vector3(0,1.37f,1.04f),.204f,Gold);
                int count=new[]{1,1,4,3,2}[j];
                for(int k=0;k<count;k++)
                {
                    h=new Hall();
                    if(j==0 || j==4)h=Props.Card('?',0);
                    if(j==1)
                    {
                        h.Ring(-U*.032f,.34f,0,.064f,Gold,32,0xd39a43);
                        for(int s=-1;s<=1;s+=2)h.Ring(U*(s*.034f),.294f,0,.001f,s==1?0x92384d:0x254676,32);
                    }
                    if(j==2)
                    {
                        if(k==3)h.Ring(V.Zero,.091f,0,.14f,Mint,12);
                        else
                        {
                            h.Ring(V.Zero,.214f,0,.39f,k==0?0xaf2545:k==1?0x2c4989:0x168662,20);
                            h.Ring(U*.38f,.22f,0,.044f,Gold,20);
                            h.Ring(V.Zero,.23f,0,.04f,Gold,20);
                        }
                    }
                    if(j==3)h=Props.Die();
                    var piece=pieces[id,k]=MeshObject("Piece",h,root);
                    if(j==1)
                    {
                        Inscription(piece,"ОРЁЛ",Vector3.up*.039f,.144f,0xffe69e,90);
                        Inscription(piece,"РЕШКА",Vector3.down*.039f,.132f,0xffe69e,-90);
                    }
                }
            }
        }
        void PlaySpecial(int id,Play p,float time)
        {
            int j=Orbit.Kind(id)-7;
            if(Orbit.IsBoard(Orbit.Kind(id))){DrawBoardCabinet(id,p,time);return;}
            if(j>=5){PlayCabinet(id,p,time);return;}
            bool idle=p.owner<0;
            float u=idle?1:Mathf.Clamp01(time/p.duration);
            float arc=Mathf.Sin(u*Mathf.PI);
            if(j==0 || j==4)
            {
                for(int k=0;k<(j==0?1:2);k++)
                {
                    var tr=pieces[id,k];
                    float f=Mathf.SmoothStep(0,1,(u-k*.17f)*1.33f);
                    tr.GetComponent<MeshFilter>().sharedMesh=Art(idle?'?':Orbit.Ranks[k==0?p.a:p.b],k==0?0:3);
                    tr.localScale=Vector3.one*1.67f;
                    tr.localPosition=new Vector3(j==0?0:k==0?-.43f:.43f,1.11f+.46f*Mathf.Sin(f*Mathf.PI),.1f);
                    tr.localRotation=Quaternion.Euler(0,0,180*(1-f));
                }
            }
            if(j==1)
            {
                pieces[id,0].localPosition=new Vector3(0,1.13f+.77f*arc,0);
                pieces[id,0].localRotation=Quaternion.Euler(180*p.a+1440*(1-u),0,0);
            }
            if(j==2)
            {
                float reveal=Mathf.SmoothStep(0,1,(u-.73f)/.27f);
                for(int i=0;i<3;i++)
                {
                    float swirl=2*Mathf.PI*Mathf.Min(1,u/.72f);
                    pieces[id,i].localPosition=new Vector3((i-1)*.71f*Mathf.Cos(swirl),
                        1.09f+(!idle && i==p.a?reveal*.49f:0),.1f+(i-1)*.65f*Mathf.Sin(swirl));
                }
                pieces[id,3].gameObject.SetActive(!idle && reveal>.1f);
                pieces[id,3].localPosition=new Vector3((p.a-1)*.71f,1.1f,.10f);
            }
            if(j==3)
                for(int k=0;k<3;k++)
                {
                    int n=idle?2+k:k==0?p.a:k==1?p.b:p.c;
                    var tr=pieces[id,k];
                    float bounce=Mathf.Abs(Mathf.Sin(u*Mathf.PI*3))*(1-u);
                    tr.localPosition=new Vector3((k-1)*.54f,1.255f+bounce*.64f,.1f+arc*.13f);
                    tr.localRotation=Quaternion.Euler(1080*(1-u),k*13,720*(1-u))*Quaternion.FromToRotation(To(Props.Normals[n-1]),Vector3.up);
                }
        }
    }
}
#endif
