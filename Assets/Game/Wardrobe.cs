#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;

namespace Luna
{
    public partial class Club
    {
        static readonly string[] ClothingKinds={"Шляпы","Причёски","Усы","Бороды","На шею","Костюмы","На лицо"};
        static readonly string[][] ClothingNames={
            new[]{"Кепка","Котелок","Корона","Берет"},new[]{"Гребень","Волна","Кудри","Каре"},
            new[]{"Щётка","Подкова","Завитки","Карандаш"},new[]{"Клин","Бакенбарды","Пышная","Эспаньолка"},
            new[]{"Галстук","Шарф","Медальон","Бабочка"},new[]{"Жилет","Мундир","Пиджак","Тренч","Бомбер","Смокинг"},
            new[]{"Очки","Монокль","Маска","Авиаторы"}};
        static readonly int[] Dye={0,0x68bca9,0xca725a,0x898bda,0xdba743,0x70a1d3,0x8cbb61,0xc993b1};
        static readonly int[] StyleColors={0x72c6c1,0xd48d6c,0xd7b362,0xad65a5,0x605db1,0xf7edd7};
        const int HouseJacket=Orbit.CompactHair+4, HouseShell=HouseJacket+1, OutfitMeshes=HouseShell+1;
        int PreviewLook=>(Me.outfit&~trialMask)|(trialOutfit&trialMask);
        static string PieceName(int piece)=>ClothingNames[Orbit.ClothingCategory(piece)][Orbit.ClothingStyle(piece)-1];
        static bool ShowPiece(int look,int dye,int n)=>n==HouseJacket?Orbit.WornStyle(look,Orbit.SuitCategory)==0:
            n==HouseShell?dye==0:Orbit.OutfitVisible(look,dye,n);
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

        // The permanent collection only grows. Equipping a costume or taking it off
        // changes the selected look without replacing the player's collection.
        sealed class WardrobeProfile
        {
            readonly string path;
            public int owned { get; private set; }
            public int look { get; private set; }
            public bool unsaved { get; private set; }
            float retryAt;
            public WardrobeProfile():this(System.IO.Path.Combine(Application.persistentDataPath,"wardrobe.v1"),
                PlayerPrefs.GetInt("wardrobe_owned"),PlayerPrefs.GetInt("wardrobe_look")) {}

            public WardrobeProfile(string file,int legacyOwned,int legacyLook)
            {
                path=file;
                bool primary=Read(path,out int unlocked,out int selected);
                bool backup=Read(path+".bak",out int spare,out int previous);
                owned=unlocked|spare|(legacyOwned&Orbit.WardrobeMask);
                look=primary?selected:backup?previous:legacyLook;
                if(owned!=unlocked || owned!=spare || (owned!=0 || look!=0) && (!primary || !backup))Save();
            }

            static bool Read(string file,out int purchases,out int selected)
            {
                purchases=selected=0;
                try
                {
                    if(!System.IO.File.Exists(file))return false;
                    var fields=System.IO.File.ReadAllText(file).Split('|');
                    if(fields.Length!=3 || fields[2]!="v1" ||
                        !int.TryParse(fields[0],out int mask) || mask<0 || mask>Orbit.WardrobeMask ||
                        !int.TryParse(fields[1],out int style) || style<0 || style>0xffffff)return false;
                    purchases=mask;selected=style;
                    return true;
                }
                catch(System.Exception ex) when(ex is System.IO.IOException || ex is System.UnauthorizedAccessException)
                {
                    Debug.LogWarning("Wardrobe read failed: "+ex.Message);
                    return false;
                }
            }

