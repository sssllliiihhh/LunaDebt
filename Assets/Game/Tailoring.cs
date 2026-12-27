#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;
using V=System.Numerics.Vector3;

namespace Luna
{
    public partial class Club
    {
        // A cut has its own outer fabric, sleeve and facing. Zero is the house outfit.
        static readonly int[] Cloth={0x76324b,0x237673,0x31416b,0x99503b,0xbc925d,0x444279,0xece3ce};
        static readonly int[] Sleeve={0x76324b,0xffe3bc,0x31416b,0x99503b,0xbc925d,0x444279,0xece3ce};
        static readonly int[] Facing={0x351e38,0x133e49,0xcb4743,0x603045,0x724447,0x262541,0x201c34};
        const int Pearl=0xffefce, Slacks=0x37344e;

        // Octagonal sections with a broad, flat front for the lapels and shirt.
        static void Cut(Hall h,int color,params (float y,float width,float depth)[] sections)
        {
            V Corner(int row,int k)
            {
                var s=sections[row];
                int i=k&7;
                return P((i==0 || i==3 || i==4 || i==7?.72f:1)*(i<4?1:-1)*s.width,s.y,
                    (i==1 || i==2 || i==5 || i==6?.66f:1)*(i<2 || i>5?1:-1)*s.depth);
            }
            for(int i=0;i<8;i++)
            {
                float light=i==7?1:i==0?.87f:i==6?1.09f:i<4?.66f:.77f;
                int last=sections.Length-1;
                h.Tri(U*sections[0].y,Corner(0,i),Corner(0,i+1),Shade(color,.48f));
                h.Tri(U*sections[last].y,Corner(last,i),Corner(last,i+1),Shade(color,1.17f));
                for(int j=1;j<=last;j++)
                {
                    float slope=(sections[j-1].depth-sections[j].depth)/(sections[j].y-sections[j-1].y);
                    h.Quad(Corner(j-1,i),Corner(j-1,i+1),Corner(j,i+1),Corner(j,i),
                        Shade(color,light+Mathf.Clamp(slope,-.24f,.24f)));
                }
            }
        }

        static void Shell(Hall h,int color)
        {
            Cut(h,color,(1.164f,.282f,.23f),(1.214f,.357f,.304f),(1.653f,.357f,.304f),
                (1.712f,.314f,.274f),(1.742f,.269f,.23f));
        }

        static void Faceplate(Hall h)
        {
            void Pane(float w,float height,float radius,float z,int color)
            {
                int start=h.faces.Count;
                h.Cap(w,height,radius,-z,.038f,color);
                V Place(V v)=>P(v.X,v.Y+1.454f,-v.Z);
                for(int i=start;i<h.faces.Count;i++)
                {
                    var f=h.faces[i];
                    f.a=Place(f.a);f.b=Place(f.b);f.c=Place(f.c);
                    h.faces[i]=f;
                }
            }
            Pane(.652f,.417f,.099f,.331f,0x392339);
            Pane(.614f,.379f,.086f,.352f,0x17162e);
            for(int s=-1;s<=1;s+=2)
            {
                h.Box(P(.358f*s,1.454f,-.018f),.076f,.22f,.211f,0x31223c);
                h.Box(P(.398f*s,1.454f,-.018f),.017f,.124f,.115f,Gold);
                float x=s*.127f;
                h.Quad(P(x-.026f,1.469f,.361f),P(x+.026f,1.469f,.361f),
                    P(x+.026f,1.547f,.361f),P(x-.026f,1.547f,.361f),Ice);
                foreach(float y in new[]{1.469f,1.547f})h.Halo(P(x,y,.362f),.026f,.026f,Ice,12);
                h.Box(P(s*.201f,1.408f,.356f),.046f,.012f,.009f,Rose);
            }
            h.Quad(P(-.25f,1.591f,.354f),P(-.19f,1.622f,.354f),P(.095f,1.622f,.354f),P(-.106f,1.591f,.354f),0x383352);
        }

