#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;

namespace Luna
{
    public partial class Club
    {
        sealed class Patron
        {
            public Transform body,left,right,shoe,boot;
            public TextMesh remark;
        }
        Patron[] visitors;
        int currentFloor;
        TextMesh marquee;
        readonly int[] carpets={0x801026,0x894514,0x07513b,0x192e75,0x531875,0x291924};
        void BuildCrowd()
        {
            marquee=Print(new GameObject("Marquee").transform,"",5.5f,19,.87f,Gold);
            visitors=new Patron[game.crowd.Length];
            int[] coats={0x26465d,0x6b193e,0x184b41,0x433758,0x262738,0x854223,0x564535};
            for(int i=0;i<visitors.Length;i++)
            {
                int coat=coats[i%coats.Length];
                int skin=i%3==0?0xaf6346:i%3==1?0xf4bd8a:0xd98958;
                var h=new Hall();
                h.Ring(U*.021f,.35f,0,0,Ink,12);
                h.Box(U*.82f,.52f,.69f,.34f,coat);
                h.Tri(P(-.16f,1.17f,.18f),P(.16f,1.17f,.18f),P(0,.84f,.18f),Ice);
                h.Box(P(0,1.08f,.197f),.21f,.075f,.04f,0x861d31);
                for(int j=0;j<3;j++)h.Box(P(0,.59f+j*.088f,.175f),.032f,.032f,.024f,Gold);
                h.Box(U*1.45f,.5f,.53f,.45f,skin);
                h.Box(U*1.69f,.53f,.16f,.48f,Dark);
                if(i%2==0)
                {
                    h.Ring(U*1.73f,.4f,0,.055f,Ink,14);
                    h.Ring(U*1.78f,.275f,0,.24f,coat,14);
                    h.Ring(U*1.81f,.281f,0,.04f,Gold,14);
                }
                else h.Box(P(0,1.45f,-.19f),.54f,.58f,.16f,Dark);
                foreach(int k in new[]{-1,1})
                {
                    h.Box(P(k*.105f,1.48f,.231f),.085f,.09f,.03f,Ice);
                    h.Box(P(k*.105f,1.47f,.251f),.044f,.066f,.015f,Ink);
                    h.Box(P(k*.104f,1.568f,.24f),.109f,.024f,.022f,Dark);
                }
                h.Box(P(0,1.32f,.23f),.1f,.048f,.02f,Dark);
                var v=visitors[i]=new Patron{body=MeshObject("Visitor "+i,h)};
                var arm=new Hall();
                arm.Box(-U*.22f,.136f,.44f,.19f,coat);
                arm.Box(-U*.47f,.137f,.15f,.18f,skin);
                var leg=new Hall();
                leg.Box(-U*.217f,.18f,.44f,.22f,Ink);
                leg.Box(P(0,-.423f,.05f),.19f,.14f,.29f,Dark);
                v.left=MeshObject("Sleeve",arm,v.body);
                v.right=Instantiate(v.left,v.body);
                v.left.localPosition=new Vector3(-.324f,1.1f,0);
                v.right.localPosition=new Vector3(.324f,1.1f,0);
                v.shoe=MeshObject("Shoe",leg,v.body);
                v.boot=Instantiate(v.shoe,v.body);
                v.shoe.localPosition=new Vector3(-.124f,.513f,0);
                v.boot.localPosition=new Vector3(.124f,.513f,0);
                v.remark=Print(v.body,new[]{"ОГО!","ВОТ ЭТО ДА!","НЕВЕРОЯТНО!","УХ ТЫ!"}[i%4],2.29f,0,.255f,0xffe79d);
                v.body.gameObject.SetActive(false);
            }
        }
        void UpdateTower()
        {
            UpdateResidents();
            if(currentFloor!=game.level)
            {
                currentFloor=game.level;
                for(int id=0;id<tableRoots.Length;id++)
                    tableRoots[id].gameObject.SetActive(game.Available(id));
                for(int i=0;i<9;i++)if(i!=1)
                    for(int j=0;j<2;j++)
                    {
                        var sign=zoneSigns[i,j];
                        sign.text=game.RoomName(i);
                        sign.characterSize=Mathf.Min(.071f,.85f/sign.text.Length);
                    }
                velvet.SetColor("_Carpet",Tone(carpets[currentFloor-1]));
                marquee.text="◆   "+currentFloor+"   /   "+Orbit.Titles[currentFloor-1].ToUpper()+"   ◆";
                playing=false;
            }
            if(menu || game.phase!=1 || !Inside)
                foreach(var v in visitors) v.body.gameObject.SetActive(false);
        }
        void UpdateCrowd(bool close,int near)
        {
            float blend=1-Mathf.Exp(-14*Time.deltaTime);
            for(int i=0;i<visitors.Length;i++)
            {
                var v=visitors[i];
                var s=game.crowd[i];
                if(s==null)continue;
                Vector3 dest=new Vector3(s.x,0,s.z);
                bool visible=(cam.transform.position-dest).sqrMagnitude>3.08f && (!close || Orbit.Dist(s.x,s.z,near)>3.2f);
                if(!v.body.gameObject.activeSelf || (dest-v.body.position).sqrMagnitude>16)v.body.position=dest;
                v.body.gameObject.SetActive(visible);
                if(!visible)continue;
                float step=Mathf.Sin(Time.time*(s.target>=0?13:7)+i)*27;
                float jump=s.amazed?Mathf.Abs(Mathf.Sin(Time.time*7))*.23f:Mathf.Abs(step)*.0016f;
                v.body.position=Vector3.Lerp(v.body.position,dest+Vector3.up*jump,blend);
                v.body.rotation=Quaternion.Slerp(v.body.rotation,Quaternion.Euler(0,s.yaw,0),blend);
                float lift=s.amazed?133+step:7;
                v.left.localRotation=Quaternion.Euler(-step,0,-lift);
                v.right.localRotation=Quaternion.Euler(step,0,lift);
                v.shoe.localRotation=Quaternion.Euler(s.amazed?0:step,0,0);
                v.boot.localRotation=Quaternion.Euler(s.amazed?0:-step,0,0);
                v.remark.gameObject.SetActive(s.amazed);
                v.remark.transform.rotation=cam.transform.rotation;
            }
        }
        void DrawElevator(float mid)
        {
            Panel(mid-213,98,426,370);
            Text(mid-210,110,420,36,"ЛИФТ   /   "+Orbit.Titles[game.level-1],22,gold);
            for(int i=0;i<6;i++)
            {
                string caption=(i+1)+"  "+(i<game.Unlocked?(Inside && game.level==i+1?"Вы здесь":Orbit.Titles[i]):"с дня "+(i*3+1));
                if(Btn(mid-196+i%2*198,156+i/2*57,191,caption,i>=game.Unlocked?navy:i+1==game.Unlocked?gold:tile,50)
                    && i<game.Unlocked && seat==game.Leader && !game.InPlay)Act(70+i);
            }
            Text(mid-198,337,396,34,"На "+game.Unlocked+" этаже • "+Orbit.Perks[game.Unlocked-1],17,teal);
            Text(mid-198,372,396,40,game.InPlay?"Дождитесь окончания ставок":seat==game.Leader?"Вся команда едет вместе":"Этаж выбирает ведущий",16,cream);
            if(Inside && seat==game.Leader && !game.InPlay && Btn(mid-192,413,384,confirmEnd>Time.time?"ПОДТВЕРДИТЬ СПУСК":"К ЛИМУЗИНУ  /  ЗАКОНЧИТЬ ДЕНЬ",tile,43))
            {
                if(confirmEnd>Time.time)Act(84);else confirmEnd=Time.time+3;
            }
        }
    }
}
#endif
