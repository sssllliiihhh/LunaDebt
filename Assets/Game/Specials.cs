#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;
using V=System.Numerics.Vector3;

namespace Luna
{
    public partial class Club
    {
        static readonly string[] rules={"Туз старший   •   Восьмёрка — возврат","Выберите сторону монеты   ×2","Найдите шар   ×3","Три одинаковых — проигрыш","Старшая карта   •   Ничья — возврат"};
        readonly Transform[] stations=new Transform[5],covers=new Transform[5];
        readonly Transform[,] pieces=new Transform[5,4];
        void BuildSpecials()
        {
            for(int j=0;j<5;j++)
            {
                int id=20+j;
                var h=new Hall();
                h.Ring(V.Zero,1.48f,0,.12f,Gold,40);
                h.Ring(U*.12f,1.39f,0,.88f,0x2b1732,24,0x421c37);
                h.Ring(U*1.0f,1.45f,0,.063f,Gold,40);
                h.Ring(U*1.063f,1.39f,0,.017f,0x0d5850,40);
                h.Ring(U*1.081f,1.29f,1.27f,.002f,Mint,40);
                h.Box(P(0,1.36f,1.09f),2.07f,.48f,.081f,Ink);
                h.Box(P(0,1.62f,1.09f),2.08f,.035f,.09f,Gold);
                var root=stations[j]=MeshObject("Club "+Orbit.Names[7+j],h);
                root.position=Centre(id)-Vector3.up*1.09f;
                Inscription(root,Orbit.Names[7+j],new Vector3(0,1.37f,1.04f),.204f,Gold);
                foreach(var padKey in pads[id])padKey.obj.SetParent(root,true);
                h=new Hall();
                h.Ring(V.Zero,1.28f,0,.155f,Gold,24);
                h.Ring(U*.16f,1.08f,0,1.07f,Ink,16,0x341c2e);
                h.Ring(U*1.23f,1.11f,0,.06f,Gold,24);
                h.Halo(U*1.94f,.63f,.06f,Gold,8);
                h.Box(P(0,1.92f,0),1,.39f,.085f,Ink);
                var plinth=covers[j]=MeshObject("Floor display",h);
                plinth.position=root.position;
                Inscription(plinth,"ЭТАЖ "+(j+2),new Vector3(0,1.92f,-.048f),.171f,Gold);
                int count=new[]{1,1,4,3,2}[j];
                for(int k=0;k<count;k++)
                {
                    h=new Hall();
                    if(j==0 || j==4)h=Props.Card('?',0);
                    if(j==1)
                    {
                        h.Ring(-U*.032f,.34f,0,.064f,Gold,32,0xd39a43);
                        for(int s=-1;s<=1;s+=2)h.Ring(U*(s*.034f),.294f,0,.001f,s==1?0x92384d:0x254676,32);
                    }
                    if(j==2)
                    {
                        if(k==3)h.Ring(V.Zero,.091f,0,.14f,Mint,12);
                        else
                        {
                            h.Ring(V.Zero,.214f,0,.39f,k==0?0xaf2545:k==1?0x2c4989:0x168662,20);
                            h.Ring(U*.38f,.22f,0,.044f,Gold,20);
                            h.Ring(V.Zero,.23f,0,.04f,Gold,20);
                        }
                    }
                    if(j==3)h=Props.Die();
                    var piece=pieces[j,k]=MeshObject("Piece",h,root);
                    if(j==1)
                    {
                        Inscription(piece,"ОРЁЛ",Vector3.up*.039f,.144f,0xffe69e,90);
                        Inscription(piece,"РЕШКА",Vector3.down*.039f,.132f,0xffe69e,-90);
                    }
                }
            }
        }
        bool SetSpecial(int id)
        {
            bool open=game.Available(id);
            int i=id-20;
            if(stations[i].gameObject.activeSelf!=open)stations[i].gameObject.SetActive(open);
            if(covers[i].gameObject.activeSelf==open)covers[i].gameObject.SetActive(!open);
            return open;
        }
        void PlaySpecial(int id,Play p,float time)
        {
            int j=id-20;
            bool idle=p.owner<0;
            float u=idle?1:Mathf.Clamp01(time/p.duration);
            float arc=Mathf.Sin(u*Mathf.PI);
            if(j==0 || j==4)
            {
                for(int k=0;k<(j==0?1:2);k++)
                {
                    var tr=pieces[j,k];
                    float f=Mathf.SmoothStep(0,1,(u-k*.17f)*1.33f);
                    tr.GetComponent<MeshFilter>().sharedMesh=Art(idle?'?':Orbit.Ranks[k==0?p.a:p.b],k==0?0:3);
                    tr.localScale=Vector3.one*1.67f;
                    tr.localPosition=new Vector3(j==0?0:k==0?-.43f:.43f,1.11f+.46f*Mathf.Sin(f*Mathf.PI),.1f);
                    tr.localRotation=Quaternion.Euler(0,0,180*(1-f));
                }
            }
            if(j==1)
            {
                pieces[j,0].localPosition=new Vector3(0,1.13f+.77f*arc,0);
                pieces[j,0].localRotation=Quaternion.Euler(180*p.a+1440*(1-u),0,0);
            }
            if(j==2)
            {
                float reveal=Mathf.SmoothStep(0,1,(u-.73f)/.27f);
                for(int i=0;i<3;i++)
                {
                    float swirl=2*Mathf.PI*Mathf.Min(1,u/.72f);
                    pieces[j,i].localPosition=new Vector3((i-1)*.71f*Mathf.Cos(swirl),
                        1.09f+(!idle && i==p.a?reveal*.49f:0),.1f+(i-1)*.65f*Mathf.Sin(swirl));
                }
                pieces[j,3].gameObject.SetActive(!idle && reveal>.1f);
                pieces[j,3].localPosition=new Vector3((p.a-1)*.71f,1.1f,.10f);
            }
            if(j==3)
                for(int k=0;k<3;k++)
                {
                    int n=idle?2+k:k==0?p.a:k==1?p.b:p.c;
                    var tr=pieces[j,k];
                    float bounce=Mathf.Abs(Mathf.Sin(u*Mathf.PI*3))*(1-u);
                    tr.localPosition=new Vector3((k-1)*.54f,1.255f+bounce*.64f,.1f+arc*.13f);
                    tr.localRotation=Quaternion.Euler(1080*(1-u),k*13,720*(1-u))*Quaternion.FromToRotation(To(Props.Normals[n-1]),Vector3.up);
                }
        }
    }
}
#endif
