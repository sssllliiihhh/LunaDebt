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

        TextMesh barLabel;
        Transform barMeter;
        int lastSeconds=-1,lastTips;
        void BuildPads()
        {
            for(int id=0;id<pads.Length;id++)
            {
                int kind=Orbit.Kind(id);
                void Add(int action,string name,float x,float y,float z,float w,float h,int col,float size,float tilt=90)
                {
                    var body=new Hall();
                    if(kind==0 && action<PlayKey)
                    {
                        body.Box(V.Zero,w-.008f,h-.008f,.052f,0x23131a);
                        body.Box(P(0,0,-.033f),w-.021f,h-.022f,.041f,col);
                    }
                    else
                    {
                        float r=h*.32f;
                        body.Cap(w-.008f,h-.008f,r,-.017f,.049f,0x101123);
                        body.Cap(w-.025f,h-.025f,r*.94f,-.023f,.006f,0xeabf77);
                        body.Cap(w-.043f,h-.043f,r*.84f,-.03f,.007f,0x19172b);
                        body.Cap(w-.066f,h-.063f,r*.72f,-.048f,.018f,Shade(col,1.42f));
                        body.Cap(w-.074f,h-.074f,r*.68f,-.053f,.005f,col);
                    }
                    var tr=MeshObject(name,body);
                    tr.position=Centre(id)+new Vector3(x,y,z);
                    tr.rotation=Quaternion.Euler(tilt,0,0);
                    var label=Inscription(tr,name,new Vector3(0,0,-.057f),size,col==Mint?0x08292c:0xfff3dc);
                    if(kind==4)barLabel=label;
                    var key=new PadKey{obj=tr,rest=tr.position,action=action,width=w,height=h};
                    pads[id].Add(key);
                }
                if(kind==0)
                {
                    var tray=new Hall();
                    tray.Box(V.Zero,3.59f,.12f,1.48f,0xa56727);
                    tray.Box(P(0,.07f,0),3.52f,.038f,1.42f,0x0d4937);
                    MeshObject("Roulette layout",tray,tableRoots[id]).position=Centre(id)+new Vector3(0,.11f,-1.65f);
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
                    Add(3,"×2",-.96f,.065f,-1.02f,.51f,.34f,0x554680,.158f);
                    Add(2,"ХВАТИТ",-.337f,.065f,-1.02f,.72f,.34f,0x945825,.138f);
                    Add(1,"ЕЩЁ",.314f,.065f,-1.02f,.557f,.34f,0x933453,.15f);
                    Add(0,"РАЗДАТЬ",.974f,.065f,-1.02f,.75f,.34f,Green,.127f);
                }
                if(kind==2)
                {
                    Add(0,"КРУТИТЬ",0,-.045f,-.92f,.97f,.256f,Mint,.114f,12);
                    Add(52,"−",-.643f,-.045f,-.92f,.284f,.256f,0x37365a,.135f,12);
                    Add(53,"+",.643f,-.045f,-.92f,.284f,.256f,0x37365a,.135f,12);
                }
                if(kind==4)
                {
                    var plaque=new Hall();
                    plaque.Cap(1.16f,.32f,.075f,0,.06f,Gold);
                    plaque.Cap(1.14f,.30f,.065f,-.009f,.01f,0x20162c);
                    var sign=MeshObject("Tip counter",plaque);
                    sign.position=Centre(id)+new Vector3(0,.56f,.32f);
                    Inscription(sign,"ЧАЕВЫЕ",new Vector3(0,.04f,-.018f),.13f,Gold);
                    var meter=new Hall();
                    meter.Box(P(.445f,0,0),.89f,.025f,.01f,Mint);
                    barMeter=MeshObject("Tips ready",meter,sign);
                    barMeter.localPosition=new Vector3(-.445f,-.078f,-.022f);
                    Add(0,"ЗАБРАТЬ",0,.005f,-.72f,1.03f,.283f,Mint,.106f,25);
                }
                if(kind==3)
                {
                    Add(4,"УЛИЧНЫЕ КОСТИ",0,.056f,-.382f,1.48f,.22f,Green,.099f);
                    string[] names={"< 7","7","> 7","ДУБЛЬ"};
                    for(int i=0;i<4;i++)Add(i==1?2:i==2?1:i,names[i],(i-1.5f)*.434f,.056f,-.736f,.43f,.28f,i==1?Green:0x822744,i==3?.102f:.15f);
                }
                if(Orbit.IsBoard(kind))continue;
                if(kind>=Orbit.Plinko)
                {
                    bool drop=kind==Orbit.Plinko;
                    Add(0,drop?"ОБЫЧНЫЙ":"ЗАПУСК",-.69f,-.28f,-.25f,1.31f,.37f,drop?0x3157ac:0xaa354f,.155f,0);
                    Add(1,drop?"РИСК":"ЗАБРАТЬ",.69f,-.28f,-.25f,1.31f,.37f,drop?0xb32c59:Green,.155f,0);
                }
                else if(kind>=7)
                {
                    string[][] labels={new[]{"НИЖЕ","ВЫШЕ"},new[]{"ОРЁЛ","РЕШКА"},new[]{"№ 1","№ 2","№ 3"},new[]{"4 – 10","11 – 17"},new[]{"ЛЕВАЯ","ПРАВАЯ"}};
                    var names=labels[kind-7];
                    for(int k=0;k<names.Length;k++)
                        Add(k,names[k],(k-(names.Length-1)*.5f)*.72f,.052f,-.77f,.70f,.34f,k==0?0xa72246:k==1?0x3157ac:Green,.117f);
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
                key.chip=MeshObject("Chip",token,key.obj.parent);
                key.chip.position=key.rest+new Vector3(key.width*.36f,.057f,-.043f);
            }
            if(key.chip!=null && key.chip.gameObject.activeSelf!=show)key.chip.gameObject.SetActive(show);
        }
        void UpdatePads(int near,bool focused)
        {
            int seconds=Mathf.Max(0,Mathf.CeilToInt(game.charge));
            int tips=game.BarTips;
            if(game.flux==1)tips+=tips/2;
            if(seconds!=lastSeconds || tips!=lastTips)
            {
                lastSeconds=seconds;lastTips=tips;
                barLabel.text=seconds>0?"ЧЕРЕЗ  "+seconds+" С":"ЗАБРАТЬ   +"+tips;
            }
            barMeter.localScale=new Vector3(1-Mathf.Clamp01(game.charge/22),1,1);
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
                if(!game.Available(id) || (kind!=0 && kind!=6))continue;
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
            Reach(k.rest-k.obj.forward*.053f);
            int f=k.action,kind=Orbit.Kind(id);
            if(Me.stake>0)
            {
                if(id!=Me.table){Hint("Вернитесь к раздаче");return;}
                if(kind==3){if(f==4)Act(4);return;}
                if(kind==Orbit.Crash){if(f==1)Act(1);return;}
                if(f==0){Hint("Ещё карту или хватит?");return;}
                if(f==3 && game.tables[id].free){Hint("Фрибет нельзя удвоить");return;}
                if(f==3 && (game.level<3 || Me.cards.Length!=2 || game.Funds(Me)<Me.stake)){Hint("Удвоение с 3 этажа при двух картах");return;}
                Act(f);return;
            }
            if(kind==4)
            {
                if(game.charge<=0)Act(0);
                return;
            }
            if(kind==2 && f>=52)
            {
                int step=game.MinBet(id);
                stake=Mathf.Clamp(stake+(f==52?-step:step),step,Mathf.Max(step,Mathf.Min(game.MaxBet(id),game.Funds(Me))));
                fresh=true;
                return;
            }
            if(kind==Orbit.Plinko)
            {
                if(!game.tables[id].CanDrop(seat))return;
            }
            else if(game.tables[id].Busy)return;
            if(kind==0)
            {
                if(draftId!=id || f==ClearKey)ClearDraft(id);
                if(f==ClearKey)return;
                if(f==PlayKey)
                {
                    if(total==0){Hint("Поставьте фишки на поле");return;}
                    if(total>game.Funds(Me)){Hint("В банке не хватает фишек");return;}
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
                if(stake<game.MinBet(id) || stake+total>Mathf.Min(game.MaxBet(id),game.Funds(Me)))
                {Hint("Проверьте сумму и лимит стола");return;}
                draft[f]+=stake;total+=stake;return;
            }
            if(kind==Orbit.Crash && f==1){Hint("Сначала запустите ракету");return;}
            if(kind==6 && f!=PlayKey){runner=f;return;}
            if(kind==1 && f!=0){Hint("Сначала нажмите «Раздать»");return;}
            if(kind==3 && f==3 && game.level<2){Hint("Дубль откроется на втором этаже");return;}
            if(stake<game.MinBet(id) || stake>Mathf.Min(game.MaxBet(id),game.Funds(Me))){Hint("Проверьте ставку");return;}
            Act(kind==6?runner:kind==7?2*(highLowThreshold-2)+f:f);
        }
    }
}
#endif
