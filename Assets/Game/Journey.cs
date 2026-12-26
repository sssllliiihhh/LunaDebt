#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;
using Stop=Luna.Orbit.Stop;
using V=System.Numerics.Vector3;
namespace Luna
{
    public partial class Club
    {
        Transform limousine,gateL,gateR;
        Stop previousRoute;
        bool sprintButton,fast;
        float journeyClock;
        static readonly Vector3 Cottage=new Vector3(210,0,0),Lobby=new Vector3(310,0,0),
            Highway=new Vector3(410,0,0),Cabin=new Vector3(530,0,0);
        Vector3 District => game.route==Stop.Home?Cottage:game.route==Stop.Casino?Vector3.zero:Lobby;
        bool Inside => game.route==Stop.Casino;

        static void CityLights(Hall h,int side)
        {
            var rng=new System.Random(197);
            for(int j=-12;j<=12;j++)
            {
                int floors=rng.Next(3,12);
                V basePoint=P(2.5f*j,-1,side*(19+rng.Next(5)));
                h.Box(basePoint+U*(floors*.56f),2.48f,1.12f*floors,2,0x251837);
                for(int k=0;k<floors;k++)
                    for(int w=-1;w<=1;w+=2)
                        if(rng.Next(4)!=0)h.Box(basePoint+P(w*.55f,.55f+k*1.08f,-side*1.03f),.65f,.32f,.04f,k%3==0?0x8d81bc:0xe8904b);
            }
        }

