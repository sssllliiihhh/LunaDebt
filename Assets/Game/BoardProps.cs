#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;
using V=System.Numerics.Vector3;
namespace Luna
{
    public partial class Club
    {

        static Mesh Floe(int color)
        {
            var h=new Hall();
            h.Ring(-U*.055f,.269f,0,.055f,0x2881ad,8,0x4ccada);
            h.Ring(V.Zero,.264f,0,.044f,color,8,0xd7ffff);
            h.Ring(U*.044f,.218f,.209f,.003f,0xffffff,16);
            return MakeMesh(h);
        }
        void BuildCrossing(GameBoard v)
        {
            v.half=new Vector2(.27f,.26f);
            v.closed=Floe(0x8ae0fd);v.highlight=Floe(0xffba38);v.success=Floe(Mint);
            var sea=new Hall();
            for(int i=0;i<25;i++)
            {
                float x=1.26f*Mathf.Sin(i*4.02f),z=.87f*Mathf.Cos(i*3.19f);
                sea.Box(P(x,1.073f,z),.15f,.005f,.013f,0x367ab4);
                sea.Box(P(x+.052f,1.073f,z+.035f),.061f,.005f,.01f,0x64bcdf);
            }
            for(int i=0;i<17;i++)
            {
                float x=(i-8)*.147f;
                float r=.098f+.071f*Mathf.Sin(i*4.4f);
                sea.Ring(P(x,1.07f,.827f),.123f,0,r,0x4ca9df,6);
                sea.Ring(P(x,1.07f+r,.827f),.124f,0,.036f,Ice,6);
            }
            for(int i=0;i<8;i++)
            {
                var t=v.buttons[i]=MeshObject("Ice",v.closed,v.root);
                t.localPosition=v.centres[i];
                v.surface[i]=t.GetComponent<MeshFilter>();
                Inscription(t,(i+1).ToString(),Vector3.up*.055f,.21f,0x12345c,90);
                if(i==7)continue;
                Vector3 next=v.centres[i+1],mid=(next+v.centres[i])*.5f;
                for(int j=-2;j<=2;j++)
                    sea.Ring(P(mid.x,1.074f,mid.z)+(i==3?V.UnitZ:V.UnitX)*(.052f*j),.012f,0,.005f,Ice,8);
            }
            MeshObject("Lagoon",sea,v.root);
            MeshObject("Pier",v.closed,v.root).localPosition=IceStart;
            var body=new Hall();
            const int coat=0x15213c;
            LockOfHair(body,0,.226f,0,.155f,.201f,.142f,0,coat);
            LockOfHair(body,0,.218f,-.059f,.133f,.159f,.112f,0,0xfff6dd);
            LockOfHair(body,0,.415f,0,.167f,.153f,.153f,0,coat);
            body.Ring(U*.306f,.16f,0,.042f,0xff3556,16);
            body.Ring(U*.334f,.161f,0,.009f,Champagne,16);
            LockOfHair(body,.122f,.252f,-.114f,.039f,.097f,.026f,.27f,0xfc3152);
            for(int s=-1;s<=1;s+=2)
            {
                LockOfHair(body,.076f*s,.035f,-.067f,.069f,.036f,.105f,0,0xff8b23);
                LockOfHair(body,.061f*s,.41f,-.11f,.077f,.093f,.058f,0,0xfff9e6);
                LockOfHair(body,.062f*s,.425f,-.161f,.024f,.033f,.014f,0,Onyx);
                LockOfHair(body,.062f*s-.007f,.437f,-.174f,.008f,.009f,.006f,0,Ice);
            }
            LockOfHair(body,0,.378f,-.168f,.048f,.029f,.063f,0,0xff9b33);
            v.penguin=MeshObject("Skipper",body,v.root);
            var wing=new Hall();
            LockOfHair(wing,0,-.092f,0,.044f,.138f,.06f,0,coat);
            v.flipperL=MeshObject("Wing",wing,v.penguin);
            v.flipperL.localPosition=new Vector3(-.138f,.28f,0);
            v.flipperR=Instantiate(v.flipperL,v.penguin);
            v.flipperR.localPosition=new Vector3(.138f,.28f,0);
            var foam=new Hall();
            for(int j=0;j<17;j++)
            {
                var pt=Dir(j*Tau/17)*(.231f+.056f*Mathf.Sin(j*4));
                LockOfHair(foam,pt.X,.168f+.136f*Mathf.Cos(j*3),pt.Z,.025f,.052f,.025f,0,j%2==0?Ice:Mint);
            }
            v.splash=MeshObject("Spray",foam,v.root);
            v.splash.gameObject.SetActive(false);
        }
        static readonly Vector3 IceStart=new Vector3(-1.222f,1.126f,-.526f);
        void AnimateCrossing(GameBoard v,Play p,float result)
        {
            bool active=p.owner>=0,broken=active && p.dealer=="Лёд проломился";
            int progress=active?p.c:0;
            int goal=Mathf.Min(8,progress+(broken?1:0));
            v.step=Mathf.MoveTowards(v.step,goal,Time.deltaTime*Mathf.Max(3.1f,6*(goal-v.step)));
            float sink=broken?Mathf.Clamp01((result+.41f)*2.7f):0;
            int n=Mathf.FloorToInt(v.step);
            float u=v.step-n,arc=Mathf.Sin(u*Mathf.PI);
            float happy=active && !broken && p.gross>0 && result<1.2f?Mathf.Abs(Mathf.Sin(Time.time*11)):0;
            for(int i=0;i<8;i++)
            {
                var floe=v.buttons[i];
                bool next=i==progress && !broken && (!active || p.gross<0);
                var mesh=next?v.highlight:i<progress?v.success:v.closed;
                if(v.surface[i].sharedMesh!=mesh)v.surface[i].sharedMesh=mesh;
                float fall=broken && i==progress?sink:0;
                floe.localPosition=v.centres[i]+Vector3.up*(.011f*Mathf.Sin(i+Time.time*3)-.35f*fall);
                floe.localRotation=Quaternion.Euler(0,0,67*fall);
            }
            var from=n==0?IceStart:v.centres[n-1];
            var to=n>=8?from:v.centres[n];
            var bird=v.penguin;
            bird.localPosition=Vector3.Lerp(from,to,u)+Vector3.up*(.045f+.322f*arc+.111f*happy-.735f*sink);
            bird.localRotation=Quaternion.Euler(-11+sink*94,-(to.x-from.x)*62,6*Mathf.Sin(Time.time*4)+arc*11);
            float flap=33+67*arc+happy*83+8*Mathf.Sin(Time.time*6);
            v.flipperL.localRotation=Quaternion.Euler(0,0,-flap);
            v.flipperR.localRotation=Quaternion.Euler(0,0,flap);
            v.splash.gameObject.SetActive(sink>0 && sink<1);
            v.splash.localPosition=from;
            v.splash.localScale=new Vector3(.6f+sink,Mathf.Sin(Mathf.PI*sink)*1.6f,.6f+sink);
        }

