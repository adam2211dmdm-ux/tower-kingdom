using System.Collections.Generic;
using UnityEngine;

// Cannon explosion v1 (Echo, 2026-12-29, approved 191537). The whole cannon hit in one asset:
// the crater ground approved at v5 (dark clay clods, turf, debris past the rim, a dirt column)
// plus the fireball, smoke and shards approved at v3. 60 frames at 60 fps = 1.0 s.
// Keys from its CHANGES.md:
//   fireball    peaks frame 10, gone by 40
//   dirt column rises from the ground, dissolves by 38
//   smoke       rises and dissolves by 60
//   ring/glow   scroll out from the hit point
//   shards and clods arc out, land, rest, then shrink-fade over 57-60
//   embers gone by 36
// The alpha cards use a material named exactly after its texture; the GROUND parts are opaque
// flat colours with no texture at all, and they must stay opaque - a fade mode there is what
// turned the crater into a decal in the first place.
public class CannonExplosionInstance : MonoBehaviour
{
    public const float Frames=60f, Fps=60f;
    public const float Life=Frames/Fps;                 // 1.0 s
    const int Ring=0, Glow=1, Smoke=2, Fireball=3, Dirt=4, Ember=5, Ground=6;
    struct Part{ public Transform t; public int cls; public Vector3 p0; public Vector3 s0;
                 public Renderer r; public Material m; public Vector3 dir; public float reach, peak; }
    Part[] parts=new Part[0];
    float t0; bool playing; float freeze=-1f;

    public int PartCount{ get{ return parts.Length; } }
    public int CardCount{ get; private set; }
    public int GroundCount{ get; private set; }

    public void Build()
    {
        var sh=Shader.Find("Sprites/Default");
        var list=new List<Part>();
        foreach(var t in GetComponentsInChildren<Transform>(true)){
            string n=t.name;
            int cls=-1;
            if(n.StartsWith("Anim_Scroll_CannonRing")) cls=Ring;
            else if(n.StartsWith("Anim_Pulse_CannonGlow")) cls=Glow;
            else if(n.StartsWith("Anim_Rise_Smoke")) cls=Smoke;
            else if(n.StartsWith("Anim_Pulse_Fireball")) cls=Fireball;
            else if(n.StartsWith("Anim_Rise_CannonDirt")) cls=Dirt;
            else if(n.IndexOf("Ember",System.StringComparison.OrdinalIgnoreCase)>=0) cls=Ember;
            else if(n.StartsWith("Anim_")) cls=Ground;      // clods, turf, shards, clumps
            if(cls<0) continue;
            var p=new Part();
            p.t=t; p.cls=cls; p.p0=t.localPosition; p.s0=t.localScale;
            p.r=t.GetComponent<Renderer>();
            if(p.r!=null){
                var orig=p.r.sharedMaterial;
                Material m;
                if(cls==Ground||cls==Ember){
                    // OPAQUE, by construction: Standard, no blend keyword, drawn in the opaque
                    // queue, keeping the package's own flat colour. The ground must never take a
                    // transparent mode (Kesho, 2026-12-29).
                    m=Models.SafeMaterial("Standard");
                    if(orig!=null) m.color=orig.color;
                    m.SetFloat("_Glossiness",0.08f);
                    m.SetFloat("_Metallic",0f);
                    m.DisableKeyword("_ALPHABLEND_ON");
                    m.DisableKeyword("_ALPHATEST_ON");
                    m.renderQueue=2000;
                } else {
                    var tex=CannonExplosionFx.TexFor(orig!=null?orig.name:"");
                    m=sh!=null?new Material(sh):Models.SafeMaterial("Unlit/Color");
                    if(tex!=null){ m.mainTexture=tex; m.color=Color.white; }
                    m.renderQueue=3095;
                    CannonExplosionFx.LogBind(orig!=null?orig.name:"none",tex,m,false);
                }
                p.r.sharedMaterial=m;
                p.r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                p.r.receiveShadows=false;
                p.m=m;
            }
            list.Add(p);
        }
        parts=list.ToArray();
        foreach(var p in parts){
            if(p.cls==Ground||p.cls==Ember) GroundCount++;
            else CardCount++;
        }
    }

