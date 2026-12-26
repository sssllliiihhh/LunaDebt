#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;
using V=System.Numerics.Vector3;

namespace Luna
{
    public partial class Club
    {
        Transform hands;
        readonly Transform[] gloves=new Transform[2];
        readonly Transform[,] digitsRig=new Transform[2,5], tipsRig=new Transform[2,5];
        float handTap=-10, stride, tableBlend;
        Vector3 touchPoint;
        int tapSide;
        const int Leather=0x49465c;

        // Cross sections in millimetres along the wrist or finger axis.
        static void Sew(Hall h,int color,params (float z,float w,float depth,float y)[] profile)
        {
            V Point(int ring,int i)
            {
                var s=profile[ring];
                float a=i*Tau/12;
                return P(s.w*Mathf.Cos(a),s.y+s.depth*Mathf.Sin(a),s.z);
            }
            for(int i=0;i<12;i++)
            {
                float light=.64f+.39f*Mathf.Sin((i+.5f)*Tau/12)+.09f*Mathf.Cos(i*Tau/12);
                for(int j=1;j<profile.Length;j++)
                {
                    float slope=(profile[j-1].depth-profile[j].depth)/Mathf.Max(1,profile[j].z-profile[j-1].z);
                    h.Quad(Point(j-1,i),Point(j-1,i+1),Point(j,i+1),Point(j,i),
                        Shade(color,Mathf.Clamp(light+.22f*slope,.31f,1.24f)));
                }
            }
        }

        static void Wristwatch(Hall h)
        {
            Sew(h,0x221827,(-28,39,30,0),(-26,40,31,0),(-6,40,31,0),(-4,39,30,0));
            V center=P(0,28,-16);
            h.Ring(center,20,0,6,0xc6803e,32);
            h.Ring(center+U*6,19,0,2,0xffd388,32);
            h.Ring(center+U*8,16,0,1,0x0c3438,32);
            for(int k=0;k<12;k++)
            {
                float a=k*Tau/12;
                h.Box(center+U*9+Dir(a)*13,3,1,1.4f,Gold,a);
            }
            h.Box(center+U*10+Dir(.63f)*5,11,1,1.5f,Mint,.63f);
            h.Box(center+U*10+Dir(2.51f)*4,9,1,2,0xffebbb,2.51f);
            h.Ring(center+U*10,2,0,1,Gold,10);
        }

        void BuildHands()
        {
            hands=new GameObject("First person").transform;
            hands.SetParent(cam.transform,false);
            float[] lengths={78,84,77,62,62};
            for(int i=0;i<2;i++)
            {
                float side=i*2-1;
                var h=new Hall();
                Sew(h,0x60213c,(-230,60,50,0),(-57,46,39,0),(-41,45,37,0),(-39,38,30,0));
                Sew(h,0xffe2ae,(-42,41,32,0),(-36,42,33,0),(-30,42,33,0),(-28,34,26,0));
                Sew(h,Leather,(-37,37,29,0),(0,35,25,0),(27,42,24,-1),(63,47,21,0),(83,46,17,1),(94,37,10,0),(96,0,0,0));
                Sew(h,0x211e32,(-6,37,27,0),(0,37,27,0),(3,36,26,0));
                Sew(h,Gold,(-2,37.4f,27.6f,0),(0,37.4f,27.6f,0));
                for(int k=-1;k<=1;k++)
                {
                    float x=k*15;
                    h.Quad(P(x*.6f-1,24.6f,19),P(x*.6f+1,24.6f,19),P(x+1,21.8f,65),P(x-1,21.8f,65),0x797288);
                }
                if(i==0)Wristwatch(h);
                else
                {
                    Sew(h,0x76244a,(-31,39,30,0),(-8,38,28,0));
                    h.Box(P(0,30,-19),16,3,16,Gold,Tau/8);
                    h.Box(P(0,32,-19),10,2,10,Mint,Tau/8);
                }
                gloves[i]=MeshObject("Dealer glove",h,hands);
                for(int j=0;j<5;j++)
                {
                    bool thumb=j==4;
                    float radius=thumb?15:j==3?10:11.9f;
                    float joint=lengths[j]*.49f;
                    var baseArt=new Hall();
                    Sew(baseArt,Leather,(-14,0,0,0),(-9,radius,radius,0),(5,radius*1.04f,radius*1.08f,0),
                        (joint-7,radius*.9f,radius*.91f,0),(joint,radius*.95f,radius*.93f,0),(joint+6,0,0,0));
                    if(j==2 && i==1)
                        Sew(baseArt,Gold,(9,12.5f,13,0),(11,13,13.5f,0),(17,13,13.5f,0),(19,12.3f,12.8f,0));
                    var root=digitsRig[i,j]=MeshObject(thumb?"Thumb":"Knuckle",baseArt,gloves[i]);
                    root.localPosition=thumb?new Vector3(-side*31,-5,28):
                        new Vector3(side*(j-1.5f)*22.7f,3,85-(j==3?12:j==2?3:j==0?4:0));
                    float end=lengths[j]-joint;
                    var tipArt=new Hall();
                    Sew(tipArt,Leather,(-8,0,0,0),(-4,radius*.86f,radius*.83f,0),
                        (2,radius*.93f,radius*.94f,0),(end*.5f,radius*.8f,radius*.8f,-1),
                        (end-8,radius*.79f,radius*.74f,-3),(end-3,radius*.59f,radius*.53f,-5),(end,0,0,-6));
                    var tip=tipsRig[i,j]=MeshObject("Fingertip",tipArt,root);
                    tip.localPosition=Vector3.forward*joint;
                }
            }
        }