        static readonly string[] BaccaratBets={"ИГРОК","БАНКИР","НИЧЬЯ"};
        void BuildSwitches(GameBoard v,bool wheel)
        {
            v.half=new Vector2(wheel?.31f:.386f,.207f);
            for(int i=0;i<v.buttons.Length;i++)
            {
                var h=new Hall();
                float w=wheel?.581f:.725f;
                Cushion(h,-U*.055f,w,.372f,.063f,.065f,Brass);
                int ink=wheel?WheelTints[i]:i==0?0x407cd7:i==1?0xbc395c:0x0c906e;
                Cushion(h,U*.008f,w-.031f,.341f,.034f,.061f,ink);
                var t=v.buttons[i]=MeshObject("Bet",h,v.root);
                t.localPosition=v.centres[i];
                Inscription(t,wheel?ColorChoices[i]:BaccaratBets[i],new Vector3(0,.048f,.055f),.11f,wheel?Ink:Ice,90);
                Inscription(t,wheel?"×"+Orbit.ColorRates[i]:i==0?"×2":i==1?"×1.95":"×9",new Vector3(0,.048f,-.072f),.12f,wheel?Ink:Champagne,90);
            }
        }
        void BuildMoneyWheel(GameBoard v)
        {
            BuildSwitches(v,true);
            var plate=new Hall();
            plate.Halo(V.Zero,.77f,.77f,Onyx,80);
            plate.Halo(P(0,0,-.004f),.76f,.032f,Brass,80);
            for(int j=0;j<100;j++)
            {
                int k=j<43?0:j<72?1:j<91?2:3;
                V RayAt(float t)=>P(Mathf.Sin(t*Tau/100),Mathf.Cos(t*Tau/100),0);
                V p=P(0,0,-.009f),a=RayAt(j),b=RayAt(j+.969f);
                plate.Quad(p+a*.132f,p+a*.706f,p+b*.706f,p+b*.132f,Shade(WheelTints[k],j%2==0?1:.84f));
                if(j%4==0)plate.Halo(a*.737f+p,.014f,.014f,Champagne,8);
            }
            plate.Halo(P(0,0,-.028f),.175f,.175f,Gold,24);
            plate.Halo(P(0,0,-.033f),.144f,.144f,Onyx,24);
            v.status.transform.localRotation=Quaternion.Euler(61,0,0);
            v.status.transform.localPosition=new Vector3(0,1.496f,.169f)+v.status.transform.localRotation*Vector3.back*.052f;
            var support=new Hall();
            for(int s=-1;s<=1;s+=2)
            {
                float x=.824f*s;
                support.Ring(P(x,1.07f,.19f),.126f,0,.069f,Brass,12);
                support.Ring(P(x,1.139f,.19f),.076f,0,.347f,Onyx,12);
                support.Ring(P(x,1.486f,.19f),.091f,0,.061f,Gold,12);
                for(int j=0;j<5;j++)support.Ring(P(1.131f*s,1.071f,.407f-.145f*j),.047f,0,.022f,WheelTints[j%4],12);
            }
            support.Box(P(0,1.431f,.226f),1.661f,.089f,.071f,Brass);
            MeshObject("Stand",support,v.root);
            v.wheel=MeshObject("Rotor",plate,v.root);
            v.wheel.localPosition=new Vector3(0,1.496f,.169f);
            for(int i=0;i<4;i++)
            {
                float a=WheelCentres[i]*Tau/100;
                var stamp=Inscription(v.wheel,"×"+Orbit.ColorRates[i],new Vector3(.493f*Mathf.Sin(a),.493f*Mathf.Cos(a),-.022f),.132f,Ink);
                stamp.transform.localRotation=Quaternion.Euler(0,0,-3.6f*WheelCentres[i]);
            }
            var pin=new Hall();
            pin.Tri(P(-.091f,.824f,-.067f),P(.091f,.824f,-.067f),P(0,.582f,-.067f),Ink);
            pin.Tri(P(-.068f,.821f,-.074f),P(.068f,.821f,-.074f),P(0,.621f,-.074f),Champagne);
            var pointer=MeshObject("Pointer",pin,v.root);
            pointer.localPosition=v.wheel.localPosition;
            pointer.localRotation=Quaternion.Euler(61,0,0);
        }
        static void PressSwitch(GameBoard v,Play p)
        {
            for(int i=0;i<v.buttons.Length;i++)
                v.buttons[i].localPosition=v.centres[i]-Vector3.up*(p.owner>=0 && p.Busy && i==p.added?.039f:0);
        }
        void SpinMoneyWheel(GameBoard v,Play p,float time)
        {
            PressSwitch(v,p);
            float u=Mathf.Clamp01(time/2.6f);
            float angle=p.owner<0?Time.time*12:(1080+3.6f*WheelCentres[p.b])*(1-Mathf.Pow(1-u,2.7f));
            v.wheel.localRotation=Quaternion.Euler(61,0,angle);
        }

