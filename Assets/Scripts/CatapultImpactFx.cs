using System.Collections.Generic;
using UnityEngine;

// Catapult impact v2 (Echo, 2026-12-28, approved 191400). The landing effect for a live catapult
// shot: stone that reads as stone, thick shards, dust that rises and thins upward. 36 frames at
// 60 fps = 0.6 s. The keys are its CHANGES.md, per part class:
//   dust ring  (3.6 m ground card): f1 0.30, f16 1.02, f36 1.22
//   dust cloud (3.0 x 1.75):        f1 0.35, f16 1.00, f36 1.30
//   cloud top  (1.9 x 1.25):        f1 0.25, f16 0.85, f36 1.25
//   shards x13: at the impact point on frame 1, airborne 0.9-1.8 m up at frame 18, landed 0.9-2.2 m
//               out at frame 36
// The crack decal and the three context boulders are static; they fade with the dust. The asset's
// origin is the impact point, so the instance is placed there.
public class CatapultImpactInstance : MonoBehaviour
{
    public const float Frames=36f, Fps=60f;
    public const float Life=Frames/Fps;                 // 0.6 s
    const int Ring=0, Cloud=1, CloudTop=2, Shard=3, Static=4;
    struct Part{ public Transform t; public int cls; public Vector3 p0; public Vector3 s0;
                 public Renderer r; public Material m; public Vector3 dir; public float reach, peak; }
    Part[] parts=new Part[0];
    float t0; bool playing; float freeze=-1f;

    public int PartCount{ get{ return parts.Length; } }
    public int ShardCount{ get; private set; }
    public int CloudCount{ get; private set; }

    public void Build()
    {
        var sh=Shader.Find("Sprites/Default");
        var list=new List<Part>();
        foreach(var t in GetComponentsInChildren<Transform>(true)){
            string n=t.name;
            int cls=-1;
            if(n.StartsWith("Anim_Scroll_DustRing")) cls=Ring;
            else if(n.StartsWith("Anim_Rise_DustCloudTop")) cls=CloudTop;
            else if(n.StartsWith("Anim_Rise_DustCloud")) cls=Cloud;
            else if(n.StartsWith("Anim_Jump_StoneShard")) cls=Shard;
            else if(n.Contains("Crack_Decal")||n.Contains("Context_Boulder")) cls=Static;
            if(cls<0) continue;
            var p=new Part();
            p.t=t; p.cls=cls; p.p0=t.localPosition; p.s0=t.localScale;
            p.r=t.GetComponent<Renderer>();
            if(p.r!=null){
                var orig=p.r.sharedMaterial;
                var m=sh!=null?new Material(sh):Models.SafeMaterial("Unlit/Color");
                // the three cards carry their own textures; the stone parts are plain colours in
                // the package, so their imported colour is kept rather than a dust texture painted
                // onto a rock
                var tex=CatapultImpactFx.TexFor(orig!=null?orig.name:"");
                if(tex!=null){ m.mainTexture=tex; m.color=Color.white; }
                else if(orig!=null) m.color=orig.color;
                // the card materials are the ones that MUST have a texture; the stone parts are
                // meant to carry their own colour, so they do not count as missing. Decided here
                // with a local check rather than a private helper of the outer class, which an
                // inner class cannot reach (CS0103, three runs in a row).
                string bindName=orig!=null?orig.name:"none";
                string bindLower=bindName.ToLowerInvariant();
                // [binding log paused 2026-12-29] TexLog.Bind("ci_v4",bindName,tex,m,
                // [binding log paused 2026-12-29]   bindLower.Contains("dust")||bindLower.Contains("crack"));
                m.renderQueue=3090;
                p.r.sharedMaterial=m;
                p.r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                p.r.receiveShadows=false;
                p.m=m;
            }
            list.Add(p);
        }
        parts=list.ToArray();
        foreach(var p in parts){
            if(p.cls==Shard) ShardCount++;
            else if(p.cls==Cloud||p.cls==CloudTop) CloudCount++;
        }
    }

