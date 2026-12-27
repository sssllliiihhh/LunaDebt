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
        const int OutfitMeshes=31;
        readonly Transform[,] outfits=new Transform[6,OutfitMeshes];
        int bagPage;
        bool shopOpen;
        int fittingPiece=-1,trialOutfit,trialMask;
        bool fittingWasInShop;

        void CloseShop()
        {
            shopOpen=false;
            ClearFitting();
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
                            if(style==0)
                            {
                                h.Ring(U*1.783f,.334f,0,.126f,color,20);
                                h.Box(P(0,1.802f,.286f),.46f,.041f,.34f,dark);
                                h.Ring(U*1.91f,.032f,0,.014f,Gold,10);
                            }
                            else if(style==1)
                            {
                                h.Ring(U*1.782f,.423f,0,.053f,dark,24);
                                h.Ring(U*1.835f,.328f,0,.194f,dark,24);
                                h.Ring(U*1.859f,.333f,.313f,.047f,color,24);
                                h.Ring(U*2.029f,.263f,0,.044f,dark,24);
                            }
                            else
                            {
                                h.Ring(U*1.782f,.371f,.313f,.113f,Gold,20);
                                for(int tooth=0;tooth<5;tooth++)
                                {
                                    var radial=Dir(tooth*Tau/5);
                                    VTooth(h,radial,color);
                                }
                            }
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
            for(int style=0;style<3;style++)
            {
                var hair=new Hall();
                int color=StyleColors[style];
                // The ends remain visible below the hat while the crown stays inside it.
                hair.Box(P(0,1.745f,-.186f),.51f,.07f,.26f,Shade(color,.62f));
                for(int side=-1;side<=1;side+=2)
                    for(int n=0;n<=style;n++)
                        hair.Box(P(side*.285f,1.747f-.024f*n,-.14f+n*.058f),
                            .075f,.051f,.21f-n*.027f,n%2==0?color:Shade(color,.63f));
                var trim=MeshObject("Hair under hat",hair,actors[id]);
                outfits[id,28+style]=trim;
                trim.gameObject.SetActive(false);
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

        static void VTooth(Hall h,System.Numerics.Vector3 radial,int color)
        {
            var point=radial*.34f+U*1.895f;
            var across=System.Numerics.Vector3.Cross(U,radial)*.089f;
            h.Tri(point-across,point+U*.16f+radial*.012f,point+across,color);
            h.Tri(point+across,point+U*.16f+radial*.012f,point-across,Shade(color,.81f));
        }

        void DressGuest(int id,Guest g)
        {
            for(int n=0;n<OutfitMeshes;n++)
            {
                bool on=Orbit.OutfitVisible(g.outfit,g.dye,n);
                var piece=outfits[id,n];
                if(piece.gameObject.activeSelf!=on)piece.gameObject.SetActive(on);
            }
        }

    }
}
#endif
