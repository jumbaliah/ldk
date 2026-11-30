using UnityEngine;

namespace LDK
{
    // Original procedural sound design; no licensed audio files or additional packages.
    public static class LDKAudioSynthesis
    {
        private const int Rate=22050;
        public static AudioClip Drive()
        {
            int count=(int)(Rate*.33f);
            float[] samples=new float[count];uint seed=0x9e3779b9u;
            float sub=0f;
            for(int i=0;i<count;i++)
            {
                float t=i/(float)Rate;
                seed=1664525u*seed+1013904223u;
                float noise=(seed>>8)/16777215f*2f-1f;
                sub+=Mathf.PI*2f*(105f-60f*t)/Rate;
                float crack=noise*Mathf.Exp(-t*39f)*.68f;
                float body=Mathf.Sin(sub)*Mathf.Exp(-t*12f)*.37f;
                samples[i]=Mathf.Clamp(crack+body,-.95f,.95f);
            }
            return Clip("LDK original driver impact",samples);
        }
        public static AudioClip Bounce()
        {
            int count=(int)(Rate*.19f);float[] samples=new float[count];uint seed=0x7263fu;
            for(int i=0;i<count;i++)
            {
                float t=i/(float)Rate;seed=1664525u*seed+1013904223u;
                float noise=(seed>>8)/16777215f*2f-1f;
                samples[i]=(.34f*noise+.38f*Mathf.Sin(2*Mathf.PI*(95f-125f*t)*t))*Mathf.Exp(-t*26f);
            }
            return Clip("LDK original bounce",samples);
        }
        public static AudioClip Record()
        {
            int count=(int)(Rate*.67f);float[] samples=new float[count];
            float[] notes={392f,494f,587.33f,783.99f};
            for(int i=0;i<count;i++)
            {
                float t=i/(float)Rate;float sample=0f;
                for(int n=0;n<notes.Length;n++)
                {
                    float start=n*.105f,age=t-start;
                    if(age<0f)continue;
                    float envelope=Mathf.Min(1f,age*90f)*Mathf.Exp(-age*5.4f);
                    sample+=(Mathf.Sin(2f*Mathf.PI*notes[n]*age)+.20f*Mathf.Sin(4f*Mathf.PI*notes[n]*age))*envelope*.18f;
                }
                samples[i]=Mathf.Clamp(sample,-.85f,.85f);
            }
            return Clip("LDK original record fanfare",samples);
        }
        private static AudioClip Clip(string name,float[] samples)
        {
            AudioClip clip=AudioClip.Create(name,samples.Length,1,Rate,false);
            clip.SetData(samples,0);return clip;
        }
    }
}