    public void Begin(Vector3 hitPoint,float freezeK)
    {
        transform.position=hitPoint;
        transform.rotation=Quaternion.Euler(0f,Random.Range(0f,360f),0f);
        for(int i=0;i<parts.Length;i++){
            parts[i].t.localPosition=parts[i].p0;
            parts[i].t.localScale=parts[i].s0;
            if((parts[i].cls==Ground||parts[i].cls==Ember)&&parts[i].r!=null){
                var d=parts[i].r.bounds.center-hitPoint; d.y=0f;
                parts[i].dir=d.sqrMagnitude>0.0004f?d.normalized:
                              new Vector3(Mathf.Cos(i*2.1f),0f,Mathf.Sin(i*2.1f));
                int k=i%12;
                parts[i].reach=0.8f+k/11f*1.6f;      // 0.8 .. 2.4 m out
                parts[i].peak =0.5f+k/11f*1.1f;      // 0.5 .. 1.6 m up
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
    static readonly float[] FireF={1f,10f,40f},  FireV={0.35f,1.00f,0.00f};
    static readonly float[] DirtF={1f,14f,38f},  DirtV={0.30f,1.00f,0.00f};
    static readonly float[] SmokeF={1f,24f,60f}, SmokeV={0.20f,1.00f,0.00f};
    static readonly float[] RingF={1f,20f,60f},  RingV={0.35f,1.00f,1.20f};
    static readonly float[] GlowF={1f,12f,40f},  GlowV={0.60f,1.00f,0.00f};

    void Apply(float k)
    {
        float f=k*Frames+0.0001f;
        for(int i=0;i<parts.Length;i++){
            var p=parts[i];
            if(p.t==null) continue;
            if(p.cls==Fireball||p.cls==Dirt||p.cls==Smoke||p.cls==Ring||p.cls==Glow){
                float s=p.cls==Fireball?Key(f,FireF,FireV):
                        p.cls==Dirt?Key(f,DirtF,DirtV):
                        p.cls==Smoke?Key(f,SmokeF,SmokeV):
                        p.cls==Ring?Key(f,RingF,RingV):Key(f,GlowF,GlowV);
                p.t.localScale=p.s0*Mathf.Max(s,0.0001f);
                if(p.r!=null) p.r.enabled=s>0.002f;
                if(p.m!=null){ var c=p.m.color; c.a=Mathf.Clamp01(s*1.6f); p.m.color=c; }
            } else if(p.cls==Ember){
                float u=Mathf.Clamp01(f/36f);
                p.t.localPosition=p.p0+p.dir*(p.reach*u)+Vector3.up*(p.peak*Mathf.Sin(u*Mathf.PI));
                p.t.localScale=p.s0*Mathf.Lerp(1f,0.001f,Mathf.Clamp01((f-30f)/6f));
                if(p.r!=null) p.r.enabled=f<36f;
            } else {
                float u=Mathf.Clamp01(f/40f);
                p.t.localPosition=p.p0+p.dir*(p.reach*u)+Vector3.up*(p.peak*Mathf.Sin(Mathf.Clamp01(f/40f)*Mathf.PI));
                float shrink=1f-Mathf.Clamp01((f-57f)/3f)*0.7f;
                p.t.localScale=p.s0*shrink;
                if(p.r!=null) p.r.enabled=f<60f;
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

public static class CannonExplosionFx
{
    public const int SlotsPerLod=4;
    static readonly string[] lodPath={
        "Models/cn_v1/cannon_explosion_LOD0","Models/cn_v1/cannon_explosion_LOD1","Models/cn_v1/cannon_explosion_LOD2"};
    static readonly GameObject[] prefab=new GameObject[3];
    static readonly float[] lodH=new float[3];
    static readonly List<CannonExplosionInstance>[] pool={
        new List<CannonExplosionInstance>(),new List<CannonExplosionInstance>(),new List<CannonExplosionInstance>()};
    static Texture2D tRing,tGlow,tSmoke,tFire,tDirt;
    public static int Spawned,Reused,PartsLod0,LastLod=-1;
    public static int MissingTex;
    public static bool GroundOpaque=true;
    static bool texLogged;

    public static void ResetCounters(){ Spawned=0; Reused=0; PartsLod0=0; LastLod=-1; MissingTex=0; GroundOpaque=true; }

    static Texture2D Load(string n)
    {
        var t=Resources.Load<Texture2D>("Models/cn_v1/"+n);
        if(t==null) Debug.LogError("CANNON EXPLOSION TEXTURE MISSING: Models/cn_v1/"+n);
        return t;
    }
    static string Norm(string n)
    {
        var sb=new System.Text.StringBuilder();
        foreach(char c in n.ToLowerInvariant()) if(c>='a'&&c<='z') sb.Append(c);
        return sb.ToString();
    }
    // v1 names every card material exactly after its texture, so the match is on the normalised
    // name and cannot miss on case or underscores.
    public static Texture2D TexFor(string matName)
    {
        if(string.IsNullOrEmpty(matName)) return null;
        string n=Norm(matName);
        if(n.Contains("ring")){ if(tRing==null) tRing=Load("tex_dust_ring"); return tRing; }
        if(n.Contains("groundglow")||n.Contains("glow")){ if(tGlow==null) tGlow=Load("tex_ground_glow"); return tGlow; }
        if(n.Contains("smoke")){ if(tSmoke==null) tSmoke=Load("tex_smoke"); return tSmoke; }
        if(n.Contains("fireball")){ if(tFire==null) tFire=Load("tex_fireball"); return tFire; }
        if(n.Contains("dirt")||n.Contains("dust")){ if(tDirt==null) tDirt=Load("tex_dust_column"); return tDirt; }
        return null;
    }
    public static void LogBind(string matName,Texture2D t,Material m,bool ground)
    {
        if(!ground&&t==null) MissingTex++;
        if(ground&&m!=null&&(m.IsKeywordEnabled("_ALPHABLEND_ON")||m.renderQueue>=3000)) GroundOpaque=false;
        if(texLogged) return;
        texLogged=true;
        Debug.Log("[TKTEX] cn_v1: "+matName+" -> "+(t!=null?t.name:"NONE (opaque ground)")+
                  " shader="+(m!=null?m.shader.name:"none")+" queue="+(m!=null?m.renderQueue:-1)+
                  " alphaBlend="+(m!=null&&(m.shader.name.IndexOf("Sprites")>=0||m.renderQueue>=3000)));
    }

    public static int LodFor(float camDist){ return camDist>26f?2:camDist>13f?1:0; }

    public static CannonExplosionInstance Spawn(Vector3 hit,float camDist,float freezeK=-1f)
    {
        int li=LodFor(camDist);
        var list=pool[li];
        for(int i=list.Count-1;i>=0;i--) if(list[i]==null) list.RemoveAt(i);
        CannonExplosionInstance inst=null;
        for(int i=0;i<list.Count;i++)
            if(list[i]!=null&&!list[i].gameObject.activeSelf){ inst=list[i]; Reused++; break; }
        if(inst==null){
            if(prefab[li]==null) prefab[li]=Resources.Load<GameObject>(lodPath[li]);
            if(prefab[li]==null){ Debug.LogError("CANNON EXPLOSION MODEL MISSING: "+lodPath[li]); return null; }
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
            go.name="CannonExplosionFx_LOD"+li;
            inst=go.AddComponent<CannonExplosionInstance>();
            inst.Build();
            list.Add(inst);
        }
        if(li==0) PartsLod0=inst.PartCount;
        LastLod=li; Spawned++;
        inst.Begin(hit,freezeK);
        // screen scale (Kesho, 2026-12-29): a ground effect, never smaller than 40 px tall at
        // 1080p at the gameplay camera, capped at 2.5x
        if(lodH[li]>0f){
            float pxB,pxA;
            float f=FxScale.Factor(lodH[li],camDist,40,out pxB,out pxA);
            inst.transform.localScale=new Vector3(f,f,f);
            if(Spawned<=3)
                Debug.Log("[TKCN] screen scale LOD"+li+" authored "+lodH[li].ToString("F2")+" m, "+
                          pxB.ToString("F0")+" px at "+camDist.ToString("F1")+" m -> factor "+f.ToString("F2")+
                          " -> "+pxA.ToString("F0")+" px");
        }
        return inst;
    }
}
