#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE)
using System.Collections;
using System.IO;
using UnityEngine;

namespace Luna
{
    public partial class Club
    {

        // Run in three separate development players. Keep the user's wardrobe untouched.
        void CheckWardrobeSave(int pass)
        {
            string path=Path.Combine(Application.persistentDataPath,"qa_luna_permanent_v1.test");
            void Check(bool ok,string reason)
            {
                if(!ok)throw new System.Exception(reason);
            }
            int old=Orbit.ClothingId(Orbit.SuitCategory,1);
            int suit=Orbit.ClothingId(Orbit.SuitCategory,6);
            int both=(1<<old)|(1<<suit);
            if(pass==1)
            {
                File.Delete(path);File.Delete(path+".bak");
                wardrobe=new WardrobeProfile(path,1<<old,Orbit.TryOn(0,old));
            }
            else wardrobe=new WardrobeProfile(path,0,0);
            seat=game.Add();menu=false;Begin();SyncWardrobe();
            Me.x=Orbit.ShopX;Me.z=Orbit.ShopZ;
            if(pass==1)
            {
                Check(Me.clothesOwned==1<<old && Orbit.WornStyle(Me.outfit,Orbit.SuitCategory)==1,"Legacy import");
                TryClothing(suit);ClearFitting();SyncWardrobe();
                Check(wardrobe.owned==1<<old,"Fitting unlocked a suit");
                Act(140+suit);
                Check(wardrobe.owned==1<<old && game.tickets==3,"Unaffordable suit");
                game.tickets=4;
                Act(140+suit);
                Check(game.tickets==0 && wardrobe.owned==both && new WardrobeProfile(path,0,0).owned==both && !wardrobe.unsaved,"Immediate purchase");
                wardrobe.Confirm(new Guest(0){clothesLoaded=true,styleLoaded=true,clothesOwned=1<<old});
                Check(wardrobe.owned==both && Orbit.WornStyle(wardrobe.look,Orbit.SuitCategory)==6,"Stale snapshot");
            }
            else
            {
                Check(Me.clothesOwned==both,"Lost purchases on restart");
                if(pass==2)Check(Orbit.WornStyle(Me.outfit,Orbit.SuitCategory)==6,"Lost equipped tuxedo");
                game.tickets=0;
                Act(140+old);
                Check(Orbit.WornStyle(Me.outfit,Orbit.SuitCategory)==1,"Old suit missing");
                Act(140+suit);Act(140+suit);Act(140+suit);
                Check(game.tickets==0 && Me.clothesOwned==both && Orbit.WornStyle(Me.outfit,Orbit.SuitCategory)==6,"Free re-equip");
                Exit();
                seat=game.Add();menu=false;Begin();SyncWardrobe();
                Check(Me.clothesOwned==both && Orbit.WornStyle(Me.outfit,Orbit.SuitCategory)==6,"Lost purchases on room change");
                Exit();
                File.Delete(path);
                if(pass==3)File.Delete(path+".bak");
            }
            Debug.Log("PASS permanent wardrobe "+pass);
        }

        void RunCaptureIfRequested()
        {
#if UNITY_EDITOR
            if (!UnityEditor.SessionState.GetBool("Luna.Capture", false))
                return;
            UnityEditor.SessionState.EraseBool("Luna.Capture");
#else
            for(int pass=1;pass<=3;pass++)
                if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-lunaSaveCheck"+pass)>=0)
                {
                    try { CheckWardrobeSave(pass);Application.Quit(); }
                    catch(System.Exception ex){Debug.LogException(ex);Application.Quit(1);}
                    return;
                }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-lunaTables")>=0)
            {
                StartCoroutine(CaptureTables());
                return;
            }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-lunaWardrobe")>=0)
            {
                StartCoroutine(CaptureWardrobe());
                return;
            }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-lunaCapture") < 0) return;
#endif
            StartCoroutine(Review());
        }

