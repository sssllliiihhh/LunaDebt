#if UNITY_5_3_OR_NEWER
using UnityEngine;
using static Luna.Hall;

namespace Luna
{
    public partial class Club
    {
        const float MirrorWidth=1.62f,MirrorHeight=2.43f;
        readonly Vector3[] clothingSpots=new Vector3[Orbit.WardrobePieces];
        Transform fittingModel,mirrorGlass;
        Camera fittingCamera;
        RenderTexture fittingImage;
        Material mirrorMaterial;
        Transform[] fittingPieces;
        int fittingSeat=-1;
        float mirrorFrame;

        void ClearFitting()
        {
            trialOutfit=trialMask=0;
            fittingPiece=-1;
        }

        void BuildFittingRoom(Transform shop)
        {
            var p=new Vector3(0,1.43f,Orbit.ShopBack+.246f);
            var frame=new Hall();
            frame.Box(P(0,0,-.033f),MirrorWidth+.18f,MirrorHeight+.18f,.08f,Ink);
            foreach(int side in new[]{-1,1})
            {
                frame.Box(P(side*(MirrorWidth*.5f+.022f),0,.013f),.058f,MirrorHeight+.07f,.052f,Gold);
                frame.Box(P(0,side*(MirrorHeight*.5f+.026f),.014f),MirrorWidth+.096f,.052f,.056f,Gold);
                frame.Box(P(side*(MirrorWidth*.5f+.15f),.11f,.036f),.049f,1.64f,.039f,Mint);
            }
            MeshObject("Mirror frame",frame,shop).localPosition=p;
            var pane=new GameObject("Fitting room mirror");
            mirrorGlass=pane.transform;
            mirrorGlass.SetParent(shop,false);
            mirrorGlass.localPosition=p;
            var mesh=new Mesh{name="Mirror surface"};
            float x=MirrorWidth*.5f,y=MirrorHeight*.5f;
            mesh.vertices=new[]{new Vector3(-x,-y,0),new Vector3(x,-y,0),new Vector3(x,y,0),new Vector3(-x,y,0)};
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            mesh.triangles=new[]{0,1,2,0,2,3};
            pane.AddComponent<MeshFilter>().sharedMesh=mesh;
            mirrorMaterial=new Material(Resources.Load<Shader>("FittingMirror"));
            mirrorMaterial.mainTexture=Texture2D.blackTexture;
            pane.AddComponent<MeshRenderer>().sharedMaterial=mirrorMaterial;
            Inscription(shop,"ПРИМЕРОЧНАЯ",p+new Vector3(0,1.48f,.034f),.162f,Gold).transform.localRotation=Quaternion.Euler(0,180,0);

            float[] heights={1.86f,1.86f,1.43f,1.24f,1.0f,.83f,1.51f};
            var racks=new Hall();
            for(int n=0;n<3;n++)
                racks.Box(P(-2.68f,.64f+n*.47f,-1.21f),.51f,.051f,4.29f,Gold);
            MeshObject("Fitting displays",racks,shop);
            for(int cat=0;cat<ClothingKinds.Length;cat++)
            {
                float z=-3.08f+.616f*cat;
                var label=Inscription(shop,ClothingKinds[cat],new Vector3(-2.39f,2.32f,z),.104f,Gold);
                label.transform.localRotation=Quaternion.Euler(0,-90,0);
                for(int style=0;style<3;style++)
                {
                    int piece=cat*3+style;
                    var slot=new Vector3(-2.53f,.81f+style*.47f,z);
                    var sample=new GameObject(ClothingNames[cat][style]);
                    sample.transform.SetParent(shop,false);
                    sample.transform.localRotation=Quaternion.Euler(0,90,0);
                    sample.transform.localScale=Vector3.one*.43f;
                    sample.transform.localPosition=slot-Vector3.up*(heights[cat]*.43f)-Vector3.right*.09f;
                    sample.AddComponent<MeshFilter>().sharedMesh=outfits[0,piece].GetComponent<MeshFilter>().sharedMesh;
                    sample.AddComponent<MeshRenderer>().sharedMaterial=velvet;
                    clothingSpots[piece]=shop.TransformPoint(slot);
                }
            }
        }

        int ClothingAtRay(Ray ray)
        {
            if(!game.AtShop(Me))return -1;
            int best=-1;
            float error=.205f*.205f;
            for(int i=0;i<clothingSpots.Length;i++)
            {
                Vector3 offset=clothingSpots[i]-ray.origin;
                float depth=Vector3.Dot(offset,ray.direction);
                if(depth<.15f || depth>2.35f)continue;
                float gap=(offset-depth*ray.direction).sqrMagnitude;
                if(gap<error){best=i;error=gap;}
            }
            return best;
        }

        int LookAtClothing()=>ClothingAtRay(cam.ViewportPointToRay(new Vector3(.5f,.5f,0)));

        void TryClothing(int piece)
        {
            if(!game.AtShop(Me) || piece<0 || piece>=Orbit.WardrobePieces)return;
            int shift=2*(piece/3);
            trialMask|=3<<shift;
            trialOutfit=Orbit.TryOn(trialOutfit,piece);
            fittingPiece=piece;
        }

