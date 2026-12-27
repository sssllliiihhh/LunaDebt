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
            Highway=new Vector3(410,0,150),Cabin=new Vector3(530,0,0);
        Vector3 District => game.route==Stop.Home?Cottage:game.route==Stop.Casino?Vector3.zero:Lobby;
        bool Inside => game.route==Stop.Casino;

        // Four continuous street fronts. All distances fit the 50 m camera range
        // even from the farthest corner of the walkable pavement.
        static void Neighbourhood(Hall h,bool casino)
        {
            var rng=new System.Random(casino?328:197);
            int glow=casino?0x4bddd0:0xffbb73;
            int side=casino?-1:1;
            h.Box(P(0,-.21f,0),56,.22f,56,0x241f32);
            for(int face=0;face<4;face++)
            {
                V outward=Dir(face*Tau/4),along=Dir((face+1)*Tau/4);
                void Slab(float x,float y,float z,float w,float height,float d,int c)
                {
                    V p=along*x+outward*z+U*y;
                    h.Box(p,face%2==0?d:w,height,face%2==0?w:d,c);
                }
                // Layer the silhouette behind the nearer shops and apartments.
                Slab(0,3,21.8f,44,7,.35f,0x291b38);
                for(int i=-5;i<=5;i++)
                {
                    float x=i*4;
                    int color=i%2==0?0x312344:0x231b36;
                    int floors=rng.Next(6,16);
                    Slab(x,floors*.61f,22,3.96f,floors*1.22f,3,color);
                    Slab(x,floors*1.22f,22,4,.13f,3.2f,0x513558);
                    if(i%2==0)Slab(x,floors*1.22f+.54f,22,1.76f,1.07f,2,color);
                    for(int k=3;k<floors;k++)
                        for(int col=-1;col<=1;col++)
                            if(rng.Next(4)>0)
                                Slab(x+col*1.07f,.59f+k*1.22f,20.45f,.67f,.46f,.03f,rng.Next(4)==0?0xf3ab59:0x78659e);
                }
                Slab(0,.015f,15,32,.23f,4.4f,0x564354);
                Slab(0,.15f,12.8f,26,.12f,.17f,0xaa836b);
                for(int j=-4;j<=4;j++)
                    Slab(j*2.5f,-.088f,11,1.26f,.018f,.084f,0xb69877);
                for(int i=-2;i<=2;i++)
                {
                    float x=i*6;
                    int n=rng.Next(1,4),c=i%2==0?0x55303d:0x39263b;
                    Slab(x,n*.73f+1.46f,17.1f,5.99f,n*1.46f+3.2f,4.1f,c);
                    Slab(x,n*1.46f+3.12f,17,6,.21f,4.5f,0x20172b);
                    Slab(x,1.3f,14.96f,5.54f,2.33f,.18f,0x1c152a);
                    int trim=(i+face)%3==0?glow:0xe77a59;
                    Slab(x,2.65f,14.64f,5.84f,.31f,1.05f,0x70223c);
                    Slab(x,2.64f,14.09f,5.81f,.06f,.04f,trim);
                    for(int k=-2;k<=2;k++)
                    {
                        Slab(x+k*1.05f,1.38f,14.84f,.92f,1.75f,.045f,k==0?0x342845:0x67404b);
                        Slab(x+k*1.05f,2.13f,14.8f,.92f,.21f,.04f,trim);
                        for(int f=0;f<n;f++)
                            Slab(x+k*1.05f,3.69f+f*1.46f,15,.71f,.88f,.14f,rng.Next(3)==0?0xd99054:0x21182c);
                    }
                }
            }
            // Leave space around the ends of both fences.
            for(int s=-1;s<=1;s+=2)
            {
                float x=6.04f*s;
                int rail=casino?0x38263c:0x64402e;
                float start=casino?6.32f:4.8f;
                h.Box(P(x,.25f,side*(start+8)/2),.34f,.54f,8-start,rail);
                h.Box(P(x,1.12f,side*(start+8)/2),.17f,.12f,8-start,casino?Gold:0x986345);
                for(float z=start;z<8;z+=casino?.41f:.28f)
                    h.Box(P(x,.67f,side*z),.12f,casino?1.17f:1.43f,casino?.055f:.25f,casino?0x1b1929:rng.Next(2)==0?rail:0x895942);
                V post=P(x,0,side*7.9f);
                h.Ring(post,.29f,0,.59f,rail,8);
                h.Ring(post,.084f,0,3.55f,Ink,8);
                h.Ring(post+U*3.29f,.26f,0,.14f,Gold,8);
                h.Ring(post+U*3.43f,.211f,0,.58f,0xffdd9a,8);
                h.Ring(post+U*4.01f,.31f,0,.11f,Ink,8);
                h.Ring(post+U*4.12f,.14f,0,.13f,Gold,8);
                h.Box(P(s*5.28f,.23f,side*8.1f),1.95f,.47f,.46f,rail);
                if(casino)
                {
                    h.Box(P(s*5.28f,.49f,side*8.1f),1.97f,.06f,.5f,Gold);
                    for(int j=-2;j<=2;j++)
                        h.Ring(P(s*5.28f+j*.33f,.5f,side*8.1f),.245f,0,.55f-.064f*Mathf.Abs(j),0x17534b,8);
                }
            }
        }

        static void BuildBed(Hall h)
        {
            const float width=1.8f,length=4.4f;
            V bed=P(Orbit.BedX,0,Orbit.BedZ);
            h.Box(bed+U*.37f,width,.74f,length,0x764531);
            h.Box(bed+P(0,.79f,-2.1f),width,1.58f,.14f,0x57301f);
            h.Box(bed+P(0,.87f,.06f),width-.08f,.26f,length-.24f,0xd9bc91);
            h.Box(bed+P(0,1.09f,-1.43f),1.32f,.18f,.77f,0xffebc7);
            const float quiltW=width-.10f,quiltL=2.8f;
            V quilt=bed+P(0,1.065f,.70f);
            h.Box(quilt,quiltW,.13f,quiltL,0x375155);
            for(int j=-5;j<=5;j++)
            {
                V stripe=quilt+P(0,.069f,j*(quiltL-.36f)/10);
                V dx=V.UnitX*(quiltW*.5f-.055f),dz=V.UnitZ*.014f;
                h.Quad(stripe-dx-dz,stripe+dx-dz,stripe+dx+dz,stripe-dx+dz,0x609490);
            }
        }

        void BuildOutfitter()
        {
            const float front=Orbit.ShopFront,back=Orbit.ShopBack,w=Orbit.ShopHalfWidth;
            const int enamel=0x2b5e5b, brick=0x684854, copper=0xd39764, warm=0xffca86;
            var h=new Hall();
            h.Box(P(0,-.074f,(front+back)*.5f),2*w,.12f,front-back,Ink);
            for(int row=0;row<10;row++)
                for(int col=0;col<10;col++)
                    h.Box(P((col-4.5f)*.58f,-.015f,back+.32f+row*.621f),.572f,.024f,.613f,
                        (row+col)%2==0?0x583e43:0x3d333e);
            h.Box(P(0,1.6f,back),2*w,3.2f,.21f,brick);
            h.Box(P(0,3.33f,(front+back)*.5f),2*w+.4f,.31f,front-back+.4f,enamel);
            h.Box(P(0,3.505f,(front+back)*.5f),2*w+.46f,.035f,front-back+.47f,copper);
            for(int side=-1;side<=1;side+=2)
            {
                h.Box(P(w*side,1.58f,(front+back)*.5f),.22f,3.16f,front-back,brick);
                h.Box(P(2.21f*side,1.50f,front),1.68f,3,.25f,enamel);
                h.Box(P(2.23f*side,1.64f,front+.146f),1.35f,1.78f,.037f,copper);
                h.Box(P(2.23f*side,1.64f,front+.172f),1.22f,1.65f,.028f,0x42374a);
                h.Box(P(2.23f*side,1.39f,front+.193f),1.23f,.055f,.016f,enamel);
                h.Box(P(2.22f*side,1.64f,front+.193f),.055f,1.65f,.016f,enamel);
                h.Box(P(2.22f*side,.70f,front+.23f),1.50f,.084f,.31f,copper);
                h.Box(P(1.24f*side,1.47f,front-.035f),.14f,2.96f,.39f,copper);
                h.Box(P(2.73f*side,1.25f,-1.69f),.43f,.12f,3.02f,copper);
                h.Box(P(2.73f*side,1.65f,-1.69f),.41f,.09f,2.85f,Gold);
                for(int n=0;n<6;n++)
                {
                    float z=-2.9f+n*.52f;
                    int tint=StyleColors[n%StyleColors.Length];
                    if(side<0)
                    {
                        h.Box(P(side*2.67f,1.41f,z),.25f,.409f,.24f,tint);
                        h.Box(P(side*2.67f,1.57f,z),.32f,.10f,.40f,Shade(tint,.75f));
                    }
                    else
                    {
                        h.Ring(P(side*2.67f,1.30f,z),.135f,0,.065f,copper,12);
                        h.Box(P(side*2.67f,1.47f,z),.15f,.254f,.19f,tint);
                    }
                }
                h.Box(P(side*2.47f,2.87f,front+.30f),.157f,.21f,.176f,warm);
                h.Box(P(side*2.47f,3.03f,front+.26f),.22f,.09f,.22f,Ink);
            }
            h.Box(P(0,2.94f,front+.09f),6.19f,.59f,.34f,Ink);
            h.Box(P(0,2.64f,front+.24f),6.17f,.04f,.028f,Mint);
            for(int col=0;col<14;col++)
                h.Box(P(-2.82f+col*.434f,2.48f,front+.60f),.425f,.105f,.73f,
                    col%2==0?0x4a775e:0xbd805d);
            h.Box(P(0,.48f,-3.89f),4.1f,.96f,.74f,enamel);
            h.Box(P(0,1.015f,-3.89f),4.27f,.115f,.84f,copper);
            h.Box(P(1.1f,1.178f,-3.81f),.53f,.20f,.35f,Ink);
            h.Box(P(1.1f,1.282f,-3.77f),.36f,.024f,.221f,Mint);
            h.Box(P(-1.22f,1.77f,back+.14f),1.90f,1.31f,.087f,0x533450);
            h.Box(P(1.22f,1.77f,back+.14f),1.90f,1.31f,.087f,0x2c4055);
            for(int i=0;i<2;i++)
            {
                float z=1.82f+i*.86f;
                h.Box(P(0,-.075f,z),2.12f,.12f,.77f,0x8d675c);
            }
            h.Box(P(0,.008f,.68f),1.61f,.023f,1.26f,0x506c5b);
            var shop=MeshObject("Outfitter beside the house",h);
            shop.position=Cottage+new Vector3(Orbit.ShopX,0,0);
            Inscription(shop,"ШТОФ  И  ФИШКА",new Vector3(0,2.95f,front+.271f),.27f,Gold).transform.localRotation=Quaternion.Euler(0,180,0);
            Inscription(shop,"ОДЕЖДА",new Vector3(-1.22f,1.92f,back+.20f),.188f,0xffbdce).transform.localRotation=Quaternion.Euler(0,180,0);
            Inscription(shop,"СНАРЯЖЕНИЕ",new Vector3(1.22f,1.92f,back+.20f),.163f,Mint).transform.localRotation=Quaternion.Euler(0,180,0);
        }

        void BuildJourney()
        {
            const int wood=0x764531,plank=0xb27647,plaster=0x674952,stone=0x322839;
            var h=new Hall();
            h.Box(P(0,-.16f,0),18,.26f,18,0x261e30);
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
                    float depth=j==1?.424f:.493f;
                    V a=P(s*4-1.45f,y,depth),b=P(s*4+1.44f,y+(j==1?-.32f:.51f),depth);
                    V up=U*.21f,back=V.UnitZ*.058f;
                    int color=j==0?wood:plank;
                    h.Quad(a,b,b+up,a+up,color);
                    h.Quad(a+up,b+up,b+up+back,a+up+back,Shade(color,1.2f));
                    h.Quad(a,b,b+back,a+back,Shade(color,.63f));
                    foreach(var end in new[]{a,b})
                        h.Quad(end,end+up,end+up+back,end+back,Shade(color,.74f));
                }
                for(int j=0;j<5;j++)h.Box(P(s*5.8f,2.2f,-7+j*1.86f),.23f,4.4f,.2f,wood);
            }
            h.Box(P(0,3.94f,1),12,.61f,.53f,wood);
            for(int j=0;j<4;j++)h.Box(P(0,4.25f,-j*2),12,.32f,.29f,wood);
            BuildBed(h);
            Neighbourhood(h,false);
            var home=MeshObject("Old boarding house",h);
            home.position=Cottage;
            BuildOutfitter();
            Inscription(home,"ВЫХОД",new Vector3(0,3.86f,.71f),.31f,0xffcd80);
            Inscription(home,"←   МАГАЗИН",new Vector3(-3,1.52f,1.23f),.21f,Mint).transform.localRotation=Quaternion.Euler(0,180,0);
            Inscription(home,"ЛИМУЗИН",new Vector3(0,2.24f,6.1f),.33f,Gold);
            h=new Hall();
            h.Box(P(0,-.11f,0),18,.2f,18,stone);
            for(int j=-6;j<=6;j++)
            {
                h.Box(P(j,.002f,0),.02f,.01f,16,0x66566a);
                h.Box(P(0,.006f,j),12,.01f,.02f,0x66566a);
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
            Portico(h);
            Neighbourhood(h,true);
            var hall=MeshObject("Grand Royale entrance",h);
            hall.position=Lobby;
            BackLane(hall);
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
            h.Box(P(0,-.13f,0),196,.24f,40,0x221e30);
            var rnd=new System.Random(26);
            for(int k=-24;k<=24;k++)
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

        readonly Transform[] blankets=new Transform[2];
        static void Portico(Hall h)
        {
            h.Box(P(0,6.27f,1.84f),13.6f,.58f,11.1f,0x382039);
            h.Box(P(0,6.61f,1.84f),13.9f,.13f,11.4f,Gold);
            h.Box(P(0,6.78f,1.84f),13.65f,.25f,11.2f,Ink);
            h.Box(P(0,6.19f,-3.73f),13.6f,.052f,.05f,Mint);
            for(int i=-1;i<=1;i++)
            {
                V p=P(0,5.96f,1.7f+i*3.03f);
                h.Box(p,9.95f,.07f,2.83f,0x71324a);
                h.Box(p-U*.039f,9.74f,.05f,2.64f,0x28192e);
                h.Ring(p-U*.093f,1.16f,1.1f,.026f,Gold,32);
                h.Ring(p-U*.112f,.87f,.8f,.051f,0xffe5b3,32);
                h.Ring(p-U*.154f,.48f,0,.13f,Gold,16);
                h.Ring(p-U*.24f,.36f,0,.1f,0xffefc3,16);
                for(int k=-1;k<=1;k+=2)h.Box(p+P(k*4.34f,-.084f,0),.078f,.05f,2.4f,Mint);
            }
            // Set back the upper floors from the entrance canopy.
            h.Box(P(0,10.26f,2.6f),12.8f,6.8f,9.4f,0x35192f);
            for(int i=0;i<5;i++)
            {
                float y=7.58f+1.31f*i;
                h.Box(P(0,y+.59f,2.6f),13.12f,.12f,9.68f,0x995138);
                for(int j=-4;j<=4;j++)
                    for(int k=-1;k<=1;k+=2)
                    {
                        int pane=(i*7+j*3+k)%4==0?0xec9d58:0x443555;
                        h.Box(P(j*1.35f,y,2.6f+k*4.71f),.94f,.86f,.06f,pane);
                        if(Mathf.Abs(j)<4)h.Box(P(k*6.41f,y,2.6f+j*1.26f),.06f,.86f,.87f,pane);
                    }
            }
            h.Box(P(0,13.86f,2.6f),13.45f,.23f,10,Gold);
            h.Box(P(0,14.12f,2.6f),13.2f,.31f,9.83f,Ink);
            for(int k=-1;k<=1;k+=2)
            {
                h.Box(P(k*5.98f,3.36f,7.31f),.17f,6.75f,.14f,0x716369);
                h.Box(P(k*3.2f,3.15f,7.45f),1.18f,.16f,.49f,Ink);
                h.Box(P(k*3.2f,3.06f,7.47f),1,.053f,.36f,0xffcb81);
                for(int j=0;j<4;j++)
                    h.Box(P(k*5.1f,2.41f+j*.13f,7.29f),.94f,.084f,.12f,0x746573);
            }
            V bin=P(0,0,8.28f);
            for(int s=-1;s<=1;s+=2)
            {
                for(int k=-1;k<=1;k+=2)h.Ring(bin+P(.96f*s,0,k*.44f),.119f,0,.21f,Ink,8);
                h.Box(bin+P(s*1.25f,1,0),.22f,.13f,.74f,0x79887a);
            }
            h.Box(bin+U*.238f,2.245f,.115f,1.12f,0x122724);
            for(int k=-1;k<=1;k+=2)
            {
                h.Box(bin+P(0,.83f,k*.58f),2.36f,1.22f,.08f,0x24554a);
                h.Box(bin+P(k*1.14f,.83f,0),.08f,1.22f,1.08f,0x24554a);
                h.Box(bin+P(0,1.35f,k*.64f),2.5f,.13f,.12f,0x3d7762);
                h.Box(bin+P(k*1.19f,1.35f,0),.12f,.13f,1.16f,0x3d7762);
            }
            h.Box(bin+U*.202f,2.41f,.108f,1.29f,0x193b34);
            for(int i=-3;i<=3;i++)h.Box(bin+P(i*.31f,.77f,.63f),.073f,.98f,.064f,0x356957);
            h.Box(bin+P(0,.93f,.68f),.71f,.38f,.04f,0xefc37b);
            for(int i=-1;i<=1;i++)h.Box(bin+P(0,.93f+i*.08f,.71f),.44f,.036f,.025f,Ink);
        }

        void BackLane(Transform parent)
        {
            for(int i=0;i<2;i++)
            {
                int s=i*2-1,coat=i==0?0x365063:0x75512e,skin=i==0?0xc3835c:0xf1b988;
                int hat=i==0?0x913b31:0x25444c,cloth=i==0?0x964739:0x38675c;
                var lid=new Hall();
                lid.Box(P(0,0,.72f),1.19f,.15f,1.44f,0x182825);
                for(int k=0;k<4;k++)lid.Box(P(s*(-.43f+k*.26f),.09f,.72f),.058f,.046f,1.26f,0x405451);
                lids[i]=MeshObject("Hinged lid",lid,parent);
                lids[i].localPosition=new Vector3(s*.61f,1.49f,7.56f);
                BuildResident(Friend(i,1),i==0?0x897042:0x405c87,0xc48261,0xd58836);
                BuildResident(Friend(i,2),i==0?0x485637:0x914850,0xedba86,0x554564);
                var h=new Hall();
                V p=P(s*3,0,8.56f);
                V At(float x,float y,float z)=>p+P(s*x,y,z);
                h.Box(p,2.79f,.055f,1.17f,0xad7445);
                h.Box(At(.03f,.061f,0),2.5f,.075f,.94f,0x493948);
                h.Box(At(.81f,.17f,0),.65f,.19f,.71f,coat);
                h.Box(At(.8f,.4f,0),.48f,.38f,.49f,skin);
                h.Box(At(.656f,.32f,0),.23f,.32f,.51f,0x452a27);
                h.Box(At(.6f,.515f,0),.11f,.16f,.454f,0x452a27);
                h.Box(At(.61f,.606f,0),.042f,.025f,.107f,Ink);
                h.Box(At(.72f,.603f,0),.082f,.072f,.075f,skin);
                h.Box(At(1.02f,.428f,0),.256f,.44f,.54f,hat);
                h.Box(At(.91f,.425f,0),.082f,.49f,.58f,Shade(hat,1.4f));
                for(int k=-1;k<=1;k+=2)
                {
                    h.Box(At(.795f,.597f,k*.119f),.023f,.021f,.094f,Ink);
                    h.Box(At(.29f,.28f,k*.336f),.54f,.21f,.165f,coat);
                    h.Box(At(.06f,.44f,k*.23f),.19f,.17f,.32f,coat);
                    h.Box(At(.06f,.532f,k*.082f),.16f,.12f,.15f,skin);
                    h.Box(At(-1.09f,.24f,k*.154f),.265f,.31f,.2f,Ink);
                    h.Box(At(-1.21f,.24f,k*.154f),.052f,.34f,.22f,0x695042);
                }
                h.Box(At(.27f,.285f,0),.57f,.36f,.56f,coat);
                h.Ring(At(.95f,.028f,.75f),.108f,0,.18f,0xe8c38f,12);
                h.Ring(At(.95f,.21f,.75f),.088f,0,.006f,Dark,12);
                sleeping[i]=MeshObject("Sleeping resident",h,parent);
                BuildResident(i,coat,skin,hat);
                var shop=new Hall();
                shop.Box(P(s*14.63f,2.07f,6),.18f,.57f,3.65f,Ink);
                shop.Box(P(s*14.55f,.68f,6),.46f,1.13f,3.26f,0x794332);
                for(int j=-4;j<=4;j++)
                {
                    V b=P(s*14.43f,1.25f,6+j*.305f);
                    shop.Ring(b,.079f,0,.28f,0x497965,8);
                    shop.Ring(b+U*.28f,.037f,0,.1f,0xe1c395,8);
                }
                var kiosk=MeshObject("Corner shop",shop,parent);
                Inscription(kiosk,"ВОДКА   •   24 Ч",new Vector3(s*14.52f,2.07f,6),.27f,Gold).transform.localRotation=Quaternion.Euler(0,s*90,0);
                var quilt=new Hall();
                quilt.Box(U*.15f,1.38f,.3f,.75f,cloth);
                quilt.Box(U*.31f,1.34f,.093f,.59f,Shade(cloth,1.14f));
                for(int j=-2;j<=2;j++)
                {
                    V a=P(j*.237f,.36f,0);
                    quilt.Box(a,.034f,.014f,.596f,0xe2b376);
                    for(int k=-1;k<=1;k+=2)quilt.Box(a+P(0,-.195f,k*.376f),.034f,.26f,.013f,0xad7949);
                }
                blankets[i]=MeshObject("Wool blanket",quilt,parent);
                blankets[i].localPosition=To(At(-.34f,.109f,0));
            }
        }

        readonly Transform[] sleeping=new Transform[2],bottles=new Transform[2],streetDice=new Transform[2];
        readonly Transform[] upper=new Transform[6],lower=new Transform[6],grip=new Transform[6];
        readonly Transform[,] guestCards=new Transform[2,2];
        readonly MeshFilter[,] guestSlots=new MeshFilter[2,3];
        readonly Patron[] walkers=new Patron[6];
        void BuildResident(int i,int coat,int skin,int hat)
        {
            var h=new Hall();
            h.Box(U*.9f,.57f,.74f,.37f,coat);
            h.Box(U*1.495f,.49f,.47f,.47f,skin);
            h.Box(U*1.695f,.54f,.19f,.52f,hat);
            h.Box(U*1.616f,.57f,.064f,.55f,Shade(hat,1.36f));
            h.Box(P(0,1.302f,.096f),.48f,.19f,.33f,0x452a27);
            h.Box(P(0,1.386f,.25f),.116f,.044f,.045f,Ink);
            h.Box(P(0,1.452f,.24f),.084f,.084f,.077f,skin);
            for(int k=-1;k<=1;k+=2)h.Box(P(k*.116f,1.52f,.24f),.064f,.042f,.016f,Ink);
            for(int k=0;k<4;k++)h.Box(P(0,.69f+k*.13f,.193f),.034f,.035f,.02f,Gold);
            var v=walkers[i]=new Patron{body=MeshObject("Neighbour",h)};
            h=new Hall();
            h.Box(-U*.215f,.163f,.44f,.2f,coat);
            h.Box(-U*.49f,.16f,.16f,.18f,skin);
            v.left=MeshObject("Left arm",h,v.body);
            v.right=Instantiate(v.left,v.body);
            h=new Hall();
            h.Box(-U*.5f,.157f,1.05f,.17f,coat);
            upper[i]=MeshObject("Sleeve",h,v.body);
            lower[i]=Instantiate(upper[i],v.body);
            h=new Hall();
            h.Box(V.Zero,.135f,.134f,.155f,skin);
            grip[i]=MeshObject("Grip",h,v.body);
            for(int j=0;i<2 && j<3;j++)
            {
                var symbol=MeshObject("Guest reel",Props.SymbolTile(0),v.body);
                symbol.localPosition=new Vector3((j-1)*.34f,1.69f,1.14f);
                guestSlots[i,j]=symbol.GetComponent<MeshFilter>();
                if(j<2)guestCards[i,j]=MeshObject("Guest hand",Props.Card('?',0),v.body);
            }
            v.left.localPosition=new Vector3(-.356f,1.17f,0);
            v.right.localPosition=new Vector3(.356f,1.17f,0);
            h=new Hall();
            h.Box(-U*.24f,.212f,.49f,.27f,0x30293b);
            h.Box(P(0,-.495f,.05f),.22f,.16f,.346f,Ink);
            v.boot=MeshObject("Boot",h,v.body);
            v.shoe=Instantiate(v.boot,v.body);
            v.boot.localPosition=new Vector3(.135f,.568f,0);
            v.shoe.localPosition=new Vector3(-.135f,.568f,0);
            h=new Hall();
            if(i>=2){v.body.gameObject.SetActive(false);return;}
            h.Ring(-U*.13f,.077f,0,.305f,0x418e7c,12);
            h.Ring(-U*.07f,.079f,0,.164f,0xffe9c9,12);
            h.Ring(U*.175f,.037f,0,.148f,0x77c4ad,12);
            h.Ring(U*.307f,.042f,0,.037f,0xc9dacc,12);
            bottles[i]=MeshObject("Bottle",h,v.body);
            streetDice[i]=MeshObject("Private roll",Props.Die(),v.body);
            streetDice[i].localScale=Vector3.one*.55f;
            v.remark=Print(v.body,"",2.07f,0,.19f,Gold);
            v.body.gameObject.SetActive(false);
        }

        readonly Transform[] lids=new Transform[2];
        static float Ease(float t,float start,float span)=>Mathf.SmoothStep(0,1,(t-start)/span);
        static int Friend(int side,int seat)=>seat==0?side:2+side*2+seat-1;
        static Vector3 Seat(int side,int seat)=>new Vector3((side*2-1)*2.95f,0,10.18f)
            -Quaternion.Euler(0,120*seat,0)*Vector3.forward*.91f;

        void Reach(int id,Vector3 target,float amount)
        {
            var v=walkers[id];
            bool active=amount>0;
            v.right.gameObject.SetActive(!active);
            upper[id].gameObject.SetActive(active);
            lower[id].gameObject.SetActive(active);
            grip[id].gameObject.SetActive(active);
            if(!active)return;
            var shoulder=v.right.localPosition;
            var hand=grip[id];
            hand.localPosition=Vector3.Lerp(shoulder+new Vector3(.05f,-.4f,.2f),v.body.InverseTransformPoint(target),amount);
            var axis=hand.localPosition-shoulder;
            var bend=Vector3.ProjectOnPlane(new Vector3(.75f,-1,.16f),axis).normalized;
            var elbow=shoulder+axis*.5f+bend*Mathf.Sqrt(Mathf.Max(.004f,.38f*.38f-axis.sqrMagnitude*.25f));
            void Sleeve(Transform tr,Vector3 start,Vector3 end)
            {
                tr.localPosition=start;
                tr.localRotation=Quaternion.FromToRotation(Vector3.down,end-start);
                tr.localScale=new Vector3(1,(end-start).magnitude,1);
            }
            Sleeve(upper[id],shoulder,elbow);Sleeve(lower[id],elbow,hand.localPosition);
        }

        void Gather(int side,float t,bool street)
        {
            int sign=side*2-1;
            float open=Ease(t,10.4f,.6f)-Ease(t,13.35f,.65f);
            lids[side].localRotation=Quaternion.Euler(-88*open,0,0);
            for(int j=1;j<=2;j++)
            {
                int id=Friend(side,j);
                var v=walkers[id];
                // The farther seat exits first, leaving the near side clear for the second jump.
                float age=t-10.96f-((sign>0?2:1)==j?0:1.34f);
                v.body.gameObject.SetActive(street && age>=0);
                if(!street || age<0)continue;
                var start=new Vector3(.61f*sign,0,8.31f);
                var seat=Seat(side,j);
                float jump=Ease(age,.62f,.94f),sit=Ease(age,1.87f,.59f);
                var pos=Vector3.Lerp(start,seat,jump);
                pos.y=Mathf.Lerp(-.45f,1.54f,Ease(age,0,.65f))*(1-jump)+.64f*Mathf.Sin(jump*Mathf.PI)-.48f*sit;
                float yaw=Mathf.LerpAngle(28*sign,j*120, Ease(age,1.38f,.59f));
                v.body.SetPositionAndRotation(Lobby+pos,Quaternion.Euler(0,yaw,0));
                float kick=Mathf.Sin(jump*Mathf.PI);
                v.boot.localRotation=Quaternion.Euler(-32*kick-87*sit,0,0);
                v.shoe.localRotation=Quaternion.Euler(27*kick-87*sit,0,0);
                v.left.localRotation=Quaternion.Euler(-98*kick-50*sit,0,-12-30*kick);
                v.right.localRotation=Quaternion.Euler(-98*kick-50*sit,0,12+30*kick);
                Reach(id,Vector3.zero,0);
            }
        }

        void Share(int side,float t)
        {
            const float turn=4.2f;
            float clock=Mathf.Max(0,t-15);
            int seat=(int)(clock/turn)%3,next=(seat+1)%3;
            float phase=clock%turn;
            int from=Friend(side,seat),to=Friend(side,next);
            Transform actor=walkers[from].body,receiver=walkers[to].body;
            var bottle=bottles[side];
            float sip=Ease(phase,.24f,.78f)-Ease(phase,1.91f,.72f);
            float pass=Ease(phase,2.72f,1.48f);
            Vector3 Rest(Transform tr)=>tr.TransformPoint(new Vector3(.397f,.895f+.018f*Mathf.Sin(t*5),.315f));
            var tilt=actor.rotation*Quaternion.Euler(-102+3*Mathf.Sin(phase*6),0,14);
            var lips=actor.TransformPoint(new Vector3(.012f,1.384f,.277f));
            var pos=Vector3.Lerp(Rest(actor),lips-tilt*Vector3.up*.344f,sip)
                +actor.forward*(.15f*Mathf.Sin(sip*Mathf.PI));
            var rotation=Quaternion.Slerp(actor.rotation,tilt,sip);
            var middle=Lobby+(Seat(side,seat)+Seat(side,next))*.5f+Vector3.up*.72f;
            pos=pass<.5f?Vector3.Lerp(pos,middle,2*pass):Vector3.Lerp(middle,Rest(receiver),2*pass-1);
            bottle.SetPositionAndRotation(pos,Quaternion.Slerp(rotation,receiver.rotation,pass));
            Reach(side,Vector3.zero,0);
            Reach(from,(pass>.5f?middle:pos)+actor.right*.07f,1-Ease(pass,.5f,.32f));
            Reach(to,(pass<.5f?middle:pos)+receiver.right*.07f+Vector3.up*(.11f*(1-pass)),Ease(pass,.16f,.34f));
        }

        void UpdateResidents()
        {
            bool street=game.route==Stop.Entrance || game.route==Stop.Pickup;
            for(int i=0;i<2;i++)
            {
                var a=game.residents[i];
                var v=walkers[i];
                int s=i*2-1;
                float t=a.time;
                bool asleep=a.plan==0 || t<.42f;
                sleeping[i].gameObject.SetActive(asleep);
                blankets[i].gameObject.SetActive(asleep);
                if(asleep && street)blankets[i].localScale=new Vector3(1,1+.048f*Mathf.Sin(Time.time*(1.4f+i*.26f)+i*2),1);
                bool casino=a.plan==1;
                bool visible=!menu && game.phase==1 && !asleep &&
                    (street && (!casino || t<Orbit.Resident.ToLift) || Inside && casino && a.table>=0 && t>=Orbit.Resident.ToLift);
                if(visible && Inside && ((atTable || watch>=0) && Orbit.Dist(cam.transform.position.x,cam.transform.position.z,a.table)<4.7f ||
                    (cam.transform.position-new Vector3(a.x,1.5f,a.z)).sqrMagnitude<.78f))visible=false;
                v.body.gameObject.SetActive(visible);
                Gather(i,a.plan==2?t:0,visible && street && !casino);
                if(!visible)continue;
                Vector3 pos=new Vector3(s*3,0,8.56f);
                float yaw=0,clock=t;
                bool walking=false;
                void Leg(float start,float end,float x,float z)
                {
                    if(clock<start)return;
                    var target=new Vector3(x,0,z);
                    if(clock<end)
                    {
                        walking=true;
                        yaw=Quaternion.LookRotation(target-pos).eulerAngles.y;
                    }
                    pos=Vector3.Lerp(pos,target,(clock-start)/(end-start));
                }
                string message=t<2?"Спасибо!":t<4?(casino?"Попытаю удачу!":"Загляну в магазин"):"";
                if(Inside)
                {
                    pos=new Vector3(a.x,0,a.z);
                    yaw=a.yaw;walking=a.playTime<=0;
                    message=walking?Orbit.Names[Orbit.Kind(a.table)]:a.rounds==0?"":
                        (a.won?"Выиграл!":Orbit.Kind(a.table)==1 && a.first==a.second && a.first<=21?"Ничья":"Не повезло")+"  •  "+a.purse;
                }
                else if(casino)
                {
                    Leg(1,3,9*s,8.56f);
                    Leg(3,7,9*s,-4.47f);
                    Leg(7,10,s,-4.47f);
                    Leg(10,13,s,5.65f);
                }
                else
                {
                    Leg(1,5,13.65f*s,6);
                    if(t>=5 && t<6.5f){yaw=90*s;message="";}
                    Leg(6.5f,10,2.95f*s,9.27f);
                    if(t>=10 && t<12.2f)message="Ребята, вылезайте!";
                }
                float sit=casino?0:Ease(t,10.3f,.68f);
                float step=walking?Mathf.Sin(clock*11)*29:0;
                pos.y=Mathf.Abs(step)*.0017f-.48f*sit;
                v.body.SetPositionAndRotation((Inside?Vector3.zero:Lobby)+pos,Quaternion.Euler(0,yaw,0));
                v.body.localScale=Vector3.one*(Inside?1:Mathf.SmoothStep(.24f,1,(t-.42f)/.48f));
                v.boot.localRotation=Quaternion.Euler(step-87*sit,0,0);
                v.shoe.localRotation=Quaternion.Euler(-step-87*sit,0,0);
                v.left.localRotation=Quaternion.Euler(step-50*sit-118*(Ease(t,10,.38f)-Ease(t,11.6f,.4f))*(casino?0:1),0,-10);
                bool holding=!casino && t>=6;
                float phase=a.playTime%3;
                int gameKind=Inside && a.playTime>0?Orbit.Kind(a.table):-1;
                float u=a.rounds>=5?1:Mathf.Min(1,phase);
                v.right.localRotation=Quaternion.Euler(gameKind<0?-step-50*sit:-58-44*Mathf.Sin(u*Mathf.PI),0,8);
                bottles[i].gameObject.SetActive(holding);
                if(holding)Share(i,t);
                else Reach(i,Vector3.zero,0);
                streetDice[i].gameObject.SetActive(gameKind==3);
                if(gameKind==3)
                {
                    var die=streetDice[i];
                    die.localPosition=new Vector3(0,1.19f+1.86f*u*(1-u),.99f+.23f*u);
                    die.localRotation=Quaternion.Euler(720*u,0,360*u)*Quaternion.FromToRotation(To(Props.Normals[Mathf.Max(1,(int)a.roll)-1]),Vector3.up);
                    if(u<1)message="Ставлю на 4–6";
                }
                for(int j=0;j<3;j++)
                {
                    var symbol=guestSlots[i,j];
                    symbol.gameObject.SetActive(gameKind==2);
                    if(gameKind==2)
                    {
                        int index=u<1?((int)(phase*18)+j*2)%6:j==0?a.first:j==1?a.second:a.roll-1;
                        symbol.sharedMesh=symbols[Mathf.Clamp(index,0,5)];
                        if(u<1)message="Крутим!";
                    }
                    if(j>=2)continue;
                    var card=guestCards[i,j];
                    card.gameObject.SetActive(gameKind==1);
                    if(gameKind==1)
                    {
                        card.localPosition=new Vector3(j*.38f-.19f,1.107f+.17f*Mathf.Sin(u*Mathf.PI),.93f+.42f*u);
                        card.localRotation=Quaternion.Euler(0,j*10-5,180*(1-u));
                        message=u<1?"Раздача":a.first+" : "+a.second+"  •  "+a.purse;
                    }
                }
                v.remark.text=message;
                v.remark.transform.rotation=cam.transform.rotation;
            }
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
