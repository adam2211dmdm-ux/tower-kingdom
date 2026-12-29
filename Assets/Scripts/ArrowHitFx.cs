using System.Collections.Generic;
using UnityEngine;

// Arrow hit v7 (Echo, 2026-12-29, approved by Kesho). Replaces the arrow impact effect only.
// v7 is the soft-edge dirt column: tex_arrow_dust, alpha 200 in the core falling to zero over
// the outer 30% of the radius, 2.4 m peak, 51x38 px at the 35 m gameplay camera, 14 frames at
// 60 fps (0.233 s). Three dust cards at engine-side alpha x1.0 / x0.62 / x0.45, an overall fade
// of 0.9 on frame 1, 1.0 frames 3-9, 0.55 at 11, 0.25 at 13 and 0 on 14; six shards that are
// gone by frame 12; clumps and mound shrink away over frames 12-14.
//
// v6 notes kept for the history:
// v4's dust produced ZERO pixels in engine: its cards used a custom Blender shader that FBX
// cannot carry, so the exported material named no texture and there was nothing to draw. v5
// makes the dust a standard material named exactly tex_dust_column with colour and alpha bound
// to that texture, makes the cards double-sided, and scales the whole effect 2.2x for the ~35 m
// gameplay camera. Shape and timing are unchanged (18 frames, 0.3 s, dust peak f8-10).
// 18 frames at 60 fps = 0.3 s, keys from its CHANGES.md:
//   dust column (Anim_Rise_Dust A/B/C 0.74 x 0.90 + DustCore A/B/C 0.34 x 0.52): rises fast,
//     peak height at frames 8-10, alpha to zero by frame 17
//   dirt clumps (Anim_Jump_DirtClump01-15): parabolic arc out of the hit point, land 12-16, then
//     shrink 0.82 / 0.55 / 0.18 and fade 0.66 / 0.33 / 0.0 over frames 16, 17, 18
//   torn-earth mound (Anim_Rise_DirtMound01-06): static at the hit point, same last-three fade
// No grass pieces. The asset's origin is the hit point, so the instance is placed there.
public class ArrowHitInstance : MonoBehaviour
{
    public const float Frames=14f, Fps=60f;
    public const float Life=Frames/Fps;                 // 0.233 s
    const int Dust=0, Core=1, Clump=2, Mound=3, Shard=4;
    struct Part{ public Transform t; public int cls; public Vector3 p0; public Vector3 s0;
                 public Renderer r; public Material m; public Vector3 dir; public float reach, peak; }
    Part[] parts=new Part[0];
    float t0; bool playing; float freeze=-1f;

    public int PartCount{ get{ return parts.Length; } }
    public int ClumpCount{ get; private set; }
    public int DustCount{ get; private set; }

    public void Build()
    {
        var sh=Shader.Find("Sprites/Default");
        var list=new List<Part>();
        foreach(var t in GetComponentsInChildren<Transform>(true)){
            string n=t.name;
            int cls;
            if(n.StartsWith("Anim_Rise_DustCore")) cls=Core;
            else if(n.StartsWith("Anim_Rise_Dust")) cls=Dust;
            else if(n.StartsWith("Anim_Jump_DirtClump")) cls=Clump;
            else if(n.StartsWith("Anim_Rise_DirtMound")) cls=Mound;
            else if(n.StartsWith("Anim_Jump_DirtShard")) cls=Shard;
            else continue;
            var p=new Part();
            p.t=t; p.cls=cls; p.p0=t.localPosition; p.s0=t.localScale;
            p.r=t.GetComponent<Renderer>();
            if(p.r!=null){
                var orig=p.r.sharedMaterial;
                var m=sh!=null?new Material(sh):Models.SafeMaterial("Unlit/Color");
                var tex=ArrowHitFx.TexFor(orig!=null?orig.name:"");
                if(tex!=null){ m.mainTexture=tex; m.color=Color.white; }
                else if(orig!=null) m.color=orig.color;      // the clay parts keep their own colour
                m.renderQueue=3105;
                p.r.sharedMaterial=m;
                p.r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                p.r.receiveShadows=false;
                p.m=m;
            }
            list.Add(p);
        }
        parts=list.ToArray();
        foreach(var p in parts){
            if(p.cls==Clump) ClumpCount++;
            else if(p.cls==Dust||p.cls==Core) DustCount++;
        }
    }