        void BuildJourney()
        {
            const int wood=0x764531,plank=0xb27647,plaster=0x674952,stone=0x322839;
            var h=new Hall();
            h.Box(P(0,-.16f,0),34,.26f,28,0x261e30);
            for(int k=0;k<24;k++)
            {
                float x=(k-11.5f)*.5f;
                h.Box(P(x,-.057f,-3.5f),.49f,.11f,9,k%3==0?0x5a3026:wood);
                h.Box(P(x,.002f,-3.5f+(k%4)),.49f,.009f,.018f,Ink);
                if(k%5!=0)h.Box(P(x,4.5f,-3.5f),.485f,.16f,9,wood);
            }
            h.Box(P(0,2.25f,-8),12,4.5f,.26f,plaster);
            h.Box(P(0,.01f,-3.7f),3.7f,.02f,5.6f,0x673035);
            for(int s=-1;s<=1;s+=2)
            {
                h.Box(P(s*1.7f,.025f,-3.7f),.044f,.02f,5.35f,plank);
                h.Box(P(s*6,2.25f,-3.5f),.3f,4.5f,9,plaster);
                h.Box(P(s*4,2.1f,1),4,4.2f,.3f,plaster);
                h.Box(P(s*2,1.96f,1),.25f,4,.5f,wood);
                h.Box(P(s*4,2.2f,.8f),2.52f,2.36f,.16f,wood);
                h.Box(P(s*4,2.2f,.69f),2.32f,2.16f,.09f,0x634988);
                h.Box(P(s*4,2.2f,.61f),.08f,2.18f,.09f,wood);
                h.Box(P(s*4,2.2f,.61f),2.34f,.08f,.09f,wood);
                for(int j=0;j<3;j++)
                {
                    float y=1.32f+j*.65f;
                    V a=P(s*4-1.45f,y,.52f),b=P(s*4+1.44f,y+(j==1?-.32f:.51f),.52f);
                    h.Quad(a,b,b+U*.21f,a+U*.21f,j==0?wood:plank);
                }
                for(int j=0;j<5;j++)h.Box(P(s*5.8f,2.2f,-7+j*1.86f),.23f,4.4f,.2f,wood);
            }
            h.Box(P(0,3.94f,1),12,.61f,.53f,wood);
            for(int j=0;j<4;j++)h.Box(P(0,4.25f,-j*2),12,.32f,.29f,wood);
            h.Box(P(4.9f,.37f,-5.2f),1.8f,.74f,4.4f,wood);
            h.Box(P(4.9f,.86f,-5.2f),1.78f,.25f,4.31f,0xd9bc91);
            h.Box(P(4.9f,1,-4.4f),1.8f,.13f,2.8f,0x375155);
            for(int j=0;j<11;j++)h.Box(P(4.86f,1.072f,-3.2f-j*.24f),1.82f,.01f,.026f,0x609490);
            h.Box(P(-4.6f,.47f,-2),1.45f,.94f,2.86f,wood);
            h.Box(P(-4.6f,1,-2),1.6f,.14f,3,plank);
            h.Box(P(-4.55f,1.31f,-2),1,.5f,1.5f,0x243742);
            for(int i=-1;i<=1;i+=2)h.Box(P(-4.54f,1.31f,-2+i*.49f),1.03f,.55f,.09f,Gold);
            h.Box(P(-4.56f,2,-2),.1f,.72f,2.97f,Ink);
            for(int j=-4;j<=4;j++)
            {
                h.Box(P(j*1.45f,.84f,9),1.32f,1.7f,.18f,wood);
                h.Box(P(j*1.45f,.9f,8.87f),.11f,2,.11f,plank);
            }
            CityLights(h,1);
            var home=MeshObject("Old boarding house",h);
            home.position=Cottage;
            Inscription(home,"СНАРЯЖЕНИЕ",new Vector3(-4.47f,2,-2),.287f,Gold).transform.localRotation=Quaternion.Euler(0,-90,0);
            Inscription(home,"ВЫХОД",new Vector3(0,3.86f,.71f),.31f,0xffcd80);
            Inscription(home,"ЛИМУЗИН",new Vector3(0,2.24f,6.1f),.33f,Gold);
            h=new Hall();
            h.Box(P(0,-.11f,0),26,.2f,26,stone);
            for(int j=-6;j<=6;j++)
            {
                h.Box(P(j,.001f,0),.02f,.01f,16,0x66566a);
                h.Box(P(0,.001f,j),12,.01f,.02f,0x66566a);
            }
            h.Box(P(0,.02f,.7f),4,.03f,12,0x832044);
            h.Box(P(0,3.5f,7),15,7,.52f,0x301829);
            h.Box(P(0,3.22f,6.67f),6.3f,6.5f,.26f,Gold);
            h.Box(P(0,3.11f,6.49f),6,6.2f,.22f,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                h.Box(P(1.87f*s,.04f,.7f),.06f,.01f,12,Gold);
                h.Box(P(s*1.34f,2.17f,6.34f),2.63f,4.3f,.1f,0x884434);
                for(int j=0;j<7;j++)h.Box(P(s*(.21f+j*.33f),2.18f,6.24f),.04f,4.33f,.04f,Gold);
                h.Box(P(s*5.97f,3,2),.32f,6,10,0x41172b);
                for(int j=0;j<4;j++)
                {
                    V col=P(s*5.48f,0,-2+2.5f*j);
                    h.Ring(col,.38f,0,6,stone,16);
                    for(int k=0;k<4;k++)h.Ring(col+U*(.16f+1.79f*k),.41f,0,.11f,Gold,16);
                    h.Box(col+P(-s*.4f,2.75f,0),.09f,2.2f,.12f,Mint);
                }
            }
            CityLights(h,-1);
            var hall=MeshObject("Grand Royale entrance",h);
            hall.position=Lobby;
            Inscription(hall,"GRAND   ROYALE",new Vector3(0,5.5f,6.21f),.534f,Gold);
            Inscription(hall,"Л И Ф Т",new Vector3(0,4.73f,6.2f),.35f,Mint);
            Inscription(hall,"ЛИМУЗИН",new Vector3(0,2.36f,-7),.34f,Gold).transform.localRotation=Quaternion.Euler(0,180,0);
            h=new Hall();
            h.Box(P(0,.032f,0),8.12f,.014f,2.39f,0x0b0915);
            h.Box(P(0,.64f,0),7.83f,.73f,2.05f,0x171522);
            h.Box(P(0,.98f,0),7.65f,.16f,2.09f,0x35354b);
            h.Box(P(0,1.31f,0),5.27f,.58f,1.83f,0x284459);
            h.Box(P(0,1.65f,0),5.41f,.15f,1.97f,0x211e31);
            for(int s=-1;s<=1;s+=2)
            {
                V a=P(s*2.66f,1.62f,-.93f),b=P(s*3.19f,1.04f,-.93f),axis=P(0,0,1.86f);
                h.Quad(a,b,b+axis,a+axis,0x34516a);
                h.Tri(a,b,P(a.X,b.Y,a.Z),0x244056);
                h.Tri(a+axis,b+axis,P(a.X,b.Y,a.Z)+axis,0x244056);
                h.Quad(a,b,b+U*.042f,a+U*.042f,Gold);
                h.Box(P(0,1.03f,s*1.048f),6.4f,.025f,.043f,0xc19258);
                h.Box(P(0,.87f,s*1.04f),7.8f,.04f,.04f,Gold);
                h.Box(P(0,.28f,s*1.02f),7.65f,.05f,.05f,0xff4080);
                for(int k=-2;k<=2;k++)h.Box(P(k*1.29f,1.32f,s*.94f),.092f,.57f,.1f,Ink);
                for(int k=-1;k<=1;k+=2)
                {
                    h.Box(P(k*1.7f,.79f,s*1.06f),.36f,.066f,.066f,Gold);
                    h.Box(P(k*3.93f,.78f,s*.72f),.08f,.19f,.47f,k>0?Ice:Rose);
                    V hub=P(2.72f*k,.433f,s*1.09f);
                    h.Halo(hub,.439f,.435f,0x090a14,24);
                    h.Halo(hub+P(0,0,.02f*s),.297f,.294f,Gold,16);
                    h.Halo(hub+P(0,0,.04f*s),.236f,.189f,0x35314a,12);
                    h.Halo(hub+P(0,0,.06f*s),.148f,.063f,Gold,8);
                }
            }
            limousine=MeshObject("Midnight limousine",h);
            limousine.position=Cottage+Vector3.forward*6.25f;
            Instantiate(limousine,Lobby-Vector3.forward*7.2f,Quaternion.identity);
            limousine=Instantiate(limousine,Highway,Quaternion.identity);
            h=new Hall();
            h.Box(P(0,-.13f,0),140,.24f,40,0x221e30);
            var rnd=new System.Random(26);
            for(int k=-16;k<=16;k++)
            {
                h.Box(P(4*k,.01f,-2),2,.02f,.09f,0xffdda1);
                for(int j=0;j<2;j++)
                {
                    int floors=rnd.Next(4,15);
                    V q=P(4*k,0,10+j*6);
                    h.Box(q+U*(floors*.63f),3.95f,floors*1.26f,4,j==0?0x271939:0x3d2850);
                    for(int a=0;a<floors;a++)for(int b=-1;b<=1;b++)
                        if(rnd.Next(4)!=0)h.Box(q+P(b,.71f+a*1.23f,-2.04f),.7f,.41f,.04f,a%4==0?Ice:Gold);
                }
                h.Box(P(4*k,.17f,4),4,.34f,.31f,k%2==0?Rose:Mint);
            }
            MeshObject("Night drive",h).position=Highway;
            h=new Hall();
            h.Box(P(0,-.1f,0),7,.2f,8,stone);
            h.Box(P(0,4.5f,0),7,.2f,8,Ink);
            h.Box(P(0,2.3f,3.5f),7,4.6f,.3f,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                h.Box(P(s*3.2f,2.2f,0),.3f,4.4f,7,0x561b2e);
                h.Box(P(s*3,2.2f,2.3f),.08f,4.4f,.1f,Gold);
                h.Box(P(0,2.2f+s*2,0),6,.07f,7,0x472333);
            }
            MeshObject("Express lift",h).position=Cabin;
            h=new Hall();
            h.Box(V.Zero,3.02f,4.4f,.2f,0x674232);
            for(int j=-4;j<=4;j++)h.Box(P(j*.32f,0,-.11f),.036f,4.4f,.04f,Gold);
            gateL=MeshObject("Lift doors",h);
            gateL.position=Cabin+Vector3.forward*3;
            gateR=Instantiate(gateL);
        }

