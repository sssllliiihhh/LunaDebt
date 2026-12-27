#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace Luna
{
    public partial class Club
    {
        Transform register;
        readonly Transform[] keys=new Transform[16];
        readonly string[] digits={"7","8","9","4","5","6","1","2","3","C","0","←","MIN","¼","½","MAX"};
        TextMesh amountDisplay, limits;
        int registerId=-1, pressed=-1;
        bool fresh;
        float release;

        TextMesh Print(Transform parent, string text, float y, float depth, float size,int tint)
        {
            var label=new GameObject(text).AddComponent<TextMesh>();
            label.transform.SetParent(parent,false);
            label.transform.localPosition=new Vector3(0,y,depth);
            label.anchor=TextAnchor.MiddleCenter;
            label.alignment=TextAlignment.Center;
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<MeshRenderer>().sharedMaterial=label.font.material;
            label.fontSize=64;
            label.fontStyle=FontStyle.Bold;
            label.characterSize=size*10/64;
            label.color=Tone(tint);
            label.text=text;
            return label;
        }
        void BuildRegister()
        {
            var h=new Hall();
            h.Cap(196,326,19,-10,16,0x100f20);
            h.Cap(192,322,17,-13,3,0xbb8748);
            h.Cap(188,318,16,-16,3,0x191b32);
            h.Box(Hall.P(0,14,-18),168,1,1,0x655236);
            var lcd=new Hall();
            lcd.Cap(168,76,10,-21,5,0x081e23);
            register=MeshObject("Brass register",h,cam.transform);
            MeshObject("Meter",lcd,register).localPosition=new Vector3(0,110,0);
            Print(register,"СТАВКА",134,-25,12,0x99c9bf);
            amountDisplay=Print(register,"0",110,-25,30,teal);
            limits=Print(register,"",84,-25,12,0xb3caca);
            for(int i=0;i<16;i++)
            {
                var key=new Hall();
                float w=i>=12?39:52;
                int tint=i==9?0x64293f:i==11?0x584029:i>=12?0x174240:0x343851;
                key.Cap(w,39,8,-4,5,0x090d1a);
                key.Cap(w-1,36,7,-7,3,Hall.Shade(tint,1.45f));
                key.Cap(w-2,34,7,-8,1,tint);
                keys[i]=MeshObject("Key "+i,key,register);
                keys[i].localPosition=i<12?new Vector3((i%3-1)*57,46-i/3*44,-25):new Vector3((i-13.5f)*43,-132,-25);
                Print(keys[i],digits[i],0,-10,i>=12?14:20,i==9?0xff99ad:i==11?gold:i>=12?teal:cream);
            }
            register.gameObject.SetActive(false);
        }
        void SetControls(int id,bool enabled)
        {
            UpdateConsole(id,enabled);
            bool visible=enabled && id>=0 && id!=4 && Me.stake==0 && (Orbit.Multiplier(id)==1 || game.progress>=3);
            register.gameObject.SetActive(visible);
            if(!visible){registerId=-1;return;}
            if(id!=registerId)
            {
                fresh=true;
                registerId=id;
                stake=Mathf.Clamp(stake,game.MinBet(id),game.MaxBet(id));
                limits.text=game.MinBet(id)+"  –  "+game.MaxBet(id);
            }
            var safe=Screen.safeArea;
            float px=Mathf.Min(safe.height/540,safe.width/940);
            float distance=.26f;
            float unit=2*distance*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)/Screen.height*px;
            register.position=cam.ScreenToWorldPoint(new Vector3(safe.x+121*px,safe.center.y-31*px,distance+unit*5));
            register.localScale=new Vector3(unit,unit,unit*.2f);
            amountDisplay.text=stake.ToString();
            amountDisplay.color=Tone(stake<game.MinBet(id)||stake>game.MaxBet(id)||stake>game.Funds(Me)?pink:teal);
            for(int i=0;i<keys.Length;i++)
            {
                var pos=keys[i].localPosition;
                pos.z=pressed==i && Time.time<release?-19:-25;
                keys[i].localPosition=pos;
            }
        }
        void Key(int i,int id)
        {
            if(i>=12)
            {
                int max=Mathf.Min(game.MaxBet(id),game.Funds(Me));
                stake=i==12?game.MinBet(id):Mathf.Max(game.MinBet(id),max/(i==13?4:i==14?2:1));
            }
            else if(i==9)stake=0;
            else if(i==11)stake/=10;
            else
            {
                int next=(fresh?0:stake)*10+digits[i][0]-'0';
                if(next<=999999)stake=next;
            }
            fresh=i>=12;
            pressed=i;
            release=Time.time+.12f;
            amountDisplay.text=stake.ToString();
            AudioSource.PlayClipAtPoint(click,register.position,.5f);
        }
        bool RegisterInput(int id)
        {
            Event ev=Event.current;
            if(ev.type==EventType.KeyDown)
            {
                int i=ev.keyCode==KeyCode.Backspace?11:ev.keyCode==KeyCode.Delete?9:System.Array.IndexOf(digits,ev.character.ToString());
                if(i>=0 && registerId==id){Key(i,id);ev.Use();return true;}
            }
            if(ev.type!=EventType.MouseDown || registerId!=id)return false;
            var px=GUI.matrix.MultiplyPoint3x4(ev.mousePosition);
            var ray=cam.ScreenPointToRay(new Vector3(px.x,Screen.height-px.y,0));
            var plane=new Plane(register.forward,register.TransformPoint(0,0,-34));
            if(!plane.Raycast(ray,out float distance))return false;
            Vector3 p=register.InverseTransformPoint(ray.GetPoint(distance));
            if(Mathf.Abs(p.x)>100 || Mathf.Abs(p.y)>162)return false;
            for(int i=0;i<16;i++)
            {
                Vector3 d=p-keys[i].localPosition;
                if(Mathf.Abs(d.x)<(i>=12?21.5f:28.5f) && Mathf.Abs(d.y)<22){Key(i,id);break;}
            }
            ev.Use();
            return true;
        }
    }
}
#endif
