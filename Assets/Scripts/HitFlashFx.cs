using System.Collections.Generic;
using UnityEngine;

// Hit flash v3 (Echo, 2026-12-28, approved 191389). The white-hot core with the short ray along
// the strike, played at the hit point. It REPLACES the flash card the sword-hit asset carried, so
// the sword hit no longer draws its own: sparks, ground glow and stone shards stay with that asset
// and the flash comes from here.
//
// 10 frames at 60 fps (~0.167 s). The keys are its CHANGES.md, per part class, not one curve for
// everything:
//   flash cards 0.92 x 0.60, texture strength 1.25: f1 0.75, f2 1.05 (peak), f4 0.55, f8 0.15, gone by f10
//   hot core    0.52 x 0.36, texture strength 2.40: f1 1.10, f2 1.00, f4 0.45, f6 0.001 (gone)
//   shards x11, warm hot/mid/dark: f1 at the contact point, f2 0.16-0.34 m out, f10 flown out and fallen
// The asset's origin IS the contact point, so the instance is placed on the hit point and nothing is
// offset afterwards.
public class HitFlashInstance : MonoBehaviour
{
    public const float Frames=10f, Fps=60f;
    public const float Life=Frames/Fps;              // ~0.1667 s
    const int Card=0, Hot=1, Shard=2;
    struct Part{ public Transform t; public int cls; public Vector3 p0; public Vector3 s0;
                 public Renderer r; public Material m; public Vector3 dir; public float reach; }
    Part[] parts=new Part[0];
    float t0; bool playing; float freeze=-1f;

    public int PartCount{ get{ return parts.Length; } }
    public int CardCount{ get; private set; }
    public int HotCount{ get; private set; }
    public int ShardCount{ get; private set; }

    public void Build()
    {
        var sh=Shader.Find("Sprites/Default");
        var tex=HitFlashFx.Tex();
        var list=new List<Part>();
        foreach(var t in GetComponentsInChildren<Transform>(true)){
            string n=t.name;
            if(!n.StartsWith("Anim_")) continue;
            var p=new Part();
            p.t=t; p.p0=t.localPosition; p.s0=t.localScale;
            if(n.Contains("FlashCard")) p.cls=Card;
            else if(n.Contains("FlashHot")) p.cls=Hot;
            else if(n.Contains("FlashShard")) p.cls=Shard;
            else continue;                                   // not one of the three classes
            p.r=t.GetComponent<Renderer>();
            if(p.r!=null){
                var m=sh!=null?new Material(sh):Models.SafeMaterial("Unlit/Color");
                if(tex!=null) m.mainTexture=tex;
                HitFlashFx.LogBind(p.r.sharedMaterial!=null?p.r.sharedMaterial.name:"none",tex,m);
                // the CHANGES gives each class its own texture strength; the material colour is
                // where that strength lives, so one texture serves all three
                float strength=p.cls==Hot?2.4f:p.cls==Card?1.25f:1f;
                // Kesho, 2026-12-29: the flash read as saturated yellow on a tan stone wall. The
                // core is now a generated WHITE radial texture, so the centre is white whatever
                // the asset's card texture is, and the cards carry a strongly saturated warm
                // tint so their edge separates from any surface it lands on.
                Color tint=p.cls==Card?new Color(1f,0.40f,0.07f):
                           p.cls==Hot?Color.white:new Color(1f,0.72f,0.42f);
                if(p.cls==Hot){
                    var wc=HitFlashFx.WhiteCore();
                    if(wc!=null) m.mainTexture=wc;
                }
                m.color=new Color(tint.r*strength,tint.g*strength,tint.b*strength,1f);
                m.renderQueue=3110;
                p.r.sharedMaterial=m;
                p.r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                p.r.receiveShadows=false;
                p.m=m;
            }
            list.Add(p);
        }
        parts=list.ToArray();
        foreach(var p in parts){
            if(p.cls==Card) CardCount++;
            else if(p.cls==Hot) HotCount++;
            else ShardCount++;
        }
        Debug.Log("[TKHFX] colour: "+HotCount+" hot-core parts on a generated white core texture, "+
                  CardCount+" flash cards on a saturated warm tint (1.00,0.40,0.07), "+
                  ShardCount+" shards warm");
    }