        void Reach(Vector3 point)
        {
            touchPoint=point;
            tapSide=cam.transform.InverseTransformPoint(point).x<-.05f?0:1;
            handTap=Time.time;
        }

        void AnimateHands(bool focused,float speed)
        {
            float unit=Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)/.7f;
            stride+=Time.deltaTime*speed*9;
            tableBlend=Mathf.MoveTowards(tableBlend,focused?1:0,Time.deltaTime*6);
            float t=(Time.time-handTap)/.32f;
            for(int i=0;i<2;i++)
            {
                float s=2*i-1;
                float swing=Mathf.Sin(stride)*speed*s;
                float press=i==tapSide && focused?Mathf.SmoothStep(0,1,Mathf.Clamp01(1-Mathf.Abs(t-.42f)/(t<.42f?.42f:.58f))):0;
                var glove=gloves[i];
                float size=Mathf.Lerp(1,.72f,tableBlend);
                glove.localScale=Vector3.one*(unit*size*.001f);
                float x=Mathf.Lerp(.351f,.433f,tableBlend)*Mathf.Min(1,cam.aspect/1.78f);
                float breath=Mathf.Sin(Time.time*2.4f+i*.7f);
                var rest=new Vector3(s*x*unit,unit*(-.229f-.047f*tableBlend+.012f*swing+.003f*breath),.425f+.016f*swing);
                glove.localRotation=Quaternion.Euler(-36+5*swing-9*press+breath,-s*(5+14*press),s*(29-24*press));
                for(int j=0;j<5;j++)
                {
                    float bend=j==0?-press*12:press*30;
                    digitsRig[i,j].localRotation=j==4?Quaternion.Euler(6,-s*(48-press*18),s*28):
                        Quaternion.Euler(7+j*3+breath*2+bend,s*(j-1.5f)*(8-4*press),0);
                    tipsRig[i,j].localRotation=j==4?Quaternion.Euler(10,s*19,0):
                        Quaternion.Euler(13+j*3+bend+speed*4,0,0);
                }
                glove.localPosition=rest;
                if(press<=0)continue;
                var target=hands.InverseTransformPoint(touchPoint);
                if(target.z<.1f)continue;
                var tip=hands.InverseTransformPoint(tipsRig[i,0].TransformPoint(0,-6,39));
                glove.localPosition+=press*(target*(tip.z/target.z)-tip);
            }
        }
    }
}
#endif
