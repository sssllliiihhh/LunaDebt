#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;
using V=System.Numerics.Vector3;
namespace Luna
{
    public partial class Club
    {
        const int Brass=0xd59750,Champagne=0xffdda0,Onyx=0x17142b;
        static readonly int[] Felt={0x184f54,0x352352,0x125280,0x5d1b35,0x0b5d4a,0x212e42,0x245472};

        // A horizontal cushion with clipped corners and a bevel lit from the left.
        static void Cushion(Hall h,V p,float w,float d,float height,float bevel,int tint)
        {
            V Corner(int k,float inset)
            {
                int i=k%8;
                float x=w*.5f-inset-((i==0 || i==3 || i==4 || i==7)?bevel:0);
                float z=d*.5f-inset-((i==1 || i==2 || i==5 || i==6)?bevel:0);
                return p+P(i<4?x:-x,0,i==0 || i==1 || i>5?z:-z);
            }
            float lip=Mathf.Min(height*.32f,bevel*.35f);
            for(int i=0;i<8;i++)
            {
                var a=Corner(i,0);var b=Corner(i+1,0);
                var c=Corner(i+1,lip)+U*height;var f=Corner(i,lip)+U*height;
                h.Quad(a,b,b+U*(height-lip),a+U*(height-lip),Shade(tint,.55f+.023f*i));
                h.Quad(a+U*(height-lip),b+U*(height-lip),c,f,Shade(tint,i<4?.81f:1.22f));
                h.Tri(p+U*height,c,f,tint);
            }
        }

        static void BuildInlay(Hall h,int kind)
        {
            int felt=Felt[kind-Orbit.Keno];
            int edge=kind==Orbit.IceWalk?0x85faff:kind==Orbit.Dragon?0xff7952:kind==Orbit.Mines?0xffb345:Mint;
            h.Ring(U*.045f,1.05f,0,.1f,Brass,32);
            h.Ring(U*.145f,.975f,0,.085f,Onyx,32);
            h.Ring(U*.23f,.81f,0,.62f,Shade(felt,.78f),32,Onyx);
            for(int i=0;i<16;i++)h.Ring(U*.215f+Dir(i*Tau/16)*.814f,.029f,0,.62f,Gold,6);
            h.Ring(U*.65f,.859f,0,.036f,edge,32);
            Cushion(h,U*.712f,3.1f,2.352f,.16f,.37f,Onyx);
            Cushion(h,U*.872f,3.22f,2.43f,.047f,.404f,Brass);
            Cushion(h,U*.919f,3.2f,2.412f,.102f,.391f,0x482640);
            Cushion(h,U*1.021f,3.13f,2.363f,.024f,.38f,Champagne);
            Cushion(h,U*1.045f,3.052f,2.286f,.025f,.374f,felt);
            for(int side=-1;side<=1;side+=2)
            {
                h.Box(P(side*1.474f,1.076f,0),.029f,.015f,1.44f,edge);
                for(int n=0;n<9;n++)
                    h.Ring(P(side*1.418f,1.071f,(n-4)*.177f),.019f,0,.011f,n%2==0?edge:Gold,8);
                h.Box(P(side*1.537f,.581f,.16f),.043f,.606f,.085f,Brass);
                h.Box(P(side*1.537f,.347f,.16f),.058f,.12f,.104f,edge);
            }
            if(kind==Orbit.ColorWheel)return;
            float top=kind==Orbit.Dragon?2.02f:1.3f;
            for(int s=-1;s<=1;s+=2)h.Ring(P(s*.78f,1.07f,1.047f),.041f,0,top-1,Gold,10);
            // Match the slope of the raised lettering along the rear rail.
            V dir=P(0,.588f,.809f),across=V.UnitX;
            var center=P(0,top,1.027f);
            for(int k=0;k<2;k++)
            {
                var q=center+P(0,-.81f,.588f)*(.014f-k*.006f);
                var x=across*(.91f-.026f*k);var y=dir*(.124f-.018f*k);
                h.Quad(q-x-y,q+x-y,q+x+y,q-x+y,k==0?Brass:Onyx);
            }
            if(kind==Orbit.DrawPoker || kind==Orbit.Baccarat)
            {
                for(int side=-1;side<=1;side+=2)
                    for(int i=0;i<3;i++)
                    {
                        V stack=P(side*(1.28f-.132f*i),1.07f,.72f+.065f*i);
                        for(int j=0;j<4+i*2;j++)
                            h.Ring(stack+U*(j*.022f),.071f,0,.021f,i==0?Rose:i==1?Blue:Mint,12,Champagne);
                    }
                for(int i=0;i<30;i++)
                {
                    float a=.27f+i*.09f;
                    h.Box(P(1.2f*Mathf.Cos(a),1.073f,.66f*Mathf.Sin(a)),.04f,.004f,.012f,Gold,a+Tau/4);
                }
            }
            if(kind==Orbit.Mines || kind==Orbit.Keno)
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*(kind==Orbit.Mines?1.197f:1.295f);
                    for(int j=-2;j<=2;j++)
                    {
                        var p=P(x,1.071f,j*.329f);
                        h.Ring(p,.095f,0,.03f,Brass,12);
                        h.Ring(p+U*.031f,.074f,0,.018f,Onyx,12);
                        h.Ring(p+U*.05f,.046f,0,.02f,edge,12);
                        h.Ring(p+U*.07f,.023f,0,.006f,Champagne,10);
                    }
                }
        }

