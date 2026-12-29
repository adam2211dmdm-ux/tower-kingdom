using System.Collections.Generic;
using UnityEngine;

// Unit death v1 (Echo, approved 191718). One asset for a soldier falling: a small dust puff that
// peaks around frames 9-12 at the unit's own scale, a ground ring, and nine clumps that hop, land
// and shrink away - everything is gone by frame 30. 30 frames at 60 fps = 0.5 s.
//
// Played from the parts' authored frame-1 pivots, like every other Echo effect here; the imported
// FBX curves are not relied on. Cards carry a material named exactly after their texture
// (tex_dust_big, tex_dust_ring); the clumps are OPAQUE flat colours and stay opaque, and they
// shrink to nothing rather than fading.
public class UnitDeathInstance : MonoBehaviour
{
    public const float Frames=30f, Fps=60f;
    public const float Life=Frames/Fps;                 // 0.5 s
    const int Ring=0, Dust=1, Clump=2;

    struct Part{
        public Transform t; public int cls;
        public Vector3 p0; public Vector3 s0; public Quaternion r0;
        public Renderer r; public Material m;
        public float hop, hopF, landF;
    }
    Part[] parts=new Part[0];
    float t0; bool playing; float freeze=-1f;

    public int PartCount{ get{ return parts.Length; } }
    public int CardCount{ get; private set; }
    public int ClumpCount{ get; private set; }

    public void Build()
    {
        var sh=Shader.Find("Sprites/Default");
        var list=new List<Part>();
        foreach(var t in GetComponentsInChildren<Transform>(true)){
            string n=t.name;
            if(n.IndexOf("Anim_",System.StringComparison.Ordinal)!=0) continue;
            int cls=-1;
            if(n.Contains("Ring")) cls=Ring;
            else if(n.Contains("Dust")) cls=Dust;
            else if(n.Contains("Clump")) cls=Clump;
            if(cls<0) continue;
            var p=new Part();
            p.t=t; p.cls=cls;
            p.p0=t.localPosition; p.s0=t.localScale; p.r0=t.localRotation;
            p.r=t.GetComponent<Renderer>();
            if(p.r!=null){
                var orig=p.r.sharedMaterial;
                Material m;
                if(cls==Clump){
                    m=Models.SafeMaterial("Standard");
                    if(orig!=null) m.color=orig.color;
                    m.SetFloat("_Glossiness",0.08f);
                    m.SetFloat("_Metallic",0f);
                    m.DisableKeyword("_ALPHABLEND_ON");
                    m.DisableKeyword("_ALPHATEST_ON");
                    m.renderQueue=2000;
                    if(m.IsKeywordEnabled("_ALPHABLEND_ON")||m.renderQueue>=3000) UnitDeathFx.SolidsOpaque=false;
                } else {
                    var tex=UnitDeathFx.TexFor(orig!=null?orig.name:"");
                    m=sh!=null?new Material(sh):Models.SafeMaterial("Unlit/Color");
                    if(tex!=null){ m.mainTexture=tex; m.color=Color.white; }
                    m.renderQueue=3095;
                    if(tex==null) UnitDeathFx.CardsMissingTexture++;
                }
                p.r.sharedMaterial=m;
                p.r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                p.r.receiveShadows=false;
                p.m=m;
            }
            if(cls==Clump){
                p.hop=0.16f+0.10f*((list.Count*13)%7)/6f;   // 0.16 .. 0.26 m up
                p.hopF=10f+4f*((list.Count*5)%5)/4f;        // peak f10-14
                p.landF=16f+6f*((list.Count*3)%6)/5f;       // down by f16-22
            }
            list.Add(p);
        }
        parts=list.ToArray();
        foreach(var p in parts){ if(p.cls==Clump) ClumpCount++; else CardCount++; }
    }

