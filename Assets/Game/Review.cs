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
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Captures");
            Directory.CreateDirectory(path);
            File.WriteAllBytes(Path.Combine(path, file + ".png"), texture.EncodeToPNG());
            Destroy(texture);
        }

        IEnumerator Review()
        {
            yield return SaveFrame("01-Menu");
            seat = game.Add();
            menu = false;
            Begin();
            yield return SaveFrame("02-Hall");
            float[] xs={0,-14,11,-14,0,14,-14,14};
            float[] zs={-8,-8,-8,10,10,10,-19,-19};
            for(int i=0;i<xs.Length;i++)
            {
                Me.x=xs[i]; Me.z=zs[i]; yaw=i==2?24:0; pitch=-5;
                yield return SaveFrame("Room-"+i);
            }
            pitch=5;
            for (int table = 0; table < 5; table++)
            {
                Me.x = Orbit.X[table];
                Me.z = Orbit.Z[table] - Orbit.Radius[table] - .6f;
                atTable = true;
                yield return SaveFrame("0" + (table + 3) + "-Station");
                int before = Me.serial;
                Act(0);
                if (table < 4)
                {
                    var play = game.tables[table];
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
