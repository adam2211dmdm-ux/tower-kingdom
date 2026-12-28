using UnityEngine;
using System.Collections.Generic;

// Synthesized sound effects (no external audio files needed).
public static class SoundFx
{
    static AudioSource src;
    // Adam: a fixed pool of sources, never one per unit. Eight is enough for
    // the hit rate of a 30-unit fight; the ninth hit steals the oldest source.
    static AudioSource[] pool = new AudioSource[8];
    static int poolIx;
    static System.Random jitter = new System.Random(20261224);
    static Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();
    public static void Init(GameObject host)
    {
        for(int i=0;i<pool.Length;i++){
            pool[i]=host.AddComponent<AudioSource>();
            pool[i].playOnAwake=false;
            pool[i].spatialBlend=0f;
        }
        src = pool[0];
    }
    // v3.8 integration: the audio catalogue owns hit sounds now. This is the
    // call the rest of the code already makes (Battle -> HitFx -> PlayHit), so
    // it forwards to the catalogue instead of synthesising a tone. A weapon
    // class with no licensed file is silence, not a generated beep.
    public static void PlayHit(string weapon)
    {
        AudioManager.PlayHit(weapon);
    }
    static AudioClip Tone(string name,float f0,float f1,float dur,float vol,bool noise=false)
    {
        AudioClip c;
        if(clips.TryGetValue(name,out c)) return c;
        int rate=22050, n=(int)(rate*dur);
        var data=new float[n];
        var rng=new System.Random(name.GetHashCode());
        for(int i=0;i<n;i++){
            float t=(float)i/n;
            float f=Mathf.Lerp(f0,f1,t);
            float env=Mathf.Sin(t*Mathf.PI);
            float v = noise ? (float)(rng.NextDouble()*2-1) : Mathf.Sin(2*Mathf.PI*f*i/rate);
            data[i]=v*env*vol;
        }
        c=AudioClip.Create(name,n,1,rate,false);
        c.SetData(data,0);
        clips[name]=c;
        return c;
    }
    public static void Play(string name)
    {
        // Every sound goes through the catalogue: it names the source file, checks
        // the licence, and applies bus, repetition window and priority. The generated
        // tones below are kept only as a development switch and are off.
        if(AudioManager.PlayLegacy(name)) return;
        if(!AudioManager.LegacyToneFallback) return;
        if(src==null) return;
        AudioClip c=null; float vol=1f;
        switch(name){
            case "click": c=Tone(name,700,500,0.08f,0.35f); break;
            case "train": c=Tone(name,500,900,0.16f,0.4f); break;
            case "spawn": c=Tone(name,600,1100,0.18f,0.4f); break;
            case "hit":   c=Tone(name,220,120,0.09f,0.30f,true); break;
            case "shoot": c=Tone(name,1400,700,0.10f,0.22f); break;
            case "tower": c=Tone(name,900,500,0.12f,0.20f); break;
            case "die":   c=Tone(name,400,90,0.35f,0.4f); break;
            case "boom":  c=Tone(name,120,40,0.6f,0.7f,true); break;
            case "win":   c=Tone(name,523,1046,0.7f,0.45f); break;
            case "lose":  c=Tone(name,392,147,0.8f,0.45f); break;
            case "error": c=Tone(name,200,160,0.15f,0.35f); break;
            case "magic": c=Tone(name,1600,2400,0.22f,0.30f); break;
            default: return;
        }
        src.PlayOneShot(c,vol);
    }
}
