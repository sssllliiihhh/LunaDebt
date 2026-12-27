#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;
using V=System.Numerics.Vector3;

namespace Luna
{
    public partial class Club
    {
        sealed class GameBoard
        {
            public Transform root,wheel,penguin,flipperL,flipperR,dragon,flame,splash;
            public TextMesh status;
            public int turn=-1,previousMask;
            public bool resting;
            public float step;
            public readonly Transform[] buttons,prizes;
            public readonly MeshFilter[] surface;
            public readonly TextMesh[] labels;
            public readonly Vector3[] centres;
            public readonly float[] opened;
            public Mesh closed,highlight,success,failure,gem,danger;
            public readonly MeshFilter[] finds;
            public MeshFilter[] cards;
            public Vector2 half;
            public GameBoard(int count)
            {
                centres=new Vector3[count];buttons=new Transform[count];prizes=new Transform[count];
                finds=new MeshFilter[count];surface=new MeshFilter[count];labels=new TextMesh[count];opened=new float[count];
            }
        }
        readonly GameBoard[] gameBoards=new GameBoard[Orbit.X.Length];
        int mineCount=3;
        static readonly string[] ColorChoices={"МЯТА","СИНИЙ","РОЗА","ЯНТАРЬ"};
        static readonly int[] WheelTints={0x36d5a6,0x588df8,0xf94f80,0xffae39};
        static readonly float[] WheelCentres={21.5f,57.5f,81.5f,95.5f};
        static void BoardCamera(int kind,ref Vector3 target,out Vector3 destination,out float fov)
        {
            bool tall=kind==Orbit.Dragon;
            bool wide=kind==Orbit.IceWalk || kind==Orbit.ColorWheel;
            target+=new Vector3(kind==Orbit.IceWalk?-.144f:kind==Orbit.ColorWheel?-.066f:0,tall?.32f:.13f,.03f);
            destination=target+(tall?new Vector3(0,3.1f,-3.15f):wide?new Vector3(0,2.95f,-2.75f):new Vector3(0,3.56f,-1.93f));
            fov=tall?44:wide?43:42;
        }

        static Vector3 CellCentre(int kind,int i)
        {
            switch(kind)
            {
                case Orbit.IceWalk:
                    int col=i<4?i:7-i;
                    return new Vector3((col-1.5f)*.572f+.133f,1.126f,(i<4?-.53f:.315f)+.069f*Mathf.Sin(i*4));
                case Orbit.Dragon:return new Vector3((i%3-1)*.565f,1.12f+.19f*(i/3),-.784f+.444f*(i/3));
                case Orbit.DrawPoker:return new Vector3((i-1.5f)*.605f,1.121f,-.086f);
                case Orbit.Baccarat:return new Vector3((i-1)*.784f,1.124f,-.718f);
                case Orbit.ColorWheel:return new Vector3((i-1.5f)*.63f,1.13f,-.763f);
                case Orbit.Keno:return new Vector3((i%5-2)*.454f,1.12f,.62f-i/5*.449f);
                default:return new Vector3((i%5-2)*.397f,1.12f,.73f-i/5*.373f);
            }
        }

        void BuildBoardCabinet(int id)
        {
            int kind=Orbit.Kind(id);
            int count=kind==Orbit.Keno?20:kind==Orbit.Mines?25:kind==Orbit.Dragon?12:kind==Orbit.IceWalk?8:kind==Orbit.Baccarat?3:4;
            var v=gameBoards[id]=new GameBoard(count);
            var h=new Hall();
            BuildInlay(h,kind);
            v.root=MeshObject(Orbit.Names[kind],h,tableRoots[id]);
            v.root.position=Centre(id)-Vector3.up*1.09f;
            for(int i=0;i<count;i++)v.centres[i]=CellCentre(kind,i);
            float top=kind==Orbit.Dragon?2.02f:1.3f;
            v.status=Inscription(v.root,"",new Vector3(0,top,1.027f),.124f,0xffdf9d,54);
            Inscription(v.root,Orbit.Names[kind],new Vector3(0,.79f,-1.182f),.139f,0xffdf9d);
            switch(kind)
            {
                case Orbit.IceWalk:BuildCrossing(v);break;
                case Orbit.DrawPoker:case Orbit.Baccarat:BuildCardTable(v,kind);break;
                case Orbit.ColorWheel:BuildMoneyWheel(v);break;
                default:BuildTiles(v,kind);break;
            }
        }

