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
            public Transform root, wheel, penguin;
            public float penguinPosition;
            public int turn=-1;
            public TextMesh title, status;
            public TextMesh[] labels;
            public Transform[] buttons;
            public int columns;
            public float dx,dy;
        }
        readonly GameBoard[] gameBoards=new GameBoard[Orbit.X.Length];
        int mineCount=3;
        static readonly string[] ColorChoices={"МЯТА","СИНИЙ","РОЗА","ЯНТАРЬ"};
        static void BoardCamera(int kind,ref Vector3 target,out Vector3 destination,out float fov)
        {
            target+=new Vector3(0,.08f,.04f);
            destination=target+new Vector3(0,3.35f,-2.16f);
            fov=43;
        }
        void BuildBoardCabinet(int id)
        {
            int kind=Orbit.Kind(id);
            int cols=kind==Orbit.Keno || kind==Orbit.Mines?5:kind==Orbit.Dragon || kind==Orbit.Baccarat?3:4;
            int count=kind==Orbit.Keno?20:kind==Orbit.Mines?25:kind==Orbit.Dragon?12:kind==Orbit.IceWalk?8:
                kind==Orbit.Baccarat?3:4;
            int rows=(count+cols-1)/cols;
            var h=new Hall();
            h.Box(P(0,.26f,0),2.32f,.52f,.84f,Dark);
            h.Box(P(0,1.82f,.12f),3.08f,2.73f,.54f,0x362541);
            h.Box(P(0,1.82f,-.175f),2.98f,2.64f,.075f,Gold);
            h.Box(P(0,1.82f,-.218f),2.87f,2.52f,.045f,0x151a32);
            int accent=kind==Orbit.Mines || kind==Orbit.Dragon?0xec765e:Mint;
            for(int i=-1;i<=1;i+=2)h.Box(P(i*1.421f,1.82f,-.249f),.028f,2.48f,.025f,accent);
            var root=MeshObject(Orbit.Names[kind],h,tableRoots[id]);
            root.position=Centre(id)-Vector3.up*1.09f;
            var v=gameBoards[id]=new GameBoard{root=root,columns=cols,dx=2.62f/cols,dy=Mathf.Min(.38f,1.88f/rows),
                buttons=new Transform[count],labels=new TextMesh[count]};
            v.title=Inscription(root,Orbit.Names[kind],new Vector3(0,2.92f,-.26f),kind==Orbit.IceWalk?.169f:.196f,accent);
            v.status=Inscription(root,"",new Vector3(0,.67f,-.27f),.143f,Gold);
            if(kind==Orbit.ColorWheel)
            {
                var wheel=new Hall();
                int[] colors={0x4acdaa,0x4381ec,0xe85b85,0xffb853};
                int[] limits={43,72,91,100};
                for(int n=0;n<100;n++)
                {
                    float a=n*Tau/100,b=(n+1)*Tau/100;
                    int color=n<limits[0]?0:n<limits[1]?1:n<limits[2]?2:3;
                    wheel.Tri(V.Zero,P(.665f*Mathf.Sin(a),.665f*Mathf.Cos(a),0),P(.665f*Mathf.Sin(b),.665f*Mathf.Cos(b),0),colors[color]);
                }
                wheel.Halo(P(0,0,-.01f),.69f,.029f,Gold);
                wheel.Halo(P(0,0,-.018f),.075f,.075f,Dark,16);
                v.wheel=MeshObject("Colored wheel",wheel,root);
                v.wheel.localPosition=new Vector3(0,1.56f,-.295f);
                Inscription(root,"▼",new Vector3(0,2.21f,-.33f),.18f,Ice);
            }
            if(kind==Orbit.IceWalk)
            {
                var bird=new Hall();
                bird.Halo(V.Zero,.17f,.17f,Ink,24);
                bird.Halo(P(0,-.036f,-.011f),.12f,.12f,Ice,20);
                bird.Halo(P(0,.102f,-.016f),.09f,.09f,Ink,18);
                bird.Tri(P(-.041f,.068f,-.023f),P(.041f,.068f,-.023f),P(0,.031f,-.023f),Gold);
                v.penguin=MeshObject("Penguin",bird,root);
            }
            var key=new Hall();
            key.Box(V.Zero,v.dx-.047f,v.dy-.044f,.039f,0x436576);
            for(int i=0;i<count;i++)
            {
                var button=v.buttons[i]=i==0?MeshObject("Cell",key,root):Instantiate(v.buttons[0],root);
                button.localPosition=BoardCell(v,i);
            }
            for(int i=0;i<count;i++)
                v.labels[i]=Inscription(v.buttons[i],"",new Vector3(0,0,-.027f),kind==Orbit.ColorWheel?.106f:.146f,Ice);
        }
        static Vector3 BoardCell(GameBoard v,int i)=>new Vector3((i%v.columns-(v.columns-1)*.5f)*v.dx,2.62f-i/v.columns*v.dy,-.285f);
        void DrawBoardCabinet(int id,Play p,float time)
        {
            var v=gameBoards[id];
            int kind=Orbit.Kind(id);
            bool active=p.owner>=0;
            bool settled=active && p.gross>=0;
            bool showResult=settled && time>=p.duration-.12f;
            float reveal=settled?Mathf.Clamp01(1-(p.duration-time)/.72f):0;
            if(v.turn!=p.turn)
            {
                v.turn=p.turn;
                v.penguinPosition=0;
            }
            v.status.text=showResult?p.dealer:kind==Orbit.IceWalk && active && p.c>0?"×"+(Orbit.BoardRate(kind,p)/100f).ToString("0.00"):"";
            if(v.wheel!=null)
            {
                float u=active?Mathf.Clamp01(time/p.duration):0;
                float sector=active?new[]{21.5f,57.5f,81.5f,95.5f}[p.b]:0;
                v.wheel.localRotation=Quaternion.Euler(0,0,(1080+3.6f*sector)*(1-Mathf.Pow(1-u,2.7f)));
            }
            if(v.penguin!=null)
            {
                float target=Mathf.Clamp(p.c,0,8);
                v.penguinPosition=Mathf.MoveTowards(v.penguinPosition,target,Time.deltaTime*3.2f);
                float step=Mathf.Max(0,v.penguinPosition-1);
                int from=Mathf.FloorToInt(step),to=Mathf.Min(from+1,7);
                float fraction=step-from;
                float drop=showResult && p.dealer=="Лёд проломился"?Mathf.Clamp01((time-p.duration+.12f)*3):0;
                v.penguin.localPosition=Vector3.Lerp(BoardCell(v,from),BoardCell(v,to),fraction)
                    +new Vector3(0,-.62f+.22f*Mathf.Sin(fraction*Mathf.PI)-drop*.32f,-.08f);
                v.penguin.localRotation=Quaternion.Euler(0,0,drop*68);
            }
            for(int i=0;i<v.labels.Length;i++)
            {
                int bit=1<<i;
                bool marked=active && (p.a&bit)!=0;
                int order=(i*7)%v.labels.Length;
                bool shown=kind==Orbit.Keno?settled && reveal>=(order+.5f)/v.labels.Length:showResult;
                bool revealed=shown && (p.b&bit)!=0;
                float jump=0;
                if(kind==Orbit.Keno && revealed)
                    jump=.10f*Mathf.Sin(Mathf.PI*Mathf.Clamp01((reveal-(order+.5f)/v.labels.Length)*5));
                string label=(i+1).ToString();
                if(kind==Orbit.Keno || kind==Orbit.Mines || kind==Orbit.Dragon)
                {
                    if(revealed)label=kind==Orbit.Keno?"◆":"×";
                    else if(marked)label="✓";
                }
                else if(kind==Orbit.Baccarat)
                {
                    label=i==0?"ИГРОК":i==1?"БАНКИР":"НИЧЬЯ";
                    if(showResult && i<2)label=(i==0?p.a:p.b).ToString();
                    marked=false;
                }
                else if(kind==Orbit.ColorWheel)
                {
                    label=ColorChoices[i]+" ×"+Orbit.ColorRates[i];
                    marked=active && (showResult?p.b==i:p.added==i);
                }
                else if(kind==Orbit.IceWalk)
                {
                    label=i+1==p.c?"♟":i<p.c?"·":i==p.c?"→":"◇";
                    marked=i<p.c;
                }
                else if(kind==Orbit.DrawPoker && p.cards.Length==4)
                {
                    int card=p.cards[i]-'A';
                    label="A23456789TJQK"[card%13].ToString()+"♠♥♦♣"[card/13];
                }
                v.labels[i].text=label;
                v.labels[i].color=Tone(revealed?(marked && kind==Orbit.Keno?Mint:Rose):marked?Gold:Ice);
                v.buttons[i].localPosition=BoardCell(v,i)+Vector3.back*((marked?.025f:0)+jump);
                v.buttons[i].localRotation=Quaternion.Euler(jump*220,0,0);
            }
        }
        void BoardButtons(int id,float middle,bool viewing)
        {
            var p=game.tables[id];
            var v=gameBoards[id];
            int kind=Orbit.Kind(id);
            bool live=p.owner==seat && p.gross<0;
            if(viewing)return;
            if(!live && p.Busy)return;
            bool chooseAtStart=kind==Orbit.Baccarat || kind==Orbit.ColorWheel;
            string action=kind==Orbit.Keno?"РОЗЫГРЫШ":kind==Orbit.DrawPoker?"ДОБОР":"ЗАБРАТЬ";
            if(live && Btn(middle-89,460,178,action,teal,44))ActAt(id,Orbit.Collect);
            if(!live && !chooseAtStart)
            {
                if(kind==Orbit.Mines)
                {
                    if(Btn(middle-180,459,40,"−",tile,43))mineCount=Mathf.Max(1,mineCount-1);
                    Text(middle-139,459,111,43,"МИН  "+mineCount,15,gold);
                    if(Btn(middle-27,459,40,"+",tile,43))mineCount=Mathf.Min(24,mineCount+1);
                }
                if(Btn(middle+25,459,158,"НАЧАТЬ",teal,43))ActAt(id,kind==Orbit.Mines?mineCount-1:0);
            }
            string guide=kind==Orbit.Keno?"Выберите до пяти плиток":kind==Orbit.DrawPoker?"Отметьте карты, которые хотите оставить":
                kind==Orbit.IceWalk?"Нажмите на следующую льдину":kind==Orbit.Dragon?"Выберите плитку в текущем ряду":
                kind==Orbit.Mines?"Открывайте клетки или заберите выплату":kind==Orbit.ColorWheel?"Нажмите на цвет":"Выберите исход";
            Text(middle-258,506,516,27,guide,14,cream);
            var input=Event.current;
            if(input.type!=EventType.MouseDown || input.button!=0 || input.mousePosition.y<82 || input.mousePosition.y>451)return;
            Vector3 pixel=GUI.matrix.MultiplyPoint3x4(input.mousePosition);
            var ray=cam.ScreenPointToRay(new Vector3(pixel.x,Screen.height-pixel.y,0));
            if(!new Plane(v.root.forward,v.root.TransformPoint(new Vector3(0,0,-.31f))).Raycast(ray,out float distance))return;
            var point=v.root.InverseTransformPoint(ray.GetPoint(distance));
            for(int i=0;i<v.buttons.Length;i++)
            {
                var center=BoardCell(v,i);
                if(Mathf.Abs(point.x-center.x)>v.dx*.47f || Mathf.Abs(point.y-center.y)>v.dy*.45f)continue;
                if(live && kind==Orbit.Dragon && i/3!=p.c)return;
                if(live && kind==Orbit.IceWalk && i!=p.c)return;
                if(live || chooseAtStart)
                {
                    Reach(v.buttons[i].position);
                    ActAt(id,kind==Orbit.Dragon?i%3:kind==Orbit.IceWalk?0:i);
                    input.Use();
                }
                return;
            }
        }
    }
}
#endif