        void TravelView()
        {
            foreach(var actor in actors)actor.gameObject.SetActive(false);
            hands.gameObject.SetActive(false);
            SetControls(-1,false);
            cam.fieldOfView=62;
            float time=journeyClock=Mathf.Clamp(journeyClock+Time.deltaTime,game.trip,game.trip+.08f);
            if(game.route==Stop.Lift || game.route==Stop.Descent)
            {
                float gap=Mathf.SmoothStep(1,0,time*3)+Mathf.SmoothStep(0,1,(time-Orbit.LiftTime+.34f)*3);
                gateL.position=Cabin+new Vector3(-1.52f-gap*2,2.2f,3);
                gateR.position=Cabin+new Vector3(1.52f+gap*2,2.2f,3);
                cam.transform.SetPositionAndRotation(Cabin+new Vector3(0,1.7f+.07f*Mathf.Sin(time*5),-1),Quaternion.identity);
            }
            else
            {
                float u=time/Orbit.DriveTime;
                limousine.position=Highway+new Vector3(80*(u-.5f),.015f*Mathf.Sin(time*13),0);
                cam.transform.position=limousine.position+new Vector3(4-7*u,2.25f,-7.7f);
                cam.transform.LookAt(limousine.position+Vector3.up*1.18f);
            }
            if(wire!=null && (sendIn-=Time.deltaTime)<0){wire.Input(0,0,0);sendIn=.25f;}
            VoiceUpdate();
        }
    }
}
#endif
