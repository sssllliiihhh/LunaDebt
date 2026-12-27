#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;

namespace Luna
{
    public partial class Club
    {
        static readonly string[] ClothingKinds={"Шляпы","Причёски","Усы","Бороды","На шею","Костюмы","На лицо"};
        static readonly string[][] ClothingNames={
            new[]{"Кепка","Котелок","Корона"},new[]{"Гребень","Волна","Кудри"},
            new[]{"Щётка","Подкова","Завитки"},new[]{"Клин","Бакенбарды","Пышная"},
            new[]{"Галстук","Шарф","Медальон"},new[]{"Жилет","Мундир","Пиджак"},
            new[]{"Очки","Монокль","Маска"}};
        static readonly int[] Dye={0,0x68bca9,0xca725a,0x898bda,0xdba743,0x70a1d3,0x8cbb61,0xc993b1};
        static readonly int[] StyleColors={0x72c6c1,0xd48d6c,0xd7b362};
        readonly Transform[,] outfits=new Transform[6,28];
        int wardrobeCategory,bagPage;
        bool wardrobeOpen,shopOpen;
        int fittingPiece=-1;

        void CloseShop()
        {
            shopOpen=false;
            fittingPiece=-1;
        }

        void SyncWardrobe()
        {
            var g=Me;
            if(menu || g==null)return;
            int owned=PlayerPrefs.GetInt("wardrobe_owned"),look=PlayerPrefs.GetInt("wardrobe_look");
            void Send(int action,int value)
            {
                if(wire==null)game.Action(seat,action,value);
                else wire.Action(action,value);
            }
            if(!g.clothesLoaded){Send(200,owned);return;}
            if(!g.styleLoaded){Send(201,look);return;}
            int selected=g.outfit|(g.dye<<14);
            if(owned==g.clothesOwned && look==selected)return;
            PlayerPrefs.SetInt("wardrobe_owned",g.clothesOwned);
            PlayerPrefs.SetInt("wardrobe_look",selected);
            PlayerPrefs.Save();
        }

        void BuildWardrobe(int id)
        {
            for(int category=0;category<7;category++)
                for(int style=0;style<3;style++)
                {
                    var h=new Hall();
                    int color=StyleColors[style],dark=Shade(color,.57f);
                    switch(category)
                    {
                        case 0:
                            h.Ring(U*1.777f,.422f,0,.047f,dark,18);
                            h.Ring(U*1.824f,.281f+style*.022f,0,.10f+style*.067f,color,style==2?8:18);
                            h.Ring(U*1.839f,.288f+style*.022f,.25f,.047f,Gold,16);
                            break;
                        case 1:
                            for(int n=-3;n<=3;n++)
                                h.Box(P(n*.095f,1.77f+(.08f+.03f*style)*(1-Mathf.Abs(n)/3f),.105f),
                                    .075f,.16f+style*.033f,.39f-.037f*Mathf.Abs(n),n%2==0?dark:color);
                            break;
                        case 2:
                            for(int side=-1;side<=1;side+=2)
                            {
                                h.Box(P(side*.092f,1.439f,.397f),.162f,.041f,.029f,dark);
                                h.Box(P(side*.166f,1.439f+style*.022f,.401f),.061f,.044f,.034f,color);
                            }
                            break;
                        case 3:
                            h.Box(P(0,1.234f,.365f),.24f+style*.15f,.149f+style*.035f,.055f,dark);
                            h.Box(P(0,1.171f-style*.016f,.384f),.14f+style*.12f,.113f,.046f,color);
                            break;
                        case 4:
                            h.Ring(U*1.079f,.279f,.252f,.032f,color,16);
                            h.Box(P(0,.992f,.277f),.074f+style*.039f,.168f,.054f,color);
                            h.Box(P(0,.945f,.315f),.06f+style*.021f,.047f,.013f,Gold);
                            break;
                        case 5:
                            h.Ring(U*.67f,.268f,.247f,.387f,dark,12);
                            for(int n=0;n<4;n++)h.Box(P(0,.747f+n*.083f,.276f),.031f,.031f,.027f,Gold);
                            h.Box(P(-.126f,.989f,.249f),.107f,.05f,.049f,color);
                            break;
                        case 6:
                            if(style==2)h.Box(P(0,1.528f,.405f),.44f,.139f,.037f,dark);
                            else
                            {
                                for(int side=-1;side<=1;side+=2)
                                    if(style==0 || side==1)
                                    {
                                        h.Halo(P(side*.146f,1.515f,.404f),.115f,.034f,Gold,18);
                                        h.Halo(P(side*.146f,1.515f,.397f),.091f,.091f,dark,18);
                                    }
                                if(style==0)h.Box(P(0,1.522f,.405f),.116f,.032f,.04f,Gold);
                            }
                            break;
                    }
                    var mesh=MeshObject(ClothingNames[category][style],h,actors[id]);
                    outfits[id,category*3+style]=mesh;
                    mesh.gameObject.SetActive(false);
                }
            for(int i=1;i<Dye.Length;i++)
            {
                var h=new Hall();
                h.Box(P(0,1.45f,-.017f),.753f,.582f,.597f,Dye[i]);
                h.Ring(U*.517f,.263f,.248f,.54f,Dye[i],12);
                var mesh=MeshObject("Tint",h,actors[id]);
                outfits[id,20+i]=mesh;
                mesh.gameObject.SetActive(false);
            }
        }

