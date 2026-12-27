#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;
using V=System.Numerics.Vector3;

namespace Luna
{
    public partial class Club
    {
        const int Fortune=18, Derby=19;
        readonly Transform[][] tracks=System.Array.ConvertAll(Orbit.X,_=>new Transform[4]);
        Transform[] runners=>tracks[active];
        readonly int[] lanes={0xf84f68,0x42d9ab,0x4894ff,0xffb530};
        readonly Transform[] wheels=new Transform[Orbit.X.Length];
        readonly float[] offsets=new float[Orbit.X.Length];

        TextMesh Inscription(Transform parent,string title,Vector3 pos,float size,int color,float tilt=0)
        {
            var text=Print(parent,title,0,0,size,color);
            text.transform.localPosition=pos;
            text.transform.localRotation=Quaternion.Euler(tilt,0,0);
            text.GetComponent<MeshRenderer>().sharedMaterial=lettering;
            return text;
        }
        void BuildArcade()
        {
            for(int i=0;i<3;i++)BuildPair(i==0?Fortune:27+i,i==0?Derby:29+i);
        }
        void BuildPair(int wheelId,int raceId)
        {
            var h=new Hall();
            h.Ring(V.Zero,1.1f,0,.18f,Dark,32,Gold);
            h.Box(P(0,.95f,.42f),.52f,1.9f,.45f,Dark);
            h.Box(P(0,1,.17f),.35f,1.91f,.07f,Gold);
            V hub=P(0,2,0);
            h.Halo(hub,1.425f,.12f,Gold);
            h.Halo(hub,.36f,.36f,Ink);
            for(int j=0;j<40;j++)
            {
                V d=Dir(j*Tau/40);
                h.Halo(hub+P(d.X*1.368f,d.Z*1.368f,-.025f),.04f,.04f,0xffeda3,10);
            }
            h.Tri(P(-.146f,3.51f,-.22f),P(.146f,3.51f,-.22f),P(0,3.13f,-.22f),Rose);
            var stand=MeshObject("Sunburst",h,tableRoots[wheelId]);
            stand.position=Centre(wheelId)-Vector3.up*1.09f;
            h=new Hall();
            V Point(float n,float r)=>P(-Mathf.Sin(n*Tau/16)*r,Mathf.Cos(n*Tau/16)*r,0);
            for(int i=0;i<16;i++)
            {
                int mult=Orbit.Prizes[i];
                int c=mult==0?0x602742:mult==1?0x286279:mult==2?0x179777:mult==3?0xb44a2f:0xe78d20;
                for(int j=0;j<5;j++)
                {
                    float a=i-.5f+j*.2f;
                    h.Quad(Point(a,.29f),Point(a,1.32f),Point(a+.2f,1.32f),Point(a+.2f,.29f),c);
                }
                var gap=P(0,0,-.006f);
                h.Quad(Point(i-.5f,.29f)+gap,Point(i-.5f,1.32f)+gap,Point(i-.48f,1.32f)+gap,Point(i-.48f,.29f)+gap,Gold);
            }
            h.Halo(P(0,0,-.008f),.34f,.035f,Gold);
            var prizeWheel=wheels[wheelId]=MeshObject("Sixteen rays",h,stand);
            prizeWheel.localPosition=new Vector3(0,2,-.06f);
            for(int i=0;i<16;i++)
            {
                var text=Inscription(prizeWheel,(Orbit.Prizes[i]==0?"×0.2":"×"+Orbit.Prizes[i]),To(Point(i,1.02f))-Vector3.forward*.012f,.171f,0xfff3cd);
                text.transform.localRotation=Quaternion.Euler(0,0,i*22.5f);
            }

            h=new Hall();
            h.Box(P(0,.89f,0),2.91f,.24f,2.99f,Dark);
            h.Box(P(0,1.02f,0),2.88f,.045f,2.95f,Gold);
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*.68f;
                h.Box(P(x,1.05f,0),.65f,.055f,2.86f,Shade(0x266a84,.6f+i*.087f));
                for(int n=0;n<6;n++)h.Box(P(x,1.081f,-1+n*.39f),.046f,.006f,.18f,Gold);
                for(int n=0;n<4;n++)h.Box(P(x+(n-1.5f)*.16f,1.084f,1.09f),.16f,.008f,.16f,n%2==0?Ice:Ink);
                var duck=new Hall();
                int plumage=lanes[i];
                duck.Box(P(0,.09f,0),.37f,.21f,.48f,plumage);
                duck.Box(P(0,.205f,.096f),.232f,.233f,.221f,Shade(plumage,1.22f));
                duck.Box(P(0,.185f,.237f),.147f,.052f,.107f,Gold);
                duck.Box(P(0,.145f,-.233f),.187f,.093f,.131f,plumage);
                foreach(int side in new[]{-1,1})
                {
                    duck.Box(P(side*.109f,.247f,.152f),.025f,.046f,.055f,Ink);
                    duck.Box(P(side*.189f,.099f,-.007f),.045f,.115f,.265f,Shade(plumage,.72f));
                }
                tracks[raceId][i]=MeshObject("Duck "+(i+1),duck,tableRoots[raceId]);
            }
            h.Box(P(0,1.49f,1.41f),2.88f,.82f,.1f,Ink);
            h.Box(P(0,1.91f,1.4f),2.91f,.038f,.15f,Gold);
            var track=MeshObject("Comet sprint",h,tableRoots[raceId]);
            track.position=Centre(raceId)-Vector3.up*1.09f;
            Inscription(track,"У Т И Н Ы Е  Б Е Г А  /  ×4",new Vector3(0,1.53f,1.34f),.237f,Gold);
        }

        void SpinPrize(Play p,float time,float old,bool changed)
        {
            var prizeWheel=wheels[active];
            if(p.owner<0){prizeWheel.localRotation=Quaternion.identity;return;}
            if(changed)offsets[active]=prizeWheel.localEulerAngles.z;
            float previousPrize=offsets[active];
            float u=Mathf.Clamp01(time/p.duration);
            float travel=1440+Mathf.Repeat(-p.a*22.5f-previousPrize,360);
            float Angle(float t)=>travel*(1-Mathf.Pow(1-Mathf.Clamp01(t/p.duration),2.35f));
            prizeWheel.localRotation=Quaternion.Euler(0,0,previousPrize+Angle(time));
            if(u<1 && (int)(Angle(time)/22.5f)!=(int)(Angle(old)/22.5f))
                AudioSource.PlayClipAtPoint(click,prizeWheel.position,.32f);
        }

        void Race(Play p,float time)
        {
            float u=p.owner<0?0:Mathf.Clamp01(time/p.duration);
            for(int i=0;i<4;i++)
            {
                float seed=p.c*.37f+11*i;
                float finish=i==p.a?1:.78f+.106f*Mathf.Sin(seed);
                float pace=u*(1-(1-finish)*u*u)+.18f*u*(1-u)*Mathf.Sin(seed+u*14);
                runners[i].position=Centre(active)+new Vector3((i-1.5f)*.68f,.117f+.007f*Mathf.Sin(80*u),-.76f+1.78f*pace);
            }
        }
    }
}
#endif