        static Hall Jewel(int tint)
        {
            var h=new Hall();
            for(int n=0;n<8;n++)
            {
                var a=Dir(Tau*n/8);var b=Dir(Tau*(n+1)/8);
                var high=a*.062f+U*.174f;var next=b*.062f+U*.174f;
                var rim=a*.121f+U*.118f;var rim2=b*.121f+U*.118f;
                h.Tri(U*.012f,rim,rim2,Shade(tint,.55f+.12f*(n%4)));
                h.Quad(rim,rim2,next,high,n%3==0?Ice:Shade(tint,1.05f+.15f*(n%3)));
                h.Tri(U*.174f,high,next,Shade(tint,1.35f));
            }
            return h;
        }
        static Hall MineModel()
        {
            var h=new Hall();
            LockOfHair(h,0,.122f,0,.111f,.109f,.111f,0,0x302437);
            for(int i=0;i<8;i++)
            {
                float a=i*Tau/8;
                h.Box(Dir(a)*.112f+U*.125f,.069f,.04f,.042f,0xff684e,a);
            }
            h.Ring(U*.216f,.064f,0,.038f,Onyx,12);
            h.Ring(U*.255f,.045f,0,.024f,0xff4837,12);
            h.Ring(U*.279f,.026f,0,.008f,Champagne,8);
            return h;
        }

        static Mesh Lid(int kind,int tint)
        {
            bool tower=kind==Orbit.Dragon;
            var h=new Hall();
            float w=tower?.516f:kind==Orbit.Keno?.415f:.361f,d=tower?.37f:kind==Orbit.Keno?.403f:.337f;
            Cushion(h,-U*.05f,w,d,.034f,.045f,Brass);
            Cushion(h,-U*.016f,w-.024f,d-.024f,.037f,.039f,tint);
            if(kind==Orbit.Mines)
            {
                h.Box(P(0,.025f,0),.112f,.012f,.112f,Champagne,Tau/8);
                h.Box(P(0,.033f,0),.077f,.009f,.077f,Shade(tint,.54f),Tau/8);
                for(int s=-1;s<=1;s+=2)h.Box(P(s*.099f,.024f,0),.058f,.008f,.011f,Gold);
            }
            if(tower)
            {
                for(int n=0;n<2;n++)
                {
                    V m=P(0,.024f,.062f-n*.081f);
                    h.Tri(m+U*.001f,m+P(-.114f,0,-.062f),m+P(.114f,0,-.062f),Champagne);
                }
            }
            return MakeMesh(h);
        }

