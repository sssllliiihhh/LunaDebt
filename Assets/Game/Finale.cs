#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;
using V=System.Numerics.Vector3;

namespace Luna
{
    public partial class Club
    {
        Transform roof,warden,lever,otherArm;
        readonly Transform[] doors=new Transform[2];
        float finaleTime;
        int lastBeat;
        static readonly Vector3 Skyline=new Vector3(120,0,0);

        void BuildFinale()
        {
            var h=new Hall();
            // Last lift above the city. The two bridge leaves open onto a deep shaft.
            for(int i=0;i<32;i++)
            {
                float t=i/31f,y=-8+i*.9f;
                int c=ToneRGB(Color.Lerp(Tone(0xff8649),Tone(0x210d35),Mathf.SmoothStep(0,1,t)));
                h.Box(P(0,y,27),77,.92f,.18f,c);
            }
            V sun=P(0,5,24);
            h.Halo(sun,6.45f,6.45f,0xffb356);
            h.Halo(sun-P(0,0,.12f),5.95f,5.95f,0x6c2148);
            h.Halo(sun-P(0,0,.2f),7.32f,.067f,Gold);
            var rand=new System.Random(49);
            for(int i=-24;i<=24;i++)
            {
                float x=i*.93f,z=rand.Next(13,21),height=rand.Next(1,9);
                h.Box(P(x,height/2-3,z),.91f,height,1,0x230f2a);
                for(int j=0;j<height*2;j++)
                    if(rand.Next(3)>0)h.Box(P(x,j*.49f-2.8f,z-.52f),.57f,.09f,.035f,j%3==0?Rose:Gold);
            }
            for(int i=0;i<4;i++)
            {
                V d=Dir(i*Tau/4);
                h.Box(d*4.64f-U*.18f,9.4f,.36f,3.24f,Dark,i*Tau/4+Tau/4);
                h.Box(d*3.19f+U*.01f,6.42f,.025f,.052f,Gold,i*Tau/4+Tau/4);
                h.Box(d*3.11f-U*17,6.3f,34,.18f,0x160c1c,i*Tau/4+Tau/4);
                for(int j=1;j<16;j++)
                    h.Box(d*3-U*(j*2),6,.076f,.09f,j%3==0?Gold:0xb12542,i*Tau/4+Tau/4);
            }
            for(int i=-1;i<=1;i+=2)
            {
                h.Box(P(i*3.36f,2.6f,4.25f),.51f,5.2f,.65f,Ink);
                h.Box(P(i*3.36f,2.6f,3.91f),.09f,4.87f,.05f,Gold);
                h.Box(P(i*3.36f,5.19f,4.25f),.81f,.15f,.93f,BrassColor);
                h.Box(P(i*1.68f,0,4.94f),3.38f,.23f,3.72f,Ink);
            }
            roof=MeshObject("The last lift",h);
            roof.position=Skyline;
            for(int j=0;j<2;j++)
            {
                int sign=j*2-1;
                h=new Hall();
                h.Box(P(-sign*1.5f,-.135f,0),3,.27f,6,0x3c1c2b);
                for(int i=0;i<10;i++)
                    h.Box(P(-sign*1.5f,.002f,i*.6f-2.7f),2.83f,.012f,.51f,i%2==0?0x63263a:0x48182a);
                h.Box(P(-sign*2.94f,.018f,0),.045f,.02f,6,Gold);
                doors[j]=MeshObject("Drop door",h,roof);
                doors[j].localPosition=new Vector3(sign*3,0,0);
            }

            h=new Hall();
            h.Ring(V.Zero,1.07f,0,.17f,Gold,12);
            h.Ring(U*.17f,.8f,0,1.68f,Ink,12,0x42122b);
            h.Box(P(0,1.85f,0),2.16f,.43f,1.1f,0x531735);
            h.Box(P(0,2.76f,0),1.48f,1.41f,1.28f,0xf7e1bb);
            h.Box(P(0,2.78f,-.67f),1.54f,.78f,.145f,Ink);
            for(int i=-1;i<=1;i+=2)
            {
                h.Halo(P(i*.336f,2.81f,-.75f),.193f,.17f,Rose,16);
                h.Box(P(i*.9f,1.85f,0),.48f,.46f,1.16f,Gold);
            }
            h.Box(P(0,2.23f,-.657f),.41f,.048f,.04f,Ink);
            h.Ring(U*3.39f,1.23f,0,.125f,Ink);
            h.Ring(U*3.5f,.83f,0,.785f,Ink);
            h.Ring(U*3.58f,.842f,0,.213f,BrassColor);
            h.Halo(P(0,1.72f,-.635f),.25f,.222f,Gold,4);
            warden=MeshObject("The collector",h,roof);
            h=new Hall();
            h.Box(P(0,-.65f,0),.42f,1.3f,.49f,0x40112a);
            h.Box(P(0,-1.18f,0),.47f,.19f,.55f,Gold);
            h.Box(P(0,-1.53f,0),.48f,.53f,.45f,0xffd699);
            lever=MeshObject("Verdict",h,warden);
            otherArm=Instantiate(lever,warden);
            otherArm.localPosition=new Vector3(-.99f,1.86f,0);
            lever.localPosition=new Vector3(.99f,1.86f,0);
        }
        const int BrassColor=0xc98a37;
        static int ToneRGB(Color c)
        {
            Color32 b=c;
            return (b.r<<16)|(b.g<<8)|b.b;
        }

