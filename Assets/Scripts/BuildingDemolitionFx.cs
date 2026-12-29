using System.Collections.Generic;
using UnityEngine;

// Building demolition v1 (Echo, approved 191718). One asset for a destroyed structure: a
// building-size dust cloud that rises and is gone by frame 90, a rubble pile that grows under the
// dust and STAYS as the end state, and debris, beams and tiles that fall, land between frames 18
// and 50 and rest. 90 frames at 60 fps = 1.5 s.
//
// The package bakes the part motion into the FBX; like every other Echo effect in this game the
// motion is played from the parts' authored frame-1 pivots (CannonExplosionFx, ArrowHitFx,
// SwordHitFx and HitFlashFx all do the same), so nothing depends on the imported animation curves.
//
// Material rule, from the package's CHANGES: every alpha card carries a material named exactly
// after its texture (tex_dust_big, tex_dust_ring); the rubble, debris, beams and tiles are OPAQUE
// flat colours and must stay opaque - a fade mode on a solid piece is what turned the cannon's
// crater into a decal.
public class DemolitionInstance : MonoBehaviour
{
    public const float Frames=90f, Fps=60f;
    public const float Life=Frames/Fps;                 // 1.5 s
    const int Ring=0, Dust=1, Low=2, Smoke=3, Puff=4, Rubble=5, Fall=6;

    struct Part{
        public Transform t; public int cls;
        public Vector3 p0; public Vector3 s0; public Quaternion r0;
        public Renderer r; public Material m;
        public float landY, landF, dirX, dirZ; public Vector3 tumble;
    }
    Part[] parts=new Part[0];
    float t0; bool playing; float freeze=-1f;

    public int PartCount{ get{ return parts.Length; } }
    public int CardCount{ get; private set; }
    public int SolidCount{ get; private set; }
    public int RubbleCount{ get; private set; }
    public int FallCount{ get; private set; }