    public void Begin(Vector3 hitPoint,float freezeK)
    {
        transform.position=hitPoint;
        transform.rotation=Quaternion.Euler(0f,Random.Range(0f,360f),0f);
        for(int i=0;i<parts.Length;i++){
            parts[i].t.localPosition=parts[i].p0;
            parts[i].t.localScale=parts[i].s0;
            if(parts[i].cls==Clump&&parts[i].r!=null){
                var d=parts[i].r.bounds.center-hitPoint; d.y=0f;
                parts[i].dir=d.sqrMagnitude>0.0001f?d.normalized:
                              new Vector3(Mathf.Cos(i*2.1f),0f,Mathf.Sin(i*2.1f));
                int k=i%15;
                parts[i].reach=0.16f+k/14f*0.34f;      // 0.16 .. 0.50 m out
                parts[i].peak =0.22f+k/14f*0.26f;      // 0.22 .. 0.48 m up
            }
            if(parts[i].cls==Shard&&parts[i].r!=null){
                var d=parts[i].r.bounds.center-hitPoint; d.y=0f;
                parts[i].dir=d.sqrMagnitude>0.0001f?d.normalized:
                              new Vector3(Mathf.Cos(i*2.1f),0f,Mathf.Sin(i*2.1f));
                parts[i].reach=0.30f;                  // shards fly further than the clumps
                parts[i].peak =0.42f;
            }
        }
        gameObject.SetActive(true);
        t0=Time.time; playing=true; freeze=freezeK;
        Apply(freezeK>=0f?freezeK:0f);
    }

    public void SetFreeze(float k){ freeze=k; Apply(Mathf.Clamp01(k)); }
    public void Stop(){ playing=false; gameObject.SetActive(false); }

    void Update()
    {
        if(!playing) return;
        float k=freeze>=0f?freeze:(Time.time-t0)/Life;
        if(freeze<0f&&k>=1f){ playing=false; gameObject.SetActive(false); return; }
        Apply(Mathf.Clamp01(k));
    }

    // v7: the whole effect fades on the pack's envelope, and the three dust cards carry their own
    // factor on top of it (CHANGES.md: A x1.0, B x0.62, C x0.45).
    static float CardAlpha(float f)
    {
        if(f<3f) return Mathf.Lerp(0.9f,1f,Mathf.Clamp01((f-1f)/2f));
        if(f<=9f) return 1f;
        if(f<11f) return Mathf.Lerp(1f,0.55f,(f-9f)/2f);
        if(f<13f) return Mathf.Lerp(0.55f,0.25f,(f-11f)/2f);
        return Mathf.Lerp(0.25f,0f,Mathf.Clamp01(f-13f));
    }
    static float CardFactor(string name)
    {
        if(name.EndsWith("DustA")) return 1.00f;
        if(name.EndsWith("DustB")) return 0.62f;
        if(name.EndsWith("DustC")) return 0.45f;
        return 1f;
    }
    // clumps and the mound shrink away over the last three frames (12, 13, 14)
    static float TailAlpha(float f)
    {
        if(f<12f) return 1f;
        if(f<13f) return 0.66f;
        if(f<14f) return 0.33f;
        return 0f;
    }
    static float TailScale(float f)
    {
        if(f<12f) return 1f;
        if(f<13f) return 0.82f;
        if(f<14f) return 0.55f;
        return 0.18f;
    }

    void Apply(float k)
    {
        float f=k*Frames+0.0001f;
        for(int i=0;i<parts.Length;i++){
            var p=parts[i];
            if(p.t==null) continue;
            if(p.cls==Dust||p.cls==Core){
                // opens on frame 3, peak height on frame 8, closed by 14
                float rise=Mathf.Clamp01((f-3f)/5f);
                float up=p.cls==Core?0.34f:0.62f;
                p.t.localPosition=p.p0+Vector3.up*(up*Mathf.SmoothStep(0f,1f,rise));
                p.t.localScale=p.s0*Mathf.Lerp(0.65f,1.05f,rise);
                float a=CardAlpha(f)*CardFactor(p.t.name);
                if(p.m!=null){ var c=p.m.color; c.a=a; p.m.color=c; }
            } else if(p.cls==Shard){
                // six shards: up, out, down and gone by frame 12
                float fly=Mathf.Clamp01((f-1f)/9f);
                p.t.localPosition=p.p0+p.dir*(p.reach*fly)+Vector3.up*(p.peak*Mathf.Sin(fly*Mathf.PI));
                p.t.localScale=p.s0*Mathf.Lerp(1f,0.35f,fly);
                if(p.m!=null){ var c=p.m.color; c.a=f<12f?Mathf.Lerp(1f,0.2f,fly):0f; p.m.color=c; }
            } else if(p.cls==Clump){
                // out of the hit point on an arc, landed by frame 14, then the three-frame dissolve
                float fly=Mathf.Clamp01((f-1f)/13f);
                float arc=Mathf.Sin(fly*Mathf.PI);
                p.t.localPosition=p.p0+p.dir*(p.reach*fly)+Vector3.up*(p.peak*arc);
                p.t.localScale=p.s0*TailScale(f);
                if(p.m!=null){ var c=p.m.color; c.a=TailAlpha(f); p.m.color=c; }
            } else {
                p.t.localScale=p.s0*TailScale(f);
                if(p.m!=null){ var c=p.m.color; c.a=TailAlpha(f); p.m.color=c; }
            }
        }
    }

