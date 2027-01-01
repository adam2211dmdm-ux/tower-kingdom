using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

// [TKPFRAME] What the camera carries and what the frame costs, in numbers with the setting each one
// came from. Kesho asked for this directly (main, 2026-12-31 17:19 EET): the camera should only
// carry what it can see, so the game is not heavy. Read-only - nothing here changes a renderer, a
// camera or a quality setting.
//
// Every number states what it counts and how it was measured, because a count that does not say
// what it counted is the thing that cost us trust earlier in this sweep. The profiler recorders are
// started in Awake and read in Audit: a recorder started and read in the same frame reports nothing.
public class TKFrameProbe : MonoBehaviour
{
    // Everything not spawned through Models.Spawn used to land in one "(no ModelSource)" bucket,
    // which is how 276,852 drawn triangles went unnamed in run 53022004512 - nearly half the scene
    // that nobody could point at (main, 2026-12-31 21:50 EET: name every contributor). The key is
    // the object's own name with its instance suffix cut, so a runtime-built cliff, a combined
    // building or a water plane names itself instead of hiding in the bucket.
    static string UntaggedKey(Renderer r)
    {
        string n=r.gameObject.name;
        if(n.EndsWith("(Clone)")) n=n.Substring(0,n.Length-7);
        int cut=n.IndexOf('(');
        if(cut>0) n=n.Substring(0,cut);
        n=n.Trim();
        // A primitive keeps Unity's own name - Cube, Cylinder, Sphere - so 144,984 triangles came
        // out as "?Cube" and named nothing. Those take their parent's name too, which is the object
        // the game actually built (Farm/Cube, Rack/Cube), so the row points at a thing.
        string[] generic={"Cube","Cylinder","Sphere","Plane","Quad","Capsule"};
        bool isGeneric=false;
        for(int i=0;i<generic.Length;i++) if(n==generic[i]){ isGeneric=true; break; }
        if(isGeneric && r.transform.parent!=null && !string.IsNullOrEmpty(r.transform.parent.name))
            n=r.transform.parent.name+"/"+n;
        return string.IsNullOrEmpty(n)?"?(unnamed)":"?"+n;
    }


    public static int RenderersTotal{get;private set;}
    public static int RenderersInFrustum{get;private set;}
    public static long TrisInFrustum{get;private set;}
    public static int CastersOn{get;private set;}
    public static bool Audited{get;private set;}

    float t0=-1f; bool done;
    int frames; float sumDt, worstDt;

    void Awake(){ t0=Time.time; }

    // Frames since boot, for the frame-target line. A capture or a scene load is a one-frame stall,
    // not gameplay, so anything over 250 ms is counted as a hitch and left out of the average.
    int hitches;
    void LateUpdate()
    {
        if(done) return;
        float dt=Time.unscaledDeltaTime;
        if(dt>0.25f){ hitches++; return; }
        frames++; sumDt+=dt; if(dt>worstDt) worstDt=dt;
    }

    // Twelve seconds in: a real match is running, the ring wall and the castle are spawned, and the
    // player camera is settled where a player would leave it.
    void Update()
    {
        if(done||t0<0f||Time.time<t0+12f) return;
        done=true;
        Audit();
    }