        void DrawBoardCabinet(int id,Play p,float time)
        {
            var v=gameBoards[id];
            int kind=Orbit.Kind(id);
            bool active=p.owner>=0,settled=active && p.gross>=0;
            bool rest=kind!=Orbit.Dragon && kind!=Orbit.IceWalk && kind!=Orbit.ColorWheel &&
                      (!active || settled && time>p.duration+1.2f);
            if(v.turn==p.turn && v.resting && rest)return;
            v.resting=rest;
            if(v.turn!=p.turn || !active && v.previousMask!=0)
            {
                v.turn=p.turn;v.step=0;v.previousMask=0;
                for(int i=0;i<v.opened.Length;i++)v.opened[i]=-10;
            }
            float result=settled?time-p.duration:-100;
            string status=Orbit.Names[kind];
            if(settled && result>=-.06f)status=p.dealer;
            else if(active && Orbit.CashBoard(kind) && p.c>0)
                status="×"+(Orbit.BoardRate(kind,p)/100f).ToString("0.00")+"   /   "+((long)p.bet*Orbit.BoardRate(kind,p)/100);
            else if(active && kind==Orbit.Keno)status="ВЫБРАНО   "+Orbit.CountBits(p.a)+" / 5";
            else if(active && kind==Orbit.Mines)status="МИН   "+p.added;
            if(kind==Orbit.ColorWheel)status=settled && result>=0?"×"+Orbit.ColorRates[p.b]:"?";
            if(v.status.text!=status)v.status.text=status;
            switch(kind)
            {
                case Orbit.IceWalk:AnimateCrossing(v,p,result);break;
                case Orbit.ColorWheel:SpinMoneyWheel(v,p,time);break;
                case Orbit.DrawPoker:case Orbit.Baccarat:DealBoard(v,kind,p,time,result);break;
                default:RevealTiles(v,kind,p,time,result);break;
            }
            v.previousMask=active?p.a:0;
        }

        // Pick the closest raised surface, including the four different tower heights.
        static int HitBoard(GameBoard v,Ray ray)
        {
            int selected=-1;
            float best=float.PositiveInfinity;
            for(int i=0;i<v.centres.Length;i++)
            {
                Vector3 centre=v.centres[i];
                if(v.cards!=null && v.cards.Length==4)centre=v.cards[i].transform.localPosition;
                if(!new Plane(v.root.up,v.root.TransformPoint(centre)).Raycast(ray,out float d) || d>=best)continue;
                var delta=v.root.InverseTransformPoint(ray.GetPoint(d))-centre;
                if(Mathf.Abs(delta.x)>v.half.x || Mathf.Abs(delta.z)>v.half.y)continue;
                best=d;selected=i;
            }
            return selected;
        }

        bool ChooseBoard(int id,int i)
        {
            if(i<0 || watch>=0 || i>=gameBoards[id].centres.Length)return false;
            var p=game.tables[id];
            int kind=Orbit.Kind(id);
            bool live=p.owner==seat && p.gross<0;
            if(!live && (p.Busy || (kind!=Orbit.Baccarat && kind!=Orbit.ColorWheel)))return false;
            if(kind==Orbit.DrawPoker && p.age<.94f)return false;
            if(kind==Orbit.Keno && Orbit.CountBits(p.a)>=5 && (p.a&(1<<i))==0)return false;
            if(kind==Orbit.Dragon && i/3!=p.c || kind==Orbit.IceWalk && i!=p.c ||
               kind==Orbit.Mines && (p.a&(1<<i))!=0)return false;
            var v=gameBoards[id];
            if(Me.stake>0 && Me.table!=id){Hint("Сначала завершите игру за своим столом");return false;}
            Vector3 at=v.root.TransformPoint(v.centres[i]);
            Reach(at);
            AudioSource.PlayClipAtPoint(click,at,.4f);
            ActAt(id,kind==Orbit.Dragon?i%3:kind==Orbit.IceWalk?0:i);
            return true;
        }