            void Save()
            {
                try
                {
                    // Another game instance can also have bought clothes on this device.
                    Read(path,out int current,out _);
                    Read(path+".bak",out int spare,out _);
                    owned|=current|spare;
                    string data=owned+"|"+look+"|v1";
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                    System.IO.File.WriteAllText(path,data);
                    System.IO.File.WriteAllText(path+".bak",data);
                    unsaved=false;
                }
                catch(System.Exception ex) when(ex is System.IO.IOException || ex is System.UnauthorizedAccessException)
                {
                    unsaved=true;
                    retryAt=Time.realtimeSinceStartup+5;
                    Debug.LogWarning("Wardrobe save failed: "+ex.Message);
                }
            }
            public void Confirm(Guest g)
            {
                if(g==null || !g.clothesLoaded || !g.styleLoaded)return;
                int combined=owned|(g.clothesOwned&Orbit.WardrobeMask);
                int selected=(g.clothesOwned&owned)==owned?g.outfit|(g.dye<<14):look;
                if(combined==owned && selected==look && (!unsaved || Time.realtimeSinceStartup<retryAt))return;
                owned=combined;look=selected;
                Save();
            }
        }
        WardrobeProfile wardrobe;
        void SyncWardrobe()
        {
            var g=Me;
            if(menu || g==null)return;
            wardrobe??=new WardrobeProfile();
            void Send(int action,int value)
            {
                if(wire==null)game.Action(seat,action,value);
                else wire.Action(action,value);
            }
            if(!g.clothesLoaded)Send(200,wardrobe.owned);
            if(g.clothesLoaded && !g.styleLoaded)Send(201,wardrobe.look);
            wardrobe.Confirm(g);
        }

        static void LockOfHair(Hall h,float x,float y,float z,float w,float height,float depth,float tilt,int tint)
        {
            float c=Mathf.Cos(tilt),s=Mathf.Sin(tilt);
            System.Numerics.Vector3 Point(int row,int i)
            {
                float a=Tau*i/10,b=Tau*(row/10f-.25f);
                float dx=w*Mathf.Cos(a)*Mathf.Cos(b),dy=height*Mathf.Sin(b);
                return P(x+c*dx-s*dy,y+c*dy+s*dx,z+depth*Mathf.Sin(a)*Mathf.Cos(b));
            }
            for(int row=0;row<5;row++)
                for(int i=0;i<10;i++)
                    h.Quad(Point(row,i),Point(row,i+1),Point(row+1,i+1),Point(row+1,i),
                        Shade(tint,.61f+.123f*row-.09f*Mathf.Cos(Tau*i/10)));
        }