        static void Jacket(Hall h,int cut)
        {
            int cloth=Cloth[cut],trim=Facing[cut];
            bool longCoat=cut==4, bomber=cut==5, military=cut==2;
            float hem=longCoat?.378f:cut==3 || cut==6?.527f:.597f;
            Cut(h,cloth,(hem,longCoat?.276f:.226f,longCoat?.197f:.164f),
                (.724f,bomber?.24f:.203f,.149f),(.986f,.263f,.185f),
                (1.072f,.277f,.185f),(1.118f,.215f,.16f),(1.147f,.134f,.132f));
            if(bomber || military)
            {
                Cut(h,trim,(1.092f,.17f,.162f),(1.16f,.158f,.147f));
                if(bomber)
                {
                    Cut(h,trim,(.573f,.223f,.163f),(.628f,.232f,.166f));
                    h.Box(P(0,.863f,.188f),.012f,.49f,.009f,Gold);
                    h.Box(P(0,1.037f,.201f),.025f,.056f,.012f,Gold);
                    h.Halo(P(-.127f,.98f,.194f),.052f,.014f,Mint,16);
                    h.Tri(P(-.151f,1,.195f),P(-.103f,1,.195f),P(-.127f,.951f,.195f),Gold);
                }
                else
                {
                    for(int i=0;i<3;i++)h.Box(P(0,.832f+.092f*i,.19f),.209f,.013f,.012f,Gold);
                }
            }
            else
            {
                float point=cut==1?.769f:.825f;
                h.Tri(P(-.132f,1.119f,.189f),P(0,point,.189f),P(.132f,1.119f,.189f),Pearl);
                for(int s=-1;s<=1;s+=2)
                {
                    h.Quad(P(s*.087f,1.126f,.193f),P(s*.187f,1.073f,.193f),
                        P(s*.133f,1.013f,.193f),P(0,point,.193f),trim);
                    h.Tri(P(s*.101f,1.025f,.195f),P(s*.18f,.998f,.195f),P(0,point-.042f,.195f),Shade(trim,1.23f));
                    h.Tri(P(s*.087f,1.124f,.197f),P(s*.055f,1.043f,.197f),P(0,1.095f,.197f),0xfffaf1);
                }
                h.Tri(P(-.18f,.92f,.197f),P(-.135f,.969f,.197f),P(-.088f,.92f,.197f),cut==6?Rose:Mint);
                h.Box(P(-.133f,.916f,.193f),.097f,.018f,.018f,trim);
            }
            for(int s=-1;s<=1;s+=2)
            {
                if(military)h.Box(P(s*.229f,1.109f,0),.117f,.041f,.278f,Gold);
                if(longCoat || military)
                    for(int k=0;k<3;k++)h.Halo(P(s*.093f,(military?.832f:.594f)+k*.092f,.202f),.018f,.018f,Gold,10);
                if(cut==3 || longCoat || bomber)
                    h.Quad(P(s*.096f,.679f,.178f),P(s*.181f,.732f,.178f),P(s*.181f,.757f,.178f),P(s*.096f,.704f,.178f),trim);
            }
            if(longCoat)
            {
                Cut(h,trim,(.704f,.217f,.171f),(.752f,.219f,.165f));
                h.Box(P(0,.728f,.179f),.086f,.056f,.018f,Gold);
            }
            else if(!bomber && !military)
                for(int j=0;j<3;j++)h.Halo(P(0,.652f+.068f*j,.178f),.015f,.015f,Gold,10);
        }

        void BuildGuest(int id)
        {
            var h=new Hall();
            h.Ring(U*.016f,.354f,0,0,Ink,20);
            Faceplate(h);
            Cut(h,0x28223c,(1.113f,.117f,.095f),(1.191f,.121f,.118f));
            Cut(h,Slacks,(.533f,.211f,.137f),(.675f,.2f,.141f));
            actors[id]=MeshObject(calls[id],h);
            BuildMouth(id);
            BuildWardrobe(id);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                var foot=new Hall();
                Cut(foot,Slacks,(-.52f,.077f,.091f),(-.32f,.087f,.089f),(-.08f,.108f,.117f),(.008f,.104f,.116f));
                foot.Box(P(0,-.573f,.046f),.188f,.053f,.304f,Ink);
                foot.Box(P(0,-.516f,.038f),.181f,.078f,.283f,0x48344b);
                foot.Box(P(0,-.468f,.127f),.091f,.017f,.048f,Gold);
                var leg=boots[id*2+i]=MeshObject("Loafer",foot,actors[id]);
                leg.localPosition=new Vector3(side*.113f,.608f,0);
                BuildArm(id,i);
            }
            actors[id].gameObject.SetActive(false);
        }
    }
}
#endif