        void DrawFittingControls(float mid)
        {
            if(!game.AtShop(Me) || shopOpen || watch>=0)return;
            var ev=Event.current;
            if(ev.type==EventType.MouseDown && ev.button==0 && ev.mousePosition.y>95 && ev.mousePosition.y<410 &&
                ev.mousePosition.x>200 && ev.mousePosition.x<width-160)
            {
                Vector3 pixel=GUI.matrix.MultiplyPoint3x4(ev.mousePosition);
                int tapped=ClothingAtRay(cam.ScreenPointToRay(new Vector3(pixel.x,Screen.height-pixel.y,0)));
                if(tapped>=0){TryClothing(tapped);ev.Use();}
            }
            int target=LookAtClothing();
            if(target>=0 && Btn(mid-156,315,312,"ПРИМЕРИТЬ  "+ClothingNames[target/3][target%3],teal,41))
                TryClothing(target);

            bool mirrorNearby=Me.z<Orbit.ShopBack+3.15f && Mathf.Abs(Me.x-Orbit.ShopX)<1.1f;
            if(mirrorNearby)
            {
                for(int i=0;i<Dye.Length;i++)
                {
                    float x=mid-147+i*37;
                    Rounded(x-2,96,35,34,8,Me.dye==i?Gold:navy);
                    if(Btn(x,98,31,"",i==0?colors[seat]:Dye[i],30))Act(170+i);
                }
            }
            if(fittingPiece<0)return;
            int piece=fittingPiece;
            bool owned=(Me.clothesOwned&(1<<piece))!=0;
            bool worn=((Me.outfit>>(2*(piece/3)))&3)==piece%3+1;
            int price=Orbit.ClothingPrice(piece);
            Rounded(mid-223,372,446,91,12,navy);
            Text(mid-213,376,426,34,"ПРИМЕРКА  ·  "+ClothingNames[piece/3][piece%3],15,gold);
            if(Btn(mid-211,414,124,"СБРОСИТЬ",tile,36))ClearFitting();
            if(mirrorNearby || game.AtShopCounter(Me))
            {
                string action=owned?(worn?"СНЯТЬ":"НАДЕТЬ"):"КУПИТЬ  /  "+price+" Б.";
                if(owned || game.tickets>=price)
                {
                    if(Btn(mid-77,414,283,action,teal,36))
                    {
                        Act(140+piece);
                        trialMask&=~(3<<(2*(piece/3)));
                        fittingPiece=-1;
                        for(int cat=0;cat<7;cat++)
                            if((trialMask&(3<<(2*cat)))!=0){fittingPiece=cat*3+((trialOutfit>>(2*cat))&3)-1;break;}
                    }
                }
                else Text(mid-72,414,278,36,"Нужно билетов  "+price,15,muted);
            }
            else Text(mid-79,414,290,36,"Подойдите к зеркалу у задней стены",13,cream);
        }

        void LateUpdate()
        {
            if(menu || Me==null || mirrorGlass==null || !game.AtShop(Me) || watch>=0)
            {
                if(fittingWasInShop)ClearFitting();
                fittingWasInShop=false;
                return;
            }
            fittingWasInShop=true;
            Vector3 pane=mirrorGlass.position,eyePos=cam.transform.position;
            float distance=eyePos.z-pane.z;
            if(distance<.30f || distance>5.9f || Vector3.Dot(cam.transform.forward,(pane-eyePos).normalized)<.35f ||
                Time.unscaledTime<mirrorFrame)return;
            mirrorFrame=Time.unscaledTime+1f/30;
            if(fittingCamera==null)
            {
                fittingImage=new RenderTexture(320,480,16);
                fittingCamera=new GameObject("Mirror camera").AddComponent<Camera>();
                fittingCamera.enabled=false;
                fittingCamera.clearFlags=CameraClearFlags.SolidColor;
                fittingCamera.backgroundColor=Tone(0x282035);
                fittingCamera.targetTexture=fittingImage;
                fittingCamera.cullingMask=cam.cullingMask;
                mirrorMaterial.mainTexture=fittingImage;
            }
            if(fittingSeat!=seat)
            {
                if(fittingModel!=null)Destroy(fittingModel.gameObject);
                fittingModel=Instantiate(actors[seat]);
                fittingPieces=new Transform[OutfitMeshes];
                for(int i=0;i<fittingPieces.Length;i++)fittingPieces[i]=fittingModel.GetChild(outfits[seat,i].GetSiblingIndex());
                fittingSeat=seat;
            }

            int preview=(Me.outfit&~trialMask)|(trialOutfit&trialMask);
            for(int i=0;i<fittingPieces.Length;i++)fittingPieces[i].gameObject.SetActive(Orbit.OutfitVisible(preview,Me.dye,i));
            fittingModel.SetPositionAndRotation(Cottage+new Vector3(Me.x,Me.height,Me.z),Quaternion.Euler(0,yaw,0));
            fittingModel.gameObject.SetActive(true);
            var reflected=new Vector3(eyePos.x,eyePos.y,pane.z-distance);
            fittingCamera.transform.SetPositionAndRotation(reflected,Quaternion.identity);
            float near=distance+.024f,ratio=near/distance;
            float left=(pane.x-MirrorWidth*.5f-reflected.x)*ratio,right=(pane.x+MirrorWidth*.5f-reflected.x)*ratio;
            float bottom=(pane.y-MirrorHeight*.5f-reflected.y)*ratio,top=(pane.y+MirrorHeight*.5f-reflected.y)*ratio;
            fittingCamera.projectionMatrix=Matrix4x4.Frustum(left,right,bottom,top,near,near+12);
            bool showHands=hands.gameObject.activeSelf;
            hands.gameObject.SetActive(false);
            mirrorGlass.gameObject.SetActive(false);
            try { fittingCamera.Render(); }
            finally
            {
                mirrorGlass.gameObject.SetActive(true);
                hands.gameObject.SetActive(showHands);
                fittingModel.gameObject.SetActive(false);
            }
        }
    }
}
#endif