        Vector3[] ReadMirrorSamples(Texture2D frame)
        {
            var samples=new Vector3[144];
            int index=0;
            for(int y=0;y<12;y++)
                for(int x=0;x<12;x++)
                {
                    var point=cam.WorldToScreenPoint(fittingModel.position+new Vector3((x-5.5f)*.069f,1.79f+y*.026f,0));
                    if(point.z<=0 || point.x<0 || point.y<0 || point.x>=frame.width || point.y>=frame.height)
                        throw new System.Exception("Test avatar outside the mirror frame");
                    var pixel=frame.GetPixel((int)point.x,(int)point.y);
                    samples[index++]=new Vector3(pixel.r,pixel.g,pixel.b);
                }
            return samples;
        }

        IEnumerator SaveFrame(string file, float delay = .7f, System.Action<Texture2D> inspect = null)
        {
            yield return new WaitForSecondsRealtime(delay);
            yield return new WaitForEndOfFrame();
            Texture2D texture;
            if(offscreenReview)
            {
                // With a hidden Windows player there may be no back buffer to read.
                var target=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
                var previous=RenderTexture.active;
                try
                {
                    cam.targetTexture=target;
                    cam.Render();
                    RenderTexture.active=target;
                    texture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                    texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                    texture.Apply();
                }
                finally
                {
                    cam.targetTexture=null;
                    RenderTexture.active=previous;
                    RenderTexture.ReleaseTemporary(target);
                }
            }
            else texture=ScreenCapture.CaptureScreenshotAsTexture();
            if (texture == null)
                throw new System.Exception("Screenshot unavailable");
            var pixels=texture.GetPixels32();
            int magenta=0;
            for(int k=0;k<pixels.Length;k+=64)
                if(pixels[k].r>248 && pixels[k].b>248 && pixels[k].g<6)magenta++;
            if(magenta>pixels.Length/6400) Debug.LogError("Missing shader in "+file);
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Captures");
            Directory.CreateDirectory(path);
            File.WriteAllBytes(Path.Combine(path, file + ".png"), texture.EncodeToPNG());
            try { inspect?.Invoke(texture); }
            finally { Destroy(texture); }
        }

        bool offscreenReview;

