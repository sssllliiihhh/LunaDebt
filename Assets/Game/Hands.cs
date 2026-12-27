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
        float handTap=-10, stride, tableBlend, fittingBlend;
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

        readonly Mesh[] cuffs=new Mesh[7],upperSleeves=new Mesh[7],relaxedHands=new Mesh[2];
        readonly MeshFilter[] wristFabric=new MeshFilter[2],armFabric=new MeshFilter[12],forearmFabric=new MeshFilter[12];
        readonly Transform[] leftArms=new Transform[6];
        readonly MeshFilter[] firstPersonSleeves=new MeshFilter[2];
        int currentCut=-1;

        void BuildSleeves()
        {
            for(int cut=0;cut<Cloth.Length;cut++)
            {
                var arm=new Hall();
                Cut(arm,Sleeve[cut],(-.283f,.045f,.049f),(-.24f,.073f,.072f),
                    (-.034f,.09f,.102f),(.032f,.075f,.083f),(.056f,.045f,.065f));
                upperSleeves[cut]=MakeMesh(arm);
                var cuff=new Hall();
                Sew(cuff,Sleeve[cut],(-248,0,0,0),(-226,69,66,0),(-184,67,59,0),
                    (-62,49,43,0),(-45,48,41,0),(-39,38,30,0));
                Sew(cuff,cut==5?Facing[cut]:Pearl,(-42,41,32,0),(-36,42,33,0),(-30,42,33,0),(-28,34,26,0));
                if(cut==2 || cut==5 || cut==4)
                {
                    Sew(cuff,cut==2?Gold:Facing[cut],(-85,54,47,0),(-71,52,46,0));
                    if(cut==2)Sew(cuff,Gold,(-66,51,45,0),(-59,51,44,0));
                    if(cut==4)cuff.Box(P(0,48,-78),22,5,20,Gold);
                }
                if(cut==3 || cut==6)
                    for(int n=0;n<3;n++)cuff.Ring(P(0,43+2*n,-64-13*n),5,0,4,Facing[cut],10);
                cuffs[cut]=MakeMesh(cuff);
            }
        }

        // The remote players use a single draw per glove baked from the first-person joints.
        Mesh RelaxedGlove(int i)
        {
            var root=gloves[i];
            var filters=root.GetComponentsInChildren<MeshFilter>();
            var parts=new CombineInstance[filters.Length];
            for(int k=0;k<parts.Length;k++)
            {
                parts[k].mesh=filters[k].sharedMesh;
                parts[k].transform=root.worldToLocalMatrix*filters[k].transform.localToWorldMatrix;
            }
            var mesh=new Mesh();
            mesh.CombineMeshes(parts);
            return mesh;
        }

        // One pose for remote avatars and the local hands. Use the replicated timer
        // so the wave and the two turns have the same phase on every client.
        readonly struct GesturePose
        {
            readonly int style;
            readonly float turn,weight,beat,pulse;
            public GesturePose(Guest g)
            {
                style=g.pose;
                float left=Mathf.Max(0,g.gesture),t=2-left;
                weight=Mathf.SmoothStep(0,1,Mathf.Min(left,t)/.18f);
                beat=Mathf.Sin(t*12);
                pulse=Mathf.Sin(t*Mathf.PI*3);
                turn=style==2?left*360:0;
            }

            public Quaternion Facing(float yaw)
            {
                float bend=style==1?24+4*pulse:style==5?13:0;
                float lean=style==6?-14:style==7?16*pulse:0;
                return Quaternion.Euler(weight*bend,yaw+turn,weight*lean);
            }
            public Vector3 Offset()
            {
                if(weight<=0)return Vector3.zero;
                float hop=style==4?.128f*Mathf.Abs(pulse):style==2?.064f*Mathf.Abs(beat):0;
                return Vector3.up*(weight*hop);
            }
            public float ArmWeight(int side)=>side>0 || (style!=0 && style!=5)?weight:0;

            public Quaternion Shoulder(int side)
            {
                switch(style)
                {
                    case 1:return Quaternion.Euler(-64,0,side*14);
                    case 2:return Quaternion.Euler(0,0,(side>0?128:-115)+beat*23);
                    case 3:return Quaternion.Euler(-83,0,side*(6+10*beat));
                    case 4:return Quaternion.Euler(0,0,side*(143+10*pulse));
                    case 5:return Quaternion.Euler(-129,0,-14);
                    case 6:return side>0?Quaternion.Euler(16,0,118):Quaternion.Euler(-122,0,16);
                    case 7:return Quaternion.Euler(0,0,side*(88+7*beat));
                    default:return Quaternion.Euler(38,0,129+beat*7);
                }
            }

            public Quaternion Wrist(int side)
            {
                Quaternion palm;
                switch(style)
                {
                    case 0:palm=Quaternion.AngleAxis(-beat*26,Vector3.forward)*Quaternion.Euler(-64,0,0);break;
                    case 1:palm=Quaternion.Euler(48,side*7,0);break;
                    case 3:palm=Quaternion.Euler(-19,-side*(48-25*beat),-side*90);break;
                    case 5:palm=Quaternion.Euler(-43,-26,15);break;
                    case 6:palm=side>0?Quaternion.Euler(-26,90,0):Quaternion.Euler(-24,43,-30);break;
                    case 7:palm=Quaternion.Euler(0,side*90,0);break;
                    default:return RestWrist(side);
                }
                return Quaternion.Inverse(Shoulder(side))*palm;
            }
        }

        static Quaternion RestWrist(int side)=>Quaternion.Euler(72,0,-side*48);
        static Vector3 WristOffset(Quaternion wrist)=>Vector3.down*.242f+wrist*Vector3.forward*.25f;

        void PoseArm(Transform shoulder,int side,float step,GesturePose pose)
        {
            var rest=Quaternion.Euler(step*28*side,0,side*9);
            float amount=pose.ArmWeight(side);
            shoulder.localRotation=amount>0?Quaternion.Slerp(rest,pose.Shoulder(side),amount):rest;
            var wrist=shoulder.GetChild(0);
            wrist.localRotation=amount>0?Quaternion.Slerp(RestWrist(side),pose.Wrist(side),amount):RestWrist(side);
            wrist.localPosition=WristOffset(wrist.localRotation);
        }

        static void AlignSleeve(Transform shoulder,Transform hand)
        {
            var elbow=hand.localPosition-hand.localRotation*Vector3.forward*(218*hand.localScale.z);
            Vector3 reach=elbow-shoulder.localPosition;
            shoulder.localRotation=Quaternion.FromToRotation(Vector3.down,reach);
            shoulder.localScale=new Vector3(1,reach.magnitude/.25f,1);
        }

        void BuildArm(int id,int i)
        {
            int side=i*2-1,n=id*2+i;
            var shoulder=MeshObject("Shoulder",upperSleeves[0],actors[id]);
            shoulder.localPosition=new Vector3(side*.291f,1.03f,0);
            shoulder.localRotation=Quaternion.Euler(0,0,side*9);
            if(i==0)leftArms[id]=shoulder;else arms[id]=shoulder;
            armFabric[n]=shoulder.GetComponent<MeshFilter>();
            var wrist=MeshObject("Glove",relaxedHands[i],shoulder);
            wrist.localScale=Vector3.one*.00116f;
            wrist.localRotation=RestWrist(side);
            wrist.localPosition=WristOffset(wrist.localRotation);
            forearmFabric[n]=MeshObject("Cuff",cuffs[0],wrist).GetComponent<MeshFilter>();
        }

        void DressArms(int id,int cut)
        {
            for(int n=id*2;n<id*2+2;n++)
            {
                if(armFabric[n].sharedMesh==upperSleeves[cut])continue;
                armFabric[n].sharedMesh=upperSleeves[cut];
                forearmFabric[n].sharedMesh=cuffs[cut];
            }
        }

        void BuildHands()
        {
            BuildSleeves();
            hands=new GameObject("First person").transform;
            hands.SetParent(cam.transform,false);
            float[] lengths={78,84,77,62,62};
            for(int i=0;i<2;i++)
            {
                float side=i*2-1;
                var h=new Hall();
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
                    root.localRotation=thumb?Quaternion.Euler(6,-side*48,side*28):
                        Quaternion.Euler(14+j*4,side*(j-1.5f)*5,0);
                    tip.localRotation=thumb?Quaternion.Euler(10,side*19,0):Quaternion.Euler(24+4*j,0,0);
                }
                relaxedHands[i]=RelaxedGlove(i);
                firstPersonSleeves[i]=MeshObject("Upper sleeve",upperSleeves[0],hands).GetComponent<MeshFilter>();
                firstPersonSleeves[i].gameObject.SetActive(false);
                wristFabric[i]=MeshObject("Cuff",cuffs[0],gloves[i]).GetComponent<MeshFilter>();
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
            int look=watch>=0 && game.team[watch]!=null?game.team[watch].outfit:PreviewLook;
            int cut=Orbit.WornStyle(look,Orbit.SuitCategory);
            if(currentCut!=cut)
            {
                currentCut=cut;
                foreach(var fabric in wristFabric)fabric.sharedMesh=cuffs[cut];
                foreach(var sleeve in firstPersonSleeves)sleeve.sharedMesh=upperSleeves[cut];
            }
            float unit=Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)/.7f;
            bool fitting=game.AtShop(Me) && watch<0;
            fittingBlend=Mathf.MoveTowards(fittingBlend,fitting?1:0,Time.deltaTime*4);
            stride+=Time.deltaTime*speed*9;
            tableBlend=Mathf.MoveTowards(tableBlend,focused?1:0,Time.deltaTime*6);
            var pose=!focused && watch<0 && game.phase==1?new GesturePose(Me):default;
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
                rest+=new Vector3(s*.094f*unit*Mathf.Min(1,cam.aspect/1.78f),-.102f*unit,.206f)*fittingBlend;
                glove.localRotation=Quaternion.Euler(-36-12*fittingBlend+5*swing-9*press+breath,
                    -s*(5+14*press+23*fittingBlend),s*(29-24*press+14*fittingBlend));
                for(int j=0;j<5;j++)
                {
                    float bend=j==0?-press*12:press*30;
                    digitsRig[i,j].localRotation=j==4?Quaternion.Euler(6,-s*(48-press*18),s*28):
                        Quaternion.Euler(7+j*3+breath*2+bend,s*(j-1.5f)*(8-4*press),0);
                    tipsRig[i,j].localRotation=j==4?Quaternion.Euler(10,s*19,0):
                        Quaternion.Euler(13+j*3+bend+speed*4,0,0);
                }
                glove.localPosition=rest;
                int side=i*2-1;
                float amount=pose.ArmWeight(side);
                var sleeveRoot=firstPersonSleeves[i].transform;
                if(sleeveRoot.gameObject.activeSelf!=(amount>0))sleeveRoot.gameObject.SetActive(amount>0);
                if(amount>0)
                {
                    var shoulder=i==0?leftArms[seat]:arms[seat];
                    var lift=pose.Shoulder(side);
                    var wrist=pose.Wrist(side);
                    var facing=pose.Facing(yaw);
                    var feet=District+new Vector3(Me.x,Me.height,Me.z)+pose.Offset();
                    var raised=feet+facing*(shoulder.localPosition+lift*WristOffset(wrist));
                    glove.position=Vector3.Lerp(glove.position,raised,amount);
                    glove.rotation=Quaternion.Slerp(glove.rotation,facing*lift*wrist,amount);
                    glove.localScale=Vector3.Lerp(glove.localScale,Vector3.one*.00116f,amount);
                    sleeveRoot.position=feet+facing*shoulder.localPosition;
                    AlignSleeve(sleeveRoot,glove);
                }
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