        void BuildWardrobe(int id)
        {
            void AddPiece(int n,string label,Hall art)
            {
                var mesh=MeshObject(label,art,actors[id]);
                outfits[id,n]=mesh;
                mesh.gameObject.SetActive(false);
            }
            var shell=new Hall();
            Shell(shell,colors[id]);
            AddPiece(HouseShell,"Enamel",shell);
            if(id!=0)
            {
                for(int n=0;n<HouseShell;n++)outfits[id,n]=Instantiate(outfits[0,n],actors[id],false);
                return;
            }
            var standard=new Hall();
            Jacket(standard,0);
            AddPiece(HouseJacket,"House jacket",standard);
            for(int category=0;category<ClothingKinds.Length;category++)
                for(int style=0;style<ClothingNames[category].Length;style++)
                {
                    var h=new Hall();
                    int color=StyleColors[style],dark=Shade(color,.57f);
                    switch(category)
                    {
                        case 0:
                            if(style==3)
                            {
                                h.Ring(U*1.728f,.309f,0,.055f,Ink,24);
                                h.Ring(P(-.045f,1.78f,0),.362f,0,.09f,color,24);
                                h.Ring(P(-.062f,1.87f,0),.277f,0,.047f,dark,24);
                                h.Halo(P(-.105f,1.816f,.36f),.036f,.036f,Gold,12);
                            }
                            else if(style==0)
                            {
                                h.Ring(U*1.727f,.334f,0,.182f,color,20);
                                h.Box(P(0,1.802f,.286f),.46f,.041f,.34f,dark);
                                h.Ring(U*1.91f,.032f,0,.014f,Gold,10);
                            }
                            else if(style==1)
                            {
                                h.Ring(U*1.727f,.423f,0,.108f,dark,24);
                                h.Ring(U*1.835f,.328f,0,.194f,dark,24);
                                h.Ring(U*1.859f,.333f,.313f,.047f,color,24);
                                h.Ring(U*2.029f,.263f,0,.044f,dark,24);
                            }
                            else
                            {
                                h.Ring(U*1.727f,.371f,.288f,.168f,Gold,20);
                                for(int tooth=0;tooth<5;tooth++)
                                {
                                    var radial=Dir(tooth*Tau/5);
                                    VTooth(h,radial,color);
                                }
                            }
                            break;
                        case 1:
                            Cut(h,dark,(1.691f,.329f,.279f),(1.76f,.341f,.292f),(1.805f,.275f,.249f));
                            if(style==3)
                            {
                                for(int side=-1;side<=1;side+=2)
                                {
                                    LockOfHair(h,.14f*side,1.762f,.071f,.219f,.105f,.26f,-side*.32f,color);
                                    LockOfHair(h,.338f*side,1.605f,.202f,.062f,.243f,.125f,side*.064f,dark);
                                }
                            }
                            else if(style==1)
                            {
                                for(int k=0;k<4;k++)
                                    LockOfHair(h,-.185f+.118f*k,1.762f+.022f*k,.103f,.123f,.148f,.238f,-.68f,
                                        Shade(color,.83f+.064f*k));
                            }
                            else if(style==2)
                            {
                                for(int k=-3;k<=3;k++)
                                {
                                    float peak=1-Mathf.Abs(k)/3f;
                                    LockOfHair(h,k*.09f,1.737f+peak*.091f,.098f+peak*.032f,.109f,
                                        .118f,.219f,.32f*k,k%2==0?color:Shade(color,.84f));
                                }
                            }
                            else
                            {
                                for(int k=0;k<5;k++)
                                    LockOfHair(h,0,1.863f-.026f*k,.217f-.106f*k,.094f,.169f,.103f,-.26f,
                                        k%2==0?color:Shade(color,.85f));
                            }
                            break;
                        case 2:
                            for(int side=-1;side<=1;side+=2)
                            {
                                if(style==3)
                                    h.Tri(P(0,1.43f,.391f),P(side*.158f,1.402f,.391f),P(side*.023f,1.411f,.391f),Ink);
                                else
                                {
                                    h.Box(P(side*.086f,1.428f,.392f),.157f,.035f,.022f,dark);
                                    if(style==1)h.Box(P(side*.151f,1.384f,.392f),.036f,.115f,.029f,color);
                                    if(style==2)h.Halo(P(side*.169f,1.457f,.405f),.043f,.023f,dark,14);
                                }
                            }
                            break;
                        case 3:
                            if(style==3)
                            {
                                h.Tri(P(-.087f,1.273f,.368f),P(.087f,1.273f,.368f),P(0,1.118f,.322f),dark);
                                h.Box(P(0,1.269f,.357f),.063f,.028f,.034f,color);
                            }
                            else if(style==1)
                            {
                                foreach(int side in new[]{-1,1})h.Box(P(.284f*side,1.35f,.325f),.073f,.224f,.104f,dark);
                            }
                            else
                            {
                                h.Box(P(0,1.218f,.328f),.24f+style*.13f,.124f,.085f,dark);
                                h.Box(P(0,1.153f-style*.018f,.324f),.14f+style*.106f,.098f,.086f,color);
                            }
                            break;
                        case 4:
                            if(style==3)
                            {
                                for(int side=-1;side<=1;side+=2)
                                    h.Quad(P(0,1.087f,.236f),P(side*.117f,1.142f,.228f),
                                        P(side*.11f,1.016f,.228f),P(0,1.063f,.236f),0xcd375a);
                                h.Box(P(0,1.079f,.234f),.055f,.056f,.038f,Gold);
                            }
                            else if(style==1)
                            {
                                Cut(h,color,(1.062f,.205f,.2f),(1.14f,.214f,.214f),(1.186f,.182f,.194f));
                                h.Box(P(.098f,.964f,.228f),.093f,.307f,.04f,dark);
                                h.Box(P(.098f,.848f,.25f),.093f,.026f,.012f,Pearl);
                            }
                            else if(style==2)
                            {
                                for(int side=-1;side<=1;side+=2)
                                    h.Quad(P(.148f*side,1.119f,.209f),P(.131f*side,1.119f,.209f),
                                        P(0,.918f,.222f),P(0,.895f,.222f),Gold);
                                h.Halo(P(0,.897f,.225f),.057f,.057f,Gold,18);
                                h.Halo(P(0,.897f,.228f),.036f,.036f,Ink,18);
                            }
                            else
                            {
                                h.Box(P(0,1.076f,.212f),.062f,.046f,.025f,dark);
                                h.Quad(P(-.018f,1.057f,.216f),P(.018f,1.057f,.216f),P(.043f,.875f,.216f),P(-.043f,.875f,.216f),color);
                                h.Tri(P(-.043f,.875f,.216f),P(.043f,.875f,.216f),P(0,.831f,.216f),dark);
                            }
                            break;
                        case 5:
                            Jacket(h,style+1);
                            break;
                        case 6:
                            if(style==3)
                            {
                                for(int side=-1;side<=1;side+=2)
                                {
                                    float x=side*.135f;
                                    h.Halo(P(x,1.507f,.397f),.109f,.109f,Gold,20);
                                    h.Halo(P(x,1.507f,.403f),.094f,.094f,0x253352,20);
                                    h.Quad(P(x-.08f,1.506f,.407f),P(x-.044f,1.568f,.407f),P(x+.063f,1.568f,.407f),P(x+.018f,1.506f,.407f),0x559299);
                                }
                                h.Box(P(0,1.549f,.397f),.118f,.016f,.011f,Gold);
                                break;
                            }
                            if(style==2)h.Box(P(0,1.528f,.405f),.44f,.139f,.037f,dark);
                            else
                            {
                                for(int side=-1;side<=1;side+=2)
                                    if(style==0 || side==1)
                                    {
                                        h.Halo(P(side*.146f,1.515f,.404f),.115f,.034f,Gold,18);
                                        if(style==0)h.Halo(P(side*.146f,1.515f,.397f),.091f,.091f,dark,18);
                                    }
                                if(style==0)h.Box(P(0,1.522f,.405f),.116f,.032f,.04f,Gold);
                            }
                            break;
                    }
                    AddPiece(Orbit.ClothingId(category,style+1),ClothingNames[category][style],h);
                }
            for(int style=0;style<4;style++)
            {
                var hair=new Hall();
                int color=StyleColors[style];
                // The ends remain visible below the hat while the crown stays inside it.
                hair.Box(P(0,1.699f,-.186f),.51f,.07f,.26f,Shade(color,.62f));
                for(int side=-1;side<=1;side+=2)
                    for(int n=0;n<=style;n++)
                        hair.Box(P(side*.31f,1.698f-.024f*n,-.14f+n*.058f),
                            .075f,.051f,.21f-n*.027f,n%2==0?color:Shade(color,.63f));
                AddPiece(Orbit.CompactHair+style,"Hair under hat",hair);
            }
            for(int i=1;i<Dye.Length;i++)
            {
                var h=new Hall();
                Shell(h,Dye[i]);
                AddPiece(Orbit.WardrobePieces+i-1,"Enamel tint",h);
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
            DressArms(id,Orbit.WornStyle(g.outfit,Orbit.SuitCategory));
            for(int n=0;n<OutfitMeshes;n++)
            {
                bool on=ShowPiece(g.outfit,g.dye,n);
                var piece=outfits[id,n];
                if(piece.gameObject.activeSelf!=on)piece.gameObject.SetActive(on);
            }
        }

    }
}
#endif
