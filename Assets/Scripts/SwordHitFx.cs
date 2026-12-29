using System.Collections.Generic;
using UnityEngine;

// Sword hit v5 (Echo, 2026-12-28, approved 191238). Geometry plus textures, not a shader.
// 6 frames at 60 fps = 0.1 s: flash on frame 1, peak on frame 2, end on frame 6. The ground
// glow shows on frames 1-2 only and lies flat on the ground. The asset's origin IS the hit
// point, so the instance is placed there and nothing is offset afterwards.
//
// The moving parts are named Anim_<Type>_<Part>, the same contract the building idle driver
// uses, and this driver switches on the type token instead of a list of part names: Pulse parts
// scale out from their own pivot, Jump parts travel away from it. A missing part is not an
// error (LOD1 has 9 objects, LOD2 has 3), but LOD0's count is measured and printed, so a short
// import cannot pass as the full effect.
public class SwordHitInstance : MonoBehaviour
{
    public const float Life=0.1f;                 // 6 frames at 60 fps
    struct Part{
        public Transform t; public string type; public Vector3 p0; public Vector3 s0;
        public Renderer r; public Material m; public Vector3 dir;
    }
    Part[] parts=new Part[0];
    Renderer glow;
    float t0; bool playing; float freeze=-1f;

    public int PartCount{ get{ return parts.Length; } }
    public Renderer Glow{ get{ return glow; } }
    // hit flash v3 replaced this asset's own flash card, so it is switched off here and the
    // approved flash plays from HitFlashFx at the same point. Sparks, glow and shards stay.
    public bool OwnFlashDisabled{ get; private set; }

    // Materials, part list, glow orientation. Runs once per pooled object, never per hit.
    public void Build()
    {
        var sh=Shader.Find("Sprites/Default");     // the same shader FxMat uses, textured and alpha-blended
        var list=new List<Part>();
        foreach(var t in GetComponentsInChildren<Transform>(true)){
            string n=t.name;
            if(!n.StartsWith("Anim_")) continue;
            int us=n.IndexOf('_',5);
            string type=us>0?n.Substring(5,us-5):n.Substring(5);
            var p=new Part();
            p.t=t; p.type=type; p.p0=t.localPosition; p.s0=t.localScale;
            p.r=t.GetComponent<Renderer>();
            if(n.Contains("FlashCard")){
                if(p.r!=null) p.r.enabled=false;
                OwnFlashDisabled=true;
                continue;
            }
            if(p.r!=null){
                var tex=SwordHitFx.TexFor(p.r.sharedMaterial!=null?p.r.sharedMaterial.name:"");
                var m=sh!=null?new Material(sh):Models.SafeMaterial("Unlit/Color");
                if(tex!=null) m.mainTexture=tex;
                m.color=Color.white;
                m.renderQueue=3100;               // the cards draw over the world, never behind it
                SwordHitFx.LogBind(p.r.sharedMaterial!=null?p.r.sharedMaterial.name:"none",tex,m);
                p.r.sharedMaterial=m;
                p.r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                p.r.receiveShadows=false;
                p.m=m;
                if(n.IndexOf("GroundGlow")>=0) glow=p.r;
            }
            list.Add(p);
        }
        // The glow belongs on the ground: whatever axis the import gave it, its thinnest
        // dimension is made vertical, once, before anything plays.
        for(int i=0;i<list.Count;i++){
            var p=list[i];
            if(p.r==null||p.t.name.IndexOf("GroundGlow")<0) continue;
            var b=p.r.bounds.size;
            if(b.y<=b.x&&b.y<=b.z) continue;
            if(b.z<=b.x) p.t.localRotation*=Quaternion.Euler(90f,0f,0f);
            else         p.t.localRotation*=Quaternion.Euler(0f,0f,90f);
        }
        parts=list.ToArray();
    }

    public void Begin(Vector3 hitPoint,float freezeK)
    {
        transform.position=hitPoint;
        transform.rotation=Quaternion.Euler(0f,Random.Range(0f,360f),0f);
        for(int i=0;i<parts.Length;i++){
            parts[i].t.localPosition=parts[i].p0;
            parts[i].t.localScale=parts[i].s0;
            // a shard travels away from the hit point in the direction it already sits in
            if(parts[i].type=="Jump"&&parts[i].r!=null){
                var d=parts[i].r.bounds.center-hitPoint; d.y=0f;
                parts[i].dir=d.sqrMagnitude>0.0004f?d.normalized:
                             new Vector3(Mathf.Cos(i*1.7f),0f,Mathf.Sin(i*1.7f));
            }
        }
        gameObject.SetActive(true);
        t0=Time.time; playing=true; freeze=freezeK;
        Apply(freezeK>=0f?freezeK:0f);
    }

    // Pin the animation to one frame (used by the capture proof); negative resumes real time.
    public void SetFreeze(float k)
    {
        freeze=k;
        Apply(Mathf.Clamp01(k));
    }

