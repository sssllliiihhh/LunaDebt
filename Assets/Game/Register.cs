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
            h.Box(Hall.P(0,0,0),186,286,22,Hall.Dark);
            h.Box(Hall.P(0,0,-13),183,281,6,Hall.Gold);
            h.Box(Hall.P(0,0,-17),178,276,4,0x29212a);
            h.Box(Hall.P(0,90,-21),160,75,5,0x071a18);
            register=MeshObject("Brass register",h,cam.transform);
            Print(register,"СТАВКА",114,-25,13,gold);
            amountDisplay=Print(register,"0",89,-25,28,teal);
            limits=Print(register,"",64,-25,13,cream);
            for(int i=0;i<16;i++)
            {
                var key=new Hall();
                key.Box(Hall.P(0,0,0),i>=12?42:49,39,8,0x100c15);
                key.Box(Hall.P(0,2,-5),i>=12?40:47,36,7,i==9?0xa43947:i>=11?Hall.Gold:0xffe2b0);
                keys[i]=MeshObject("Key "+i,key,register);
                keys[i].localPosition=i<12?new Vector3((i%3-1)*54,23-i/3*44,-25):new Vector3((i-13.5f)*44,-156,-25);
                Print(keys[i],digits[i],2,-10,i>=12?14:22,i==9?cream:navy);
            }
            register.gameObject.SetActive(false);
        }
        void SetControls(int id,bool enabled)
        {
            bool visible=enabled && id>=0 && id!=4 && !game.tables[id].Busy && Me.stake==0 && (Orbit.Multiplier(id)==1 || game.progress>=3);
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
            register.position=cam.ScreenToWorldPoint(new Vector3(safe.x+139*px,safe.center.y-17*px,distance+unit*25));
            register.localScale=Vector3.one*unit;
            amountDisplay.text=stake.ToString();
            amountDisplay.color=Tone(stake<game.MinBet(id)||stake>game.MaxBet(id)||stake>game.bank?pink:teal);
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
                int max=Mathf.Min(game.MaxBet(id),game.bank);
                stake=i==12?game.MinBet(id):Mathf.Max(game.MinBet(id),max/(i==13?4:i==14?2:1));
            }
            else if(i==9)stake=0;
            else if(i==11)stake/=10;
            else
            {
                int next=(fresh?0:stake)*10+digits[i][0]-'0';
                if(next<=99999)stake=next;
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
            if(Mathf.Abs(p.x)>96 || Mathf.Abs(p.y)>178)return false;
            for(int i=0;i<16;i++)
            {
                Vector3 d=p-keys[i].localPosition;
                if(Mathf.Abs(d.x)<(i>=12?22:27) && Mathf.Abs(d.y)<22){Key(i,id);break;}
            }
            ev.Use();
            return true;
        }
    }
}
#endif
