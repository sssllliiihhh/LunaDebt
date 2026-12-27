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
        Material mirrorMaterial;
        Transform[] fittingPieces;
        int fittingSeat=-1;
        readonly Transform[] mirrorGloves=new Transform[2],mirrorShoulders=new Transform[2],mirrorFeet=new Transform[2];
        readonly MeshFilter[] mirrorCuffs=new MeshFilter[2],mirrorSleeves=new MeshFilter[2];
        Transform mirrorLips,mirrorMouth;

        void FitReflection()
        {
            for(int i=0;i<2;i++)
            {
                var arm=i==0?leftArms[seat]:arms[seat];
                var shoulder=mirrorShoulders[i]=fittingModel.GetChild(arm.GetSiblingIndex());
                shoulder.GetChild(0).gameObject.SetActive(false);
                mirrorSleeves[i]=shoulder.GetComponent<MeshFilter>();
                mirrorFeet[i]=fittingModel.GetChild(boots[seat*2+i].GetSiblingIndex());
                var glove=mirrorGloves[i]=Instantiate(gloves[i],fittingModel,false);
                mirrorCuffs[i]=glove.GetChild(wristFabric[i].transform.GetSiblingIndex()).GetComponent<MeshFilter>();
            }
            mirrorMouth=fittingModel.GetChild(mouths[seat].GetSiblingIndex());
            mirrorLips=fittingModel.GetChild(resting[seat].GetSiblingIndex());
        }

        void ReflectPose(Vector3 feet,Quaternion local)
        {
            // Work in the player's upright frame. The mirrored parent provides the plane reflection.
            for(int i=0;i<2;i++)
            {
                var hand=mirrorGloves[i];
                hand.localPosition=local*(gloves[i].position-feet);
                hand.localRotation=local*gloves[i].rotation;
                hand.localScale=gloves[i].localScale;
                for(int j=0;j<5;j++)
                {
                    var digit=hand.GetChild(digitsRig[i,j].GetSiblingIndex());
                    digit.localRotation=digitsRig[i,j].localRotation;
                    digit.GetChild(0).localRotation=tipsRig[i,j].localRotation;
                }
                if(mirrorCuffs[i].sharedMesh!=cuffs[currentCut])
                    mirrorCuffs[i].sharedMesh=cuffs[currentCut];
                if(mirrorSleeves[i].sharedMesh!=upperSleeves[currentCut])
                    mirrorSleeves[i].sharedMesh=upperSleeves[currentCut];
                AlignSleeve(mirrorShoulders[i],hand);
                mirrorFeet[i].localRotation=Quaternion.Euler((i==0?27:-27)*Mathf.Sin(stride)*pad.magnitude,0,0);
            }
            mirrorMouth.gameObject.SetActive(mouths[seat].gameObject.activeSelf);
            mirrorLips.gameObject.SetActive(resting[seat].gameObject.activeSelf);
            mirrorMouth.localPosition=mouths[seat].localPosition;
            mirrorMouth.localScale=mouths[seat].localScale;
        }

        void ClearFitting()
        {
            trialOutfit=trialMask=0;
            fittingPiece=-1;
        }

        void BuildFittingRoom(Transform shop)
        {
            var p=new Vector3(0,1.43f,Orbit.ShopBack+.246f);
            var frame=new Hall();
            foreach(int side in new[]{-1,1})
            {
                frame.Box(P(side*(MirrorWidth*.5f+.022f),0,.013f),.058f,MirrorHeight+.07f,.052f,Gold);
                frame.Box(P(0,side*(MirrorHeight*.5f+.026f),.014f),MirrorWidth+.096f,.052f,.056f,Gold);
                frame.Box(P(side*(MirrorWidth*.5f+.15f),.11f,.036f),.049f,1.64f,.039f,Mint);
            }
            MeshObject("Mirror frame",frame,shop).localPosition=p;
            var backing=new Hall();
            backing.Box(P(0,0,-.115f),MirrorWidth,MirrorHeight,.005f,0x74788d);
            backing.Box(P(-.51f,.02f,-.112f),.024f,MirrorHeight-.05f,.003f,0x8d93a3);
            backing.Box(P(.53f,.02f,-.112f),.021f,MirrorHeight-.05f,.003f,0x8d93a3);
            mirrorGlass=MeshObject("Mirror backing",backing,shop);
            mirrorGlass.localPosition=p;
            mirrorMaterial=new Material(Resources.Load<Shader>("FittingMirror"));
            Vector3 center=mirrorGlass.position;
            mirrorMaterial.SetVector("_MirrorCenter",new Vector4(center.x,center.y,center.z,0));
            mirrorMaterial.SetVector("_MirrorSize",new Vector4(MirrorWidth*.5f,MirrorHeight*.5f,0,0));
            Inscription(shop,"ПРИМЕРОЧНАЯ",p+new Vector3(0,1.48f,.034f),.162f,Gold).transform.localRotation=Quaternion.Euler(0,180,0);

            var racks=new Hall();
            for(int n=0;n<4;n++)
            {
                float y=.48f+n*.47f;
                racks.Box(P(-2.69f,y,-1.51f),.51f,.048f,4.83f,0x47273b);
                racks.Box(P(-2.429f,y,-1.51f),.02f,.025f,4.83f,Gold);
            }

            for(int cat=0;cat<ClothingKinds.Length;cat++)
            {
                float z=-3.61f+.6f*(cat>Orbit.SuitCategory?cat+1:cat);
                bool suit=cat==Orbit.SuitCategory;
                var label=Inscription(shop,ClothingKinds[cat],new Vector3(-2.39f,2.53f,z+(suit?.3f:0)),.103f,Gold);
                label.transform.localRotation=Quaternion.Euler(0,-90,0);
                for(int style=0;style<ClothingNames[cat].Length;style++)
                {
                    int piece=Orbit.ClothingId(cat,style+1);
                    int row=suit?style%3+1:style;
                    var slot=new Vector3(-2.57f,.708f+row*.47f,z+(suit && style>=3?.6f:0));
                    var mesh=outfits[0,piece].GetComponent<MeshFilter>().sharedMesh;
                    var sample=MeshObject(PieceName(piece),mesh,shop);
                    sample.localRotation=Quaternion.Euler(0,90,0);
                    var size=mesh.bounds.size;
                    float scale=Mathf.Min(1.7f,Mathf.Min(.43f/Mathf.Max(size.x,size.z),.338f/size.y));
                    sample.localScale=Vector3.one*scale;
                    sample.localPosition=slot-sample.localRotation*mesh.bounds.center*scale;
                    float baseY=.508f+row*.47f;
                    float stand=.2f-size.y*scale*.5f;
                    racks.Ring(P(-2.57f,baseY,z+(suit && style>=3?.6f:0)),.127f,0,.017f,0xc5986a,16);
                    if(cat==2 || cat==3 || cat==6)
                    {
                        float support=slot.x-size.z*scale*.5f-.035f;
                        racks.Box(P(support,baseY+.102f,slot.z),.021f,.203f,.025f,Gold);
                        racks.Box(P(support,slot.y,slot.z),.025f,.233f,.466f,cat==2?0xca9574:0x233349);
                        racks.Box(P(support+.012f,slot.y+.118f,slot.z),.013f,.012f,.463f,Gold);
                    }
                    else racks.Box(P(-2.576f,baseY+stand*.5f+.02f,slot.z),.02f,stand+.04f,.024f,Gold);
                    clothingSpots[piece]=shop.TransformPoint(slot);
                }
            }
            MeshObject("Fitting displays",racks,shop);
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
                if(depth<.15f || depth>2.95f)continue;
                float gap=(offset-depth*ray.direction).sqrMagnitude;
                if(gap<error){best=i;error=gap;}
            }
            return best;
        }

        int LookAtClothing()=>ClothingAtRay(cam.ViewportPointToRay(new Vector3(.5f,.5f,0)));

        void TryClothing(int piece)
        {
            if(!game.AtShop(Me) || piece<0 || piece>=Orbit.WardrobePieces)return;
            trialMask|=Orbit.StyleMask(Orbit.ClothingCategory(piece));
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
            if(target>=0 && Btn(mid-156,315,312,"ПРИМЕРИТЬ  "+PieceName(target),teal,41))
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
            if(wardrobe!=null && wardrobe.unsaved)
                Text(mid-210,381,420,35,"Не удалось сохранить гардероб. Повторяем…",15,pink);
            if(fittingPiece<0)return;
            int piece=fittingPiece;
            bool ready=Me.clothesLoaded && Me.styleLoaded;
            bool owned=(Me.clothesOwned&(1<<piece))!=0;
            bool worn=Orbit.WornStyle(Me.outfit,Orbit.ClothingCategory(piece))==Orbit.ClothingStyle(piece);
            int price=Orbit.ClothingPrice(piece);
            Rounded(mid-223,430,446,91,12,navy);
            string title=!ready?"ЗАГРУЗКА":owned?"УЖЕ КУПЛЕНО":"ПРИМЕРКА";
            Text(mid-213,434,426,34,title+"  ·  "+PieceName(piece),15,owned?teal:gold);
            if(Btn(mid-211,472,124,"СБРОСИТЬ",tile,36))ClearFitting();
            if(!ready)return;
            if(mirrorNearby || game.AtShopCounter(Me))
            {
                string action=owned?(worn?"СНЯТЬ":"НАДЕТЬ"):"КУПИТЬ НАВСЕГДА  /  "+price+" Б.";
                if(owned || game.tickets>=price)
                {
                    if(Btn(mid-77,472,283,action,teal,36))
                    {
                        Act(140+piece);
                        trialMask&=~Orbit.StyleMask(Orbit.ClothingCategory(piece));
                        fittingPiece=-1;
                        for(int cat=0;cat<7;cat++)
                            if((trialMask&Orbit.StyleMask(cat))!=0)
                            {
                                fittingPiece=Orbit.ClothingId(cat,Orbit.WornStyle(trialOutfit,cat));
                                break;
                            }
                    }
                }
                else Text(mid-72,472,278,36,"Нужно билетов  "+price,15,muted);
            }
            else Text(mid-79,472,290,36,"Подойдите к зеркалу у задней стены",13,cream);
        }

        void LateUpdate()
        {
            UpdateEmotes();
            bool inShop=!menu && Me!=null && game.AtShop(Me);
            if(!inShop && fittingWasInShop)ClearFitting();
            fittingWasInShop=inShop;
            if(menu || Me==null || game.phase!=1 || currentCut<0 || game.route!=Orbit.Stop.Home || mirrorGlass==null || watch>=0)
            {
                if(fittingModel!=null && fittingModel.gameObject.activeSelf)fittingModel.gameObject.SetActive(false);
                return;
            }

            Vector3 pane=mirrorGlass.position;
            Vector3 position=Cottage+new Vector3(Me.x,Me.height,Me.z);
            float distance=position.z-pane.z;
            if(distance<.15f || distance>6 || Mathf.Abs(position.x-pane.x)>3.1f)
            {
                if(fittingModel!=null && fittingModel.gameObject.activeSelf)fittingModel.gameObject.SetActive(false);
                return;
            }
            if(fittingSeat!=seat)
            {
                if(fittingModel!=null)Destroy(fittingModel.gameObject);
                fittingModel=Instantiate(actors[seat]);
                fittingModel.name="Mirror reflection";
                fittingPieces=new Transform[OutfitMeshes];
                for(int i=0;i<fittingPieces.Length;i++)
                    fittingPieces[i]=fittingModel.GetChild(outfits[seat,i].GetSiblingIndex());
                FitReflection();
                foreach(var mesh in fittingModel.GetComponentsInChildren<MeshRenderer>(true))
                    mesh.sharedMaterial=mirrorMaterial;
                fittingSeat=seat;
            }

            // Cancel the body turn when converting the live hands to local space.
            // The reflected root then applies the turn exactly once, with reversed yaw.
            var pose=new GesturePose(Me);
            var facing=pose.Facing(yaw);
            var reflectedFacing=new Quaternion(-facing.x,-facing.y,facing.z,facing.w);
            position+=pose.Offset();
            distance=position.z-pane.z;
            ReflectPose(position,Quaternion.Inverse(facing));
            int preview=PreviewLook;
            for(int i=0;i<fittingPieces.Length;i++)
            {
                bool visible=ShowPiece(preview,Me.dye,i);
                if(fittingPieces[i].gameObject.activeSelf!=visible)fittingPieces[i].gameObject.SetActive(visible);
            }
            position.z=pane.z-distance;
            fittingModel.SetPositionAndRotation(position,reflectedFacing);
            fittingModel.localScale=new Vector3(1,1,-1);
            if(!fittingModel.gameObject.activeSelf)fittingModel.gameObject.SetActive(true);
        }
    }
}
#endif