        Transform boardConsole,mainKey,mineDial;
        TextMesh keyText,dialText;
        int priorCount;
        Transform ConsoleKey(Transform parent,float w,float x,int color,string caption,out TextMesh label)
        {
            var h=new Hall();
            h.Cap(w,47,12,0,7,Onyx);
            h.Cap(w-2,44,10,-1,1,Brass);
            h.Cap(w-5,41,9,-4,3,Shade(color,1.26f));
            h.Cap(w-7,38,8,-6,2,color);
            var button=MeshObject("Key",h,parent);
            button.localPosition=Vector3.right*x;
            label=Print(button,caption,0,-7,17,cream);
            return button;
        }
        void PrepareConsole()
        {
            boardConsole=new GameObject("Table controls").transform;
            boardConsole.SetParent(cam.transform,false);
            mainKey=ConsoleKey(boardConsole,168,0,0x08654e,"НАЧАТЬ",out keyText);
            var meter=new Hall();
            meter.Cap(203,48,12,2,6,Onyx);
            meter.Cap(200,45,12,1,1,Brass);
            meter.Cap(197,42,11,0,1,0x191c35);
            mineDial=MeshObject("Mines",meter,boardConsole);
            mineDial.localPosition=Vector3.left*89;
            dialText=Print(mineDial,"",0,-2,16,Champagne);
            ConsoleKey(mineDial,46,-79,0x463454,"−",out _);
            ConsoleKey(mineDial,46,79,0x463454,"+",out _);
        }
        void UpdateConsole(int id,bool enabled)
        {
            int kind=enabled?Orbit.Kind(id):-1;
            bool show=Orbit.IsBoard(kind) && kind!=Orbit.ColorWheel && kind!=Orbit.Baccarat;
            bool live=false;
            if(show)
            {
                var p=game.tables[id];
                live=p.owner==seat && p.gross<0;
                show=live?(kind==Orbit.DrawPoker?p.age>=.94f:kind==Orbit.Keno?p.a!=0:p.c>0):!p.Busy;
            }
            if(!show)
            {
                if(boardConsole!=null && boardConsole.gameObject.activeSelf)boardConsole.gameObject.SetActive(false);
                return;
            }
            if(boardConsole==null)PrepareConsole();
            boardConsole.gameObject.SetActive(true);
            var safe=Screen.safeArea;
            float px=Mathf.Min(safe.height/540,safe.width/940);
            float unit=.5f*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*px/Screen.height;
            boardConsole.position=cam.ScreenToWorldPoint(new Vector3(safe.center.x,safe.center.y-209*px,.25f));
            boardConsole.localScale=new Vector3(unit,unit,unit*.15f);
            bool dial=!live && kind==Orbit.Mines;
            mineDial.gameObject.SetActive(dial);
            if(priorCount!=mineCount)
            {
                priorCount=mineCount;
                dialText.text="МИН   "+mineCount;
            }
            mainKey.localPosition=Vector3.right*(dial?106:0);
            string caption=!live?"НАЧАТЬ":kind==Orbit.Keno?"РОЗЫГРЫШ":kind==Orbit.DrawPoker?"ДОБОР":"ЗАБРАТЬ";
            if(keyText.text!=caption)keyText.text=caption;
        }
        bool PressConsole(int id,Ray ray)
        {
            if(boardConsole==null || !boardConsole.gameObject.activeSelf)return false;
            if(!new Plane(boardConsole.forward,boardConsole.position).Raycast(ray,out float d))return false;
            var point=boardConsole.InverseTransformPoint(ray.GetPoint(d));
            if(Mathf.Abs(point.y)>25)return false;
            bool dial=mineDial.gameObject.activeSelf;
            var p=game.tables[id];
            if(Me.stake>0 && Me.table!=id){Hint("Сначала завершите игру за своим столом");return true;}
            if(Mathf.Abs(point.x-mainKey.localPosition.x)<=85)
            {
                if(p.owner==seat && p.gross<0)ActAt(id,Orbit.Collect);
                else if(!p.Busy)ActAt(id,dial?mineCount-1:0);
            }
            else if(dial && Mathf.Abs(point.x-mineDial.localPosition.x)<=103)
            {
                float x=point.x-mineDial.localPosition.x;
                if(Mathf.Abs(x)>52)mineCount=Mathf.Clamp(mineCount+(x>0?1:-1),1,24);
            }
            else return false;
            AudioSource.PlayClipAtPoint(click,boardConsole.position,.5f);
            return true;
        }

        void BoardButtons(int id,float middle,bool viewing)
        {
            if(viewing)return;
            var p=game.tables[id];
            int kind=Orbit.Kind(id);
            bool live=p.owner==seat && p.gross<0;
            if(!live && p.Busy)return;
            string guide=kind==Orbit.Keno?"Выберите до пяти номеров":kind==Orbit.DrawPoker?"Коснитесь карт, которые хотите оставить":
                kind==Orbit.IceWalk?"Коснитесь подсвеченной льдины":kind==Orbit.Dragon?"Выберите ступень в светящемся ряду":
                kind==Orbit.Mines?"Открывайте ячейки до первой мины":kind==Orbit.ColorWheel?"Поставьте на цвет":"Выберите исход";
            Rounded(middle-182,508,364,27,8,navy);
            Text(middle-182,508,364,27,guide,14,cream);
            var input=Event.current;
            if(input.type!=EventType.MouseDown || input.button!=0 || input.mousePosition.y<82)return;
            Vector3 pixel=GUI.matrix.MultiplyPoint3x4(input.mousePosition);
            var ray=cam.ScreenPointToRay(new Vector3(pixel.x,Screen.height-pixel.y,0));
            if(PressConsole(id,ray) || input.mousePosition.y<=452 && ChooseBoard(id,HitBoard(gameBoards[id],ray)))input.Use();
        }
    }
}
#endif