    // the dust column measured on its own, so "the dust draws" and "the effect is N px" are two
    // separate numbers instead of one that hides the other (Kesho, 2026-12-29)
    public Bounds ClassBounds(bool dustOnly)
    {
        Bounds b=new Bounds(transform.position,Vector3.zero); bool any=false;
        foreach(var p in parts){
            if(p.r==null) continue;
            bool isDust=p.cls==Dust||p.cls==Core;
            if(isDust!=dustOnly) continue;
            if(!any){ b=p.r.bounds; any=true; } else b.Encapsulate(p.r.bounds);
        }
        return b;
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

public static class ArrowHitFx
{
    public const int SlotsPerLod=8;                  // arrows land far more often than anything else
    static readonly string[] lodPath={
        "Models/ah_v7/arrow_hit_LOD0","Models/ah_v7/arrow_hit_LOD1","Models/ah_v7/arrow_hit_LOD2"};
    static readonly GameObject[] prefab=new GameObject[3];
    static readonly float[] lodH=new float[3];   // authored height per LOD, for the screen-scale rule
    static readonly List<ArrowHitInstance>[] pool={
        new List<ArrowHitInstance>(),new List<ArrowHitInstance>(),new List<ArrowHitInstance>()};
    static Texture2D tDust;
    public static int Spawned,Reused,PartsLod0,LastLod=-1;

    public static void ResetCounters(){ Spawned=0; Reused=0; PartsLod0=0; LastLod=-1; }

    public static Texture2D TexFor(string matName)
    {
        // v5 (Echo, 191470): the dust material is a standard Principled BSDF named exactly
        // tex_dust_column, so the name reaches the engine and the texture comes with it. v4's
        // custom Blender shader exported a material name with no texture behind it, which is why
        // the dust produced zero pixels. Match on "dust" in any case so a re-export cannot
        // silently miss by capitalisation.
        if(string.IsNullOrEmpty(matName)||matName.ToLowerInvariant().IndexOf("dust")<0) return null;
        if(tDust==null){
            // v6 (Echo, 191547): the v5 texture's alpha peaked at 139/255 with a mean of 25, so no
            // card of any size could draw a pixel. v6 ships tex_dust_column_dense (max 255, mean
            // 54). The dense one is tried first and the old name kept as a fallback so a re-export
            // under either name still binds.
            // v7 ships tex_arrow_dust; the v6 names stay as fallbacks so a re-export under an
            // older name still binds instead of drawing nothing.
            tDust=Resources.Load<Texture2D>("Models/ah_v7/tex_arrow_dust");
            if(tDust==null) tDust=Resources.Load<Texture2D>("Models/ah_v6/tex_dust_column_dense");
            if(tDust==null) tDust=Resources.Load<Texture2D>("Models/ah_v6/tex_dust_column");
            if(tDust==null) Debug.LogError("ARROW HIT TEXTURE MISSING: Models/ah_v7/tex_arrow_dust");
            else Debug.Log("[TKTEX] ah_v7: dust texture "+tDust.name+" "+tDust.width+"x"+tDust.height);
        }
        return tDust;
    }

    public static int LodFor(float camDist){ return camDist>16f?2:camDist>8f?1:0; }

    public static ArrowHitInstance Spawn(Vector3 hit,float camDist,float freezeK=-1f)
    {
        int li=LodFor(camDist);
        var list=pool[li];
        for(int i=list.Count-1;i>=0;i--) if(list[i]==null) list.RemoveAt(i);
        ArrowHitInstance inst=null;
        for(int i=0;i<list.Count;i++)
            if(list[i]!=null&&!list[i].gameObject.activeSelf){ inst=list[i]; Reused++; break; }
        if(inst==null){
            if(prefab[li]==null) prefab[li]=Resources.Load<GameObject>(lodPath[li]);
            if(prefab[li]==null){ Debug.LogError("ARROW HIT MODEL MISSING: "+lodPath[li]); return null; }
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
            go.name="ArrowHitFx_LOD"+li;
            inst=go.AddComponent<ArrowHitInstance>();
            inst.Build();
            list.Add(inst);
        }
        if(li==0) PartsLod0=inst.PartCount;
        LastLod=li; Spawned++;
        inst.Begin(hit,freezeK);
        // screen scale (Kesho, 2026-12-29): never smaller than 40 px tall at 1080p at the
        // gameplay camera, capped at 2.5x
        if(lodH[li]>0f){
            float pxB,pxA;
            float f=FxScale.Factor(lodH[li],camDist,40,out pxB,out pxA);
            inst.transform.localScale=new Vector3(f,f,f);   // also resets a pooled instance
            if(Spawned<=3)
                Debug.Log("[TKAH] screen scale LOD"+li+" authored "+lodH[li].ToString("F2")+" m, "+
                          pxB.ToString("F0")+" px at "+camDist.ToString("F1")+" m -> factor "+f.ToString("F2")+
                          " -> "+pxA.ToString("F0")+" px");
        }
        return inst;
    }
}
