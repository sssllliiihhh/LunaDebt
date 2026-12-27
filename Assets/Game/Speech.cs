#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace Luna
{
    public partial class Club
    {
        readonly Transform[] mouths=new Transform[6];
        readonly Transform[] resting=new Transform[6];
        readonly float[] openness=new float[6];
        readonly float[] speechWindow=new float[160];
        float micLevel,micUntil;

        void BuildMouth(int id)
        {
            var h=new Hall();
            h.Halo(Hall.P(0,0,0),1,1,Hall.Ice,32);
            h.Halo(Hall.P(0,0,.002f),.83f,.83f,0x280f24,32);
            for(int j=0;j<12;j++)
            {
                float x=j/6f-1, next=(j+1)/6f-1;
                System.Numerics.Vector3 Lip(float u,float v) =>
                    Hall.P(.57f*u,-.44f+v*(1-u*u),.004f);
                h.Quad(Lip(x,-.26f),Lip(next,-.26f),Lip(next,.27f),Lip(x,.27f),0xff6688);
            }
            mouths[id]=MeshObject("Speech",h,actors[id]);
            var line=new Hall();
            for(int k=0;k<10;k++)
            {
                System.Numerics.Vector3 Smile(float t,float y)=>Hall.P(.091f*t,.022f*t*t+y,0);
                float a=k*.2f-1,b=a+.2f;
                line.Quad(Smile(a,-.008f),Smile(a,.008f),Smile(b,.008f),Smile(b,-.008f),Hall.Ice);
            }
            resting[id]=MeshObject("Resting lips",line,actors[id]);
            resting[id].localPosition=new Vector3(0,1.361f,.368f);
            PoseMouth(id,0);
        }

        void PoseMouth(int i,float amount)
        {
            bool speaking=amount>.045f;
            if(mouths[i].gameObject.activeSelf!=speaking)
            {
                mouths[i].gameObject.SetActive(speaking);
                resting[i].gameObject.SetActive(!speaking);
            }
            openness[i]=amount;
            mouths[i].localScale=new Vector3(.114f-.021f*amount,.011f+.059f*amount,1);
            mouths[i].localPosition=new Vector3(0,1.361f-.029f*amount,.368f);
        }

        // RMS after removing DC. A soft gate keeps quiet input from twitching.
        static float SpeechLevel(float[] samples)
        {
            float sum=0,power=0;
            foreach(float x in samples){sum+=x;power+=x*x;}
            float mean=sum/samples.Length;
            float rms=Mathf.Sqrt(Mathf.Max(0,power/samples.Length-mean*mean));
            return Mathf.Clamp01(Mathf.Log10(Mathf.Max(.008f,rms)/.008f)/1.24f);
        }

        void ResetSpeech()
        {
            for(int i=0;i<6;i++)
            {
                if(speakers[i]!=null)speakers[i].Stop();
                if(mouths[i]!=null)PoseMouth(i,0);
            }
        }

        void AnimateSpeech()
        {
            for(int i=0;i<6;i++)
            {
                var source=speakers[i];
                bool present=game.phase==1 && game.team[i]!=null;
                float target=0;
                if(source!=null && source.isPlaying)
                {
                    int pos=source.timeSamples;
                    if(!present || (pos-writeHead[i]+8000)%8000<3800)
                        source.Stop();
                    // Follow the playback head, not the arrival time of network packets.
                    else if(source.clip.GetData(speechWindow,(pos+7920)%8000))
                        target=SpeechLevel(speechWindow);
                }
                if(i==seat && miked && Time.unscaledTime<micUntil)target=micLevel;
                float prev=openness[i];
                if(prev==0 && target==0)continue;
                float speed=target>prev?42:21;
                float value=Mathf.Lerp(prev,target,1-Mathf.Exp(-speed*Time.unscaledDeltaTime));
                PoseMouth(i,!present || value<.006f?0:value);
            }
        }
    }
}
#endif