    public void Audit()
    {
        Debug.Log("[TKPFRAME] ===== frame audit start (12 s into the match, read-only) =====");
        var cams=Camera.allCameras;
        Camera main=null;
        foreach(var c in cams) if(c!=null&&c.enabled&&(main==null||c.depth>main.depth)) main=c;
        if(main==null) main=Camera.main;

        // 1. Frustum culling, per camera. Unity has no per-camera switch for it: it is per renderer,
        //    and what defeats it in practice is a renderer whose world bounds are far larger than the
        //    mesh, so the whole thing is kept whenever any corner is on screen. The oversized count
        //    below is that number. Occlusion culling IS per camera.
        foreach(var c in cams)
        {
            if(c==null) continue;
            Debug.Log("[TKPFRAME] cam "+c.name+" enabled="+c.enabled+" depth="+c.depth.ToString("F1")
                +" ortho="+c.orthographic+" size="+(c.orthographic?c.orthographicSize.ToString("F2"):"-")
                +" fov="+(c.orthographic?"-":c.fieldOfView.ToString("F1"))
                +" far="+c.farClipPlane.ToString("F1")+" near="+c.nearClipPlane.ToString("F2")
                +" cullMask=0x"+c.cullingMask.ToString("X")+" occlusionCulling="+c.useOcclusionCulling
                +" hdr="+c.allowHDR+" msaa="+c.allowMSAA
                +" target="+(c.targetTexture!=null?c.targetTexture.name:"screen"));
        }

        // 2. Occlusion: is there a bake at all. umbraDataSize is the byte size of the baked data the
        //    player shipped with; zero means no bake, whatever the per-camera flag says.
        Debug.Log("[TKPFRAME] occlusion umbraDataSize="+UmbraSize()
            +" camerasWithFlagOn="+CountOcclusionCameras(cams)+"/"+cams.Length);

        // 3. LOD coverage per spawned model, grouped by the model each renderer was spawned from
        //    (ModelSource.requested, set by Models.Spawn), plus the quality knobs that decide when a
        //    level switches.
        Debug.Log("[TKPFRAME] lod groupsInScene="+Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Length
            +" bias="+QualitySettings.lodBias.ToString("F2")
            +" maximumLODLevel="+QualitySettings.maximumLODLevel
            +" vSync="+QualitySettings.vSyncCount);

        var rends=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        RenderersTotal=0;
        var byModel=new Dictionary<string,int[]>();
        var lodGroups=new Dictionary<string,LODGroup>();
        foreach(var r in rends)
        {
            if(r==null||!r.enabled) continue;
            RenderersTotal++;
            var src=r.GetComponentInParent<ModelSource>();
            string key=(src!=null&&!string.IsNullOrEmpty(src.requested))?src.requested:UntaggedKey(r);
            int[] row;
            if(!byModel.TryGetValue(key,out row)){ row=new int[2]; byModel[key]=row; }
            row[0]++;
            var lg=r.GetComponentInParent<LODGroup>();
            if(lg!=null){ row[1]++; lodGroups[key]=lg; }
        }
        var keys=new List<string>(byModel.Keys);
        keys.Sort((a,b)=>byModel[b][0].CompareTo(byModel[a][0]));
        int withLod=0,withoutLod=0;
        foreach(var k in keys) if(byModel[k][1]>0) withLod++; else withoutLod++;
        Debug.Log("[TKPFRAME] lodkinds models="+keys.Count+" withLODGroup="+withLod+" withoutLODGroup="+withoutLod);
        int shown=0;
        foreach(var k in keys)
        {
            if(shown++>=40){ Debug.Log("[TKPFRAME] lodkinds (stopped at 40)"); break; }
            LODGroup lg; lodGroups.TryGetValue(k,out lg);
            string levels="-";
            if(lg!=null)
            {
                var l=lg.GetLODs();
                var sb=new StringBuilder();
                for(int i=0;i<l.Length;i++)
                {
                    if(i>0) sb.Append(',');
                    sb.Append(l[i].screenRelativeTransitionHeight.ToString("F3"));
                    if(main!=null) sb.Append("@").Append(LodDistance(lg,l[i].screenRelativeTransitionHeight,main).ToString("F0")).Append("m");
                }
                // The size beside the transitions is the group's LOCAL size, and printing it as a bare
                // "size=" cost us a wrong conclusion once: the wall read size=0.1 next to transitions
                // at 19/57/171 m and looked broken when it was the number that was mislabelled
                // (main, 2026-01-01 11:56 EET). Local and world are both printed now.
                Vector3 sc=lg.transform.lossyScale;   // lossyScale is a Vector3; reading it into a float lost two runs' builds
                float worldSize=lg.size*Mathf.Max(Mathf.Abs(sc.y),Mathf.Max(Mathf.Abs(sc.x),Mathf.Abs(sc.z)));
                levels=sb.ToString()+" localSize="+lg.size.ToString("F2")+" worldSize="+worldSize.ToString("F1");
            }
            Debug.Log("[TKPFRAME] lodkind "+k+" renderers="+byModel[k][0]+" withLODGroup="+byModel[k][1]
                +" transitions="+levels);
        }
        // The gate main asked for (main, 2026-01-01 01:45 EET): a model that ships LOD files beside
        // it must carry a LODGroup. farm_crop shipped farm_crop_LOD1.fbx and _LOD2.fbx, was spawned
        // without the _LOD0 suffix, and drew LOD0 for ever while the frame table quietly reported
        // withLODGroup=0. That is now a named failure instead of a number somebody has to notice.
        int lodProbed=0, lodFail=0;
        foreach(var k in keys)
        {
            if(byModel[k][1]>0) continue;            // it has a group, nothing to answer
            string stem=k;
            int sl=stem.LastIndexOf('/');
            if(sl>=0) stem=stem.Substring(sl+1);
            if(stem.EndsWith("_LOD0")) stem=stem.Substring(0,stem.Length-5);
            if(string.IsNullOrEmpty(stem)) continue;
            lodProbed++;
            var probe=Resources.Load<GameObject>(Models.ResPath(stem+"_LOD1"));
            if(probe==null) continue;                 // no LOD files beside it: single mesh is correct
            lodFail++;
            Debug.Log("[TKLODGATE] FAIL "+k+" has "+stem+"_LOD1 beside it and withLODGroup=0, renderers="
                +byModel[k][0]);
        }
        Debug.Log("[TKLODGATE] kindsProbed="+lodProbed+" missingGroup="+lodFail
            +" verdict="+(lodFail==0?"PASS":"FAIL"));

        // 4. Cost at the default camera. Frustum test is GeometryUtility.TestPlanesAABB against the
        //    renderer's own world bounds, so "inFrustum" means the camera would submit it. Triangles
        //    are GetIndexCount(0)/3 per submitted renderer, which is what the mesh asks the GPU to
        //    draw, not a heuristic. Batches and SetPass come from the render profiler; a build with
        //    profiling stripped reports them as unavailable rather than as zero.
        // LOD-aware triangle count (main, 2026-12-31 19:32 EET: the ceiling is under 150,000 triangles
        // drawn at the default camera). Counting every renderer's LOD0 would be a number no build ever
        // draws. For each LODGroup the level the camera is actually in is decided from the same
        // screen-relative thresholds Unity uses, and only that level's renderers are counted.
        var activeByLod=new HashSet<EntityId>();
        var groupsInScene=Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
        int lodGroupsCounted=0;
        if(main!=null){
            foreach(var lg in groupsInScene){
                if(lg==null||!lg.enabled) continue;
                var lods=lg.GetLODs();
                if(lods==null||lods.Length==0) continue;
                float dist=Vector3.Distance(main.transform.position,lg.transform.position);
                int level=lods.Length-1;
                for(int i=0;i<lods.Length;i++){
                    if(dist<=LodDistance(lg,lods[i].screenRelativeTransitionHeight,main)){ level=i; break; }
                }
                if(level<0||level>=lods.Length) level=lods.Length-1;
                foreach(var r in lods[level].renderers) if(r!=null) activeByLod.Add(r.GetEntityId());
                lodGroupsCounted++;
            }
        }
        int inFrustum=0; long trisIn=0, trisAll=0, trisDrawn=0;
        var matsInFrustum=new HashSet<EntityId>(); var meshesInFrustum=new HashSet<EntityId>();  // GetInstanceID is obsolete-as-error in Unity 6 (CS0619, run 52996404992)
        var planes=main!=null?GeometryUtility.CalculateFrustumPlanes(main):null;
        var oversized=new List<Renderer>();
        var bigTris=new List<KeyValuePair<string,long>>();
        var perModelTris=new Dictionary<string,long>();
        foreach(var r in rends)
        {
            if(r==null||!r.enabled) continue;
            long t=TriCount(r);
            trisAll+=t;
            if(planes!=null&&GeometryUtility.TestPlanesAABB(planes,r.bounds))
            {
                inFrustum++;
                trisIn+=t;
                // drawn = in the frustum AND, when the model has a LODGroup, in the level that group
                // would show at this distance. A renderer with no LODGroup is always drawn.
                // The same test decides the total and the per-model table (main, 2026-12-31 21:50
                // EET). Before this, trisByModel summed EVERY LOD level of every renderer in
                // frustum while trisDrawn counted only the active level, so a model's row could be
                // several times what it actually draws - bush_detailed read 251,110 that way. The
                // rows now add up to trisDrawn, which is the number the ceiling is judged on.
                bool drawn=!HasLodGroupAncestor(r)||activeByLod.Contains(r.GetEntityId());
                if(drawn) trisDrawn+=t;
                if(r.sharedMaterial!=null) matsInFrustum.Add(r.sharedMaterial.GetEntityId());
                var mf0=r.GetComponent<MeshFilter>();
                var sm0=r as SkinnedMeshRenderer;
                var msh=mf0!=null?mf0.sharedMesh:(sm0!=null?sm0.sharedMesh:null);
                if(msh!=null) meshesInFrustum.Add(msh.GetEntityId());
                var src=r.GetComponentInParent<ModelSource>();
                string key=(src!=null&&!string.IsNullOrEmpty(src.requested))?src.requested:UntaggedKey(r);
                if(drawn){ long cur; perModelTris.TryGetValue(key,out cur); perModelTris[key]=cur+t; }
            }
            // A world-bounds diagonal over 120 m cannot be culled usefully: one corner on screen keeps
            // the whole renderer. The threshold is stated here so the number can be argued with.
            if(r.bounds.size.magnitude>120f) oversized.Add(r);
        }
        RenderersInFrustum=inFrustum; TrisInFrustum=trisIn;
        Debug.Log("[TKPFRAME] draw renderersTotal="+RenderersTotal+" renderersInFrustum="+inFrustum
            +" trisTotal="+trisAll+" trisInFrustum="+trisIn
            +" trisDrawn="+trisDrawn+" trisInFrustumAllLOD0="+trisIn+" lodGroups="+lodGroupsCounted
            +" distinctMaterialsInFrustum="+matsInFrustum.Count
            +" distinctMeshesInFrustum="+meshesInFrustum.Count
            +" drawCallFloor="+Mathf.Max(matsInFrustum.Count,meshesInFrustum.Count)
            +" batches=unavailable setPass=unavailable"
            +" (the shipped player assemblies carry no ProfilerRecorder type - every DLL in the build"
            +" output was checked - so the renderer's own batch and SetPass counters cannot be read"
            +" from inside this build; drawCallFloor is the measured lower bound instead)");
        // One line for the ceiling (main, 2026-12-31 19:32 EET): 150,000 triangles drawn at the
        // default camera, 30 fps on a mid-range Android. The verdict is printed, not left to the reader.
        // The tier and the frame target (main, 2026-12-31 19:33 EET): the MID tier is the one that has
        // to hold 30 fps, the high tier keeps its shadows and its 132 m far clip. The fps here is
        // measured on the proof runner, so when that runner is a software rasteriser the number says
        // nothing about a phone - the line says which it is rather than letting it be read as device
        // performance.
        float fpsAvg=frames>0&&sumDt>0f?frames/sumDt:0f;
        float fpsMin=worstDt>0f?1f/worstDt:0f;
        string dev=SystemInfo.graphicsDeviceName??"";
        bool software=dev.ToLowerInvariant().Contains("llvmpipe")||dev.ToLowerInvariant().Contains("softpipe")
                      ||dev.ToLowerInvariant().Contains("swiftshader")||dev.ToLowerInvariant().Contains("software");
        int tier=GameBootstrap.QualityTierNow;
        int target=Application.targetFrameRate;
        Debug.Log("[TKPFRAME] SUMMARY tier="+tier+" targetFps="+(target>0?target.ToString():"unlimited")
            +" fpsAvg="+fpsAvg.ToString("F1")+" fpsMin="+fpsMin.ToString("F1")+" hitches="+hitches
            +" fpsIsDevice="+(!software)+" gpu="+(dev.Length>0?dev:"unknown")
            +" renderers="+RenderersTotal+" inFrustum="+inFrustum
            +" trisDrawn="+trisDrawn+" trisAllLOD0InFrustum="+trisIn
            +" drawCallFloor="+Mathf.Max(matsInFrustum.Count,meshesInFrustum.Count)
            +" ceiling150k="+(trisDrawn<=150000?"PASS":"OVER by "+(trisDrawn-150000)));
        // One line for main to quote (main, 2026-01-01 01:45 EET): trisDrawn, the ceiling and the
        // over/under in one place, so the budget answer does not have to be assembled from the
        // summary line and the ceiling text on the end of it.
        Debug.Log("[TKPFRAME] BUDGET trisDrawn="+trisDrawn+" ceiling=150000 delta="+(trisDrawn-150000>0?"+":"")+(trisDrawn-150000)
            +" verdict="+(trisDrawn<=150000?"UNDER":"OVER"));
        var tm=new List<KeyValuePair<string,long>>(perModelTris);
        tm.Sort((a,b)=>b.Value.CompareTo(a.Value));
        int n=0;
        foreach(var kv in tm)
        {
            if(n++>=10) break;
            Debug.Log("[TKPFRAME] trisByModel "+kv.Key+" tris="+kv.Value);
        }
        Debug.Log("[TKPFRAME] oversizedBounds threshold=120m count="+oversized.Count);
        n=0;
        foreach(var r in oversized)
        {
            if(n++>=10) break;
            Debug.Log("[TKPFRAME] oversized "+r.name+" diag="+r.bounds.size.magnitude.ToString("F1")+"m type="+r.GetType().Name);
        }

        // 5. Shadow casters. A caster beyond the shadow distance costs nothing to render but still
        //    holds the shadow-pass setup, so both numbers are printed together.
        int on=0,two=0,only=0,off=0,beyond=0;
        float shadowDist=QualitySettings.shadowDistance;
        int shadowLights=0;
        foreach(var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if(l!=null&&l.enabled&&l.shadows!=LightShadows.None) shadowLights++;
        foreach(var r in rends)
        {
            if(r==null||!r.enabled) continue;
            switch(r.shadowCastingMode)
            {
                case ShadowCastingMode.On: on++; break;
                case ShadowCastingMode.TwoSided: two++; break;
                case ShadowCastingMode.ShadowsOnly: only++; break;
                default: off++; break;
            }
            if(r.shadowCastingMode!=ShadowCastingMode.Off&&main!=null&&
               Vector3.Distance(r.bounds.center,main.transform.position)>shadowDist) beyond++;
        }
        CastersOn=on+two;
        Debug.Log("[TKPFRAME] shadow castersOn="+on+" twoSided="+two+" shadowsOnly="+only+" off="+off
            +" lightsWithShadows="+shadowLights+" shadowDistance="+shadowDist.ToString("F1")
            +" mode="+QualitySettings.shadows+" castersBeyondDistance="+beyond);

        // 6. Spawned per match and never culled: particle systems and trails. cullingMode tells Unity
        //    whether to pause a system off screen; looping systems are the ones that never stop.
        var ps=Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
        int playing=0,looping=0,alwaysSim=0,totalParticles=0;
        var heavy=new List<KeyValuePair<string,int>>();
        foreach(var p in ps)
        {
            if(p==null) continue;
            var m=p.main;
            if(m.cullingMode.ToString()=="AlwaysSimulate") alwaysSim++;   // by name: the enum type is stripped from this build's assemblies
            if(p.isPlaying){ playing++; if(m.loop) looping++; }
            if(p.isPlaying&&m.cullingMode.ToString()=="AlwaysSimulate")
                Debug.Log("[TKPFRAME] fxcull "+p.name+" culling=AlwaysSimulate loop="+m.loop+" particles="+p.particleCount+" root="+p.transform.root.name);
            int pc=p.particleCount; totalParticles+=pc;
            if(pc>0) heavy.Add(new KeyValuePair<string,int>(p.name+"/"+p.transform.root.name,pc));
        }
        heavy.Sort((a,b)=>b.Value.CompareTo(a.Value));
        var trails=Object.FindObjectsByType<TrailRenderer>(FindObjectsSortMode.None);
        int trailsOn=0;
        foreach(var t in trails) if(t!=null&&t.enabled&&t.emitting) trailsOn++;
        Debug.Log("[TKPFRAME] fx particleSystems="+ps.Length+" playing="+playing+" looping="+looping
            +" alwaysSimulate="+alwaysSim+" particlesAlive="+totalParticles
            +" trails="+trails.Length+" trailsEmitting="+trailsOn);
        n=0;
        foreach(var kv in heavy)
        {
            if(n++>=10) break;
            Debug.Log("[TKPFRAME] fxheavy "+kv.Key+" particles="+kv.Value);
        }
        Audited=true;
    }

    // StaticOcclusionCulling is not in this build's assemblies (checked: no UnityEngine type in the
    // player output carries it), so it is asked for by name at runtime instead of being called
    // directly. A zero means no bake; "unavailable" means this build cannot answer, and both are
    // printed as they are rather than guessed at.
    static string UmbraSize()
    {
        var t=System.Type.GetType("UnityEngine.StaticOcclusionCulling, UnityEngine.CoreModule");
        if(t==null) return "unavailable (type absent from this build's assemblies)";
        var p=t.GetProperty("umbraDataSize",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
        if(p==null) return "unavailable (no umbraDataSize property)";
        try{ var v=p.GetValue(null); return v==null?"unavailable (null)":v.ToString()+(System.Convert.ToInt64(v)>0?" baked=True":" baked=False"); }
        catch(System.Exception e){ return "unavailable ("+e.GetType().Name+")"; }
    }

    static bool HasLodGroupAncestor(Renderer r)
    {
        for(var t=r.transform;t!=null;t=t.parent) if(t.GetComponent<LODGroup>()!=null) return true;
        return false;
    }

    static int CountOcclusionCameras(Camera[] cams)
    {
        int n=0;
        foreach(var c in cams) if(c!=null&&c.useOcclusionCulling) n++;
        return n;
    }

    static long TriCount(Renderer r)
    {
        Mesh m=null;
        var mf=r.GetComponent<MeshFilter>();
        if(mf!=null) m=mf.sharedMesh;
        var sm=r as SkinnedMeshRenderer;
        if(sm!=null) m=sm.sharedMesh;
        if(m==null) return 0;
        long t=0;
        for(int i=0;i<m.subMeshCount;i++) t+=m.GetIndexCount(i);
        return t/3;
    }

    // The distance in metres at which a LOD level switches, from the projection Unity uses:
    // a screen-relative height h is reached at d = size / (2*h*tan(fov/2)) for perspective, and
    // d = size / (2*h) * orthoSize for orthographic.
    static float LodDistance(LODGroup lg,float h,Camera cam)
    {
        if(h<=0.0001f) return 0f;
        // LODGroup.size is LOCAL space and Unity multiplies it by the group's world scale when it
        // picks a level. This line printed the local size alone, so a model that is scaled up read
        // its transitions as if it were tiny: the wall printed 0/1/2 m while standing 3.4 m tall
        // (Instinct, 2026-01-01 10:31 EET).
        var sc=lg.transform.lossyScale;
        float worldSize=lg.size*Mathf.Max(Mathf.Abs(sc.y),Mathf.Max(Mathf.Abs(sc.x),Mathf.Abs(sc.z)));
        if(cam.orthographic) return worldSize/(2f*h)*cam.orthographicSize*2f;
        return worldSize/(2f*h*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*0.5f));
    }
}