    public void Begin(Vector3 pos,float freezeK)
    {
        transform.position=pos;
        transform.rotation=Quaternion.Euler(0f,Random.Range(0f,360f),0f);
        for(int i=0;i<parts.Length;i++){
            parts[i].t.localPosition=parts[i].p0;
            parts[i].t.localScale=parts[i].s0;
            parts[i].t.localRotation=parts[i].r0;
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
    static readonly float[] RingF ={1f,12f,30f}, RingV ={0.30f,1.00f,1.25f};
    static readonly float[] RingAF={1f,12f,26f}, RingAV={0.80f,0.55f,0.00f};
    static readonly float[] DustF ={1f,10f,22f,30f}, DustV ={0.25f,1.00f,1.05f,1.00f};
    static readonly float[] DustAF={1f,9f,20f,30f},  DustAV={0.45f,0.95f,0.60f,0.00f};
    static readonly float[] DustRF={1f,30f}, DustRV={0.00f,0.25f};

    void Apply(float k)
    {
        float f=Mathf.Clamp01(k)*Frames+0.0001f;
        for(int i=0;i<parts.Length;i++){
            var p=parts[i];
            if(p.t==null) continue;
            if(p.cls==Clump){
                // hop, land, then shrink away over f27-30 (the package's own shrink-fade, done as
                // a shrink so the solid pieces never need a transparent mode)
                float up=Mathf.Clamp01(f/Mathf.Max(1f,p.hopF));
                float down=Mathf.Clamp01((f-p.hopF)/Mathf.Max(1f,p.landF-p.hopF));
                float h=p.hop*(up-down*down);
                float shrink=1f-Mathf.Clamp01((f-27f)/3f);
                p.t.localPosition=new Vector3(p.p0.x,p.p0.y+Mathf.Max(0f,h),p.p0.z);
                p.t.localScale=p.s0*Mathf.Max(shrink,0.0001f);
                if(p.r!=null) p.r.enabled=shrink>0.004f;
                continue;
            }
            float sc,al,rise;
            if(p.cls==Ring){ sc=Key(f,RingF,RingV); al=Key(f,RingAF,RingAV); rise=0f; }
            else { sc=Key(f,DustF,DustV); al=Key(f,DustAF,DustAV); rise=Key(f,DustRF,DustRV); }
            p.t.localScale=p.s0*Mathf.Max(sc,0.0001f);
            p.t.localPosition=p.p0+Vector3.up*rise;
            if(p.r!=null) p.r.enabled=sc>0.002f&&al>0.004f;
            if(p.m!=null){ var c=p.m.color; c.a=Mathf.Clamp01(al); p.m.color=c; }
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

public static class UnitDeathFx
{
    public const int SlotsPerLod=6;
    static readonly string[] lodPath={
        "Models/ud_v1/unit_death_LOD0","Models/ud_v1/unit_death_LOD1","Models/ud_v1/unit_death_LOD2"};
    static readonly GameObject[] prefab=new GameObject[3];
    static readonly float[] lodH=new float[3];
    static readonly List<UnitDeathInstance>[] pool={
        new List<UnitDeathInstance>(),new List<UnitDeathInstance>(),new List<UnitDeathInstance>()};
    static Texture2D tBig,tRing;
    public static int Spawned,Reused,PartsLod0,LastLod=-1,CardsMissingTexture;
    public static bool SolidsOpaque=true;
    public static float LastScale=1f;
    public static UnitDeathInstance Last;

    public static void ResetCounters(){
        Spawned=0; Reused=0; PartsLod0=0; LastLod=-1; CardsMissingTexture=0; SolidsOpaque=true;
        LastScale=1f; Last=null;
    }

    static Texture2D Load(string n)
    {
        var t=Resources.Load<Texture2D>("Models/ud_v1/"+n);
        if(t==null) Debug.LogError("UNIT DEATH TEXTURE MISSING: Models/ud_v1/"+n);
        return t;
    }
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
        if(n.Contains("ring")){ if(tRing==null) tRing=Load("tex_dust_ring"); return tRing; }
        if(n.Contains("dust")||n.Contains("smoke")||n.Contains("puff")){
            if(tBig==null) tBig=Load("tex_dust_big"); return tBig;
        }
        return null;
    }

    public static int LodFor(float camDist){ return camDist>30f?2:camDist>15f?1:0; }

    // unitHeightM is the dead soldier's real height. The asset is authored at soldier scale, so
    // this only trims it to the body in front of it, and FxScale keeps a puff on a distant unit
    // from disappearing (35 px tall at 1080p, the number this project uses for a unit effect).
    public static UnitDeathInstance Spawn(Vector3 pos,float camDist,float unitHeightM,float freezeK=-1f)
    {
        int li=LodFor(camDist);
        var list=pool[li];
        for(int i=list.Count-1;i>=0;i--) if(list[i]==null) list.RemoveAt(i);
        UnitDeathInstance inst=null;
        for(int i=0;i<list.Count;i++)
            if(list[i]!=null&&!list[i].gameObject.activeSelf){ inst=list[i]; Reused++; break; }
        if(inst==null){
            if(prefab[li]==null) prefab[li]=Resources.Load<GameObject>(lodPath[li]);
            if(prefab[li]==null){ Debug.LogError("UNIT DEATH MODEL MISSING: "+lodPath[li]); return null; }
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
            go.name="UnitDeathFx_LOD"+li;
            inst=go.AddComponent<UnitDeathInstance>();
            inst.Build();
            list.Add(inst);
        }
        if(li==0) PartsLod0=inst.PartCount;
        float scale=Mathf.Clamp(unitHeightM/1.7f,0.7f,1.6f);
        float pxB,pxA;
        float f2=FxScale.Factor(lodH[li]*scale,camDist,35,out pxB,out pxA);
        scale*=f2;
        inst.transform.localScale=new Vector3(scale,scale,scale);
        inst.Begin(pos,freezeK);
        LastLod=li; Spawned++; LastScale=scale; Last=inst;
        if(Spawned<=6)
            Debug.Log("[TKDX] unit death LOD"+li+" parts="+inst.PartCount+" cards="+inst.CardCount+
                      " clumps="+inst.ClumpCount+" unit "+unitHeightM.ToString("F2")+" m -> scale "+
                      scale.ToString("F2")+"x ("+pxB.ToString("F0")+" px -> "+pxA.ToString("F0")+
                      " px) at "+camDist.ToString("F1")+" m from the camera");
        return inst;
    }
}