        void BuildTiles(GameBoard v,int kind)
        {
            bool tower=kind==Orbit.Dragon,keno=kind==Orbit.Keno;
            v.half=tower?new Vector2(.28f,.21f):keno?new Vector2(.223f,.222f):new Vector2(.197f,.185f);
            v.closed=Lid(kind,tower?0x76283b:keno?0x1e5262:0x395273);
            v.highlight=Lid(kind,tower?0xe65d27:0xd38331);
            v.success=Lid(kind,0x12a479);v.failure=Lid(kind,0xb0334a);
            var h=new Hall();
            var prize=MakeMesh(Jewel(tower?0xff9c16:0x2fffc3));
            if(!keno)v.danger=MakeMesh(MineModel());
            v.gem=prize;
            if(tower)
            {
                for(int r=1;r<4;r++)
                {
                    var origin=P(0,1.07f,.444f*r-.784f);
                    Cushion(h,origin,1.71f,.442f,r*.19f,.032f,0x422239);
                    Cushion(h,origin+U*(.19f*r-.058f),1.674f,.448f,.028f,.018f,Gold);
                }
                BuildGuardian(v,h);
            }
            for(int i=0;i<v.buttons.Length;i++)
            {
                Vector3 pos=v.centres[i];
                var t=v.buttons[i]=MeshObject("Cover",v.closed,v.root);
                t.localPosition=pos;
                v.surface[i]=t.GetComponent<MeshFilter>();
                if(keno)v.labels[i]=Inscription(t,(i+1).ToString(),Vector3.up*.032f,.199f,0xfff3d8,90);
                else
                {
                    h.Ring(P(pos.x,pos.y-.047f,pos.z),.164f,0,.012f,Onyx,12);
                    h.Ring(P(pos.x,pos.y-.035f,pos.z),.149f,.139f,.011f,Brass,12);
                    var item=v.prizes[i]=MeshObject("Find",prize,v.root);
                    item.localPosition=pos;
                    v.finds[i]=item.GetComponent<MeshFilter>();
                    item.gameObject.SetActive(false);
                }
            }
            if(!keno)MeshObject("Vault",h,v.root);
        }

        void BuildGuardian(GameBoard v,Hall plinth)
        {
            var head=new Hall();
            for(int s=-1;s<=1;s+=2)
            {
                float x=1.078f*s;
                for(int j=0;j<6;j++)
                {
                    var foot=P(x,1.07f+.124f*j,.344f+.045f*j);
                    plinth.Ring(foot,.199f,0,.124f,0x802434,8);
                    plinth.Ring(foot+U*.083f,.214f,0,.034f,Gold,8);
                }
                for(int j=0;j<3;j++)
                {
                    var p=P(x,1.07f,-.78f+.349f*j);
                    plinth.Ring(p,.137f,0,.095f,Onyx,8);
                    plinth.Ring(p+U*.096f,.11f,0,.028f,Brass,8);
                    LockOfHair(plinth,x,1.21f,p.Z,.082f,.126f,.082f,0,0xff6430);
                }
                // Gold swept horns, layered cheek fins, slanted eyes and fangs.
                for(int k=0;k<3;k++)
                {
                    float off=(.122f+k*.039f)*s;
                    head.Tri(P(off,.031f,-.12f),P(off+s*.14f,.22f-k*.082f,.15f),P(off+s*.081f,-.117f,.028f),k==0?Gold:0xe53935);
                }
                for(int i=0;i<5;i++)
                    head.Ring(P((.134f+i*.022f)*s,.127f+.041f*i,.023f*i),.071f-i*.012f,0,.059f,Gold,7);
                LockOfHair(head,s*.115f,.065f,-.174f,.083f,.052f,.047f,s*.41f,0xffe759);
                LockOfHair(head,s*.114f,.059f,-.215f,.018f,.044f,.012f,0,Ink);
                LockOfHair(head,s*.108f,.129f,-.163f,.124f,.033f,.063f,s*.411f,0xd32c30);
                LockOfHair(head,s*.063f,-.026f,-.325f,.023f,.022f,.022f,0,Ink);
                head.Tri(P(s*.121f,-.078f,-.283f),P(s*.066f,-.078f,-.31f),P(s*.082f,-.178f,-.292f),Ice);
            }
            LockOfHair(head,0,.022f,0,.234f,.193f,.213f,0,0xac1c38);
            LockOfHair(head,0,-.057f,-.219f,.15f,.068f,.128f,0,0xe04832);
            LockOfHair(head,0,-.136f,-.166f,.127f,.044f,.119f,0,Brass);
            v.dragon=MeshObject("Ember",head,v.root);
            var twin=Instantiate(v.dragon,v.root);
            twin.localPosition=new Vector3(-1.078f,1.94f,.561f);
            twin.localRotation=Quaternion.Euler(-15,-24,0);
            var fire=new Hall();
            for(int i=0;i<11;i++)
                LockOfHair(fire,.024f*Mathf.Sin(i*3),.018f*Mathf.Cos(i),i*.097f,.055f,.065f,.087f,0,i%2==0?0xff4121:0xffbb33);
            v.flame=MeshObject("Dragon breath",fire,v.root);
            v.flame.gameObject.SetActive(false);
        }