        void DressGuest(int id,Guest g)
        {
            for(int n=0;n<28;n++)
            {
                bool on=n<21?((g.outfit>>(2*(n/3)))&3)==n%3+1:g.dye==n-20;
                var piece=outfits[id,n];
                if(piece.gameObject.activeSelf!=on)piece.gameObject.SetActive(on);
            }
        }

        Transform fittingModel;
        Camera fittingCamera;
        RenderTexture fittingImage;
        Transform[] fittingPieces;
        int fittingSeat=-1,fittingLook=-1;
        void DrawFittingPreview(float mid)
        {
            int preview=Orbit.TryOn(Me.outfit,fittingPiece);
            int current=preview|(Me.dye<<14);
            if(Event.current.type==EventType.Repaint)
            {
                if(fittingSeat!=seat)
                {
                    if(fittingModel!=null)Destroy(fittingModel.gameObject);
                    if(fittingCamera==null)
                    {
                        fittingImage=new RenderTexture(168,248,16);
                        fittingCamera=new GameObject("Wardrobe camera").AddComponent<Camera>();
                        fittingCamera.enabled=false;
                        fittingCamera.orthographic=true;
                        fittingCamera.orthographicSize=1.17f;
                        fittingCamera.clearFlags=CameraClearFlags.SolidColor;
                        fittingCamera.backgroundColor=Tone(0x261d38);
                        fittingCamera.targetTexture=fittingImage;
                        fittingCamera.farClipPlane=12;
                        fittingCamera.transform.position=new Vector3(933,1.05f,3.8f);
                        fittingCamera.transform.rotation=Quaternion.LookRotation(new Vector3(-3,-.09f,-3.8f));
                    }
                    fittingModel=Instantiate(actors[seat]);
                    fittingModel.SetPositionAndRotation(new Vector3(930,0,0),Quaternion.identity);
                    fittingPieces=new Transform[28];
                    for(int n=0;n<fittingPieces.Length;n++)fittingPieces[n]=fittingModel.GetChild(outfits[seat,n].GetSiblingIndex());
                    fittingSeat=seat;
                    fittingLook=-1;
                }
                if(fittingLook!=current)
                {
                    for(int n=0;n<fittingPieces.Length;n++)
                        fittingPieces[n].gameObject.SetActive(n<21?((preview>>(2*(n/3)))&3)==n%3+1:Me.dye==n-20);
                    fittingModel.gameObject.SetActive(true);
                    fittingCamera.Render();
                    fittingModel.gameObject.SetActive(false);
                    fittingLook=current;
                }
            }
            if(fittingImage!=null)GUI.DrawTexture(new Rect(mid-452,185,119,176),fittingImage);
        }

        void DrawWardrobe(float mid)
        {
            Rounded(mid-414,135,828,354,16,navy);
            DrawFittingPreview(mid+59);
            Text(mid-280,142,312,36,"ГАРДЕРОБ",21,cream,true);
            Text(mid+104,142,186,36,"БИЛЕТЫ  "+game.tickets,17,gold);
            if(Btn(mid-246,187,42,"‹",tile,43)){wardrobeCategory=(wardrobeCategory+6)%7;fittingPiece=-1;}
            if(Btn(mid+327,187,42,"›",tile,43)){wardrobeCategory=(wardrobeCategory+1)%7;fittingPiece=-1;}
            Text(mid-228,187,456,43,ClothingKinds[wardrobeCategory],20,teal);
            for(int style=0;style<3;style++)
            {
                int piece=wardrobeCategory*3+style;
                float x=mid-248+206*style;
                bool owned=(Me.clothesOwned&(1<<piece))!=0;
                bool on=((Me.outfit>>(2*wardrobeCategory))&3)==style+1;
                if(fittingPiece==piece)Rounded(x-2,234,186,166,13,teal);
                Rounded(x,237,182,160,13,tile);
                GUI.DrawTexture(new Rect(x+72,241,38,38),Badge(Orbit.Goods.Length+piece));
                Text(x,275,182,33,ClothingNames[wardrobeCategory][style],16,StyleColors[style]);
                string action=on?"СНЯТЬ":owned?"НАДЕТЬ":"КУПИТЬ  "+Orbit.ClothingPrice(piece)+" Б.";
                if(Btn(x+9,309,164,fittingPiece==piece?"СБРОСИТЬ ПРИМЕРКУ":"ПРИМЕРИТЬ",tile,33))
                    fittingPiece=fittingPiece==piece?-1:piece;
                if(owned || game.tickets>=Orbit.ClothingPrice(piece))
                {
                    if(Btn(x+9,349,164,action,on?gold:teal,37))
                    {
                        Act(140+piece);
                        fittingPiece=-1;
                    }
                }
                else Text(x+9,349,164,37,action,15,muted);
            }
            Text(mid-397,359,123,29,fittingPiece<0?"ВАШ НАРЯД":"ПРИМЕРКА",13,fittingPiece<0?cream:teal);
            Text(mid-260,407,132,35,"ЦВЕТ КОРПУСА",13,cream);
            for(int i=0;i<Dye.Length;i++)
            {
                float x=mid-124+i*46;
                Rounded(x-2,410,38,38,9,Me.dye==i?Gold:navy);
                if(Btn(x,412,34,"",i==0?colors[seat]:Dye[i],34))Act(170+i);
            }
        }
    }
}
#endif
