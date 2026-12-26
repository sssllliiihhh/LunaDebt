#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE)
using System.Collections;
using System.IO;
using UnityEngine;

namespace Luna
{
    public partial class Club
    {
        void RunCaptureIfRequested()
        {
#if UNITY_EDITOR
            if (!UnityEditor.SessionState.GetBool("Luna.Capture", false))
                return;
            UnityEditor.SessionState.EraseBool("Luna.Capture");
#else
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-lunaCapture") < 0) return;
#endif
            StartCoroutine(Review());
        }

        IEnumerator SaveFrame(string file, float delay = .7f)
        {
            yield return new WaitForSecondsRealtime(delay);
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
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
            Destroy(texture);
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
            }
            Exit();
            yield return null;
            seat = game.Add();
            menu = false;
            Begin();
            yield return SaveFrame("02-Hall");
            Me.z=-19;
            yield return SaveFrame("Lift");
            game.round=15;game.phase=2;Begin();
            yield return SaveFrame("Crown");
            Me.z=-19;
            yield return SaveFrame("LiftUnlocked");
            Act(70);
            yield return null;
            game.round=1;game.phase=3;Begin();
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
                Act(0);
                if (table < 4)
                {
                    var play = game.tables[table];
                    if(table==0)play.gross=play.bet*2; // deterministic crowd test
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