    public void Stop(){ playing=false; gameObject.SetActive(false); }

    void Update()
    {
        if(!playing) return;
        float k=freeze>=0f?freeze:(Time.time-t0)/Life;
        if(freeze<0f&&k>=1f){ playing=false; gameObject.SetActive(false); return; }
        Apply(Mathf.Clamp01(k));
    }

    // frame 1 = 0/6, frame 2 = 1/6 (peak), frame 6 = 5/6 -> end at 1
    void Apply(float k)
    {
        const float f2=1f/6f, f3=2f/6f, f6=5f/6f;
        float up=Mathf.Clamp01(k/Mathf.Max(0.0001f,f2));            // rise into frame 2
        float down=Mathf.Clamp01((k-f2)/Mathf.Max(0.0001f,1f-f2));  // fall away after it
        float scale=Mathf.Lerp(0.30f,1f,up)*(1f-0.85f*down);
        float alpha=Mathf.Lerp(0.55f,1f,up)*(1f-down);
        for(int i=0;i<parts.Length;i++){
            var p=parts[i];
            if(p.t==null) continue;
            if(p.type=="Pulse"){
                p.t.localScale=p.s0*scale;
                bool onGlow=p.r!=null&&p.r==glow;
                if(onGlow){ // frames 1-2 only, and flat on the ground
                    bool vis=k<=f3;
                    p.r.enabled=vis;
                    if(p.m!=null){ var c=p.m.color; c.a=vis?(k<=f2?0.9f:0.5f):0f; p.m.color=c; }
                } else if(p.m!=null){ var c=p.m.color; c.a=alpha; p.m.color=c; }
            } else if(p.type=="Jump"){
                float dist=3.4f*Life*k;                             // ~0.34 m over the whole 0.1 s
                float arc=Mathf.Sin(Mathf.Clamp01(k/f6)*Mathf.PI)*0.10f;
                p.t.localPosition=p.p0+p.dir*dist+Vector3.up*arc;
                p.t.localScale=p.s0*Mathf.Lerp(1f,0.45f,down);
                if(p.m!=null){ var c=p.m.color; c.a=1f-down; p.m.color=c; }
            }
        }
    }

    public Bounds WorldBounds()
    {
        var rs=GetComponentsInChildren<Renderer>(true);
        if(rs.Length==0) return new Bounds(transform.position,Vector3.zero);
        var b=rs[0].bounds;
        for(int i=1;i<rs.Length;i++) b.Encapsulate(rs[i].bounds);
        return b;
    }
}

public static class SwordHitFx
{
    public const int SlotsPerLod=6;
    static readonly string[] lodPath={
        "Models/sh_v6/sword_hit_LOD0","Models/sh_v6/sword_hit_LOD1","Models/sh_v6/sword_hit_LOD2"};
    static readonly GameObject[] prefab=new GameObject[3];
    static readonly float[] lodH=new float[3];   // authored height per LOD, for the screen-scale rule
    static readonly List<SwordHitInstance>[] pool={
        new List<SwordHitInstance>(),new List<SwordHitInstance>(),new List<SwordHitInstance>()};
    static Texture2D texSpark,texFlash,texGlow,texAtlas;
    public static int Spawned,Reused,PartsLod0,LastLod=-1;

    public static void ResetCounters(){ Spawned=0; Reused=0; PartsLod0=0; LastLod=-1; }

    static Texture2D LoadTex(string n)
    {
        var t=Resources.Load<Texture2D>("Models/sh_v6/"+n);
        if(t==null) Debug.LogError("SWORD HIT TEXTURE MISSING: Models/sh_v6/"+n);
        return t;
    }
    // sword-hit v6 (Echo, 191481): every card material is named exactly after its texture, so a
    // card whose texture did not come through shows up here instead of as a solid quad on screen.
    public static int MissingTex;
    static bool texLogged;
    static void LogBind(string matName,Texture2D t,Material m)
    {
        if(t==null) MissingTex++;
        if(texLogged) return;
        texLogged=true;
        Debug.Log("[TKTEX] sh_v6: "+matName+" -> "+(t!=null?t.name:"NONE")+
                  " shader="+(m!=null?m.shader.name:"none")+" queue="+(m!=null?m.renderQueue:-1)+
                  " alphaBlend="+(m!=null&&(m.shader.name.IndexOf("Sprites")>=0||m.renderQueue>=3000)));
    }

    static Texture2D SparkTex(){ if(texSpark==null) texSpark=LoadTex("tex_spark_directional"); return texSpark; }
    static Texture2D FlashTex(){ if(texFlash==null) texFlash=LoadTex("tex_flash"); return texFlash; }
    static Texture2D GlowTex(){ if(texGlow==null) texGlow=LoadTex("tex_ground_glow"); return texGlow; }
    static Texture2D Atlas(){ if(texAtlas==null) texAtlas=LoadTex("atlas_sword_hit"); return texAtlas; }