    public void Begin(Vector3 hitPoint,float freezeK)
    {
        transform.position=hitPoint;
        transform.rotation=Quaternion.Euler(0f,Random.Range(0f,360f),0f);
        for(int i=0;i<parts.Length;i++){
            parts[i].t.localPosition=parts[i].p0;
            parts[i].t.localScale=parts[i].s0;
            if(parts[i].cls==Shard&&parts[i].r!=null){
                var d=parts[i].r.bounds.center-hitPoint; d.y=0f;
                parts[i].dir=d.sqrMagnitude>0.0004f?d.normalized:
                              new Vector3(Mathf.Cos(i*1.7f),0f,Mathf.Sin(i*1.7f));
                parts[i].reach=0.16f+(i%11)/10f*0.18f;        // 0.16 .. 0.34 m by frame 2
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

    // linear interpolation through a frame table, frames given in 60 fps frame numbers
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
    static readonly float[] CardF={1f,2f,4f,8f,10f}, CardV={0.75f,1.05f,0.55f,0.15f,0f};
    static readonly float[] HotF ={1f,2f,4f,6f},       HotV ={1.10f,1.00f,0.45f,0f};
    static readonly float[] ShardF={1f,2f,6f,10f},     ShardV={0f,1f,1.6f,2.2f}; // fraction of the frame-2 reach, still travelling at frame 10

    void Apply(float k)
    {
        float f=k*Frames+0.0001f;                 // 1-based frame number
        for(int i=0;i<parts.Length;i++){
            var p=parts[i];
            if(p.t==null) continue;
            if(p.cls==Card){
                float s=Key(f,CardF,CardV);
                p.t.localScale=p.s0*Mathf.Max(s,0.0001f);
                if(p.r!=null) p.r.enabled=s>0.002f;
                if(p.m!=null){ var c=p.m.color; c.a=Mathf.Clamp01(s*1.6f); p.m.color=c; }
            } else if(p.cls==Hot){
                float s=Key(f,HotF,HotV);
                p.t.localScale=p.s0*Mathf.Max(s,0.0001f);
                if(p.r!=null) p.r.enabled=s>0.002f;
                if(p.m!=null){ var c=p.m.color; c.a=Mathf.Clamp01(s*1.6f); p.m.color=c; }
            } else {
                float travel=Key(f,ShardF,ShardV)*p.reach;
                float fall=f>6f?-(f-6f)/4f*0.10f:0f;          // flown out, then fallen by frame 10
                p.t.localPosition=p.p0+p.dir*travel+Vector3.up*fall;
                p.t.localScale=p.s0*Mathf.Lerp(1f,0.5f,Mathf.Clamp01((f-6f)/4f));
                if(p.m!=null){ var c=p.m.color; c.a=1f-Mathf.Clamp01((f-6f)/4f); p.m.color=c; }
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

public static class HitFlashFx
{
    public const int SlotsPerLod=6;
    static readonly string[] lodPath={
        "Models/hf_v4/hit_flash_LOD0","Models/hf_v4/hit_flash_LOD1","Models/hf_v4/hit_flash_LOD2"};
    static readonly GameObject[] prefab=new GameObject[3];
    static readonly float[] lodH=new float[3];   // authored height per LOD, for the screen-scale rule
    static readonly List<HitFlashInstance>[] pool={
        new List<HitFlashInstance>(),new List<HitFlashInstance>(),new List<HitFlashInstance>()};
    static Texture2D tex;
    public static int Spawned,Reused,PartsLod0,LastLod=-1;

    public static void ResetCounters(){ Spawned=0; Reused=0; PartsLod0=0; LastLod=-1; }

    // hit flash v4 (Echo, 191481): the cards are named after their texture, so a card that lost
    // its texture is counted here rather than discovered as a solid quad on screen.
    public static int MissingTex;
    static bool texLogged;
    static void LogBind(string matName,Texture2D t,Material m)
    {
        if(t==null) MissingTex++;
        if(texLogged) return;
        texLogged=true;
        Debug.Log("[TKTEX] hf_v4: "+matName+" -> "+(t!=null?t.name:"NONE")+
                  " shader="+(m!=null?m.shader.name:"none")+" queue="+(m!=null?m.renderQueue:-1)+
                  " alphaBlend="+(m!=null&&(m.shader.name.IndexOf("Sprites")>=0||m.renderQueue>=3000)));
    }

    static Texture2D whiteCore;
    // A plain white radial dot, generated: the hot core's own texture is the asset's warm card,
    // which is what made the core read yellow on stone. The core needs to be white in the middle
    // and gone at the edge, and that is four lines of code rather than an asset change.
    public static Texture2D WhiteCore()
    {
        if(whiteCore!=null) return whiteCore;
        const int n=64;
        whiteCore=new Texture2D(n,n,TextureFormat.RGBA32,false);
        whiteCore.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<n;y++) for(int x=0;x<n;x++){
            float dx=(x+0.5f)/n*2f-1f, dy=(y+0.5f)/n*2f-1f;
            float a=Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy));
            a*=a;
            whiteCore.SetPixel(x,y,new Color(1f,1f,1f,a));
        }
        whiteCore.Apply();
        return whiteCore;
    }

    public static Texture2D Tex()
    {
        if(tex==null){
            tex=Resources.Load<Texture2D>("Models/hf_v4/tex_flash_strike");
            if(tex==null) tex=Resources.Load<Texture2D>("Models/hf_v4/atlas_hit_flash");
            if(tex==null) Debug.LogError("HIT FLASH TEXTURE MISSING: Models/hf_v4/tex_flash_strike");
        }
        return tex;
    }

    public static int LodFor(float camDist){ return camDist>16f?2:camDist>8f?1:0; }

    public static HitFlashInstance Spawn(Vector3 hit,float camDist,float freezeK=-1f)
    {
        int li=LodFor(camDist);
        var list=pool[li];
        for(int i=list.Count-1;i>=0;i--) if(list[i]==null) list.RemoveAt(i);
        HitFlashInstance inst=null;
        for(int i=0;i<list.Count;i++)
            if(list[i]!=null&&!list[i].gameObject.activeSelf){ inst=list[i]; Reused++; break; }
        if(inst==null){
            if(prefab[li]==null) prefab[li]=Resources.Load<GameObject>(lodPath[li]);
            if(prefab[li]==null){ Debug.LogError("HIT FLASH MODEL MISSING: "+lodPath[li]); return null; }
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
            go.name="HitFlashFx_LOD"+li;
            inst=go.AddComponent<HitFlashInstance>();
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
                Debug.Log("[TKHFX] screen scale LOD"+li+" authored "+lodH[li].ToString("F2")+" m, "+
                          pxB.ToString("F0")+" px at "+camDist.ToString("F1")+" m -> factor "+f.ToString("F2")+
                          " -> "+pxA.ToString("F0")+" px");
        }
        return inst;
    }
}