        void RevealTiles(GameBoard v,int kind,Play p,float time,float result)
        {
            bool tower=kind==Orbit.Dragon,keno=kind==Orbit.Keno,active=p.owner>=0;
            int order=0;
            if(tower)
            {
                v.dragon.localPosition=new Vector3(1.078f,1.942f+.024f*Mathf.Sin(Time.time*3),.561f);
                v.dragon.localRotation=Quaternion.Euler(-15+4*Mathf.Sin(3*Time.time),27,0);
                v.flame.gameObject.SetActive(false);
            }
            for(int i=0;i<v.buttons.Length;i++)
            {
                int bit=1<<i;
                bool marked=active && (p.a&bit)!=0, drawn=active && (p.b&bit)!=0;
                if(marked && (v.previousMask&bit)==0)v.opened[i]=time;
                var button=v.buttons[i];
                if(keno)
                {
                    float since=drawn?result+.68f-.09f*order++:-100;
                    var face=since>=0?(marked?v.success:v.failure):marked?v.highlight:v.closed;
                    if(v.surface[i].sharedMesh!=face)v.surface[i].sharedMesh=face;
                    button.localPosition=v.centres[i]+Vector3.up*((marked?.044f:0)+.122f*Mathf.Sin(Mathf.Clamp01(since*4)*Mathf.PI));
                    continue;
                }
                bool current=tower && i/3==(active?p.c:0) && !drawn;
                Mesh lid=current?v.highlight:v.closed;
                if(v.surface[i].sharedMesh!=lid)v.surface[i].sharedMesh=lid;
                float age=marked?time-v.opened[i]:drawn?result+.46f-.011f*i:-100;
                float lift=Mathf.Clamp01(age*4);
                if(button.gameObject.activeSelf!=(lift<1))button.gameObject.SetActive(lift<1);
                if(lift<1)
                {
                    button.localPosition=v.centres[i]+new Vector3(0,.121f*lift+(current?.027f:0),.146f*lift);
                    button.localScale=Vector3.one*(1-lift);
                    button.localRotation=Quaternion.Euler(104*lift,0,0);
                }
                var prize=v.prizes[i];
                if(prize.gameObject.activeSelf!=(lift>0))prize.gameObject.SetActive(lift>0);
                if(lift<=0)continue;
                var mesh=drawn?v.danger:v.gem;
                if(v.finds[i].sharedMesh!=mesh)v.finds[i].sharedMesh=mesh;
                float bounce=Mathf.Sin(lift*Mathf.PI);
                prize.localPosition=v.centres[i]+Vector3.up*(.162f*bounce-.021f);
                prize.localScale=Vector3.one*(lift+.25f*bounce);
                prize.localRotation=Quaternion.Euler(0,i*29+time*53,0);
                if(tower && drawn && age<.61f)
                {
                    var mouth=v.dragon.TransformPoint(0,-.09f,-.28f);
                    var direction=prize.position-mouth;
                    v.flame.gameObject.SetActive(true);
                    v.flame.SetPositionAndRotation(mouth,Quaternion.LookRotation(direction));
                    v.flame.localScale=new Vector3(1,1,direction.magnitude*Mathf.Clamp01(age*6));
                }
            }
        }
    }
}
#endif