    // the asset's own material names, mapped to the textures it shipped with
    // v6 names every card material exactly after its texture (tex_flash, tex_ground_glow,
    // tex_spark_directional): match on the normalised name, because "tex_flash" contains no
    // capital "Flash" and the old test silently fell through to the atlas.
    static string NormName(string n)
    {
        var sb=new System.Text.StringBuilder();
        foreach(char c in n.ToLowerInvariant()) if(c>='a'&&c<='z') sb.Append(c);
        return sb.ToString();
    }
    public static Texture2D TexFor(string matName)
    {
        if(string.IsNullOrEmpty(matName)) return Atlas();
        string n=NormName(matName);
        if(n.Contains("flash")) return FlashTex();
        if(n.Contains("glow")) return GlowTex();
        if(n.Contains("spark")) return SparkTex();
        return Atlas();
    }

    public static int LodFor(float camDist){ return camDist>16f?2:camDist>8f?1:0; }

    public static SwordHitInstance Spawn(Vector3 hit,float camDist,float freezeK=-1f)
    {
        int li=LodFor(camDist);
        var list=pool[li];
        for(int i=list.Count-1;i>=0;i--) if(list[i]==null) list.RemoveAt(i);   // scene teardown drops them
        SwordHitInstance inst=null;
        for(int i=0;i<list.Count;i++){
            if(list[i]!=null&&!list[i].gameObject.activeSelf){ inst=list[i]; Reused++; break; }
        }
        if(inst==null){
            if(prefab[li]==null) prefab[li]=Resources.Load<GameObject>(lodPath[li]);
            if(prefab[li]==null){ Debug.LogError("SWORD HIT MODEL MISSING: "+lodPath[li]); return null; }
            if(list.Count>=SlotsPerLod){
                var old=list[0]; list.RemoveAt(0);
                if(old!=null) Object.Destroy(old.gameObject);
            }
            if(lodH[li]<=0f){
                var prs=prefab[li].GetComponentsInChildren<Renderer>(true);
                if(prs.Length>0){
                    var pb=prs[0].bounds;
                    for(int k=1;k<prs.Length;k++) pb.Encapsulate(prs[k].bounds);
                    lodH[li]=pb.size.y;
                }
            }
            var go=(GameObject)Object.Instantiate(prefab[li]);
            go.name="SwordHitFx_LOD"+li;
            inst=go.AddComponent<SwordHitInstance>();
            inst.Build();
            list.Add(inst);
        }
        if(li==0) PartsLod0=inst.PartCount;
        LastLod=li; Spawned++;
        inst.Begin(hit,freezeK);
        // screen scale (Kesho, 2026-12-29): never smaller than 35 px tall at 1080p at the
        // gameplay camera, capped at 2.5x
        if(lodH[li]>0f){
            float pxB,pxA;
            float f=FxScale.Factor(lodH[li],camDist,35,out pxB,out pxA);
            inst.transform.localScale=new Vector3(f,f,f);   // also resets a pooled instance
            if(Spawned<=3)
                Debug.Log("[TKSFX] screen scale LOD"+li+" authored "+lodH[li].ToString("F2")+" m, "+
                          pxB.ToString("F0")+" px at "+camDist.ToString("F1")+" m -> factor "+f.ToString("F2")+
                          " -> "+pxA.ToString("F0")+" px");
        }
        return inst;
    }
}

// Screen scale for effects (Kesho, 2026-12-29). The effects are authored on a world scale and the
// game is judged on a screen scale: at the gameplay camera the ground point is ~35 m away, so a
// 0.6 m effect is 8 px tall and reads as nothing. Every effect therefore carries a minimum
// on-screen height at 1080p at the gameplay camera - 35 px for an effect on a unit, 60 px on a
// building, 40 px for a ground effect - scaled up to that and capped at 2.5x so nothing balloons.
public static class FxScale
{
    public static float Factor(float worldHeight,float camDist,int minPx,out float pxBefore,out float pxAfter)
    {
        var cam=Camera.main;
        float fov=cam!=null?cam.fieldOfView:52f;
        float tanHalf=Mathf.Tan(fov*0.5f*Mathf.Deg2Rad);
        float dist=Mathf.Max(0.5f,camDist);
        float pxPerM=(Screen.height>0?Screen.height:1080)/(2f*dist*Mathf.Max(0.0001f,tanHalf));
        pxBefore=worldHeight*pxPerM;
        // the target is stated at 1080p, so the required world size does not depend on this device
        float needWorld=minPx*(2f*dist*tanHalf)/1080f;
        float f=Mathf.Clamp(needWorld/Mathf.Max(0.0001f,worldHeight),1f,2.5f);
        pxAfter=pxBefore*f;
        return f;
    }
}
