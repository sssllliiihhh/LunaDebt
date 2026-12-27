#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace Luna
{
    public partial class Club
    {
        static readonly string[] EmoteNames={"Привет","Поклон","Танец","Хлопки","Победа","Фейспалм","Даб","Самолёт"};
        bool emotesOpen;
        Transform emoteWheel;
        readonly Transform[] wheelSectors=new Transform[Orbit.EmoteCount];
        TextMesh wheelCaption;
        int hoveredEmote=-1;
        static int EmoteSector(Vector2 point)
        {
            if(point.sqrMagnitude<65*65 || point.sqrMagnitude>211*211)return -1;
            return Mathf.FloorToInt(Mathf.Atan2(point.x,-point.y)*4/Mathf.PI+8.5f)%8;
        }
        void PickEmote(int n)
        {
            emotesOpen=false;
            if(n>=0 && n<Orbit.EmoteCount)Act(Orbit.EmoteAction+n);
        }

        void PaintWheel()
        {
            var baseArt=new Hall();
            baseArt.Halo(System.Numerics.Vector3.Zero,216,216,navy,96);
            baseArt.Halo(Hall.P(0,0,-1),214,2,gold,96);
            baseArt.Halo(Hall.P(0,0,-1),63,2,teal,64);
            emoteWheel=MeshObject("Emotions",baseArt,cam.transform);
            wheelCaption=Print(emoteWheel,"ЭМОЦИИ",10,-8,16,teal);
            Print(emoteWheel,"ОТМЕНА",-13,-8,12,muted);
            var art=new Hall();
            void Dot(Vector2 pos,int radius,int color)
            {
                art.Halo(Hall.P(pos.x,pos.y,-5),radius,radius,color,12);
            }
            void Line(Vector2 a,Vector2 b,int color)
            {
                Vector2 norm=Vector2.Perpendicular(b-a).normalized*2.4f;
                System.Numerics.Vector3 P(Vector2 v)=>Hall.P(v.x,v.y,-5);
                art.Quad(P(a-norm),P(a+norm),P(b+norm),P(b-norm),color);
                Dot(a,2,color);Dot(b,2,color);
            }
            int[,] poses={{-19,-8,19,18},{-16,-9,24,-15},{-20,17,21,6},{-4,15,4,15},
                {-19,20,19,20},{-18,-11,3,17},{7,10,25,17},{-26,4,26,4}};
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI/4;
                art=new Hall();
                System.Numerics.Vector3 Rim(float r,int j)
                {
                    float a=angle+(j-6)*.063f;
                    return Hall.P(r*Mathf.Sin(a),r*Mathf.Cos(a),-2);
                }
                for(int j=0;j<12;j++)
                {
                    art.Quad(Rim(69,j),Rim(69,j+1),Rim(202,j+1),Rim(202,j),i%2==0?0x413358:0x322b4a);
                    art.Quad(Rim(202,j),Rim(202,j+1),Rim(206,j+1),Rim(206,j),i%2==0?gold:teal);
                }
                var p=new Vector2(Mathf.Sin(angle)*138,13+Mathf.Cos(angle)*138);
                int ink=i%2==0?0xffcd83:0x83ebdc;
                var chest=p+new Vector2(i==1?10:i==6?5:0,4);
                Dot(chest+new Vector2(i==1?10:0,i==1?4:12),7,ink);
                Line(chest,p+Vector2.down*9,ink);
                for(int k=0;k<2;k++)
                {
                    var end=p+new Vector2(poses[i,k*2],poses[i,k*2+1]);
                    Line(chest,end,ink);
                    Line(p+Vector2.down*9,p+new Vector2((2*k-1)*10,i==2 && k==1?-13:-22),ink);
                }
                var sector=wheelSectors[i]=MeshObject(EmoteNames[i],art,emoteWheel);
                var label=Print(sector,EmoteNames[i],p.y-32,-7,15,cream);
                label.transform.localPosition+=Vector3.right*p.x;
            }
        }

        int HoverEmote(Vector2 screen)
        {
            var safe=Screen.safeArea;
            float px=Mathf.Min(safe.height/540,safe.width/940);
            return px<=0?-1:EmoteSector(new Vector2(screen.x-safe.center.x,safe.center.y-screen.y)/px);
        }
        void UpdateEmotes()
        {
            if(!emotesOpen)
            {
                if(emoteWheel!=null && emoteWheel.gameObject.activeSelf)emoteWheel.gameObject.SetActive(false);
                return;
            }
            if(emoteWheel==null)PaintWheel();
            emoteWheel.gameObject.SetActive(true);
            var safe=Screen.safeArea;
            float px=Mathf.Min(safe.height/540,safe.width/940);
            float unit=.48f*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)*px/Screen.height;
            emoteWheel.position=cam.ScreenToWorldPoint(new Vector3(safe.center.x,safe.center.y,.24f));
            emoteWheel.localScale=new Vector3(unit,unit,unit*.15f);
            hoveredEmote=HoverEmote(Input.mousePosition);
            wheelCaption.text=hoveredEmote<0?"ЭМОЦИИ":EmoteNames[hoveredEmote];
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                wheelSectors[i].localPosition=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0)*(hoveredEmote==i?8:0);
            }
        }

        void DrawEmotes(float mid)
        {
            var ev=Event.current;
            int n=EmoteSector(ev.mousePosition-new Vector2(mid,270));
            if(ev.type==EventType.KeyDown && ev.keyCode>=KeyCode.Alpha1 && ev.keyCode<=KeyCode.Alpha8)
            {
                PickEmote((int)ev.keyCode-(int)KeyCode.Alpha1);
                ev.Use();
            }
            if(ev.type==EventType.MouseUp)
            {
                PickEmote(ev.button==0?n:-1);
                ev.Use();
            }
            else if(ev.type==EventType.MouseDown || ev.type==EventType.MouseDrag)ev.Use();
        }
    }
}
#endif
