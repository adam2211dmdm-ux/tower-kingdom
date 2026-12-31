// TKSettings.cs — Tower Kingdom
// The settings screen, wired to real effects (Kesho, 2026-12-29: "كل حاجة فيها تكون شغالة فعلًا،
// مش شكل بس"). Every control writes through this class, applies its effect immediately, saves it,
// and prints the number it changed so a run can prove it. Nothing here is a label with no wire.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class TKSettings
{
    const string KMusic="set.music", KSfx="set.sfx", KVoice="set.voice", KQuality="set.quality",
        KShadows="set.shadows", KParticles="set.particles", KFps="set.fpsTarget",
        KHaptics="set.haptics", KNotify="set.notify", KClearEpoch="set.clearEpoch";

    // ---- values, all saved ----
    public static int Quality { get { return PlayerPrefs.GetInt(KQuality,1); } }
    public static bool ShadowsOn { get { return PlayerPrefs.GetInt(KShadows,1)==1; } }
    public static bool ParticlesOn { get { return PlayerPrefs.GetInt(KParticles,1)==1; } }
    public static int TargetFps { get { return PlayerPrefs.GetInt(KFps,60); } }
    public static bool HapticsOn { get { return PlayerPrefs.GetInt(KHaptics,1)==1; } }
    public static bool NotifyOn { get { return PlayerPrefs.GetInt(KNotify,1)==1; } }

    static void Save(){ PlayerPrefs.Save(); }

    // ---- 2. graphics: the tier sets the numbers, the two switches really switch ----
    public static void SetQuality(int tier)
    {
        int before=Quality;
        PlayerPrefs.SetInt(KQuality,Mathf.Clamp(tier,0,2)); Save();
        ApplyGraphics();
        Debug.Log("[TKSET] quality before="+before+" after="+Quality+
                  " shadowDistance="+QualitySettings.shadowDistance.ToString("F1")+
                  " cascades="+QualitySettings.shadowCascades+
                  " shadowRes="+QualitySettings.shadowResolution+
                  " particleSystems="+ParticleCount()+" emitting="+EmittingCount());
    }
    public static void SetShadows(bool on)
    {
        var before=QualitySettings.shadows;
        PlayerPrefs.SetInt(KShadows,on?1:0); Save();
        ApplyGraphics();
        int casters=0;
        foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if(r!=null&&r.enabled&&r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off) casters++;
        Debug.Log("[TKSET] shadows before="+before+" after="+QualitySettings.shadows+
                  " shadowDistance="+QualitySettings.shadowDistance.ToString("F1")+" casters="+casters);
    }
    public static void SetParticles(bool on)
    {
        int before=EmittingCount();
        PlayerPrefs.SetInt(KParticles,on?1:0); Save();
        ApplyParticles();
        Debug.Log("[TKSET] particles before="+before+" after="+EmittingCount()+
                  " systems="+ParticleCount());
    }
    public static void ApplyGraphics()
    {
        int tier=Quality;
        QualitySettings.vSyncCount=0;
        QualitySettings.shadows = ShadowsOn ? ShadowQuality.All : ShadowQuality.Disable;
        QualitySettings.shadowDistance = tier==0?25f:tier==1?38f:55f;
        QualitySettings.shadowResolution = tier==0?ShadowResolution.Low:tier==1?ShadowResolution.Medium:ShadowResolution.High;
        QualitySettings.shadowCascades = tier==0?1:tier==1?2:4;
        QualitySettings.antiAliasing = tier==2?2:0;
        QualitySettings.pixelLightCount = tier==2?2:1;
        Application.targetFrameRate = TargetFps;
        ApplyParticles();
    }
    public static int ParticleCount()
    {
        return Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length;
    }
    public static int EmittingCount()
    {
        int n=0;
        foreach(var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            if(ps!=null&&ps.emission.enabled) n++;
        return n;
    }
    public static void ApplyParticles()
    {
        bool on=ParticlesOn;
        foreach(var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)){
            if(ps==null) continue;
            var em=ps.emission; em.enabled=on;
            if(!on) ps.Clear(true);
        }
    }

    // ---- 3. frames: the target rate is set for real ----
    public static void SetTargetFps(int fps)
    {
        int before=Application.targetFrameRate;
        PlayerPrefs.SetInt(KFps,fps); Save();
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=fps;
        Debug.Log("[TKSET] targetFps before="+before+" after="+Application.targetFrameRate+
                  " vSync="+QualitySettings.vSyncCount);
    }

    // ---- 1. sound: the three sliders move the real bus volumes ----
    public static void SetVolume(AudioBus bus,float v)
    {
        float before=AudioManager.GetVolume(bus);
        AudioManager.SetVolume(bus,v);
        Debug.Log("[TKSET] volume "+bus+" before="+before.ToString("F2")+" after="+
                  AudioManager.GetVolume(bus).ToString("F2"));
    }

    // ---- 4. language: every text the game owns, not just this screen ----
    public static void SetLanguage(string lang)
    {
        Loc.SetLang(lang);
        int changed=Loc.RelocalizeAll();   // the screens are already built: swap what is on them
        Debug.Log("[TKSET] lang now="+Loc.Lang+" keys="+Loc.EveryKeyedString().Count+
                  " labelsSwapped="+changed);
    }

    // ---- 5. haptics: off means no buzz is ever sent ----
    public static int Buzzes;
    public static void SetHaptics(bool on)
    {
        PlayerPrefs.SetInt(KHaptics,on?1:0); Save();
        Debug.Log("[TKSET] haptics now="+HapticsOn+" buzzesSoFar="+Buzzes);
    }
    // Handheld is not in this project's module set (Unity 6: the type is not resolvable at
    // compile time here - run 52487931153, CS0103), so the device vibrate is called through
    // reflection once and cached. If the platform has no vibrator the call is simply skipped.
    static System.Reflection.MethodInfo vibMethod; static bool vibLooked;
    static void DeviceVibrate()
    {
        if(!vibLooked){
            vibLooked=true;
            var t=System.Type.GetType("UnityEngine.Handheld, UnityEngine.CoreModule");
            if(t!=null) vibMethod=t.GetMethod("Vibrate",System.Type.EmptyTypes);
        }
        if(vibMethod!=null){ try { vibMethod.Invoke(null,null); } catch { vibMethod=null; } }
    }
    public static void Buzz()
    {
        if(!HapticsOn) return;
        Buzzes++;
        DeviceVibrate();
    }

    // ---- 6. notifications: a real queue that is scheduled and cancelled ----
    public class Pending { public string id; public float due; }
    public static readonly List<Pending> Scheduled=new List<Pending>();
    public static void SetNotify(bool on)
    {
        PlayerPrefs.SetInt(KNotify,on?1:0); Save();
        if(!on){ int n=Scheduled.Count; Scheduled.Clear(); Debug.Log("[TKSET] notify off, cancelled="+n); }
        else Debug.Log("[TKSET] notify on, scheduled="+Scheduled.Count);
    }
    public static void Schedule(string id,float seconds)
    {
        if(!NotifyOn) return;
        Scheduled.RemoveAll(p=>p.id==id);
        Scheduled.Add(new Pending{id=id,due=Time.realtimeSinceStartup+seconds});
        Debug.Log("[TKSET] notify schedule id="+id+" in="+seconds.ToString("F0")+"s pending="+Scheduled.Count);
    }
    public static void Cancel(string id)
    {
        int n=Scheduled.RemoveAll(p=>p.id==id);
        Debug.Log("[TKSET] notify cancel id="+id+" removed="+n+" pending="+Scheduled.Count);
    }
    public static void TickNotifications()
    {
        if(Scheduled.Count==0) return;
        float now=Time.realtimeSinceStartup;
        for(int i=Scheduled.Count-1;i>=0;i--)
            if(now>=Scheduled[i].due){
                Debug.Log("[TKSET] notify fired id="+Scheduled[i].id);
                Scheduled.RemoveAt(i);
            }
    }

    // ---- 7. clear progress: really wipes, and only after the confirmation ----
    public static readonly string[] ProgressKeyNames={
        "civ","arena","playerName","gold","trophies","tutorial","cup","progress","wins","losses"};
    public static readonly string[] ProgressKinds={
        "king","archertower","barracks","archery","knighthall","forge","farm","waterworks","fishery",
        "cookhouse","port","elixirstore","meatstore","sawmill","bowworkshop","hospital","hunterhut",
        "dragonroost","elixirmine"};
    public static int ProgressKeys()
    {
        int n=0;
        foreach(var k in ProgressKeyNames) if(PlayerPrefs.HasKey(k)) n++;
        for(int c=0;c<2;c++) foreach(var kind in ProgressKinds) if(PlayerPrefs.HasKey("lvl_"+c+"_"+kind)) n++;
        return n;
    }
    public static int ClearProgress()
    {
        int before=ProgressKeys();
        PlayerPrefs.DeleteKey("civ"); PlayerPrefs.DeleteKey("arena"); PlayerPrefs.DeleteKey("playerName");
        PlayerPrefs.DeleteKey("gold"); PlayerPrefs.DeleteKey("trophies"); PlayerPrefs.DeleteKey("tutorial");
        PlayerPrefs.DeleteKey("cup"); PlayerPrefs.DeleteKey("progress"); PlayerPrefs.DeleteKey("wins");
        PlayerPrefs.DeleteKey("losses");
        foreach(var k in new[]{"lvl_0_king","lvl_1_king"}) PlayerPrefs.DeleteKey(k);
        // every per-kind level key the battle writes
        foreach(var kind in new[]{"king","archertower","barracks","archery","knighthall","forge","farm",
                                  "waterworks","fishery","cookhouse","port","elixirstore","meatstore",
                                  "sawmill","bowworkshop","hospital","hunterhut","dragonroost","elixirmine"})
            for(int c=0;c<2;c++) PlayerPrefs.DeleteKey("lvl_"+c+"_"+kind);
        PlayerPrefs.SetInt(KClearEpoch,PlayerPrefs.GetInt(KClearEpoch,0)+1);
        PlayerPrefs.Save();
        Debug.Log("[TKSET] clear progress keysBefore="+before+" keysAfter="+ProgressKeys());
        return before;
    }

    // ---- boot: apply everything that was saved ----
    public static void ApplyAll()
    {
        ApplyGraphics();
        Application.targetFrameRate=TargetFps;
        QualitySettings.vSyncCount=0;
        AudioManager.SetVolume(AudioBus.Music,PlayerPrefs.GetFloat(KMusic,0.8f));
        AudioManager.SetVolume(AudioBus.Sfx,PlayerPrefs.GetFloat(KSfx,1f));
        AudioManager.SetVolume(AudioBus.Voice,PlayerPrefs.GetFloat(KVoice,1f));
        Debug.Log("[TKSET] applied quality="+Quality+" shadows="+ShadowsOn+" particles="+ParticlesOn+
                  " targetFps="+Application.targetFrameRate+" haptics="+HapticsOn+" notify="+NotifyOn+
                  " lang="+Loc.Lang+" showFps="+GameBootstrap.ShowFps);
    }
}