        void BuildCardTable(GameBoard v,int kind)
        {
            bool poker=kind==Orbit.DrawPoker;
            if(!poker)BuildSwitches(v,false);
            else v.half=new Vector2(.291f,.39f);
            var h=new Hall();
            for(int i=0;i<6;i++)h.Box(P(0,1.081f+.013f*i,.762f),.337f,.012f,.466f,i%2==0?Gold:Ice);
            var deck=MeshObject("Shoe",Art('?',0),v.root);
            deck.localPosition=new Vector3(0,1.162f,.762f);
            deck.localRotation=Quaternion.Euler(0,0,180);
            v.cards=new MeshFilter[poker?4:6];
            for(int i=0;i<v.cards.Length;i++)
            {
                var card=MeshObject("Hand",Art('?',0),v.root);
                v.cards[i]=card.GetComponent<MeshFilter>();
                if(poker)
                {
                    var c=v.centres[i];
                    Cushion(h,P(c.x,1.071f,c.z),.55f,.741f,.01f,.033f,Brass);
                    Cushion(h,P(c.x,1.081f,c.z),.531f,.72f,.007f,.027f,0x084036);
                    v.labels[i]=Inscription(v.root,"",new Vector3(c.x,1.092f,-.619f),.083f,Champagne,90);
                }
            }
            if(!poker)
                for(int j=0;j<2;j++)
                {
                    float x=j==0?-.637f:.637f;
                    Cushion(h,P(x,1.071f,.131f),1.19f,.762f,.011f,.101f,0x153551);
                    v.labels[j]=Inscription(v.root,BaccaratBets[j],new Vector3(x,1.092f,-.35f),.137f,Champagne,90);
                }
            MeshObject("Layout",h,v.root);
        }
        void DealBoard(GameBoard v,int kind,Play p,float time,float result)
        {
            bool poker=kind==Orbit.DrawPoker;
            int split=poker?-1:p.cards.IndexOf('/');
            if(!poker)PressSwitch(v,p);
            for(int i=0;i<v.cards.Length;i++)
            {
                int side=i%2,n=i/2;
                bool held=poker && p.owner>=0 && (p.a&(1<<i))!=0;
                int index=poker?i:side==0?n:split+1+n;
                bool visible=p.owner>=0 && index<p.cards.Length && (poker || split>=2 && (side!=0 || index<split));
                char code=visible?p.cards[index]:'?';
                int value=code-'A';
                bool redraw=poker && !held && p.gross>=0;
                float u=!visible?1:Mathf.Clamp01((redraw?result+.74f-i*.106f:time-i*.185f)/.376f);
                var mf=v.cards[i];var t=mf.transform;
                if(poker)
                {
                    string text=held?"ОСТАВЛЕНО":visible && p.gross<0?"ОСТАВИТЬ":"";
                    if(v.labels[i].text!=text)v.labels[i].text=text;
                }
                else if(i<2)
                {
                    string label=BaccaratBets[i];
                    if(visible && result>=-.27f)label+="   "+(i==0?p.a:p.b);
                    if(v.labels[i].text!=label)v.labels[i].text=label;
                }
                bool show=poker || visible || n<2;
                if(t.gameObject.activeSelf!=show)t.gameObject.SetActive(show);
                if(!show)continue;
                Mesh art=!visible?Art('?',0):poker?Art("A23456789TJQK"[value%13],value/13):Art(code,(p.turn+i)%4);
                if(mf.sharedMesh!=art)
                {
                    if(visible && u<1 && Vector3.Distance(v.root.position,cam.transform.position)<6)AudioSource.PlayClipAtPoint(slide,v.root.position,.6f);
                    mf.sharedMesh=art;
                }
                int count=!visible?2:side==0?split:p.cards.Length-split-1;
                var end=poker?v.centres[i]+(held?new Vector3(0,.086f,.112f):Vector3.zero):
                    new Vector3((side==0?-.637f:.637f)+(n-(count-1)*.5f)*.366f,1.113f+n*.01f,.114f);
                float arc=Mathf.Sin(u*Mathf.PI);
                t.localPosition=Vector3.Lerp(new Vector3(0,1.18f+i*.019f,.762f),end,u)+Vector3.up*arc*.362f;
                t.localScale=Vector3.one*Mathf.Lerp(1,poker?1.48f:1.044f,u);
                t.localRotation=Quaternion.Euler(0,arc*24,visible?180*(1-u):180);
            }
        }
    }
}
#endif