    public void Build()
    {
        var sh=Shader.Find("Sprites/Default");
        var list=new List<Part>();
        foreach(var t in GetComponentsInChildren<Transform>(true)){
            string n=t.name;
            if(n.IndexOf("Anim_",System.StringComparison.Ordinal)!=0) continue;
            int cls=-1;
            if(n.Contains("Ring")) cls=Ring;
            else if(n.Contains("DustLow")) cls=Low;
            else if(n.Contains("Dust")) cls=Dust;
            else if(n.Contains("Smoke")) cls=Smoke;
            else if(n.Contains("Puff")) cls=Puff;
            else if(n.Contains("Rubble")) cls=Rubble;
            else if(n.Contains("Debris")||n.Contains("Beam")||n.Contains("Tile")) cls=Fall;
            if(cls<0) continue;
            var p=new Part();
            p.t=t; p.cls=cls;
            p.p0=t.localPosition; p.s0=t.localScale; p.r0=t.localRotation;
            p.r=t.GetComponent<Renderer>();
            if(p.r!=null){
                var orig=p.r.sharedMaterial;
                Material m;
                if(cls==Rubble||cls==Fall){
                    // OPAQUE by construction: the package's own flat colour, no blend keyword, in
                    // the opaque queue. The pile and the fallen pieces must never take a fade mode.
                    m=Models.SafeMaterial("Standard");
                    if(orig!=null) m.color=orig.color;
                    m.SetFloat("_Glossiness",0.08f);
                    m.SetFloat("_Metallic",0f);
                    m.DisableKeyword("_ALPHABLEND_ON");
                    m.DisableKeyword("_ALPHATEST_ON");
                    m.renderQueue=2000;
                    if(m.IsKeywordEnabled("_ALPHABLEND_ON")||m.renderQueue>=3000)
                        BuildingDemolitionFx.SolidsOpaque=false;
                } else {
                    var tex=BuildingDemolitionFx.TexFor(orig!=null?orig.name:"");
                    m=sh!=null?new Material(sh):Models.SafeMaterial("Unlit/Color");
                    if(tex!=null){ m.mainTexture=tex; m.color=Color.white; }
                    m.renderQueue=3095;
                    if(tex==null) BuildingDemolitionFx.CardsMissingTexture++;
                }
                p.r.sharedMaterial=m;
                p.r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                p.r.receiveShadows=false;
                p.m=m;
            }
            if(cls==Fall){
                float h=p.r!=null?Mathf.Abs(p.r.bounds.size.y):0.4f;
                p.landY=Mathf.Max(0.05f,h*0.45f);
                p.landF=18f+32f*((list.Count*7)%16)/15f;     // CHANGES: pieces land f18-50
                var flat=new Vector3(p.p0.x,0f,p.p0.z);
                if(flat.sqrMagnitude>0.0004f){ flat.Normalize(); p.dirX=flat.x; p.dirZ=flat.z; }
                p.tumble=new Vector3((float)((list.Count*37)%100)/100f-0.5f,
                                     (float)((list.Count*53)%100)/100f-0.5f,
                                     (float)((list.Count*71)%100)/100f-0.5f)*220f;
            }
            list.Add(p);
        }
        parts=list.ToArray();
        foreach(var p in parts){
            if(p.cls==Rubble||p.cls==Fall) SolidCount++; else CardCount++;
            if(p.cls==Rubble) RubbleCount++;
            if(p.cls==Fall) FallCount++;
        }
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
    // scale (relative to the authored card), rise (metres up) and alpha, per class
    static readonly float[] RingF ={1f,30f,60f,90f},  RingV ={0.30f,0.95f,1.45f,1.55f};
    static readonly float[] RingAF={1f,30f,60f,90f},  RingAV={0.85f,0.60f,0.25f,0.00f};
    static readonly float[] DustF ={1f,22f,55f,90f},  DustV ={0.28f,1.00f,1.10f,1.15f};
    static readonly float[] DustAF={1f,20f,55f,90f},  DustAV={0.55f,0.95f,0.55f,0.00f};
    static readonly float[] DustRF={1f,90f},          DustRV={0.00f,0.90f};
    static readonly float[] LowF  ={1f,16f,50f,80f},  LowV  ={0.32f,1.00f,1.05f,1.05f};
    static readonly float[] LowAF ={1f,16f,45f,80f},  LowAV ={0.50f,0.90f,0.45f,0.00f};
    static readonly float[] LowRF ={1f,80f},          LowRV ={0.00f,0.35f};
    static readonly float[] SmokeF={1f,40f,90f},      SmokeV={0.25f,1.00f,1.05f};
    static readonly float[] SmokeAF={1f,40f,90f},     SmokeAV={0.40f,0.85f,0.00f};
    static readonly float[] SmokeRF={1f,90f},         SmokeRV={0.00f,1.70f};
    static readonly float[] PuffF ={1f,14f,60f},      PuffV ={0.30f,1.00f,1.10f};
    static readonly float[] PuffAF={1f,14f,60f},      PuffAV={0.50f,0.90f,0.00f};
    static readonly float[] PuffRF={1f,60f},          PuffRV={0.00f,0.50f};
    static readonly float[] RubbleF={1f,20f,45f,90f}, RubbleV={0.03f,0.45f,1.00f,1.00f};

    void Apply(float k)
    {
        float f=Mathf.Clamp01(k)*Frames+0.0001f;
        for(int i=0;i<parts.Length;i++){
            var p=parts[i];
            if(p.t==null) continue;
            if(p.cls==Rubble){
                // grows out of the ground and STAYS: the pile is the end state, it never fades
                float s=Mathf.Clamp01(Key(f,RubbleF,RubbleV));
                p.t.localScale=p.s0*Mathf.Max(s,0.001f);
                if(p.r!=null) p.r.enabled=s>0.004f;
                continue;
            }
            if(p.cls==Fall){
                // falls from its authored height, lands on its own side of the pile, then rests
                float u=Mathf.Clamp01(f/Mathf.Max(1f,p.landF));
                float e=u*u*(3f-2f*u);
                float y=Mathf.Lerp(p.p0.y,p.landY,e);
                p.t.localPosition=new Vector3(p.p0.x+p.dirX*0.55f*e,y,p.p0.z+p.dirZ*0.55f*e);
                p.t.localRotation=p.r0*Quaternion.Euler(p.tumble*e);
                p.t.localScale=p.s0;
                if(p.r!=null) p.r.enabled=true;
                continue;
            }
            float sc, rise, al;
            if(p.cls==Ring){ sc=Key(f,RingF,RingV); rise=0f; al=Key(f,RingAF,RingAV); }
            else if(p.cls==Dust){ sc=Key(f,DustF,DustV); rise=Key(f,DustRF,DustRV); al=Key(f,DustAF,DustAV); }
            else if(p.cls==Low){ sc=Key(f,LowF,LowV); rise=Key(f,LowRF,LowRV); al=Key(f,LowAF,LowAV); }
            else if(p.cls==Smoke){ sc=Key(f,SmokeF,SmokeV); rise=Key(f,SmokeRF,SmokeRV); al=Key(f,SmokeAF,SmokeAV); }
            else { sc=Key(f,PuffF,PuffV); rise=Key(f,PuffRF,PuffRV); al=Key(f,PuffAF,PuffAV); }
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

public static class BuildingDemolitionFx
{
    public const int SlotsPerLod=3;
    static readonly string[] lodPath={
        "Models/dm_v1/building_demolition_LOD0","Models/dm_v1/building_demolition_LOD1","Models/dm_v1/building_demolition_LOD2"};
    static readonly GameObject[] prefab=new GameObject[3];
    static readonly float[] lodSize=new float[3];
    static readonly List<DemolitionInstance>[] pool={
        new List<DemolitionInstance>(),new List<DemolitionInstance>(),new List<DemolitionInstance>()};
    static Texture2D tBig,tRing;
    public static int Spawned,Reused,PartsLod0,LastLod=-1,CardsMissingTexture;
    public static bool SolidsOpaque=true;
    public static float LastScale=1f, LastFootprint;
    public static DemolitionInstance Last;      // the instance the game just made, for the proof captures

    public static void ResetCounters(){
        Spawned=0; Reused=0; PartsLod0=0; LastLod=-1; CardsMissingTexture=0; SolidsOpaque=true;
        LastScale=1f; LastFootprint=0f; Last=null;
    }

    static Texture2D Load(string n)
    {
        var t=Resources.Load<Texture2D>("Models/dm_v1/"+n);
        if(t==null) Debug.LogError("DEMOLITION TEXTURE MISSING: Models/dm_v1/"+n);
        return t;
    }
    static string Norm(string n)
    {
        var sb=new System.Text.StringBuilder();
        foreach(char c in n.ToLowerInvariant()) if(c>='a'&&c<='z') sb.Append(c);
        return sb.ToString();
    }
    // The package names every card material exactly after its texture, so the match is on the
    // normalised name and cannot miss on case or underscores. "ring" is tested first because
    // tex_dust_ring also contains "dust".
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

    public static int LodFor(float camDist){ return camDist>34f?2:camDist>17f?1:0; }

    // footprintM is the destroyed building's real footprint across, in metres. The asset is
    // authored 5 m across (rubble spread +-2.5 m, puffs +-1.43 m), so the scale is the ratio and a
    // barracks gets a barracks-size cloud instead of a castle-size one.
    public static DemolitionInstance Spawn(Vector3 pos,float camDist,float footprintM,float freezeK=-1f)
    {
        int li=LodFor(camDist);
        var list=pool[li];
        for(int i=list.Count-1;i>=0;i--) if(list[i]==null) list.RemoveAt(i);
        DemolitionInstance inst=null;
        for(int i=0;i<list.Count;i++)
            if(list[i]!=null&&!list[i].gameObject.activeSelf){ inst=list[i]; Reused++; break; }
        if(inst==null){
            if(prefab[li]==null) prefab[li]=Resources.Load<GameObject>(lodPath[li]);
            if(prefab[li]==null){ Debug.LogError("DEMOLITION MODEL MISSING: "+lodPath[li]); return null; }
            if(list.Count>=SlotsPerLod){
                var old=list[0]; list.RemoveAt(0);
                if(old!=null) Object.Destroy(old.gameObject);
            }
            if(lodSize[li]<=0f){
                var prs=prefab[li].GetComponentsInChildren<Renderer>(true);
                if(prs.Length>0){
                    var pb=prs[0].bounds;
                    for(int k=1;k<prs.Length;k++) pb.Encapsulate(prs[k].bounds);
                    lodSize[li]=Mathf.Max(pb.size.x,pb.size.z);
                }
            }
            var go=(GameObject)Object.Instantiate(prefab[li]);
            go.name="BuildingDemolitionFx_LOD"+li;
            inst=go.AddComponent<DemolitionInstance>();
            inst.Build();
            list.Add(inst);
        }
        if(li==0) PartsLod0=inst.PartCount;
        float scale=Mathf.Clamp(footprintM/5f,0.55f,4f);
        inst.transform.localScale=new Vector3(scale,scale,scale);
        inst.Begin(pos,freezeK);
        LastLod=li; Spawned++; LastScale=scale; LastFootprint=footprintM; Last=inst;
        if(Spawned<=6)
            Debug.Log("[TKDX] demolition LOD"+li+" parts="+inst.PartCount+" cards="+inst.CardCount+
                      " solids="+inst.SolidCount+" (rubble "+inst.RubbleCount+", falling "+inst.FallCount+
                      ") footprint "+footprintM.ToString("F2")+" m -> scale "+scale.ToString("F2")+
                      "x at "+camDist.ToString("F1")+" m from the camera");
        return inst;
    }
}
