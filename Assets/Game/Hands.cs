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
        float handTap=-10, stride;
        void BuildHands()
        {
            hands=new GameObject("First person").transform;
            hands.SetParent(cam.transform,false);
            for(int i=0;i<2;i++)
            {
                float side=i*2-1;
                var h=new Hall();
                void Oval(V centre,V radius,int color,float lean=0)
                {
                    V Surface(int a,int b)
                    {
                        float lat=(b/7f-.5f)*Mathf.PI;
                        float lon=Tau*a/12;
                        float z=Mathf.Cos(lon)*Mathf.Cos(lat)*radius.Z;
                        return centre+P(Mathf.Sin(lon)*Mathf.Cos(lat)*radius.X+lean*z,Mathf.Sin(lat)*radius.Y,z);
                    }
                    for(int a=0;a<12;a++)
                        for(int b=0;b<7;b++)
                            h.Quad(Surface(a,b),Surface(a+1,b),Surface(a+1,b+1),Surface(a,b+1),Shade(color,.63f+.068f*b));
                }
                Oval(P(0,0,-.116f),P(.063f,.054f,.125f),0x38142c);
                Oval(P(0,0,-.051f),P(.068f,.058f,.025f),Gold);
                Oval(P(0,0,-.034f),P(.069f,.058f,.024f),0x682437);
                Oval(P(0,0,.024f),P(.068f,.051f,.076f),0xffe7ba);
                for(int j=0;j<3;j++)
                    Oval(P(side*(j-1)*.047f,.007f,.103f-.013f*Mathf.Abs(j-1)),P(.0235f,.029f,.049f),0xfff4de,(j-1)*side*.27f);
                Oval(P(-side*.075f,.016f,.02f),P(.028f,.036f,.058f),0xffe6c0,-side*.42f);
                h.Box(P(0,.054f,-.037f),.039f,.009f,.038f,Gold,Tau/8);
                h.Box(P(0,.06f,-.037f),.022f,.005f,.022f,Mint,Tau/8);
                gloves[i]=MeshObject("Glove",h,hands);
            }
        }
        void AnimateHands(bool focused,float speed)
        {
            float unit=Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)/.7f;
            stride+=Time.deltaTime*speed*10;
            float tap=Mathf.Max(0,1-(Time.time-handTap)*4.3f);
            for(int i=0;i<2;i++)
            {
                float s=2*i-1;
                float swing=Mathf.Sin(stride)*speed*s;
                float press=i==1?Mathf.Sin(tap*Mathf.PI):0;
                var glove=gloves[i];
                float size=focused?.62f:1;
                glove.localScale=Vector3.one*(unit*size);
                float x=(focused?.405f:.329f)*Mathf.Min(1,cam.aspect/1.77f);
                glove.localPosition=new Vector3(s*(x-.065f*press)*unit,unit*((focused?-.254f:-.244f)+.05f*press+.011f*swing+.003f*Mathf.Sin(Time.time*3)),.375f+.012f*swing+press*.093f);
                glove.localRotation=Quaternion.Euler(-56+6*swing+24*press,-s*6,s*(12+press*10));
            }
        }
    }
}
#endif