        IEnumerator CaptureTables()
        {
            yield return null;
            seat=game.Add();menu=false;Begin();
            yield return null;
            offscreenReview=true;
            game.round=16;Me.z=4;Act(80);game.Tick(5);Me.z=5;Act(70);game.Tick(3);
            game.bank=1000000;
            yield return null;
            for(int kind=7;kind<=Orbit.Baccarat;kind++)
            {
                int id=0;
                while(Orbit.Kind(id)!=kind)id++;
                game.level=1;while(game.level<6 && !game.Available(id))game.level++;
                game.seconds=230;atTable=false;yield return null;
                Me.x=Orbit.X[id];Me.z=Orbit.Z[id]-2.1f;atTable=true;
                stake=game.MinBet(id);
                string file=(Screen.width*2<Screen.height*3?"Tablet-":"Table-")+kind;
                yield return SaveFrame(file,.78f);
                var v=gameBoards[id];
                if(v!=null)
                    for(int i=0;i<v.centres.Length;i++)
                    {
                        var pixel=cam.WorldToScreenPoint(v.root.TransformPoint(v.centres[i]));
                        var safe=Screen.safeArea;
                        float unit=Mathf.Min(safe.width/940,safe.height/540);
                        float y=270+(safe.center.y-pixel.y)/unit;
                        float x=(pixel.x-safe.x)/unit;
                        if(y<82 || y>452 || x<221 || x>safe.width/unit-170 || HitBoard(v,cam.ScreenPointToRay(pixel))!=i)
                            Debug.LogError("Table ray "+kind+" cell "+i+" at "+pixel+" y="+y);
                    }
                if(kind==Orbit.Baccarat || kind==Orbit.ColorWheel)ChooseBoard(id,1);
                else if(v!=null)
                {
                    if(kind==Orbit.Mines)
                    {
                        for(int n=0;n<2;n++)PressConsole(id,cam.ScreenPointToRay(cam.WorldToScreenPoint(mineDial.TransformPoint(79,0,0))));
                        if(mineCount!=5)Debug.LogError("Mine selection failed");
                    }
                    PressConsole(id,cam.ScreenPointToRay(cam.WorldToScreenPoint(mainKey.position)));
                }
                else ActAt(id,0);
                var p=game.tables[id];
                if(p.owner!=seat){Debug.LogError("Board start failed "+kind+" at "+Me.z+" level "+game.level);continue;}
                if(kind==Orbit.Keno || kind==Orbit.DrawPoker)
                {
                    yield return new WaitForSecondsRealtime(1);
                    ChooseBoard(id,0);ChooseBoard(id,2);
                    if(kind==Orbit.Keno){ChooseBoard(id,11);ChooseBoard(id,16);}
                    yield return SaveFrame(file+"-Hold",.28f);
                    PressConsole(id,cam.ScreenPointToRay(cam.WorldToScreenPoint(mainKey.position)));
                    if(p.gross<0)Debug.LogError("Collect failed "+id);
                }
                if(kind==Orbit.IceWalk || kind==Orbit.Dragon)ChooseBoard(id,0);
                if(kind==Orbit.Mines)
                {
                    int count=0;
                    for(int i=0;count<4;i++)if((p.secret&(1<<i))==0){ChooseBoard(id,i);count++;}
                    yield return SaveFrame(file+"-Safe",.46f);
                    for(int i=0;i<25;i++)if((p.secret&(1<<i))!=0){ChooseBoard(id,i);break;}
                }
                yield return SaveFrame(file+"-Motion",kind==Orbit.IceWalk?.13f:kind==Orbit.Dragon?.23f:kind<14?1.48f:.44f);
                if(kind==Orbit.ColorWheel || kind==Orbit.Baccarat)game.Tick(2.4f);
                yield return SaveFrame(file+"-Result",.63f);
                game.Tick(25);game.Tick(3);
            }
            Debug.Log("Tables capture complete");
            Application.Quit();
        }

        IEnumerator CaptureWardrobe()
        {
            yield return null;
            seat=game.Add();
            menu=false;
            Begin();
            yield return null;
            offscreenReview=true;
            yield return WardrobeReview();
            Debug.Log("Wardrobe capture complete");
            Application.Quit();
        }

