using UnityEngine;

// Replace the two generated loops with recorded clips in the queue inspector.
public sealed class QueueSound
{
    readonly AudioSource murmur,cry;
    readonly AudioClip generatedMurmur,generatedCry;

    public QueueSound(GameObject host,AudioClip voices,AudioClip tears)
    {
        if(!voices) voices=generatedMurmur=MakeLoop(false);
        if(!tears) tears=generatedCry=MakeLoop(true);
        murmur=Loop(host,voices);
        cry=Loop(host,tears);
    }

    static AudioSource Loop(GameObject host,AudioClip clip)
    {
        var source=host.AddComponent<AudioSource>();
        source.clip=clip;
        source.volume=0;
        source.loop=true;
        source.spatialBlend=0;
        source.Play();
        return source;
    }

    public void Fade(float intensity,float dt)
    {
        murmur.volume=Mathf.MoveTowards(murmur.volume,.42f*Mathf.Clamp01(intensity*1.6f),dt*.18f);
        cry.volume=Mathf.MoveTowards(cry.volume,.45f*Mathf.InverseLerp(.25f,1,intensity),dt*.18f);
    }

    public void Dispose()
    {
        if(generatedMurmur) Object.Destroy(generatedMurmur);
        if(generatedCry) Object.Destroy(generatedCry);
    }

    public static AudioClip MakeLoop(bool crying)
    {
        const int rate=22050;
        float[] data=new float[rate*8];
        var random=new System.Random(crying?18:38);
        for(int voice=0;voice<(crying?2:9);voice++){
            double phase=0;
            float basePitch=(crying?425:190)+random.Next(105);
            float offset=(float)random.NextDouble()*4;
            float period=crying?2.45f+voice*.8f:.31f+voice*.027f;
            for(int i=0;i<data.Length;i++){
                float t=i/(float)rate;
                float u=((t+offset)%period)/period;
                float envelope=Mathf.Sin(Mathf.PI*Mathf.Min(1,u*1.32f));
                float pitch=basePitch*(1+.17f*envelope+.026f*Mathf.Sin(34*t+offset)-.13f*u);
                phase+=pitch*2*System.Math.PI/rate;
                float wave=(float)(System.Math.Sin(phase)+.35*System.Math.Sin(2*phase)+.18*System.Math.Sin(3*phase));
                data[i]+=wave*envelope*(crying?.19f:.053f);
            }
        }
        for(int i=0;i<rate/10;i++){
            data[i]*=10f*i/rate;
            data[data.Length-1-i]*=10f*i/rate;
        }
        var clip=AudioClip.Create(crying?"Плач":"Гомон",data.Length,1,rate,false);
        clip.SetData(data,0);
        return clip;
    }
}