        void ShowEnding()
        {
            if(roof==null)BuildFinale();
            if(!roof.gameObject.activeSelf)roof.gameObject.SetActive(true);
            float t=finaleTime=Mathf.Clamp(finaleTime+Time.deltaTime,game.ending,game.ending+.075f);
            float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.3f,4,t));
            float drop=Mathf.Max(0,t-6.95f);
            float fall=4.9f*drop*drop;
            float slam=Mathf.SmoothStep(0,1,Mathf.InverseLerp(6.56f,6.97f,t));
            warden.localPosition=new Vector3(0,.13f+.04f*Mathf.Sin(t*3),5.03f);
            otherArm.localRotation=Quaternion.Euler(23+12*lift+18*slam,0,-22-13*lift);
            lever.localRotation=Quaternion.Euler(124*lift-102*slam,0,15);
            for(int i=0;i<2;i++)
                doors[i].localRotation=Quaternion.Euler(0,0,(i*2-1)*94*Mathf.SmoothStep(0,1,drop*2.4f));
            cam.backgroundColor=Tone(0x190b22);
            cam.fieldOfView=62+17*Mathf.Clamp01(drop);
            cam.transform.position=Skyline+new Vector3(.03f*Mathf.Sin(t*3),1.62f-fall,-1.62f+lift*1.24f);
            cam.transform.rotation=Quaternion.Euler(-10-64*Mathf.SmoothStep(0,1,drop*.71f),0,drop*11);
            hands.gameObject.SetActive(t>=2.3f && t<9.25f);
            AnimateHands(false,Mathf.Clamp01(drop));
            for(int i=0;i<6;i++)
            {
                bool show=i!=seat && game.team[i]!=null;
                actors[i].gameObject.SetActive(show);
                if(!show)continue;
                DressGuest(i,game.team[i]);
                leftArms[i].localRotation=Quaternion.Euler(0,0,-120*Mathf.Clamp01(drop*3));
                int side=i%2==0?-1:1;
                actors[i].SetPositionAndRotation(Skyline+new Vector3(side*(1.42f+.37f*(i/2)),-fall,1.74f-i/2*1.1f),Quaternion.Euler(-drop*31,-side*39,0));
                arms[i].localRotation=Quaternion.Euler(0,0,135*Mathf.Clamp01(drop*3));
            }
            int beat=Mathf.FloorToInt(t);
            if(beat!=lastBeat && beat>=4 && beat<=7)
                AudioSource.PlayClipAtPoint(beat==7?loss:click,cam.transform.position,.78f);
            lastBeat=beat;
        }
        void EndingOverlay(float mid)
        {
            float t=finaleTime;
            if(t<2.3f)
            {
                Fill(0,0,width,540,navy,1);
                Text(mid-320,143,640,65,"ДЕНЬ "+game.round+"   /   КВОТА НЕ ВЫПОЛНЕНА",28,pink);
                Text(mid-320,216,640,43,"Банк  "+game.bank+"     /     Квота  "+game.quota,23,cream);
                Fill(mid-210,282,420,10,tile);
                Fill(mid-210,282,420*Mathf.Clamp01((float)game.bank/game.quota),10,gold);
                Text(mid-280,308,560,40,"Не хватило "+(game.quota-game.bank)+" фишек",18,gold);
                return;
            }
            if(t<4)Text(mid-300,410,600,60,"Последний лифт идёт только вниз.",22,cream);
            if(t>=4 && t<7)Text(mid-100,386,200,90,Mathf.CeilToInt(7-t).ToString(),54,gold);
            if(t>8.56f)Fill(0,0,width,540,0x040207,Mathf.Clamp01((t-8.56f)*1.55f));
        }
    }
}
#endif
