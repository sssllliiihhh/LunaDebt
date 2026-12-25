#if UNITY_5_3_OR_NEWER
using UnityEngine;
using System.Collections;
using System.Collections.Concurrent;

namespace Luna
{
    public partial class Club
    {
        readonly ConcurrentQueue<float[]>[] voices = new ConcurrentQueue<float[]>[6];
        readonly AudioSource[] speakers = new AudioSource[6];
        AudioClip microphone, win, loss;
        int cursor;
        bool pending, miked;
        float flash;
        int amount;
        AudioClip Effect(bool good)
        {
            float[] data = new float[12000];
            var random = new System.Random(777);
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / 24000f;
                float time = good ? t % .09f : t;
                float clang = Mathf.Sin(time * (good ? 7700 : 1140 - 670 * t)) + .39f * Mathf.Sin(time * (good ? 13410 : 716));
                data[i] = .26f * (clang + (float)(random.NextDouble() - .5) * Mathf.Exp(-time * 85)) * Mathf.Exp(-time * (good ? 43 : 9)) * (1 - 2 * t);
            }

            var clip = AudioClip.Create(good ? "Chips" : "Drop", data.Length, 1, 24000, false);
            clip.SetData(data, 0);
            return clip;
        }

        void SetupAudio()
        {
            win = Effect(true);
            loss = Effect(false);
            for (int i = 0; i < 6; i++)
            {
                var queue = voices[i] = new ConcurrentQueue<float[]>();
                int pos = 320;
                float[] block = null;
                var source = speakers[i] = gameObject.AddComponent<AudioSource>();
                source.loop = true;
                source.spatialBlend = 0;
                source.clip = AudioClip.Create("Comms", 8000, 1, 8000, true, samples =>
                {
                    for (int j = 0; j < samples.Length; j++)
                    {
                        if (pos >= 320 && queue.TryDequeue(out block))
                            pos = 0;
                        samples[j] = pos < 320 ? block[pos++] : 0;
                    }
                });
                source.Play();
            }
        }

#if UNITY_IOS && !UNITY_EDITOR
 [System.Runtime.InteropServices.DllImport("__Internal")] static extern void LunaImpact();
#endif
        static void Pulse()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    using (activity)
                    using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                    using (var view = window.Call<AndroidJavaObject>("getDecorView"))
                        view.Call<bool>("performHapticFeedback", 3);
                }));
            }
#elif UNITY_IOS && !UNITY_EDITOR
 LunaImpact();
#endif
        }

        void Feedback(Guest g, int id)
        {
            if (g.table < 0)
                return;
            AudioSource.PlayClipAtPoint(g.delta < 0 ? loss : win, new Vector3(Orbit.X[g.table], 1.4f, Orbit.Z[g.table]), .95f);
            if (id == seat || id == watch)
            {
                flash = Time.time + 1.35f;
                amount = g.delta;
#if UNITY_ANDROID || UNITY_IOS
                if (id == seat && Application.isMobilePlatform && g.delta > 0)
                    Pulse();
#endif
            }
        }

        void ReceiveVoice(byte[] data)
        {
            int i = data[0] - 10;
            if (data.Length != 641 || voices[i].Count > 8)
                return;
            var samples = new float[320];
            for (int k = 0; k < 320; k++)
                samples[k] = (short)(data[k * 2 + 1] | data[k * 2 + 2] << 8) / 32768f;
            voices[i].Enqueue(samples);
        }

        IEnumerator Unmute()
        {
            pending = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            {
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
                float end = Time.realtimeSinceStartup + 15;
                while (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone) && Time.realtimeSinceStartup < end)
                    yield return null;
                if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
                {
                    pending = false;
                    yield break;
                }
            }

#else
 yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
 if(!Application.HasUserAuthorization(UserAuthorization.Microphone)){pending=false;yield break;}
#endif
            if (pending && wire != null && Microphone.devices.Length > 0)
            {
                microphone = Microphone.Start(null, true, 2, 8000);
                cursor = 0;
                miked = microphone != null;
            }

            pending = false;
        }

        void Mute()
        {
            if (miked)
            {
                Microphone.End(null);
                Destroy(microphone);
            }

            pending = miked = false;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                Mute();
        }

        void VoiceUpdate()
        {
            if (!miked || wire == null)
                return;
            int now = Microphone.GetPosition(null);
            if (now < 0)
                return;
            int diff = (now - cursor + 16000) % 16000;
            if (diff > 1600)
            {
                cursor = now;
                return;
            }

            while (diff >= 320)
            {
                var frame = new float[320];
                microphone.GetData(frame, cursor);
                byte[] buffer = new byte[640];
                for (int k = 0; k < 320; k++)
                {
                    short value = (short)(Mathf.Clamp(frame[k], -1, 1) * 32767);
                    buffer[2 * k] = (byte)value;
                    buffer[2 * k + 1] = (byte)(value >> 8);
                }

                wire.Send(5, buffer);
                cursor = (cursor + 320) % 16000;
                diff -= 320;
            }
        }
    }
}
#endif