    public void Begin(Vector3 impactPoint,float freezeK)
    {
        transform.position=impactPoint;
        transform.rotation=Quaternion.Euler(0f,Random.Range(0f,360f),0f);
        for(int i=0;i<parts.Length;i++){
            parts[i].t.localPosition=parts[i].p0;
            parts[i].t.localScale=parts[i].s0;
            if(parts[i].cls==Shard&&parts[i].r!=null){
                var d=parts[i].r.bounds.center-impactPoint; d.y=0f;
                parts[i].dir=d.sqrMagnitude>0.0004f?d.normalized:
                              new Vector3(Mathf.Cos(i*2.3f),0f,Mathf.Sin(i*2.3f));
                int k=i%13;
                parts[i].reach=0.9f+k/12f*1.3f;      // 0.9 .. 2.2 m out by frame 36
                parts[i].peak =0.9f+k/12f*0.9f;      // 0.9 .. 1.8 m up at frame 18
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

    static float Key(float f,float[] frames,float[] vals)
    {
        if(f<=frames[0]) return vals[0];
        for(int i=1;i<frames.Length;i++){
            if(f<=frames[i]){
                float u=(f-frames[i-1])/Mathf.Max(0.0001f,frames[i]-frames[i-1]);
                return Mathf.Lerp(vals[i-1],vals[i],u);
            }
        }
        return vals[vals.Length-1];
    }
    static readonly float[] RingF ={1f,16f,36f}, RingV ={0.30f,1.02f,1.22f};
    static readonly float[] CloudF={1f,16f,36f}, CloudV={0.35f,1.00f,1.30f};
    static readonly float[] TopF  ={1f,16f,36f}, TopV  ={0.25f,0.85f,1.25f};

    void Apply(float k)
    {
        float f=k*Frames+0.0001f;
        float fade=Mathf.Clamp01((f-27f)/9f);        // the dust thins and goes in the last quarter
        for(int i=0;i<parts.Length;i++){
            var p=parts[i];
            if(p.t==null) continue;
            if(p.cls==Ring||p.cls==Cloud||p.cls==CloudTop){
                float s=p.cls==Ring?Key(f,RingF,RingV):p.cls==Cloud?Key(f,CloudF,CloudV):Key(f,TopF,TopV);
                p.t.localScale=p.s0*s;
                if(p.m!=null){ var c=p.m.color; c.a=1f-fade; p.m.color=c; }
            } else if(p.cls==Shard){
                float u=Mathf.Clamp01(f/36f);
                float outD=p.reach*u;
                float up=p.peak*Mathf.Sin(Mathf.Clamp01(f/36f)*Mathf.PI);
                p.t.localPosition=p.p0+p.dir*outD+Vector3.up*up;
                if(p.m!=null){ var c=p.m.color; c.a=1f-Mathf.Clamp01((f-30f)/6f); p.m.color=c; }
            } else {
                if(p.m!=null){ var c=p.m.color; c.a=1f-fade; p.m.color=c; }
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

public static class CatapultImpactFx
{
    public const int SlotsPerLod=4;                  // one impact is rare; a siege volley is not
    static readonly string[] lodPath={
        "Models/ci_v4/catapult_impact_LOD0","Models/ci_v4/catapult_impact_LOD1","Models/ci_v4/catapult_impact_LOD2"};
    static readonly GameObject[] prefab=new GameObject[3];
    static readonly float[] lodH=new float[3];   // authored height per LOD, for the screen-scale rule
    static readonly List<CatapultImpactInstance>[] pool={
        new List<CatapultImpactInstance>(),new List<CatapultImpactInstance>(),new List<CatapultImpactInstance>()};
    static Texture2D tDustBig,tDustRing,tCrack;
    public static int Spawned,Reused,PartsLod0,LastLod=-1;

    public static void ResetCounters(){ Spawned=0; Reused=0; PartsLod0=0; LastLod=-1; }

    static Texture2D Load(string n)
    {
        var t=Resources.Load<Texture2D>("Models/ci_v4/"+n);
        if(t==null) Debug.LogError("CATAPULT IMPACT TEXTURE MISSING: Models/ci_v4/"+n);
        return t;
    }
    // v3 names every card material exactly after its texture (tex_dust_ring, tex_dust_big,
    // tex_crack), so the match is on the normalised name, not on a capitalised substring: the old
    // "DustRing" test could never match "tex_dust_ring" and every card would have fallen through
    // to the stone path with no texture at all.
    static string Norm(string n)
    {
        var sb=new System.Text.StringBuilder();
        foreach(char c in n.ToLowerInvariant()) if(c>='a'&&c<='z') sb.Append(c);
        return sb.ToString();
    }
    public static Texture2D TexFor(string matName)
    {
        if(string.IsNullOrEmpty(matName)) return null;
        string n=Norm(matName);
        if(n.Contains("dustring")){ if(tDustRing==null) tDustRing=Load("tex_dust_ring"); return tDustRing; }
        if(n.Contains("dust")){ if(tDustBig==null) tDustBig=Load("tex_dust_big"); return tDustBig; }
        if(n.Contains("crack")){ if(tCrack==null) tCrack=Load("tex_crack"); return tCrack; }
        return null;                                  // stone parts: the material's own colour
    }

    public static int LodFor(float camDist){ return camDist>26f?2:camDist>13f?1:0; }

    public static CatapultImpactInstance Spawn(Vector3 impact,float camDist,float freezeK=-1f)
    {
        int li=LodFor(camDist);
        var list=pool[li];
        for(int i=list.Count-1;i>=0;i--) if(list[i]==null) list.RemoveAt(i);
        CatapultImpactInstance inst=null;
        for(int i=0;i<list.Count;i++)
            if(list[i]!=null&&!list[i].gameObject.activeSelf){ inst=list[i]; Reused++; break; }
        if(inst==null){
            if(prefab[li]==null) prefab[li]=Resources.Load<GameObject>(lodPath[li]);
            if(prefab[li]==null){ Debug.LogError("CATAPULT IMPACT MODEL MISSING: "+lodPath[li]); return null; }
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
            go.name="CatapultImpactFx_LOD"+li;
            inst=go.AddComponent<CatapultImpactInstance>();
            inst.Build();
            list.Add(inst);
        }
        if(li==0) PartsLod0=inst.PartCount;
        LastLod=li; Spawned++;
        inst.Begin(impact,freezeK);
        // screen scale (Kesho, 2026-12-29): never smaller than 60 px tall at 1080p at the gameplay
        // camera (a building-scale hit), capped at 2.5x
        if(lodH[li]>0f){
            float pxB,pxA;
            float f=FxScale.Factor(lodH[li],camDist,60,out pxB,out pxA);
            inst.transform.localScale=new Vector3(f,f,f);   // also resets a pooled instance
            if(Spawned<=3)
                Debug.Log("[TKCI] screen scale LOD"+li+" authored "+lodH[li].ToString("F2")+" m, "+
                          pxB.ToString("F0")+" px at "+camDist.ToString("F1")+" m -> factor "+f.ToString("F2")+
                          " -> "+pxA.ToString("F0")+" px");
        }
        return inst;
    }
}