        IEnumerator WardrobeReview()
        {
            Me.x=Orbit.ShopX;Me.z=-2.35f;yaw=180;pitch=5;
            TryClothing(1);
            TryClothing(5);
            Vector3[] firstHat=null,crown=null;
            yield return SaveFrame("FittingMirror",inspect:frame=>firstHat=ReadMirrorSamples(frame));
            TryClothing(2);
            yield return SaveFrame("FittingMirror-Crown",inspect:frame=>crown=ReadMirrorSamples(frame));
            int changed=0;
            for(int i=0;i<crown.Length;i++)
                if((crown[i]-firstHat[i]).sqrMagnitude>.014f)changed++;
            if(changed<6)throw new System.Exception("The mirror image did not change after trying on another hat");
            ClearFitting();
            Me.x=Orbit.ShopX-.37f;Me.z=-1.52f;yaw=-90;pitch=5;
            yield return SaveFrame("Wardrobe-Rack");
            for(int piece=0;piece<clothingSpots.Length;piece++)
            {
                var from=cam.transform.position;
                from.z=Mathf.Clamp(clothingSpots[piece].z,-3.2f,.42f);
                var ray=new Ray(from,(clothingSpots[piece]-from).normalized);
                if(ClothingAtRay(ray)!=piece)
                    Debug.LogError("Display unreachable from aisle: "+PieceName(piece));
            }
            Me.x=Orbit.ShopX;Me.z=-3.09f;yaw=180;pitch=10;
            TryClothing(Orbit.ClothingId(0,4));
            TryClothing(Orbit.ClothingId(4,4));
            for(int cut=1;cut<=6;cut++)
            {
                TryClothing(Orbit.ClothingId(Orbit.SuitCategory,cut));
                yield return SaveFrame("Wardrobe-Cut-"+cut,cut==1?.75f:.28f);
                for(int side=0;side<2;side++)
                {
                    if(currentCut!=cut || mirrorCuffs[side].sharedMesh!=wristFabric[side].sharedMesh ||
                        mirrorGloves[side].GetComponent<MeshFilter>().sharedMesh!=gloves[side].GetComponent<MeshFilter>().sharedMesh)
                        Debug.LogError("Mismatched glove or sleeve for cut "+cut);
                    for(int j=0;j<5;j++)
                    {
                        var tip=tipsRig[side,j].position;
                        tip.z=2*mirrorGlass.position.z-tip.z;
                        var reflected=mirrorGloves[side].GetChild(digitsRig[side,j].GetSiblingIndex()).GetChild(0);
                        if(Vector3.Distance(reflected.position,tip)>.001f)Debug.LogError("Finger out of sync "+side+"/"+j);
                    }
                }
            }
            // Exercise the same actions as the HUD and check the reflection after LateUpdate.
            Vector3 idle=mirrorGloves[1].position;
            var front=fittingModel.rotation;
            Act(90);
            yield return SaveFrame("Mirror-Hello",.38f);
            Vector3 wave=mirrorGloves[1].position;
            if(wave.y<idle.y+.08f || Quaternion.Angle(front,fittingModel.rotation)>1)
                throw new System.Exception("Greeting failed to raise the right hand in the mirror");
            yield return SaveFrame("Mirror-Hello-Return",.23f);
            if(Vector3.Distance(wave,mirrorGloves[1].position)<.05f)
                throw new System.Exception("Reflected hand did not wave");
            Act(92);
            yield return SaveFrame("Mirror-Dance",.25f);
            if(Quaternion.Angle(front,fittingModel.rotation)<55)
                throw new System.Exception("Reflected body did not turn");
            for(int i=0;i<2;i++)
            {
                var palm=gloves[i].position;
                palm.z=2*mirrorGlass.position.z-palm.z;
                if(Vector3.Distance(palm,mirrorGloves[i].position)>.001f)
                    throw new System.Exception("Hand detached during turn");
            }
            yield return SaveFrame("Mirror-Dance-Front",.72f);
            yield return SaveFrame("Mirror-Idle",1.15f);
            if(Quaternion.Angle(front,fittingModel.rotation)>1 || Vector3.Distance(idle,mirrorGloves[1].position)>.025f)
                throw new System.Exception("Mirror did not return to idle");
            Debug.Log("Mirror greeting and dance passed");
            emotesOpen=true;
            yield return SaveFrame("Emote-Wheel",.35f);
            for(int i=0;i<Orbit.EmoteCount;i++)
            {
                float a=i*Mathf.PI/4;
                int sector=EmoteSector(new Vector2(Mathf.Sin(a),-Mathf.Cos(a))*135);
                PickEmote(sector);
                if(Me.pose!=i || Me.gesture<=0)throw new System.Exception("Wrong emote sector "+i);
                yield return SaveFrame("Emote-"+i,.49f);
            }
            yield return new WaitForSecondsRealtime(1.6f);
            ClearFitting();
            yield return SaveFrame("Wardrobe-Reset");
            Me.x=0;Me.z=-1.2f;yaw=180;pitch=12;
            for(int i=1;i<6;i++)
            {
                var guest=game.team[game.Add()];
                guest.x=(3-i)*1.07f;
                guest.z=-4.29f;
                guest.yaw=(i-3)*7;
                guest.outfit=Orbit.TryOn(0,Orbit.ClothingId(Orbit.SuitCategory,i+1));
                guest.outfit=Orbit.TryOn(guest.outfit,Orbit.ClothingId(i==3?1:0,1+(i-1)%4));
                guest.outfit=Orbit.TryOn(guest.outfit,Orbit.ClothingId(4,i==5?4:i));
                if(i==2 || i==4)guest.outfit=Orbit.TryOn(guest.outfit,Orbit.ClothingId(6,i));
            }
            yield return SaveFrame("Wardrobe-Friends",.85f);
            for(int i=1;i<6;i++)game.Leave(i);
        }

