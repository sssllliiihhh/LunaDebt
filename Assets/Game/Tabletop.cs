#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
namespace Luna
{
    public partial class Club
    {
        const int PlayKey=50, ClearKey=51, Green=0x198962;
        sealed class PadKey
        {
            public Transform obj,chip;
            public Vector3 rest;
            public int action;
            public float width, height;
        }
        readonly List<PadKey>[] pads=System.Array.ConvertAll(Orbit.X,_=>new List<PadKey>());
        readonly int[] draft=new int[Orbit.Fields];
        int draftId=-1,total,runner;
        float keyRelease;
        PadKey downKey;
        string prompt="";
        float promptUntil;

        void BuildPads()
        {
            for(int id=0;id<pads.Length;id++)
            {
                int kind=Orbit.Kind(id);
                void Add(int action,string name,float x,float y,float z,float w,float h,int col,float size,float tilt=90)
                {
                    var body=new Hall();
                    body.Box(V.Zero,w-.008f,h-.008f,.052f,0x23131a);
                    body.Box(P(0,0,-.033f),w-.021f,h-.022f,.041f,col);
                    var tr=MeshObject(name,body);
                    tr.position=Centre(id)+new Vector3(x,y,z);
                    tr.rotation=Quaternion.Euler(tilt,0,0);
                    Inscription(tr,name,new Vector3(0,0,-.057f),size,0xfff3dc);
                    var key=new PadKey{obj=tr,rest=tr.position,action=action,width=w,height=h};
                    pads[id].Add(key);
                }
                if(kind==0)
                {
                    var tray=new Hall();
                    tray.Box(V.Zero,3.59f,.12f,1.48f,0xa56727);
                    tray.Box(P(0,.07f,0),3.52f,.038f,1.42f,0x0d4937);
                    MeshObject("Roulette layout",tray).position=Centre(id)+new Vector3(0,.11f,-1.65f);
                    for(int j=0;j<3;j++)
                        Add(43+j,(j*12+1)+" – "+(j*12+12),-.717f+j*.717f,.229f,-1.12f,.717f,.215f,Green,.132f);
                    Add(2,"0",-1.56f,.229f,-1.59f,.26f,.708f,Green,.17f);
                    for(int n=1;n<=36;n++)
                        Add(n+2,n.ToString(),-1.30f+((n-1)/3)*.26f,.229f,-1.83f+(n-1)%3*.24f,.26f,.24f,Orbit.Red(n)?0xc02642:Ink,.14f);
                    string[] names={"1–18","ЧЁТ","КРАСН.","ЧЁРН.","НЕЧЁТ","19–36"};
                    int[] codes={41,39,0,1,40,42};
                    for(int i=0;i<6;i++)
                        Add(codes[i],names[i],-1.30f+i*.52f,.229f,-2.11f,.52f,.29f,i==2?0xc02642:i==3?Ink:0x365454,.105f);
                    Add(PlayKey,"ПУСК",1.372f,.23f,-1.12f,.575f,.29f,Green,.135f);
                    Add(ClearKey,"СБРОС",-1.372f,.23f,-1.12f,.575f,.29f,0x983144,.114f);
                }
                if(kind==1)
                {
                    Add(3,"×2",-.96f,.065f,-1.02f,.51f,.34f,0x593994,.158f);
                    Add(2,"ХВАТИТ",-.337f,.065f,-1.02f,.72f,.34f,0xa76b19,.138f);
                    Add(1,"ЕЩЁ",.314f,.065f,-1.02f,.557f,.34f,0xad273e,.15f);
                    Add(0,"РАЗДАТЬ",.974f,.065f,-1.02f,.75f,.34f,Green,.127f);
                }
                if(kind==2)Add(0,"КРУТИТЬ",0,.053f,-.899f,1.02f,.232f,Green,.15f,24);
                if(kind==3)
                {
                    string[] names={"< 7","7","> 7","ДУБЛЬ"};
                    for(int i=0;i<4;i++)Add(i==1?2:i==2?1:i,names[i],(i-1.5f)*.434f,.056f,-.736f,.43f,.28f,i==1?Green:0x8b2746,i==3?.102f:.15f);
                }
                if(kind==5)Add(0,"ПУСК",0,.91f,-.185f,.54f,.32f,Green,.147f,0);
                if(kind==6)
                {
                    for(int i=0;i<4;i++)Add(i,"№ "+(i+1),(i-1.5f)*.68f,.045f,-1.22f,.674f,.31f,Shade(lanes[i],.74f),.167f);
                    Add(PlayKey,"СТАРТ",0,.055f,-1.57f,1.43f,.322f,Green,.172f);
                }
            }
        }
        void ClearDraft(int id)
        {
            draftId=id;total=0;System.Array.Clear(draft,0,draft.Length);
        }
        void PlaceChip(PadKey key,bool show)
        {
            if(show && key.chip==null)
            {
                var token=new Hall();
                token.Ring(V.Zero,.066f,0,.045f,Gold,16,Ice);
                token.Ring(U*.046f,.054f,0,.012f,0x385aa6,16);
                token.Ring(U*.059f,.035f,.025f,0,Ice,16);
                key.chip=MeshObject("Chip",token);
                key.chip.position=key.rest+new Vector3(key.width*.36f,.057f,-.043f);
            }
            if(key.chip!=null && key.chip.gameObject.activeSelf!=show)key.chip.gameObject.SetActive(show);
        }
        void UpdatePads(int near,bool focused)
        {
            if(downKey!=null && Time.time>=keyRelease)
            {
                downKey.obj.position=downKey.rest;
                downKey=null;
            }
            if(!focused || near!=draftId || (near>=0 && game.tables[near].Busy))
                if(total>0)ClearDraft(-1);
            for(int id=0;id<pads.Length;id++)
            {
                int kind=Orbit.Kind(id);
                if(kind!=0 && kind!=6)continue;
                var play=game.tables[id];
                foreach(var k in pads[id])
                {
                    if(k.action>=Orbit.Fields)continue;
                    bool selected=kind==6 ? (play.owner>=0 && (play.Busy || !focused || near!=id)?play.b:runner)==k.action :
                        play.Moving && play.chips!=null ? play.chips[k.action]>0 : id==draftId && draft[k.action]>0;
                    PlaceChip(k,selected);
                }
            }
        }
        PadKey FindPad(int id,Ray ray)
        {
            foreach(var k in pads[id])
            {
                var tr=k.obj;
                if(!new Plane(tr.forward,tr.position-tr.forward*.053f).Raycast(ray,out float distance))continue;
                Vector3 p=tr.InverseTransformPoint(ray.GetPoint(distance));
                if(Mathf.Abs(p.x)<k.width/2 && Mathf.Abs(p.y)<k.height/2)return k;
            }
            return null;
        }
        void Hint(string message){prompt=message;promptUntil=Time.time+1.65f;}
        void PressPad(int id,PadKey k)
        {
            if(downKey!=null)downKey.obj.position=downKey.rest;
            downKey=k;keyRelease=Time.time+.135f;
            k.obj.position=k.rest+k.obj.forward*.026f;
            AudioSource.PlayClipAtPoint(click,k.obj.position,.7f);
            handTap=Time.time;
            int f=k.action,kind=Orbit.Kind(id);
            if(Me.stake>0)
            {
                if(id!=Me.table){Hint("Вернитесь к раздаче");return;}
                if(f==0){Hint("Ещё карту или хватит?");return;}
                if(f==3 && (game.level<3 || Me.cards.Length!=2 || game.bank<Me.stake)){Hint("Удвоение с 3 этажа при двух картах");return;}
                Act(f);return;
            }
            if(game.tables[id].Busy)return;
            if(kind==0)
            {
                if(draftId!=id || f==ClearKey)ClearDraft(id);
                if(f==ClearKey)return;
                if(f==PlayKey)
                {
                    if(total==0){Hint("Поставьте фишки на поле");return;}
                    if(total>game.bank){Hint("В банке не хватает фишек");return;}
                    if(wire==null)game.Action(seat,0,0,draft);
                    else
                    {
                        var data=new byte[draft.Length*4];
                        System.Buffer.BlockCopy(draft,0,data,0,data.Length);
                        wire.Send(7,data);
                    }
                    ClearDraft(-1);
                    return;
                }
                if(stake<game.MinBet(id) || stake+total>Mathf.Min(game.MaxBet(id),game.bank))
                {Hint("Проверьте сумму и лимит стола");return;}
                draft[f]+=stake;total+=stake;return;
            }
            if(kind==6 && f!=PlayKey){runner=f;return;}
            if(kind==1 && f!=0){Hint("Сначала нажмите «Раздать»");return;}
            if(kind==3 && f==3 && game.level<2){Hint("Дубль откроется на втором этаже");return;}
            if(stake<game.MinBet(id) || stake>Mathf.Min(game.MaxBet(id),game.bank)){Hint("Проверьте ставку");return;}
            Act(kind==6?runner:f);
        }
    }
}
#endif