        IEnumerator Review()
        {
            yield return SaveFrame("01-Menu");
            Connect(true);
            float until=Time.realtimeSinceStartup+10;
            while(joining && Time.realtimeSinceStartup<until)yield return null;
            if(menu || code.Length!=6 || local==null)throw new System.Exception("Host failed: "+notice);
            using(var friend=new Wire(address==""?"127.0.0.1":address,code))
            {
                until=Time.realtimeSinceStartup+6;
                while(game.Count<2 && Time.realtimeSinceStartup<until)yield return null;
                if(game.Count!=2)throw new System.Exception("Join failed: "+friend.error);
                yield return SaveFrame("LAN-Lobby");
                Begin();
                until=Time.realtimeSinceStartup+6;
                while(game.phase!=1 && Time.realtimeSinceStartup<until)yield return null;
                if(game.phase!=1)throw new System.Exception("Room start failed");
                yield return SaveFrame("LAN-Playing");
                Debug.Log("Luna LAN host and join passed");
                using(var quiet=new Wire("127.0.0.1",code))
                {
                    until=Time.realtimeSinceStartup+3;
                    while(game.Count<3 && Time.realtimeSinceStartup<until)yield return null;
                    if(game.Count!=3)throw new System.Exception("Silent observer failed");
                    yaw=66;pitch=8;
                    friend.Input(0,.74f,-125);
                    quiet.Input(0,0,-90);
                    yield return new WaitForSecondsRealtime(.32f);
                    friend.Input(0,0,-125);
                    yield return SaveFrame("Speech-Quiet",.3f);
                    // Send synthetic PCM through the same relay as a real microphone.
                    var packet=new byte[640];
                    for(int k=0;k<320;k++)
                    {
                        short sample=(short)(4800*Mathf.Sin(2*Mathf.PI*6*k/320));
                        packet[k*2]=(byte)sample;
                        packet[2*k+1]=(byte)(sample>>8);
                    }
                    float peak=0;
                    for(int frame=0;frame<13;frame++)
                    {
                        friend.Send(5,packet);
                        yield return new WaitForSecondsRealtime(.035f);
                        peak=Mathf.Max(peak,openness[1]);
                        if(openness[2]!=0)Debug.LogError("Silent player mouth moved");
                    }
                    yield return SaveFrame("Speech-Open",.01f);
                    yield return SaveFrame("Speech-Pause",.75f);
                    if(peak<.55f || openness[1]!=0 || openness[2]!=0)
                        Debug.LogError("Speech animation failed "+peak+" / "+openness[1]+" / "+openness[2]);
                    else Debug.Log("Speech animation passed, peak "+peak);
                }
            }
            Exit();
            yield return null;
            seat = game.Add();
            menu = false;
            Begin();
            yield return SaveFrame("Home");
            Me.x=-3.5f;Me.z=-3;yaw=-8;pitch=-8;
            yield return SaveFrame("Shutters");
            Me.x=1;Me.z=-4.45f;yaw=103;pitch=21;
            yield return SaveFrame("Bed");
            Me.x=2.73f;Me.z=-2.54f;yaw=141;pitch=45;Act(91);
            yield return SaveFrame("Blanket",.38f);
            Me.x=5.3f;Me.z=7.2f;yaw=116;pitch=22;
            yield return SaveFrame("Corner");
            Me.x=-5;Me.z=5;yaw=-120;pitch=0;
            yield return SaveFrame("Porch");
            pitch=5;
            Me.x=-6.9f;Me.z=4.95f;yaw=-132;pitch=2;
            yield return SaveFrame("Outfitter");
            Me.x=Orbit.ShopX+1.55f;Me.z=-2.53f;yaw=180;pitch=0;
            Interact();
            yield return SaveFrame("Shop");
            shopOpen=false;
            yield return WardrobeReview();
            Me.x=Orbit.ShopX+1.55f;Me.z=-2.53f;
            game.tickets=5;
            Act(100);Act(101);Act(102);
            if(Me.inventory!=7 || Me.perks!=0 || game.shields!=0)throw new System.Exception("Inventory activation");
            Me.x=0;Me.z=3.65f;yaw=0;
            yield return SaveFrame("PickupHome");
            Act(80);yield return SaveFrame("Drive",1.8f);
            while(game.Transit)yield return null;
            yield return SaveFrame("Entrance");
            Me.x=-5.3f;Me.z=-6;yaw=-83;pitch=20;Act(91);
            yield return SaveFrame("Side",.4f);
            Me.x=5.3f;Me.z=-4;yaw=60;pitch=4;
            yield return SaveFrame("Street");
            Me.x=7.4f;Me.z=-13;yaw=-27;pitch=-28;
            yield return SaveFrame("Facade");
            Me.x=0;Me.z=-2.6f;yaw=0;pitch=-45;
            yield return SaveFrame("Ceiling");
            Me.x=11;Me.z=3;yaw=-27;pitch=6;
            yield return SaveFrame("Lane");
            Me.x=0;Me.z=13.85f;yaw=180;pitch=13;
            yield return SaveFrame("Backyard");
            Me.x=3.32f;Me.z=10.53f;yaw=189;pitch=30;
            yield return SaveFrame("Sleeping");
            int beforeGift=game.bank;
            Interact();
            if(game.bank!=beforeGift-Orbit.Gift || game.residents[1].plan==0)throw new System.Exception("Gift rejected");
            Me.x=-3;Act(95);
            if(game.bank!=beforeGift-2*Orbit.Gift || game.residents[0].plan==0)throw new System.Exception("Second gift rejected");
            // Cover both scenes without assigning a fixed role to either side.
            int shopSide=game.residents[1].plan==2?1:0,sign=shopSide*2-1;
            var shopper=game.residents[shopSide];
            shopper.plan=2;game.residents[1-shopSide].plan=1;
            Me.x=11.5f*sign;Me.z=8.6f;yaw=140*sign;pitch=8;
            game.Tick(4.9f);
            yield return SaveFrame("Kiosk");
            Me.x=1.65f*sign;Me.z=13.55f;yaw=180;pitch=9;
            shopper.time=11.25f;
            yield return SaveFrame("FriendsJump",.55f);
            Me.x=3*sign;Me.z=13.2f;yaw=180;pitch=16;
            shopper.time=15.65f;
            yield return SaveFrame("Bottle",.55f);
            shopper.time=17.92f;
            yield return SaveFrame("Pass",.54f);
            shopper.time=19.92f;
            yield return SaveFrame("FriendSip",.54f);
            game.residents[1-shopSide].time=shopper.time;
            Me.x=-1.3f;yaw=0;pitch=5;
            Me.z=5;
            yield return SaveFrame("Lift");
            Act(70);
            yield return SaveFrame("Elevator",1);
            while(game.Transit)yield return null;
            yield return SaveFrame("02-Hall");
            mapOpen=true;
            yield return SaveFrame("Interactive-Map");
            mapOpen=false;
            Act(110);
            if(game.shields!=1 || Me.inventory!=6)throw new System.Exception("Shield activation");
            Me.x=game.beacon%2==0?-6:6;Me.z=(game.beacon<2?-7:7)-1.5f;
            yield return SaveFrame("Booster");
            int beforePickup=game.bank;
            Interact();
            if(game.beacon>=0 || game.bank!=beforePickup+game.TokenValue)throw new System.Exception("Pickup failed");
            var neighbour=game.residents[1-shopSide];game.Tick(15);Me.x=neighbour.x-2.7f;Me.z=neighbour.z+1.4f;yaw=120;pitch=4;
            yield return SaveFrame("NeighbourGame");
            Me.x=-1.3f;Me.z=-16;yaw=0;pitch=5;
            Act(91);
            yield return SaveFrame("Jump",.3f);
            game.bank=4410;game.seconds=0;
            yield return SaveFrame("Descent");
            while(game.Transit)yield return null;
            yield return SaveFrame("Pickup");
            Me.z=-5;Act(80);
            yield return SaveFrame("Quota",3);
            while(game.Transit)yield return null;
            yield return SaveFrame("Carry");
            Me.x=Orbit.ShopX+1.55f;Me.z=-2.53f;yaw=180;pitch=0;
            Interact();
            yield return SaveFrame("ShopTomorrow");
            game.round=3;yield return SaveFrame("ShopThird");game.round=2;
            Me.x=0;yaw=0;
            Me.x=0;Me.z=4;Act(80);game.Tick(5);Me.z=5;Act(70);game.Tick(3);
            game.bank=0;Me.z=-19;Act(84);game.Tick(3);Me.z=-5;Act(80);game.Tick(5);
            yield return SaveFrame("Failed");
            yield return SaveFrame("Verdict",4.45f);
            yield return SaveFrame("Drop",2.76f);
            yield return SaveFrame("GameOver",2.56f);
            yield return SaveFrame("Restart",5.88f);
            if(game.round!=1 || game.bank!=1000 || game.quota!=1200 || game.phase!=1)
                Debug.LogError("Campaign restart failed");
            game.round=15;game.phase=2;Begin();
            Me.z=4;Act(80);game.Tick(5);Me.z=5;
            yield return SaveFrame("LiftUnlocked");
            Act(75);game.Tick(3);
            yield return SaveFrame("Crown");
            game.bank=100000;
            game.round=16;
            for(int table=48;table<Orbit.X.Length;table+=3)
            {
                game.level=1;while(!game.Available(table))game.level++;
                atTable=false;yield return null;
                Me.x=Orbit.X[table];Me.z=Orbit.Z[table]-2.1f;atTable=true;
                stake=game.MinBet(table);
                yield return SaveFrame("New-"+Orbit.Kind(table));
                Act(0);
                var board=game.tables[table];
                if(board.owner!=seat)throw new System.Exception("Board start "+table);
                if(board.gross<0){Act(0);Act(1);Act(Orbit.Collect);}
                if(board.gross<0)game.Tick(25);
                while(board.Busy)yield return null;
                yield return SaveFrame("New-Result-"+Orbit.Kind(table),.2f);
            }
            for(int table=20;table<25;table++)
            {
                game.level=table-18;atTable=false;yield return null;
                Me.x=0;Me.z=-12;yaw=0;pitch=9;
                yield return SaveFrame("Floor-"+game.level);
                Me.x=Orbit.X[table];Me.z=Orbit.Z[table]-2.18f;atTable=true;
                yield return SaveFrame("Special-"+table);
                stake=game.MinBet(table);
                PressPad(table,pads[table][0]);
                if(!game.tables[table].Moving)Debug.LogError("Special failed "+table);
                while(game.tables[table].Busy)yield return null;
                yield return SaveFrame("Prize-"+table,.1f);
            }
            atTable=false;
            game.round=1;game.phase=3;Begin();
            Me.z=4;Act(80);game.Tick(5);Me.z=5;Act(70);game.Tick(3);
            yield return null;
            float[] xs={0,-14,11,-14,0,14,-14,14};
            float[] zs={-8,-8,-8,10,10,10,-19,-19};
            for(int i=0;i<xs.Length;i++)
            {
                Me.x=xs[i]; Me.z=zs[i]; yaw=i==2?24:0; pitch=-5;
                yield return SaveFrame("Room-"+i);
            }
            Me.x=0; Me.z=8; yaw=180; pitch=-14;
            yield return SaveFrame("Sign-Reverse");
            yaw=0;
            pitch=5;
            for(int id=Fortune;id<=Derby;id++)
            {
                game.level=id==Fortune?1:2;atTable=false;yield return null;
                Me.x=Orbit.X[id];Me.z=Orbit.Z[id]-2.6f;atTable=true;
                yield return SaveFrame("Arcade-"+id);
                if(id==Derby)PressPad(id,pads[id][2]);
                PressPad(id,pads[id][pads[id].Count-1]);
                if(!game.tables[id].Moving)Debug.LogError("Arcade failed "+id);
                yield return SaveFrame("Run-"+id,2.3f);
                while(game.tables[id].Busy)yield return null;
            }
            game.level=1;atTable=false;yield return null;
            foreach(int id in new[]{42,45})
            {
                Me.x=Orbit.X[id];Me.z=Orbit.Z[id]-2.25f;atTable=true;stake=20;
                string gameName=id==42?"Plinko":"Crash";
                yield return SaveFrame(gameName+"Ready");
                PressPad(id,pads[id][0]);
                if(!game.tables[id].Busy)throw new System.Exception("Failed to start "+gameName);
                if(id==45)game.tables[id].crashAt=6;
                if(id==42)
                {
                    for(int n=1;n<10;n++)
                    {
                        yield return new WaitForSeconds(.23f);
                        PressPad(id,pads[id][n%2]);
                    }
                    if(game.tables[id].Airborne!=10)throw new System.Exception("Plinko burst failed");
                    yield return SaveFrame(gameName,.38f);
                }
                else yield return SaveFrame(gameName,3.6f);
                if(id==45)PressPad(id,pads[id][1]);
                while(game.tables[id].Busy)yield return null;
                yield return SaveFrame(gameName+"Result",.1f);
            }
            for (int table = 0; table < 5; table++)
            {
                Me.x = Orbit.X[table];
                Me.z = Orbit.Z[table] - Orbit.Radius[table] - .6f;
                atTable = true;
                yield return SaveFrame("0" + (table + 3) + "-Station");
                if(table==0)
                {
                    Key(8,0); Key(4,0); Key(0,0);
                    if(stake!=357)Debug.LogError("Register input failed");
                    yield return SaveFrame("Register");
                }
                else stake=20;
                int before = Me.serial;
                if(table==0)
                {
                    stake=20;
                    PressPad(0,pads[0].Find(k=>k.action==12));
                    PressPad(0,pads[0].Find(k=>k.action==1));
                    yield return SaveFrame("Bets");
                    PressPad(0,pads[0].Find(k=>k.action==PlayKey));
                }
                else
                {
                    var button=pads[table].Find(k=>k.action==0);
                    if(FindPad(table,new Ray(cam.transform.position,button.rest-cam.transform.position))!=button)
                        Debug.LogError("Button aim failed "+table);
                    PressPad(table,button);
                    if(table==2)yield return SaveFrame("Touch",.12f);
                }
                if (table < 4)
                {
                    var play = game.tables[table];
                    if(table==0)play.gross=play.bet+200; // deterministic crowd test
                    yield return SaveFrame("0" + (table + 3) + "-Motion", table == 1 ? .61f : play.duration * .43f);
                    while (play.Moving)
                        yield return null;
                    if (Me.stake > 0)
                    {
                        yield return SaveFrame("04-Hand", .25f);
                        Act(1);
                        while (play.Moving)
                            yield return null;
                        if (Me.stake > 0)
                            Act(2);
                        while (play.Moving)
                            yield return null;
                    }
                }

                if (Me.serial != before + 1)
                    Debug.LogError("Station failed: " + table);
                yield return SaveFrame("0" + (table + 3) + "-Result");
                if(table==0)
                {
                    atTable=false;
                    for(int j=0;j<160 && !System.Array.Exists(game.crowd,v=>v.amazed);j++)
                        yield return new WaitForSeconds(.05f);
                    var fan=System.Array.Find(game.crowd,v=>v.amazed);
                    if(fan!=null)
                    {
                        yaw=Mathf.Atan2(fan.x-Me.x,fan.z-Me.z)*Mathf.Rad2Deg;
                        pitch=-12;
                        yield return SaveFrame("Crowd");
                    }
                }
                yield return new WaitForSeconds(.85f);
            }

            Debug.Log("Luna capture complete");
            Exit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
#endif
