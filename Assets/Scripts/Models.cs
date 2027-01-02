using UnityEngine;
using System.Collections.Generic;

// Real KayKit models (CC0) loaded from Resources/Models. FBX prefabs imported by Unity.
public static class Models
{
    // Adam/Muse: the scene has no reflection source at all - no probe, no skybox, only the
    // three-colour Trilight ambient - so anything with metallic above zero has nothing to
    // reflect and reads as plastic. This assigns the art agent's environment cubemap as the
    // custom reflection for the scene. The families that should read as metal, per the
    // material spec, are the gold family (gold trim, coins, crowns, buttons that are metal)
    // and the iron/steel family (blades, armour plate, the iron pile). Stone, wood, cloth and
    // grass are not on that list and must not reflect.
    // The built-in Standard shader has no per-material reflection slot: the reflection it
    // samples is the scene's, and how much of it a surface shows is weighted by its own
    // metallic value. So the family list is enforced by metallic, which this patch does NOT
    // set - the material pass does. What this patch guarantees is that when that pass lands,
    // there is a real environment to reflect instead of a flat colour.
    public static class Reflections
    {
        public const string EnvPath="Cubemaps/TK-Env";
        static bool done;
        public static bool Done { get { return done; } }
        public static void ResetForRecreate() { done = false; }
        public static void Init()
        {
            if(done) return; done=true;
            var cube=Resources.Load<Cubemap>(EnvPath);
            if(cube==null){
                // A missing asset must not blacken every metal surface: with no custom
                // reflection the scene keeps the default one, which is exactly today's look.
                Debug.LogError("REFLECTION: no cubemap at Resources/"+EnvPath+" - keeping the default reflection, metals are unchanged");
                return;
            }
            RenderSettings.defaultReflectionMode=UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture=cube;
            Debug.Log("REFLECTION: environment cubemap in use, "+cube.width+" px faces");
        }
    }


    // Shader.Find returns null in player for stripped shaders (e.g. Particles/Standard Unlit);
    // new Material(null) throws and killed Awake before UI built on device. Always fall back.
    public static Material SafeMaterial(string shaderName)
    {
        var sh = Shader.Find(shaderName);
        if (sh == null){ Debug.LogError("SHADER FALLBACK: wanted '"+shaderName+"' got 'Standard' (shader stripped or missing)"); sh = Shader.Find("Standard"); }
        if (sh == null) sh = Shader.Find("Unlit/Color");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("UI/Default");
        return new Material(sh);
    }
    public static Material SafeMaterial(string shaderName, Color color)
    {
        var m = SafeMaterial(shaderName); m.color = color; return m;
    }
    static Dictionary<string,GameObject> cache = new Dictionary<string,GameObject>();

    // WHAT AN INSTANCE REALLY CAME FROM (main, 2026-12-30 10:48 EET). Every Mixamo FBX imports
    // with its mesh object named after the armature - all of them are called "Fluid" - so a check
    // that compares the spawned object's name compares nothing and reads red for a good model.
    // The asset path is the only stable identity, so Spawn stamps it on the instance and the
    // proof reads it back. resolved[name] is the path Load actually used, so a fallback shows up
    // here as the file it fell back to instead of the file that was asked for.
    // top-level (below), because Unity only adds a MonoBehaviour that is not nested
    static Dictionary<string,string> resolved = new Dictionary<string,string>();
    public static string ResolvedPath(string name)
    {
        if (string.IsNullOrEmpty(name)) return "-";
        string p;
        return resolved.TryGetValue(name, out p) && p != null ? p : name;
    }
    // One place that turns a model name into a Resources path (main, 2026-12-30 15:49 EET).
    // SourceOf answers with "Models/..." ALREADY IN IT, and three separate callers each prefixed
    // another "Models/" - the dark beast lost its model that way this morning and the horse lost its
    // LOD2 that way this afternoon. A caller that builds "Models/" + name by hand is the bug, so the
    // prefixing lives here and nobody else does it.
    public static string ResPath(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        while (name.StartsWith("Models/Models/")) name = name.Substring("Models/".Length); // prepush:ok - this line IS the fix
        if (name.StartsWith("Models/") || name.StartsWith("Characters/")) return name;
        return "Models/" + name;
    }
    public static string SourceOf(GameObject go)
    {
        if (go == null) return "-";
        var ms = go.GetComponentInChildren<ModelSource>(true);
        return ms != null && !string.IsNullOrEmpty(ms.path) ? ms.path : "-";
    }
    // A building's distinctive face has to look at the player, not away from him. The gameplay
    // camera stands on the -x/-z side of the point it looks at, so a model whose front faces +z
    // shows its plain back all match (Kesho, 2026-12-29). The forge is the one that reads wrong:
    // its fire mouth, banner and anvil are on the far side, and a player sees a stone cottage.
    // Run 42 proved the geometry - the FRONT shot from +z and the real gameplay camera from
    // -x/-z both showed plain wall, so the fire is on +x and a half turn puts it on -x, the side
    // the camera is on. This is a visual yaw only: the entity's forward, footprint and pathing
    // are unchanged, and everything that aims at the building keeps aiming at the same place.
    // The yaw of the model that actually loaded. The dark archery carries no offset of its own:
    // its front markers (banners z +2.21..2.40, brazier flames +2.78..3.14, hanging targets
    // +2.83..3.02) sit on the same side as the approved light range's (banners +3.44..3.76, flames
    // +3.49..3.83, targets +6.47..7.08), so one convention covers both and the kind table answers
    // for the dark range too (main, 2026-12-30 21:43 EET: if they sit at +z like the dark one, the
    // offset comes out).
    public static float ModelYawOffset(string kind,string modelName)
    {
        return ModelYawOffset(kind);
    }
    public static float ModelYawOffset(string kind)
    {
        // Kesho, 2026-12-29: every building shows the camera its back. The Muse packages are all
        // authored the same way, with the front (door, fire mouth, banner, harbour mouth) on the
        // +z side, and the player's camera stands on the -x/-z side, so every one of them is
        // turned half round. The kit models that were authored for this camera keep their yaw.
        switch(kind){
            case "forge": case "farm": case "knighthall": case "cookhouse": case "port":
            case "waterworks": case "elixirmine": case "elixirstore": case "sawmill":
            case "fishery": case "gate": case "hospital":
                // hospital added 2027-01-02 12:11 EET from its own frame in run 53268936636: it was
                // the one kind still at yaw 0 and the photograph shows a plain stone gable, no door
                // and no entrance, with the vent on the far slope. It is a Muse atlas package like
                // the rest of this list, so its front is on +z and it was the omission, not the model
                // (main, 2027-01-02 12:11 EET: one building, one line of data).
                return 180f;
            default: return 0f;
        }
    }

    public static GameObject Load(string name)
    {
        GameObject go;
        if (cache.TryGetValue(name,out go)) return go;
        // the tree pack: one FBX holds all three trees, so it is assembled per kind, not loaded
        // by file name. A null return means the pack is not in the build - the kit tree below
        // still answers, and TreePrefab has already printed which file was missing.
        string treeKind=TreeKindFor(name);
        if(treeKind!=null){
            go=TreePrefab(treeKind);
            if(go!=null){ cache[name]=go; return go; }
        }
        // the approved rock replaces the rock_detailed pair; the file names stay, so every
        // spawn site, obstacle radius and capture filter keeps working unchanged
        if(RockSourceFor(name)!=null){
            go=RockPrefab(name);
            if(go!=null){ cache[name]=go; return go; }
        }
        // the Mixamo characters live at Resources/Characters/<name>, not under Models
        // A name that already carries its own "Models/" root is used as it is (main, 2026-12-30
        // 11:57 EET): the beast is spawned as "Models/wb_v1/Warrok_dark_beast", and prepending the
        // folder again asked for "Models/Models/wb_v1/Warrok_dark_beast", which does not exist - so
        // the dark creature has been spawning with no model at all, in every run, and the log said
        // MODEL MISSING while the editor audit loaded the same file fine.
        string used = (name.StartsWith("Characters/") || name.StartsWith("Models/")) ? name : "Models/"+name;
        go = Resources.Load<GameObject>(used);
        // v2.8 Adam: no silent substitution. A name that cannot be resolved is
        // printed with what was wanted and what it got, every time, so a cliff
        // can never quietly become a boulder again. The fallback still runs, but
        // it is never quiet.
        if (go == null){
            string fb=FallbackFor(name);
            if(fb!=null){
                go=Resources.Load<GameObject>("Models/"+fb);
                if(go!=null){ used="Models/"+fb; Debug.LogError("MODEL FALLBACK: wanted '"+name+"' got '"+fb+"' (real model missing from Resources/Models)"); }
            }
        }
        if (go == null) Debug.LogError("MODEL MISSING: "+name);
        // No model in a shipped build may draw with Unity's error shader. Magenta reads as broken
        // software before it reads as anything else, and the elixirstore's three bush props and a
        // part inside the farm mill drew magenta in run 53268936636 because their material slots
        // resolved to nothing (main, 2027-01-02 12:11 EET: magenta outranks any facing problem).
        // Every part that had to be fixed is named, and the fallback keeps the frame reading as a
        // prop rather than as a bug.
        if (go != null) FixErrorMaterials(go, name);
        resolved[name]=used;
        cache[name] = go;
        return go;
    }

    static Material s_errorFallback;
    // A renderer whose material slot resolved to nothing draws with Unity's magenta error shader,
    // which no player reads as anything but a broken game. Each one is named with its part and slot
    // and what it had, then given one shared flat fallback so the frame stays readable.
    static int FixErrorMaterials(GameObject go, string modelName)
    {
        int fixedCount = 0;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            var mats = r.sharedMaterials;
            if (mats == null || mats.Length == 0) continue;
            bool ch = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                string had = null;
                if (m == null) had = "null material";
                else if (m.shader == null) had = "material with no shader";
                else if (m.shader.name != null && m.shader.name.Contains("InternalErrorShader")) had = "error shader";
                if (had == null) continue;
                if (s_errorFallback == null)
                {
                    s_errorFallback = SafeMaterial("Standard");
                    s_errorFallback.color = new Color(0.42f, 0.45f, 0.38f, 1f);
                }
                mats[i] = s_errorFallback;
                ch = true; fixedCount++;
                Debug.Log("[TKMAGENTA] " + modelName + " part=" + r.name + " slot=" + i + " had=" + had);
            }
            if (ch) r.sharedMaterials = mats;
        }
        if (fixedCount > 0) Debug.Log("[TKMAGENTA] " + modelName + " fixedSlots=" + fixedCount);
        return fixedCount;
    }
    // ===== what is actually inside an imported body (main, 2026-12-30 10:48 EET) =====
    // The two Tpose files load with zero renderers while their neighbours load fine, and a guess
    // costs a window. This prints the numbers that separate them: how many transforms the file
    // has, how many meshes, how many submeshes, the path the geometry sits under, and whether the
    // skinned renderer is there at all. Castle_Guard_01_raw is the working control.
    public static void MeshDiagnostics(string name)
    {
        var go = Load(name);
        if (go == null){ Debug.Log("[TKMESH] "+name+" LOAD=NULL"); return; }
        var all = go.GetComponentsInChildren<Transform>(true);
        var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var mf  = go.GetComponentsInChildren<MeshFilter>(true);
        int subs = 0; long verts = 0;
        for (int i = 0; i < smr.Length; i++) if (smr[i] != null && smr[i].sharedMesh != null){ subs += smr[i].sharedMesh.subMeshCount; verts += smr[i].sharedMesh.vertexCount; }
        for (int i = 0; i < mf.Length; i++)  if (mf[i]  != null && mf[i].sharedMesh  != null){ subs += mf[i].sharedMesh.subMeshCount;  verts += mf[i].sharedMesh.vertexCount; }
        string path = "none";
        if (smr.Length > 0 && smr[0] != null) path = NodePath(go.transform, smr[0].transform);
        else if (mf.Length > 0 && mf[0] != null) path = NodePath(go.transform, mf[0].transform);
        var rs = go.GetComponentsInChildren<Renderer>(true);
        Debug.Log("[TKMESH] "+name+" asset="+ResolvedPath(name)+
                  " nodes="+all.Length+" skinned="+smr.Length+" meshFilters="+mf.Length+
                  " renderers="+rs.Length+" submeshes="+subs+" verts="+verts+
                  " geometryUnder="+path);
    }
    static string NodePath(Transform root, Transform t)
    {
        if (t == null) return "none";
        var s = t.name;
        var p = t.parent;
        int guard = 0;
        while (p != null && p != root && guard++ < 32){ s = p.name+"/"+s; p = p.parent; }
        return s;
    }
    // the substitution table, in one place so the boot audit and the loader agree
    public static string FallbackFor(string name)
    {
        if(name.StartsWith("bow_workshop")||name.StartsWith("sawmill")||name.StartsWith("forge")||name.StartsWith("hospital_"))
            return "building_blacksmith_"+(name.EndsWith("red")?"red":"blue");
        if(name.StartsWith("hunter_hut"))
            return "building_home_A_"+(name.EndsWith("red")?"red":"blue");
        // hunter hut v2: the old hut stays as the fallback, so a failed v2 import leaves a hut
        // on the map instead of an invisible building
        if(name.StartsWith("hh_v2"))
            return "hunter_hut_red";
        // dark hospital v2: the v3 pair stays installed, so a failed v4 import leaves the v3
        // hospital on the site instead of an invisible building (Muse's v2 pack, 2026-12-31).
        if(name.StartsWith("hp_v4"))
            return "hp_v3/red/hospital-v3-atlas_LOD0";
        // dark forge v2: the light forge v11 stays installed, so a failed v12 import leaves a forge
        // on the site instead of an invisible building (Muse's v2 pack, 2026-12-31).
        if(name.StartsWith("fg_v12"))
            return "fg_v11/forge-v11_LOD0";
        // dark elixir mine v2: the light gm_v7 mine stays installed, so a failed em_v3 import
        // leaves a mine on the site instead of an invisible building (2026-12-31).
        if(name.StartsWith("em_v3"))
            return "gm_v7/elixir-mine-atlas-v7_LOD0";
        // dark sawmill v1: the light sm_v10 mill stays installed, so a failed sm_v11 import leaves
        // a sawmill on the site instead of an invisible building (2026-12-31).
        if(name.StartsWith("sm_v11"))
            return "sm_v10/sawmill-v10-atlas_LOD0";
        // dark hunter hut v1: the light hh_v2 hut stays installed, so a failed hh_v3 import leaves
        // a hut on the site instead of an invisible building (2026-12-31).
        if(name.StartsWith("hh_v3"))
            return "hh_v2/red/hunterhut-v2-red_LOD0";
        // meat store v3: the v1.9 harbor model stays as the fallback
        if(name.StartsWith("ms_v3"))
            return "meat_store_red";
        // the v2 store is kept as the fallback so a v3 import failure leaves a store on the
        // map instead of an invisible building, and the fallback is logged, never silent.
        // v4 store first: if its import fails, the v3 pair is still installed and keeps a store on
        // the map; if that is gone too, the v2 pair below is the last resort.
        // dark archery v4: if its import fails the light v4 range stands on the site, which is a
        // building Kesho approved rather than an empty plot, and the fallback is logged
        if(name.StartsWith("da_v4/archery-dark")) return "ar_v4/archery-v4-red_LOD0";
        // knighthall dark v3: the light v5 hall stands on the site if the dark pack fails to import
        if(name.StartsWith("khd_v3/")) return "kh_v5/kh_v5_LOD0";
        if(name.StartsWith("es_v4/elixir-store-v4")) return "elixir_store_blue";
        if(name.StartsWith("elixir_store")) return "gold_store_"+(name.EndsWith("red")?"red":"blue");
        if(name=="pine_tree") return "tree_pine";
        if(name=="oak_tree") return "tree_oak";
        if(name=="bush_detailed") return "bush";
        if(name.StartsWith("rock_detailed")||name=="cliff_wall") return "rock_a";
        return null;
    }

    // v2.8: the boot audit. Every name the game can ask for, resolved once at
    // startup, so the log says what is missing before anything reaches a phone.
    // Returns the number of names that did not resolve exactly.
    public static int AuditAll()
    {
        var names=new System.Collections.Generic.List<string>();
        // scenery and props
        names.AddRange(new[]{"terrain","ground","cliff_wall","rock_detailed_a","rock_detailed_b","rock_a",
            "pine_tree","oak_tree","tree_pine","tree_oak","bush","bush_detailed","stone_wall",
            // Instinct 188310: "gate"/"terrain_tenbase" stay OUT of AuditAll
            // until their assets install - both have deliberate runtime
            // fallbacks (stone_wall / shared terrain), so listing them now
            // prints two false errors every boot. Re-add at install.
            "crystal_heart","iron_pile","deer","arrow","sword_2handed","building_destroyed",
            "building_windmill_blue","building_windmill_red","building_home_A_blue","building_home_A_red",
            "building_home_B_blue","building_home_B_red","ca2/dark_castle_LOD0","dark_tower","dark_barracks",
            "king_blue","king_red","dr_v4/dragon-v4-blue_LOD0","dr_v4/dragon-v4-red_LOD0",
            "dr_v7/dragon-v7-red_LOD0"});
        // every building, both sides, both civilisations
        string[] bkinds={"king","archertower","barracks","archery","knighthall","hunterhut","hospital",
            "wall","bowworkshop","sawmill","forge","farm","waterworks","fishery","cookhouse","port",
            "elixirstore","meatstore","dragonroost","elixirmine"};
        foreach(var k in bkinds){
            names.Add(Building(k,0,0)); names.Add(Building(k,1,0));
            names.Add(Building(k,0,1)); names.Add(Building(k,1,1));
        }
        // every unit, both civilisations
        string[] ukinds={"swordsman","archer","knight","firemage","magicarcher","shadowknight","hero",
            "worker","octo","spy","cavalry","medic","catapult","darkcatapult","darkcavalry","dragon"};
        foreach(var k in ukinds){ names.Add(UnitModel(k,0)); names.Add(UnitModel(k,1)); }
        int bad=0;
        foreach(var n in names){
            if(string.IsNullOrEmpty(n)) continue;
            // the trees are assembled from the pack, so the audit asks the loader, not the file
            string tk=TreeKindFor(n);
            if(tk!=null){
                if(TreePrefab(tk)!=null) continue;
                bad++;
                Debug.LogError("MODEL AUDIT: tree pack missing for '"+n+"', the kit tree will answer");
                continue;
            }
            // the Mixamo characters live under Resources/Characters, not Resources/Models
            if(Resources.Load<GameObject>(n.StartsWith("Characters/")?n:"Models/"+n)!=null) continue;
            bad++;
            string fb=FallbackFor(n);
            bool ok=fb!=null&&Resources.Load<GameObject>("Models/"+fb)!=null;
            Debug.LogError("MODEL AUDIT: '"+n+"' missing"+(ok?(" -> falls back to '"+fb+"'"):" -> NOTHING, it will be invisible"));
        }
        Debug.Log("MODEL AUDIT DONE: "+names.Count+" names checked, "+bad+" missing");
        return bad;
    }

    // What a placed model's renderers actually say: material, main texture, shader, colour, and which
    // LOD level is the one being drawn. Kesho's wall reads as a striped rail rather than the stone wall
    // and the size table says the height is right, so the answer is in the binding, not the numbers: a
    // fallback material, a missing texture, or a LOD1/LOD2 copy with nothing bound all look like that.
    // Printed by the class that owns the model (main, 2026-12-31 13:13 EET).
    public static void LogRenderers(GameObject go, string tag)
    {
        if (go == null) return;
        string lodInfo = "no LODGroup";
        var lg = go.GetComponent<LODGroup>();
        if (lg != null) {
            var ls = lg.GetLODs();
            int drawing = -1;
            for (int i = 0; i < ls.Length; i++)
                if (ls[i].renderers != null && ls[i].renderers.Length > 0 && ls[i].renderers[0] != null && ls[i].renderers[0].enabled) { drawing = i; break; }
            lodInfo = "lods=" + ls.Length + " drawing=LOD" + drawing +
                      (ls.Length > 0 ? " firstAt=" + ls[0].screenRelativeTransitionHeight.ToString("F3") : "");
        }
        Debug.Log("[TKMODEL] " + tag + " model=" + go.name + " " + lodInfo +
                  " localScale=" + go.transform.localScale.x.ToString("F3"));
        int n = 0;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) {
            if (r == null) continue;
            var m = r.sharedMaterial;
            var smr = r as SkinnedMeshRenderer;
            string mesh = smr != null && smr.sharedMesh != null ? smr.sharedMesh.name : r.gameObject.name;
            Debug.Log("[TKMODEL] " + tag + " r" + n + " obj=" + r.gameObject.name + " mesh=" + mesh +
                      " enabled=" + r.enabled +
                      " mat=" + (m != null ? m.name : "NULL") +
                      " tex=" + (m != null && m.mainTexture != null ? m.mainTexture.name : "NULL") +
                      " shader=" + (m != null && m.shader != null ? m.shader.name : "NULL") +
                      " colour=" + (m != null ? m.color.ToString() : "-"));
            n++;
            if (n >= 14) { Debug.Log("[TKMODEL] " + tag + " (stopped at 14 renderers)"); break; }
        }
    }
    // The light wall ships six materials with NO texture at all - castle34_blue_court_a, _court_b,
    // _court_joint, _stone, _stone_d, _stone_l - so it renders as six flat stone colours, and those
    // six bands are what Kesho circled as stripes. The model is a proper crenellated wall; the
    // binding was never there, because the light wall is the bare name `stone_wall` and
    // TemporaryTextureBinding only binds for a model installed in its own folder. Muse's light
    // package ships the two masonry sheets, so they are bound here by name. Each material keeps its
    // own colour as the tint: those colours are the shading (0.98 / 0.88 / 0.62) that gave the wall
    // its depth, and dropping them would flatten it again in a different way.
    public static void BindLightWallSheets(GameObject go)
    {
        if(go==null) return;
        var sheet=Resources.Load<Texture2D>("Models/wall_light/stone_wall");
        var trim=Resources.Load<Texture2D>("Models/wall_light/stone_wall_trim");
        if(sheet==null&&trim==null){ Debug.LogWarning("[TKTEX] stone_wall: no sheets in Models/wall_light"); return; }
        // Run 52965035344 and the file itself: stone_wall.fbx carries NO UV data at all - not one
        // LayerElementUV in it. A texture on a mesh without UVs samples ONE texel for every vertex,
        // so binding the sheets made the light wall darker instead of showing masonry: each of the
        // six materials showed a single dark texel of the sheet multiplied by its own colour, and at
        // the gameplay camera the wall read as a black bar. A texture that cannot be sampled is not
        // a texture. The six stone colours stay until the model is unwrapped, and the line says so
        // rather than reporting six of six and meaning nothing.
        int uvVerts=0, meshVerts=0;
        foreach(var mf in go.GetComponentsInChildren<MeshFilter>(true)){
            var me=mf!=null?mf.sharedMesh:null; if(me==null) continue;
            meshVerts+=me.vertexCount;
            if(me.uv!=null&&me.uv.Length>0) uvVerts+=me.vertexCount;
        }
        if(uvVerts==0){
            Debug.Log("[TKTEX] stone_wall light sheets: NOT BOUND - the model has no UV map ("+meshVerts
                +" vertices, 0 with a uv channel), so a sheet would show one texel and darken the wall."
                +" Its six stone colours stay. Muse has to unwrap the wall for the sheets to show.");
            return;
        }
        int bound=0, seen=0;
        foreach(var r in go.GetComponentsInChildren<MeshRenderer>(true)){   // LOD1/LOD2 are separate objects and need it too
            if(r==null) continue;
            var mats=r.sharedMaterials;
            bool changed=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null) continue;
                seen++;
                // Its own sheet first: the pack names six materials and ships six sheets, so the
                // wall shows masonry rather than one generic stone (Instinct, 2026-01-01 07:35 EET).
                var tex=(Texture2D)null;
                string own; if(SharedSheet.TryGetValue(m.name,out own)) tex=Resources.Load<Texture2D>(own);
                if(tex==null){
                    string mn2=m.name.ToLowerInvariant();
                    tex=(mn2.EndsWith("_d")||mn2.EndsWith("_l"))?trim:sheet;   // the two shading variants take the trim sheet
                }
                if(tex==null) continue;
                var nm=new Material(m); nm.mainTexture=tex;
                mats[i]=nm; changed=true; bound++;
            }
            if(changed) r.sharedMaterials=mats;
        }
        Debug.Log("[TKTEX] stone_wall light sheets: "+bound+" of "+seen+" material(s) textured, uv on "
            +uvVerts+" of "+meshVerts+" vertices");
        // Which sheet each wall mesh actually wears, once per run (main, 2026-01-01 09:58 EET). In the
        // 05g frame the merlons read as plain boxes while the wall body under them shows courses, and
        // the answer is the material and sheet behind each mesh, not another look at the picture.
        if(s_wallSheetLogged) return;
        s_wallSheetLogged=true;
        var named=new HashSet<string>();
        foreach(var r in go.GetComponentsInChildren<MeshRenderer>(true)){
            if(r==null) continue;
            var mf=r.GetComponent<MeshFilter>();
            string mn=(mf!=null&&mf.sharedMesh!=null)?mf.sharedMesh.name:"-";
            foreach(var m in r.sharedMaterials){
                if(m==null) continue;
                string line=mn+"|"+BaseMatName(m.name)+"|"+(m.mainTexture!=null?m.mainTexture.name:"NONE");
                if(!named.Add(line)) continue;
                Debug.Log("[TKTEXWALL] mesh="+mn+" mat='"+BaseMatName(m.name)+"' tex="+
                          (m.mainTexture!=null?m.mainTexture.name:"NONE"));
            }
        }
    }
    static bool s_wallSheetLogged;
    // main, 2026-01-01 13:01 EET: a unit that arrived at the wrong size was corrected instance by
    // instance, so every new spawn arrived wrong again and needed its own correction. The factor is
    // now remembered per SOURCE model and applied at spawn, which is what makes the fix stick.
    public static readonly System.Collections.Generic.Dictionary<string,float> SourceScale=
        new System.Collections.Generic.Dictionary<string,float>();
    // The dark rider's own material names (main, 2026-01-01 13:01 EET). Only the faction-coloured
    // ones are renamed: Black, Skin, ivory, lips, leather_l, hair_brown and gold are the same skin,
    // eyes, leather and gold on both sides and stay shared on purpose, so one sheet serves both.
    static readonly string[,] DarkRiderRenames={
        {"armor_blue","dark_armor"}, {"cloth_blue_d","dark_cloth_d"}, {"cloth_blue_l","dark_cloth_l"},
        {"gem_blue","dark_gem"}, {"eye_blue","dark_eye"}, {"steel","dark_steel"},
        {"Mat_Team_cloth","dark_team_cloth"} };
    static void DarkRiderMaterials(GameObject go){
        if(go==null) return;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool ch=false;
            for(int i=0;i<mats.Length;i++){
                if(mats[i]==null) continue;
                string n=mats[i].name; int inst=n.IndexOf(" (Instance)");
                if(inst>0) n=n.Substring(0,inst);
                for(int k=0;k<DarkRiderRenames.GetLength(0);k++){
                    if(n!=DarkRiderRenames[k,0]) continue;
                    var m2=new Material(mats[i]); m2.name=DarkRiderRenames[k,1];
                    mats[i]=m2; ch=true; break;
                }
            }
            if(ch) r.sharedMaterials=mats;
        }
    }
    // main, 2026-01-01 13:01 EET: the golden deer is the deer relabelled (Battle.cs spawns a deer and
    // sets kind=goldendeer), so it reads exactly like every other deer. Its own material copies,
    // multiplied toward gold, make the event read with no model work and without renaming the deer's
    // materials: the deer and the golden deer must not repaint each other.
    public static void GoldenDeerTint(GameObject go){
        if(go==null) return;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool ch=false;
            for(int i=0;i<mats.Length;i++){
                if(mats[i]==null) continue;
                var m2=new Material(mats[i]);
                if(m2.HasProperty("_Color")){
                    Color c=m2.GetColor("_Color");
                    m2.SetColor("_Color",new Color(
                        Mathf.Clamp01(c.r*0.55f+0.45f),
                        Mathf.Clamp01(c.g*0.55f+0.33f),
                        Mathf.Clamp01(c.b*0.35f+0.02f),c.a));
                }
                if(m2.HasProperty("_EmissionColor")){
                    m2.EnableKeyword("_EMISSION");
                    m2.SetColor("_EmissionColor",new Color(0.30f,0.21f,0.03f));
                }
                mats[i]=m2; ch=true;
            }
            if(ch) r.sharedMaterials=mats;
        }
    }
    public static GameObject Spawn(string name, Transform parent, Vector3 pos, float rotY, float scale)
    {
        var prefab = Load(name);
        if (prefab == null) return null;
        var go = Object.Instantiate(prefab, parent);
        var src = go.AddComponent<ModelSource>(); src.requested = name; src.path = ResolvedPath(name);
        go.transform.localPosition = pos; // local: previews/units attach correctly
        // Blender pivot models import lying on their backs in Unity: stand them up
        // LOCAL rotation: setting world rotation here flipped the model
        // against a pre-rotated parent (enemy spawned facing -Z came
        // backwards, v2.3). rotY is relative to the parent, always.
        // v3.8 Muse: a Blender pivot model imports lying on its back and needs the -90 about X.
        // Not every asset does, and a horse tipped onto its back reads as a flat red shape on
        // the path, which is exactly what the close-up showed. For the cavalry only, the tip is
        // decided by MEASURING the model instead of assuming it: a standing figure is taller
        // than it is wide, a model lying on its back is as wide as it is tall with its length
        // along z. Every other model keeps the old behaviour untouched.
        bool tip = true;
        if(name.StartsWith("cavalry_")) tip = LooksTipped(go);
        // The Arabian horse (hr_v2) may be a Z-up pack like the old cavalry files: without the same
        // tip it lies on its back, which reads as a thin sliver head-on and made the Horseman card
        // and the in-match cavalry run tail-first (Kesho, 2026-12-29). Measured, not assumed:
        // LooksTipped decides from the bounds, so a Y-up delivery is left alone.
        bool horse=name.StartsWith("hr_v2/");
        if(horse) tip = LooksTipped(go);
        // Adam 34x30 castle: dark_castle is now authored upright in metres like
        // building_castle_blue/red; the old dark pivot tip would lay it on its back.
        if((IsPivotModel(name)||name.StartsWith("dark_")||name.StartsWith("dragon_roost")||horse)&&name!="dark_castle")
            go.transform.localRotation = Quaternion.Euler(0,rotY,0)*(tip?Quaternion.Euler(-90f,0,0):Quaternion.identity);
        else
            go.transform.localRotation = Quaternion.Euler(0,rotY,0);
        go.transform.localScale = Vector3.one*scale;
        float srcScale;
        if(SourceScale.TryGetValue(name,out srcScale)&&srcScale>0f&&srcScale!=1f) go.transform.localScale*=srcScale;
        // main, 2026-01-01 13:01 EET: the dark rider carried the light rider's material names, so one
        // sheet named armor_blue was worn by both and the dark cavalry came out blue. Its own copies,
        // renamed BEFORE the bind pass below so a dark_* sheet binds to them by name.
        if(name!=null&&name.Contains("arabian-horse-dark")) DarkRiderMaterials(go);
        TemporaryTextureBinding(go,name);
        if(name=="stone_wall") BindLightWallSheets(go);   // bare model name: the folder binding above never runs for it
        if(name.StartsWith("Characters/")) BindCharacterTextures(go,name);
        // the tree pack arrives with its own three-level LODGroup built from three files; a model
        // that already carries one is not given a second
        if(go.GetComponent<LODGroup>()==null) AttachLods(go,name);
        return go;
    }

    // ---- LOD (2026-12-29) ----
    // The Muse packages ship LOD1 and LOD2 beside every LOD0, and the build has always contained
    // them (Resources ships the whole folder) - nothing ever loaded them, so every building and
    // effect drew its full mesh at every distance. This builds the LODGroup from the files that
    // are actually on disk and names what it found. A model with no LOD1 keeps its single mesh
    // and is not invented: the kit's own models have no LOD variants at all.
    // marks the instantiated LOD1/LOD2 copies, and says which level it is: BuildingIdle drives
    // LOD0 and LOD1 and leaves LOD2 frozen (Kesho, 2026-12-29)
    public class LodChild : MonoBehaviour { public int level; }
    static readonly HashSet<string> lodReported = new HashSet<string>();
    // Screen-height thresholds, and the scenery set gets its own (Kesho 2026-12-29: the rocks look
    // like blocks). A building fills the frame up close, so 55% / 18% / 6% is right for it: at the
    // play camera the lower level is the one on screen and nobody can tell. Scenery is the opposite
    // case - a 0.5 to 1.5 m rock at the play camera is a few percent of screen height, so under the
    // building thresholds it draws LOD2 permanently, which is the block Kesho is looking at. Rocks,
    // cliffs and bushes keep LOD0 down to 22% and LOD1 to 7%, so inside the play area they draw
    // their own geometry. Trees keep the building thresholds on purpose: 85 of them at full detail
    // is the budget, and a canopy loses nothing visible when it decimates.
    static void LodThresholds(string stem, out float t0, out float t1)
    {
        string s = (stem ?? "").ToLowerInvariant();
        // crops belong to the scenery set too (Instinct, 2026-01-01 04:44 EET): a 0.45 m tuft at the
        // play camera is a few percent of screen height, so the building thresholds (55% / 18%) kept
        // every crop at LOD0 for ever and the group this fix built would have done nothing. Run
        // 53070744356 read farm_crop 1080 renderers withLODGroup=1080 transitions=0.550@0m,0.180@0m.
        bool scenery = s.Contains("rock") || s.Contains("cliff") || s.Contains("boulder") || s.Contains("bush")
                       || s.Contains("crop");
        t0 = scenery ? 0.22f : 0.55f;
        t1 = scenery ? 0.07f : 0.18f;
    }
    // Kit models ship one mesh. The editor step (LodGenerator) writes decimated LOD1/LOD2 meshes
    // for them under Resources/ModelsGenerated; this builds the same three-level LODGroup from
    // those meshes by cloning each renderer with the lighter mesh (Kesho, 2026-12-29).
    static int AttachGeneratedLods(GameObject go,string stem)
    {
        var l1=new List<Renderer>(); var l2=new List<Renderer>();
        var filters=go.GetComponentsInChildren<MeshFilter>(true);
        foreach(var mf in filters){
            if(mf==null||mf.sharedMesh==null||mf.sharedMesh.subMeshCount!=1) continue;
            var mr=mf.GetComponent<MeshRenderer>();
            if(mr==null) continue;
            string baseName=stem+(mf.name==stem?"":"_"+mf.name);
            var m1=Resources.Load<Mesh>("ModelsGenerated/"+baseName+"_LOD1");
            if(m1==null) continue;
            var m2=Resources.Load<Mesh>("ModelsGenerated/"+baseName+"_LOD2");
            l1.Add(CloneWithMesh(mf,mr,m1,"_lod1",1));
            if(m2!=null) l2.Add(CloneWithMesh(mf,mr,m2,"_lod2",2));
        }
        if(l1.Count==0) return 0;
        var own=new List<Renderer>();
        foreach(var r in go.GetComponentsInChildren<Renderer>(true))
            if(r!=null&&r.GetComponent<LodChild>()==null) own.Add(r);
        var levels=new List<Renderer[]>();
        levels.Add(own.ToArray());
        levels.Add(l1.ToArray());
        if(l2.Count>0) levels.Add(l2.ToArray());
        var lg=go.GetComponent<LODGroup>();
        if(lg==null) lg=go.AddComponent<LODGroup>();
        var lods=new LOD[levels.Count];
        float t0,t1; LodThresholds(stem,out t0,out t1);
        for(int i=0;i<levels.Count;i++) lods[i]=new LOD(i==0?t0:i==1?t1:0.06f,levels[i]);
        lg.SetLODs(lods);
        lg.RecalculateBounds();
        if(lodReported.Add(stem+"#gen")){
            var sb=new System.Text.StringBuilder();
            for(int i=0;i<levels.Count;i++) sb.Append(" lod"+i+"="+levels[i].Length);
            Debug.Log("[TKLOD] "+stem+" generated lods="+levels.Count+sb.ToString()+" thr="+t0.ToString("0.00")+"/"+t1.ToString("0.00"));
        }
        return levels.Count;
    }
    static Renderer CloneWithMesh(MeshFilter mf,MeshRenderer mr,Mesh mesh,string suffix,int level)
    {
        var clone=new GameObject(mf.name+suffix);
        var t=clone.transform;
        t.SetParent(mf.transform.parent,false);
        t.localPosition=mf.transform.localPosition;
        t.localRotation=mf.transform.localRotation;
        t.localScale=mf.transform.localScale;
        clone.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=clone.AddComponent<MeshRenderer>();
        r.sharedMaterials=mr.sharedMaterials;
        clone.AddComponent<LodChild>().level=level;
        return r;
    }

    public static int AttachLods(GameObject go, string name)
    {
        if(go==null||string.IsNullOrEmpty(name)) return 0;
        // two families: the Muse packages name their files <model>_LOD0 and ship LOD1/LOD2 beside
        // them; the kit models have no variants at all and get the meshes the editor generated.
        bool packed=name.EndsWith("_LOD0");
        if(!packed&&name.StartsWith("Characters/")) return 0;   // Mixamo characters are skinned
        // a skinned model needs an animator per level to keep its pose; the horse has LOD files
        // but its animation is driven on the root, so its lower levels would stand still. Left
        // single-mesh on purpose until the pack ships LODs with their own rigs.
        if(go.GetComponentInChildren<SkinnedMeshRenderer>(true)!=null){
            if(lodReported.Add(name+"#skin"))
                Debug.Log("[TKLOD] "+name+" skipped: skinned model, its lower levels would not animate");
            return 0;
        }
        // a small prop or an effect (an arrow hit, a flash) is a few decimetres across: a second
        // and third copy of it would cost more to spawn than the triangles it saves
        if(packed){
            float span=0f;
            foreach(var r in go.GetComponentsInChildren<Renderer>(true)) if(r!=null) span=Mathf.Max(span,r.bounds.size.magnitude);
            if(span<3f) return 0;   // an effect a few decimetres across: copies cost more than they save
        }
        string stem=packed?name.Substring(0,name.Length-5):name;
        // A pack that ships LOD files beside its model gets a group whether or not the spawn name
        // ends in _LOD0 (main, 2026-01-01 01:45 EET). farm_crop ships farm_crop_LOD1.fbx and
        // _LOD2.fbx beside it, is spawned as "farm_crop", so it fell through to the generated path,
        // found nothing in ModelsGenerated - its mesh is multi-submesh and LodGenerator skips those -
        // and drew LOD0 for ever: run 53047107657 read farm_crop renderers=360 withLODGroup=0 at
        // 24,120 tris. Generated meshes are still preferred for the kit models that have none.
        if(!packed){
            int generated=AttachGeneratedLods(go,stem);
            if(generated>0) return generated;
        }
        var p1=Resources.Load<GameObject>(ResPath(stem+"_LOD1"));
        if(p1==null) return 0;
        var p2=Resources.Load<GameObject>(ResPath(stem+"_LOD2"));
        var root=go.transform;
        var levels=new List<Renderer[]>();
        levels.Add(go.GetComponentsInChildren<Renderer>(true));   // LOD0: what the model shipped with
        for(int li=0;li<2;li++){
            var p=li==0?p1:p2;
            if(p==null) continue;
            var inst=Object.Instantiate(p,root);
            inst.name=p.name+"_lod";
            inst.transform.localPosition=Vector3.zero;
            inst.transform.localRotation=Quaternion.identity;
            inst.transform.localScale=Vector3.one;
            // The LOD copies get the texture binder too. Without this, only the LOD0 model was
            // bound, and every material the package does NOT embed in the FBX stayed flat on the
            // two lower levels: run 52879778325 measured iron_dark untextured on all four dark
            // packs at distance, while LOD0 was bound (2026-12-31 04:39 EET).
            TemporaryTextureBinding(inst,stem+"_LOD"+(li+1));
            foreach(var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.AddComponent<LodChild>().level=li+1;
            levels.Add(inst.GetComponentsInChildren<Renderer>(true));
        }
        var lg=go.GetComponent<LODGroup>();
        if(lg==null) lg=go.AddComponent<LODGroup>();
        var lods=new LOD[levels.Count];
        // 55% / 18% / 6% of screen height for a building, 22% / 7% for scenery: see LodThresholds
        float pt0,pt1; LodThresholds(stem,out pt0,out pt1);
        for(int i=0;i<levels.Count;i++) lods[i]=new LOD(i==0?pt0:i==1?pt1:0.06f,levels[i]);
        lg.SetLODs(lods);
        lg.RecalculateBounds();
        if(lodReported.Add(name)){
            var sb=new System.Text.StringBuilder();
            for(int i=0;i<levels.Count;i++) sb.Append(" lod"+i+"="+levels[i].Length);
            Debug.Log("[TKLOD] "+name+" lods="+levels.Count+sb.ToString()+" thr="+pt0.ToString("0.00")+"/"+pt1.ToString("0.00"));
        }
        return levels.Count;
    }

    // TEMPORARY texture binding for models exported from the v2 kit (Kesho, 2026-12-29).
    // The kit's exports arrive with materials that carry NO texture at all, so every surface
    // renders as the material's flat colour: the elixirmine is an untextured rock and reads as a
    // tan slab filling the frame. Muse is fixing the export at the source; this binds the
    // textures that ship in the model's own folder, by material name, so the mine can be judged
    // tonight. It is NOT a rule: when the export is fixed every material arrives with its own
    // texture and this function finds nothing to do and says so.
    static readonly Dictionary<string,Material> tmpTexMats=new Dictionary<string,Material>();
    // ===== character bodies (Kesho via main, 2026-12-30 17:00 EET: "every model that spawns in
    // battle must carry a real texture") =====
    // Why the Mixamo bodies arrived flat, and it is two separate faults in TemporaryTextureBinding:
    //   1. it collects MeshRenderer only, and every Mixamo body is a SkinnedMeshRenderer, so the
    //      pass returned 0 before it looked at anything;
    //   2. it searches Models/<folder> for textures, and the characters live under Characters/,
    //      so even a body it did reach would have found an empty set.
    // Neither is a missing asset. The sheets for five of these bodies are already in the tree
    // (Characters/Textures): Guard_02, Knight, Nightshade, Paladin, Erika_Archer_Clothes,
    // Peasant_Man, Demon and Heraklios. Only Pete_raw (Ch17_body) and Brute_raw (blinn7) have no
    // sheet anywhere in the project, and those two are named in the log rather than painted with
    // someone else's map - a wrong texture reads worse than a flat one.
    static Dictionary<string,Material> charTexMats=new Dictionary<string,Material>();
    static Texture2D[] charTexSet;
    static Texture2D[] CharacterTextures(){
        if(charTexSet!=null) return charTexSet;
        var list=new List<Texture2D>();
        var a=Resources.LoadAll<Texture2D>("Characters/Textures");
        if(a!=null) list.AddRange(a);
        charTexSet=list.ToArray();
        return charTexSet;
    }
    // ===== the body table (main, 2026-12-30 17:17 EET: explicit, no fuzzy matching) =====
    // One row per body material -> the sheet that belongs to it. Read it and you know exactly what
    // a body wears. If a material is not here, the body is left flat and the reason is logged as an
    // error at spawn - it never guesses, because a guess is how a body ends up wearing another
    // body's skin. Every sheet named here is in Assets/Resources/Characters/Textures/ today.
    // 2026-12-30 (Instinct): this table is keyed by the material name the RUNTIME reports, and both
    // the row and the lookup now go through one normaliser that keeps digits. The first version
    // keyed the table with these raw literals while the lookup ran NormName, which drops every
    // character outside a-z - so "Guard_02" became "guard" and could never match the row
    // "guard_02". Every body in run 52787370438 logged bound=0 because of that one mismatch, not
    // because the sheets were missing. The rows below the original block are the exact strings that
    // run's log reported, each mapped to the sheet of its own kit in Characters/Textures.
    static readonly Dictionary<string,string> BodySheetRows=new Dictionary<string,string>{
        // Pete_raw (light worker) - Mixamo Ch17, two sheets, materials named after the sheets
        {"ch17_body",              "Ch17_1001_Diffuse"},
        {"ch17_1001",              "Ch17_1001_Diffuse"},
        {"ch17_1002",              "Ch17_1002_Diffuse"},
        // Brute_raw (dark worker / cook) - Mixamo MaleBruteA, per-part sheets
        {"malebrutea_body",        "MaleBruteA_Body_diffuse"},
        {"malebrutea_bottom",      "MaleBruteA_Bottom_diffuse1"},
        {"malebrutea_hair",        "MaleBruteA_Hair_diffuse"},
        {"malebrutea_moustache",   "MaleBruteA_Moustache_diffuse"},
        {"malebrutea_shoes",       "MaleBruteA_Shoes_diffuse1"},
        // the bodies whose sheets were already in the tree
        {"guard_02",               "Guard_02__diffuse"},
        {"knight",                 "Knight_diffuse"},
        {"nightshade",             "Nightshade_diffuse"},
        {"paladin",                "Paladin_diffuse"},
        {"erika_archer_clothes",   "Erika_Archer_Clothes_diffuse"},
        {"femalefita_body",        "FemaleFitA_Body_diffuse"},
        {"peasant_man",            "Peasant_Man_diffuse"},
        {"demon",                  "Demon__diffuse"},
        {"battalion-leader-heraklios-body", "battalion-leader-heraklios-body_diffuse"},
        {"battalion-leader-heraklios",      "battalion-leader-heraklios_diffuse"},
        // ---- rows for the exact material names run 52787370438 reported with no row ----
        // Each one is the model's own kit: the sheet name is the source kit's name, so a body can
        // only ever wear its own skin. Eye and arrow parts are given their own rows, and a part
        // with no sheet in the tree is named in BodyNoSheet below instead of being guessed at.
        {"Guard_02",              "Guard_02__diffuse"},          // Castle_Guard_01_raw (swordsman)
        {"Nightshade_MAT",        "Nightshade_diffuse"},          // Nightshade_J_Friedrich
        {"Knight_MAT2",           "Knight_diffuse"},              // Knight_D_Pelegrini_raw
        {"Paladin_MAT",           "Paladin_diffuse"},             // Paladin_J_Nordstrom_raw
        {"Demon_MAT",             "Demon__diffuse"},              // Demon_raw
        {"Peasant_Man_02",        "Peasant_Man_diffuse"},         // Peasant_Man
        {"phong4",                "MaleBruteA_Body_diffuse"},     // Brute_raw (dark worker / cook)
        {"Akai_MAT1",             "Erika_Archer_Clothes_diffuse"},// Erika_Archer_raw
        {"Body_MAT1",             "Erika_Archer_Clothes_diffuse"},// Erika_Archer_raw
        {"phong1",                "Erika_Archer_Clothes_diffuse"},// Erika_Archer_raw
        {"Arrow_MAT",             "Arrow_DIFF"},                  // Erika_Archer_raw, its own arrow sheet
        // 2026-01-01 (main, 14:31 EET): the two sheets below were drawn and installed after this
        // table was written, and both were still answered by a stale row - EyeSpec_MAT1 as "no sheet
        // anywhere in Characters/Textures" and blinn7 as "not a body". Neither was a lookup path
        // failing: the rows themselves were out of date. Run 53131182562 named them:
        // "[TKTEXC] NO SHEET for Characters/Erika_Archer_raw/EyeSpec_MAT1" and the axe on all four
        // workers bare with blinn7.png sitting in Characters/Textures the whole time.
        {"EyeSpec_MAT1",          "EyeSpec_MAT1"},                // Erika_Archer_raw eyes
        {"blinn7",                "blinn7"},                      // the axe mesh the workers carry
    };
    // A material the runtime reports that has no sheet anywhere in Characters/Textures. These get
    // their own answer in the log ("NO SHEET") so a missing sheet is never read as a missing row.
    static readonly string[] BodyNoSheetNames={
        "Mat_Steel","Mat_SteelDark","Mat_VoidFace","Mat_EmberEyes",  // spy, both teams
        "Mat_BlackEye","Mat_BoneTrim","Mat_CageGlow","Mat_CageThing","Mat_CorkDark",
        "Mat_DarkVial0","Mat_IronDark","Mat_TeamRed",                // doctor dark
        "Mat_Brass","Mat_Cork","Mat_DarkLeather","Mat_LanternGlow",
        "Mat_TeamBlue","Mat_Vial0",                                  // doctor light
    };
    // One normaliser for the rows and for the lookup: lower case, digits kept, everything else
    // dropped. NormName below strips digits too, which would fold MaleBruteA_Body_diffuse and
    // MaleBruteA_Body_diffuse1 into one key and hand a body the wrong sheet.
    static string BodyKey(string s){
        var sb=new System.Text.StringBuilder();
        foreach(char c in s.ToLowerInvariant()) if((c>='a'&&c<='z')||(c>='0'&&c<='9')) sb.Append(c);
        return sb.ToString();
    }
    static readonly Dictionary<string,string> BodySheets=BuildBodySheets();
    static Dictionary<string,string> BuildBodySheets(){
        var d=new Dictionary<string,string>();
        foreach(var kv in BodySheetRows) d[BodyKey(kv.Key)]=kv.Value;
        return d;
    }
    static readonly HashSet<string> BodyNoSheet=BuildBodyNoSheet();
    static HashSet<string> BuildBodyNoSheet(){
        var set=new HashSet<string>();
        foreach(var n in BodyNoSheetNames) set.Add(BodyKey(n));
        return set;
    }
    // Materials that are NOT a body skin and must stay as they are: the axe a worker carries, eyes,
    // eyelashes, earrings and the rig's own normal sheet. Listed so "no row" and "not a body" are
    // two different answers in the log instead of one.
    static readonly string[] NotABody={
        "malebrutea_eyes","malebrutea_eyelashes","malebrutea_earrings",
        "malebrutea_meshes","malebrutea_moustaches","malebrutea_bottoms","malebrutea_stdnm",
    };
    static readonly HashSet<string> bodyRowsWarned=new HashSet<string>();
    static bool HasBodyRow(string matName){
        string m=BodyKey(matName);
        if(BodySheets.ContainsKey(m)) return true;
        if(BodyNoSheet.Contains(m)) return true;
        foreach(var n in NotABody) if(m==BodyKey(n)) return true;
        return false;
    }
    static Texture2D SheetByName(string sheet){
        var set=CharacterTextures();
        string want=BodyKey(sheet);
        foreach(var t in set) if(t!=null && BodyKey(t.name)==want) return t;
        return null;
    }
    public static int BindCharacterTextures(GameObject go,string modelName){
        if(go==null) return 0;
        var rends=go.GetComponentsInChildren<Renderer>(true);
        if(rends.Length==0) return 0;
        int bound=0, noRow=0, noSheet=0; string detail="";
        foreach(var r in rends){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool ch=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null||m.mainTexture!=null) continue;
                string key=BodyKey(m.name);
                string sheet;
                if(!BodySheets.TryGetValue(key,out sheet)){
                    if(BodyNoSheet.Contains(key)){
                        noSheet++;
                        if(bodyRowsWarned.Add(key))
                            Debug.LogError("[TKTEXC] NO SHEET for "+modelName+"/"+m.name+
                                           " - no sheet for it in Characters/Textures, so it stays flat");
                        if(detail.Length<200) detail+=" NOSHEET:"+m.name;
                        continue;
                    }
                    if(!HasBodyRow(m.name)){
                        noRow++;
                        if(bodyRowsWarned.Add(key))
                            Debug.LogError("[TKTEXC] NO ROW in BodySheets for "+modelName+"/"+m.name+
                                           " - the body stays flat until someone adds the row and the sheet");
                        if(detail.Length<200) detail+=" NOROW:"+m.name;
                    }
                    continue;   // listed as not-a-body: deliberately left alone
                }
                var tex=SheetByName(sheet);
                if(tex==null){
                    noSheet++;
                    if(bodyRowsWarned.Add(key+"|"+sheet))
                        Debug.LogError("[TKTEXC] row for "+m.name+" names "+sheet+".png but that file is not in Characters/Textures");
                    if(detail.Length<200) detail+=" NOSHEET:"+sheet;
                    continue;
                }
                string mk=key+"|"+tex.name;
                Material nm;
                if(!charTexMats.TryGetValue(mk,out nm)||nm==null){
                    nm=new Material(m);
                    nm.mainTexture=tex;
                    nm.mainTextureScale=new Vector2(1f,1f);
                    charTexMats[mk]=nm;
                }
                mats[i]=nm; ch=true; bound++;
            }
            if(ch) r.sharedMaterials=mats;
        }
        Debug.Log("[TKTEXC] "+modelName+": bound="+bound+" noRow="+noRow+" missingSheet="+noSheet+
                  (detail.Length>0?" |"+detail:""));
        return bound;
    }

    // Sheets that already sit in the tree, in a sibling pack, for materials whose own pack does not
    // ship them (main, 2026-01-01 07:34 EET: bind the slots that can be closed from sheets we hold).
    // Every path below was checked in the tree before it was written here; nothing is invented and a
    // name that is not in this table is left flat exactly as before. Bush, BushDark, BushLight and
    // Steel live in fg_v11; iron, recess, smoke, smoke_fade and smoke_mid in dr_v2; GoldFinial in
    // gt_v1; Rope in cp_v4; bone in kh_v7; FireGlow and EmberGlow in fy_v5.
    static readonly System.Collections.Generic.Dictionary<string,string> SharedSheet=
        new System.Collections.Generic.Dictionary<string,string>{
            {"Bush","Models/fg_v11/textures/Bush"},
            {"BushDark","Models/fg_v11/textures/BushDark"},
            {"BushLight","Models/fg_v11/textures/BushLight"},
            {"steel","Models/fg_v11/textures/Steel"},
            {"iron","Models/dr_v2/textures/iron"},
            {"Recess","Models/dr_v2/textures/recess"},
            {"smoke","Models/dr_v2/textures/smoke"},
            // SmokeFade and SmokeMid moved to Muse's dedicated sheets below.
            {"GoldFinial","Models/gt_v1/textures/GoldFinial"},
            {"rope","Models/cp_v4/textures/Rope"},
            {"bone","Models/kh_v7/textures/bone"},
            {"FireGlow","Models/fy_v5/textures/FireGlow"},
            {"EmberGlow","Models/fy_v5/textures/EmberGlow"},
            // The wall's own six, which Muse shipped with the UV fix and which already sit in the
            // castle pack's textures folder under exactly these names (Instinct, 2026-01-01 07:35
            // EET, on main's install order). The wall model lives at the Models root, so the
            // per-folder binder never reaches it and BindLightWallSheets is where these land.
            {"castle34_blue_court_a","Models/ca2/textures/castle34_blue_court_a"},
            {"castle34_blue_court_b","Models/ca2/textures/castle34_blue_court_b"},
            {"castle34_blue_court_joint","Models/ca2/textures/castle34_blue_court_joint"},
            {"castle34_blue_stone","Models/ca2/textures/castle34_blue_stone"},
            {"castle34_blue_stone_d","Models/ca2/textures/castle34_blue_stone_d"},
            {"castle34_blue_stone_l","Models/ca2/textures/castle34_blue_stone_l"},
            // Muse's eleven missing sheets (main, 2026-01-01 08:02 EET). Each file name is lowercase
            // and each key below is the material name exactly as the audit prints it - a sheet whose
            // name does not match a material sits in the folder looking done while the slot stays
            // bare, which is the failure main named. All eleven are 512x512 with real content.
            {"Flame","Models/shared_sheets/flame"},
            {"straw","Models/shared_sheets/straw"},
            {"TargetCream","Models/shared_sheets/targetcream"},
            {"CrystalHeart","Models/shared_sheets/crystalheart"},
            {"SmokeMid","Models/shared_sheets/smokemid"},
            {"SmokeFade","Models/shared_sheets/smokefade"},
            {"CaveShadow","Models/shared_sheets/caveshadow"},
            {"crystal","Models/shared_sheets/crystal"},
            {"gold","Models/shared_sheets/gold"},
            {"Standard","Models/shared_sheets/standard"},
            {"Foam","Models/shared_sheets/foam"},
            // The saddle blanket, generated here (main, 2026-01-01 14:05 EET): the last bare slot in
            // the game and nobody's to draw. Its mesh has no UV channel, so it binds and cannot show
            // until the horse is re-exported - the audit counts it bound, the screen will not show it.
            {"Mat_Team_cloth","Models/shared_sheets/mat_team_cloth"},
            // Muse's round three (Kesho via main, 2026-01-01 13:08 EET): the seven names the
            // dark rider got in the rename. They bind before TintTeam and only on that model.
            {"dark_armor","Models/shared_sheets/dark_armor"},
            {"dark_cloth_d","Models/shared_sheets/dark_cloth_d"},
            {"dark_cloth_l","Models/shared_sheets/dark_cloth_l"},
            {"dark_eye","Models/shared_sheets/dark_eye"},
            {"dark_gem","Models/shared_sheets/dark_gem"},
            {"dark_steel","Models/shared_sheets/dark_steel"},
            {"dark_team_cloth","Models/shared_sheets/dark_team_cloth"},
            // Kesho via main, 2026-01-01 13:05 EET: Muse's round-two unit sheets. One key per
            // runtime material name, file lowercased; a key that does not match the audit line
            // leaves the slot bare with the sheet sitting in the folder looking done.
            {"Black","Models/shared_sheets/black"},
            {"Leather","Models/shared_sheets/leather"},
            {"Skin","Models/shared_sheets/skin"},
            {"armor_blue","Models/shared_sheets/armor_blue"},
            {"cloth_blue_d","Models/shared_sheets/cloth_blue_d"},
            {"cloth_blue_l","Models/shared_sheets/cloth_blue_l"},
            {"eye_blue","Models/shared_sheets/eye_blue"},
            {"gem_blue","Models/shared_sheets/gem_blue"},
            {"hair_brown","Models/shared_sheets/hair_brown"},
            {"ivory","Models/shared_sheets/ivory"},
            {"leather_l","Models/shared_sheets/leather_l"},
            {"lips","Models/shared_sheets/lips"},
            {"medic_red","Models/shared_sheets/medic_red"},
            {"medic_white","Models/shared_sheets/medic_white"},
            {"stretcher_canvas","Models/shared_sheets/stretcher_canvas"},
            {"Antler","Models/shared_sheets/antler"},
            {"Pink","Models/shared_sheets/pink"},
            {"White","Models/shared_sheets/white"},
            {"brass","Models/shared_sheets/brass"},
            {"coin_gold","Models/shared_sheets/coin_gold"},
            {"eye_brown","Models/shared_sheets/eye_brown"},
            {"gem_red","Models/shared_sheets/gem_red"},
            {"loot_sack","Models/shared_sheets/loot_sack"},
            {"skin_l","Models/shared_sheets/skin_l"},
            {"spy_disguise_cloth","Models/shared_sheets/spy_disguise_cloth"},
            {"spy_leather","Models/shared_sheets/spy_leather"},
            {"spy_vial","Models/shared_sheets/spy_vial"},
            {"steel_l","Models/shared_sheets/steel_l"},
        };
    static int BindSharedSheets(Renderer[] rends)
    {
        int bound=0;
        foreach(var r in rends){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool ch=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i];
                if(m==null||m.mainTexture!=null) continue;
                string look=BaseMatName(m.name);
                string path; if(!SharedSheet.TryGetValue(look,out path)) continue;
                var tex=Resources.Load<Texture2D>(path);
                if(tex==null) continue;
                string key="shared/"+m.name+"|"+tex.name;
                Material nm;
                if(!tmpTexMats.TryGetValue(key,out nm)||nm==null){
                    nm=new Material(m);
                    nm.mainTexture=tex;
                    tmpTexMats[key]=nm;
                }
                mats[i]=nm; ch=true; bound++;
            }
            if(ch) r.sharedMaterials=mats;
        }
        // No log here: this runs on every spawn, and the caller prints the same count once per model
        // (main, 2027-01-01 22:37 EET). It returns the number so the summary line can carry it.
        return bound;
    }

    // One detail line per distinct model, not per spawn (main, 2027-01-01 22:37 EET). The proof run
    // wrote 122,000 texture lines, each with a stack trace, for a 227 MB log: every spawn of every
    // deer, tree and unit re-bound and re-printed the same facts. The first spawn of a model prints
    // the whole detail; later spawns print nothing, and a model that gains a texture problem still
    // announces itself because its first line changes. The count is kept so a reader can tell a
    // model that spawned once from one that spawned a thousand times.
    static readonly Dictionary<string,int> texSpawnCount=new Dictionary<string,int>();
    static bool TexLogDetail(string modelName)
    {
        int n;
        texSpawnCount.TryGetValue(modelName,out n);
        texSpawnCount[modelName]=++n;
        if(n==1) return true;
        if(n%250==0)
            Debug.Log("[TKTEX] "+modelName+" spawn #"+n+" - the detail was printed on its first spawn");
        return false;
    }
    public static int TemporaryTextureBinding(GameObject go,string modelName)
    {
        if(go==null||string.IsNullOrEmpty(modelName)) return 0;
        // main, 2026-01-01 13:05 EET: a model installed at the Models root (spy, deer, ship_blue,
        // ship_red, the bush) returned here and was never bound at all - which is why the spy's
        // `gold` stayed bare with a shared sheet already in the map, and why Standard on the
        // waterworks did. The root is a folder like any other: empty prefix, sheets in Models/
        // and Models/textures/.
        int slash=modelName.LastIndexOf('/');
        string folder=slash<=0?"":modelName.Substring(0,slash);   // "" = the Models root, else e.g. "gm_v5"
        // Bind only what the package actually ships, in the model's own folder or its textures/
        // subfolder. A material whose texture is not in the package is left flat and named in the
        // log; nothing is invented, so a package that ships nothing (the catapult) stays visibly
        // flat and says so instead of being quietly repainted.
        var rends=go.GetComponentsInChildren<MeshRenderer>(true);
        if(rends.Length==0) return 0;
        bool detail=TexLogDetail(modelName);
        var missing=new List<string>();
        foreach(var r in rends){
            if(r==null) continue;
            foreach(var m in r.sharedMaterials)
                if(m!=null&&m.mainTexture==null&&!missing.Contains(m.name)) missing.Add(m.name);
        }
        if(detail) Debug.Log("[TKTEX] "+modelName+" placed: "+rends.Length+" renderers, "+
                  (missing.Count==0?"every material already carries a texture":
                   "materials with NO texture: "+string.Join(", ",missing.ToArray())));
        int bound=0;
        // Shared sheets first: a material whose sheet lives in a sibling pack is bound here, and the
        // per-folder pass below then leaves it alone because it already carries a texture.
        int sharedBound=BindSharedSheets(rends); bound+=sharedBound;
        foreach(var r in rends){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool ch=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null||m.mainTexture!=null) continue;
                var tex=TempTexture(folder,m.name);
                if(tex==null) continue;
                string key=folder+"/"+m.name+"|"+tex.name;
                Material nm;
                if(!tmpTexMats.TryGetValue(key,out nm)||nm==null){
                    nm=new Material(m);
                    nm.mainTexture=tex;
                    string tn=tex.name.ToLowerInvariant();
                    if(tn.Contains("rock")||tn.Contains("gravel")||tn.Contains("dirt"))
                        nm.mainTextureScale=new Vector2(2f,2f);
                    // A plume or smoke material must be TRANSPARENT or its card renders as a grey
                    // slab. FBX does not carry Unity's blend mode, so the material is rebuilt as a
                    // faded one here: alpha blend, no depth write, drawn after the opaque pass.
                    string mn=m.name.ToLowerInvariant();
                    if(mn.Contains("smoke")||mn.Contains("plume")||mn.Contains("fade")){
                        var shStd=Shader.Find("Standard");
                        if(shStd!=null){
                            var tr=new Material(shStd);
                            tr.mainTexture=tex;
                            tr.color=new Color(1f,1f,1f,1f);
                            tr.SetFloat("_Mode",2f);                       // Fade
                            tr.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                            tr.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                            tr.SetInt("_ZWrite",0);
                            tr.DisableKeyword("_ALPHATEST_ON");
                            tr.EnableKeyword("_ALPHABLEND_ON");
                            tr.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                            tr.renderQueue=3000;
                            tr.mainTextureScale=new Vector2(1f,1f);
                            nm=tr;
                        }
                    }
                    tmpTexMats[key]=nm;
                }
                mats[i]=nm; ch=true; bound++;
                if(detail) Debug.Log("[TKTEX] "+folder+": "+m.name+" -> "+tex.name+
                          " shader="+nm.shader.name+" queue="+nm.renderQueue+
                          " alphaBlend="+nm.IsKeywordEnabled("_ALPHABLEND_ON"));
            }
            if(ch) r.sharedMaterials=mats;
        }
        // The count is not enough: brk_v4/textures holds one png on disk while this line reported 41,
        // so the number a reader would take for "the package has sheets to bind" was not the number
        // of sheets. The names are printed with it, so the next run can be read instead of trusted
        // (main, 2026-12-31 17:03 EET: the K>0 test is a permanent column, so it has to be honest).
        var sheetSet=TempTextures(folder);
        string sheetNames="";
        for(int si=0;si<sheetSet.Length&&si<12;si++) if(sheetSet[si]!=null) sheetNames+=(si>0?",":"")+sheetSet[si].name;
        // Is the set actually this package's? main, 2026-12-31 17:04 EET: if LoadAll is walking the
        // whole Resources tree instead of the folder, the binder has been matching against every
        // texture in the game, which would explain a count that cannot be trusted for any kind. Each
        // sheet is asked for again by its exact path in this model's own folder; the ones that come
        // back are this package's, the rest are somebody else's. Printed, not acted on, until the
        // next run says which of the two it is.
        int ownFolder=0;
        for(int si=0;si<sheetSet.Length;si++){
            var t=sheetSet[si]; if(t==null) continue;
            if(Resources.Load<Texture2D>("Models/"+folder+"/"+t.name)==t
               ||Resources.Load<Texture2D>("Models/"+folder+"/textures/"+t.name)==t) ownFolder++;
        }
        if(detail) Debug.Log("[TKTEX] "+modelName+": "+missing.Count+" materials had no texture, "+bound+
                  " bound ("+sharedBound+" from shared sheets), package ships "+sheetSet.Length+" inOwnFolder="+ownFolder+
                  " ["+sheetNames+(sheetSet.Length>12?",...":"")+"]"+
                  " textures (TEMPORARY - Muse fixes the export)");
        // A smoke or plume material must be TRANSPARENT. This runs even when the FBX already
        // carried the texture - which is exactly the case the first version missed: the port's
        // SmokePlume arrived textured, so it was never rebound, and it rendered in the opaque queue
        // as a solid card (run 52441334352: shader Standard, queue 2000, alphaBlend False).
        int faded=0;
        foreach(var r in rends){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool ch=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null) continue;
                string mn=m.name.ToLowerInvariant();
                if(!(mn.Contains("smoke")||mn.Contains("plume")||mn.Contains("fade"))) continue;
                if(m.IsKeywordEnabled("_ALPHABLEND_ON")&&m.renderQueue>=3000) continue;  // already faded
                var shStd=Shader.Find("Standard");
                if(shStd==null) break;
                var tr=new Material(shStd);
                // keep the export's own name on the replacement: the transparency pass is a
                // diagnostic as well as a fix, and a material that comes back as "Standard"
                // makes every later report of it (the port's smoke line) say it is missing
                tr.name=m.name;
                tr.mainTexture=m.mainTexture;
                tr.color=new Color(1f,1f,1f,1f);
                tr.SetFloat("_Mode",2f);
                tr.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                tr.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                tr.SetInt("_ZWrite",0);
                tr.DisableKeyword("_ALPHATEST_ON");
                tr.EnableKeyword("_ALPHABLEND_ON");
                tr.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                tr.renderQueue=3000;
                // a smoke card is seen from every side and must not throw a shadow (Muse,
                // 2026-12-29, the hunter hut chimney): cull off, and the renderer stops casting
                tr.SetInt("_Cull",(int)UnityEngine.Rendering.CullMode.Off);
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                mats[i]=tr; ch=true; faded++;
                if(detail) Debug.Log("[TKTEX] "+folder+": "+m.name+" made transparent (queue 3000, alpha blend) texture="+
                          (tr.mainTexture!=null?tr.mainTexture.name:"NONE"));
            }
            if(ch) r.sharedMaterials=mats;
        }
        if(faded>0) bound+=faded;
        // Normal maps (Kesho, 2026-12-29): the surfaces read as smooth plastic because the
        // binder had no bump path. Every material on the model gets its own normal when the
        // package ships one, and a flat material with a bump map loses the hard highlight that
        // made it look moulded.
        int normals=0;
        foreach(var r in rends){
            if(r==null) continue;
            var mats=r.sharedMaterials; bool chN=false;
            for(int i=0;i<mats.Length;i++){
                var m=mats[i]; if(m==null) continue;
                if(m.GetTexture("_BumpMap")!=null) continue;
                var nt=TempNormal(folder,m.name);
                if(nt==null) continue;
                string keyN=folder+"/"+m.name+"|bump|"+nt.name;
                Material mn2;
                if(!tmpTexMats.TryGetValue(keyN,out mn2)||mn2==null){
                    mn2=new Material(m);
                    mn2.SetTexture("_BumpMap",nt);
                    mn2.EnableKeyword("_NORMALMAP");
                    if(mn2.HasProperty("_Glossiness")&&mn2.GetFloat("_Glossiness")>0.5f)
                        mn2.SetFloat("_Glossiness",0.25f);   // a bump map over a mirror is still plastic
                    tmpTexMats[keyN]=mn2;
                }
                mats[i]=mn2; chN=true; normals++;
            }
            if(chN) r.sharedMaterials=mats;
        }
        if(normals>0){ bound+=normals;
            if(detail) Debug.Log("[TKTEX] "+modelName+": "+normals+" normal map(s) bound"); }
        // Every material still bare after both passes names the exact string it looked up, so the next
        // miss is a line in the log and not a run of deduction (main, 2026-01-01 09:57 EET). The raw
        // name is what Unity holds, the looked-up name is what the binder searched for.
        var misses=new HashSet<string>();
        foreach(var r in rends){
            if(r==null) continue;
            foreach(var m in r.sharedMaterials){
                if(m==null||m.mainTexture!=null) continue;
                if(!misses.Add(m.name)) continue;
                if(detail) Debug.Log("[TKTEXMISS] "+modelName+" mat='"+m.name+"' lookedUp='"+BaseMatName(m.name)+
                          "' folder="+folder+" inShared="+SharedSheet.ContainsKey(BaseMatName(m.name)));
            }
        }
        return bound;
    }
    static readonly Dictionary<string,Texture2D[]> tmpTexSets=new Dictionary<string,Texture2D[]>();
    static Texture2D[] TempTextures(string folder)
    {
        Texture2D[] set;
        if(tmpTexSets.TryGetValue(folder,out set)) return set;
        var list=new List<Texture2D>();
        // Buildings spawn as "gm_v5/x" and load from Resources/Models/gm_v5; characters spawn as
        // "Characters/spy/spy_light_LOD0" and load from Resources/Characters/spy. Both roots are
        // tried, each also one folder down in textures/, so a sheet next to the model or one level
        // below it is found wherever the pack put it (main, 2026-12-31 17:19 EET, character sheets).
        // cv1, rk_v1 and tv1 ship their sheets in a "tex" subfolder, not "textures", so the rock
        // pack was entirely flat with its own albedo sitting one directory away (main, 2026-12-31
        // 20:11 EET, the materials report). Both spellings are tried.
        string[] roots={"Models/"+folder,"Models/"+folder+"/textures","Models/"+folder+"/tex",folder,folder+"/textures",folder+"/tex"};
        var tried=new HashSet<string>();
        foreach(var root in roots){
            if(!tried.Add(root)) continue;
            var a=Resources.LoadAll<Texture2D>(root);
            if(a!=null) list.AddRange(a);
        }
        set=list.ToArray();
        tmpTexSets[folder]=set;
        return set;
    }
    // Unity names a duplicated material "gold (Instance)" and the binder used to search for that whole
    // string, so every material that had been copied before the bind stayed bare while the audit -
    // which strips the suffix - printed a clean "gold" beside it (Instinct, 2026-01-01 09:57 EET, on
    // main's order: the lookup and the report have to read the same string). Run 53097975439 lost
    // gold on the cavalry, darkcavalry and spy buckles and Standard on the waterworks wheel to this.
    public static string BaseMatName(string n)
    {
        if(string.IsNullOrEmpty(n)) return "";
        int i=n.LastIndexOf(" (Instance)");
        return i>0?n.Substring(0,i):n;
    }
    static string NormName(string s)
    {
        // Digits are kept. Dropping them collapsed two different character atlases onto one name:
        // Ch31_1002_Diffuse (the spy) and Ch30_1002_Normal (the doctor) both became "chdiffuse" and
        // "chnormal", so a sheet could be matched across characters and the match could not be
        // argued with from the log (main, 2026-12-31 17:19 EET, spy/doctor sheets).
        var sb=new System.Text.StringBuilder();
        foreach(char c in s.ToLowerInvariant()) if((c>='a'&&c<='z')||(c>='0'&&c<='9')) sb.Append(c);
        return sb.ToString();
    }
    // Material name -> the texture the kit shipped for it. The first entry that the package
    // actually contains wins; a name that matches nothing stays unbound and is logged.
    static Texture2D TempTexture(string folder,string matName)
    {
        var set=TempTextures(folder);
        if(set.Length==0) return null;
        // A duplicate material arrives from the artist as "castle_stone.002", and the sheet is
        // castle_stone.png. Without this the dark castle's stone and roof could not reach their own
        // sheets while the blue castle's could - the difference between the two models is a suffix
        // (main, 2026-12-31 19:39 EET, dark castle render).
        string baseName=BaseMatName(matName??"");
        int dot=baseName.LastIndexOf('.');
        if(dot>0&&dot<baseName.Length-1){
            bool digits=true;
            for(int i=dot+1;i<baseName.Length;i++) if(baseName[i]<'0'||baseName[i]>'9'){ digits=false; break; }
            if(digits) baseName=baseName.Substring(0,dot);
        }
        string n=NormName(baseName);
        foreach(var t in set) if(NormName(t.name)==n) return t;    // the file is named after the material
        // Flat by design: an exact-named sheet still wins above, but the fuzzy table must not reach
        // these. Smoke, crystals and glows take their own names, never a stone sheet.
        if(IsFlatByDesign(baseName)) return null;
        string[] want;
        // Characters (main, 2026-12-31 17:19 EET, Muse's spy/doctor mapping). The sheets sit in
        // Resources/Characters/<role>/textures, and the model the game spawns is the LOD FBX there -
        // whose material names are NOT the names in Muse's list, because that list is the raw
        // spy.fbx / medic_team.fbx. These rows are keyed to the LOD names, which are what renders.
        // The doctor's two LOD FBX share one textures folder, so the body atlas is chosen by
        // material name (Peasant_Man_02 light, Ch30_Body dark), never by folder.
        if(n.Contains("ch31body")) want=new[]{"ch311002diffuse","leonarddiffuse"};
        else if(n.Contains("ch24body")) want=new[]{"ninjadiffusedark"};
        else if(n.Contains("ch30body")) want=new[]{"maynarddiffuse2","doctordiffuse"};
        else if(n.Contains("peasantman")) want=new[]{"doctordiffuse","maynarddiffuse1"};
        else if(n.Contains("teamscarf")) want=new[]{"texscarfblue"};
        else if(n.Contains("teamstrap")) want=new[]{"texteamred"};
        else if(n.Contains("teamtabard")) want=new[]{"textabardred","textabardblue"};
        else if(n.Contains("teamblue")) want=new[]{"textabardblue","teamblue"};
        else if(n.Contains("teamred")) want=new[]{"textabardred","texteamred","teamred"};
        else if(n.Contains("elixir")) want=new[]{"elixirglow","crystal","glow"};
        else if(n.Contains("banner")||n.Contains("team")) want=new[]{"bannerred","teamred","banner"};
        // Muse's correction (main, 2026-12-31 17:19 EET): dirt_kit and grass_kit have NO material in
        // any shipped FBX - the ground, path and grass materials lived in Muse's source scene and were
        // never exported. The 17:15 mapping of grass_kit to Grass and dirt_kit to DirtPathApron* is
        // cancelled, those sheets stay unbound, and ground stays as the code already draws it. Bush,
        // BushDark and BushLight are flat by design and are matched by exact name before this table.
        else if(n.Contains("bush")||n.Contains("leaf")) want=new[]{"bush"};
        else if(n.Contains("gravel")) want=new[]{"gravel"};
        // egg_stone is the khawariq egg, cave_gradient is the cave rock - both named by Muse, neither
        // reachable from the material names EggScale and CaveRock without a row (main, 17:15 EET).
        else if(n.Contains("egg")) want=new[]{"eggstone","egg"};
        else if(n.Contains("caverock")) want=new[]{"cavegradient","cave"};
        // kh_v7's sheet set, read off its own MATERIALS.txt (Muse pack 1, 2026-12-31): three names the
        // table could not reach - Bone takes bone.png, StoneTrim takes stonetrim_baked (the generic
        // stone row's want list has no stonetrim in it), and RockDarkB takes rockdarkb_baked before
        // the generic rock row takes it to rockdark_baked.
        else if(n.Contains("bone")) want=new[]{"bone","bonewhite"};
        else if(n.Contains("rockdarkb")) want=new[]{"rockdarkbbaked","rockdarkb"};
        else if(n.Contains("trim")&&n.Contains("stone")) want=new[]{"stonetrimbaked","stonetrim"};
        // brk_v4's three slate roof materials are SlateRoof / SlateRoofB / SlateRoofC and its sheets
        // are slate_roof, slateroofb_baked, slateroofc_baked. The generic slate row pointed at ashlar
        // and stonewall, so B and C stayed bare with their own sheets sitting in the folder.
        else if(n.Contains("shinglelean")) want=new[]{"shingleleanbaked","shinglelean"};
        else if(n.Contains("shinglea")) want=new[]{"shingleabaked","shinglea"};
        else if(n.Contains("shingleb")) want=new[]{"shinglebbaked","shingleb"};
        else if(n.Contains("shinglec")) want=new[]{"shinglecbaked","shinglec"};
        else if(n.Contains("shingle")) want=new[]{"shingleabaked","shingle"};
        else if(n.Contains("meatdark")) want=new[]{"meatdarkbaked","meatdark"};
        else if(n.Contains("slateroofb")) want=new[]{"slateroofbbaked","slateroofb"};
        else if(n.Contains("slateroofc")) want=new[]{"slateroofcbaked","slateroofc"};
        else if(n.Contains("castleroof")||n.Contains("roof")) want=new[]{"castleroof","shingleroof","shingle"};
        else if(n.Contains("castlemoss")||n.Contains("moss")) want=new[]{"castlemoss"};
        else if(n.Contains("flagstone")) want=new[]{"flagstone"};
        else if(n.Contains("darktimber")) want=new[]{"darktimber","darkwood"};
        else if(n.Contains("timber")||n.Contains("wood")||n.Contains("plank")||n.Contains("cart")) want=new[]{"woodplanks","wood","timber"};
        else if(n.Contains("canvas")||n.Contains("awning")||n.Contains("sack")||n.Contains("cloth")) want=new[]{"canvasawning","canvas","cloth"};
        // tex_leather_spy is the spy's, tex_leather_dark/light the doctor's; each pack ships only its
        // own, so the folder decides between them and the building rows keep working as before.
        else if(n.Contains("leather")||n.Contains("apron")) want=new[]{"texleatherspy","texleatherdark","texleatherlight","leatherapron","leather"};
        else if(n.Contains("flame")) want=new[]{"flamegradient","flame","furnacefire"};
        else if(n.Contains("fire")||n.Contains("glow")||n.Contains("furnace")) want=new[]{"furnacefire","fire","glow","flamegradient"};
        // v4 elixir store material names (Kesho, 2026-12-29): ashlar stone and iron plate are its
        // two largest surfaces and neither name was in this table, so both would have arrived flat
        // and the store would have read as a painted block.
        else if(n.Contains("ashlar")||n.Contains("slate")) want=new[]{"darkashlar","ashlar","stonewall","stonedark"};
        else if(n.Contains("ironplate")||n.Contains("plate")||n.Contains("steel")||n.Contains("bronze")) want=new[]{"ironplate","steeldark","metal","bronze"};
        else if(n.Contains("iron")||n.Contains("steel")||n.Contains("metal")) want=new[]{"steeldark","stonedark","stonewall","rockcrag","metal","bronze"};
        // castle v2 (2026-12-29): its body material is castle_blue / castle_red / castle_dark,
        // which matched no row here, so the walls would have arrived flat under a roof and
        // moss that were textured. The pack ships one stone sheet for all three.
        // The castle BODY row sits here, after every specific family, and that order is the fix
        // (main, 2026-12-31 16:14 EET: sweep for a general prefix tested before a specific one).
        // It used to sit above the roof, moss, timber, iron and glow rows, and every material on
        // ca2's castles is named castle34_blue_*, so the general prefix caught all of them: the
        // roof took the stone sheet, and castle_roof.png and castle_moss.png were shipped and
        // never bound at all. Nothing shows that today because the meshes have no UVs, and it
        // would have surfaced the day Muse's unwrap landed as a stone roof with no explanation.
        else if(n.Contains("castleblue")||n.Contains("castlered")||n.Contains("castledark")) want=new[]{"castlestone","stonewall"};
        else if(n.Contains("rock")||n.Contains("recess")||n.Contains("soot")||n.Contains("stone")||n.Contains("wall")||n.Contains("trim")) want=new[]{"rockcrag","stonewall","stonedark","rock"};
        else want=new string[0];
        foreach(var w in want){
            foreach(var t in set) if(!IsDataMap(t.name)&&NormName(t.name)==w) return t;
            foreach(var t in set) if(!IsDataMap(t.name)&&NormName(t.name).Contains(w)) return t;
        }
        return null;
    }
    // Normal maps (Kesho, 2026-12-29): the castle shipped stone, roof and moss normals and the
    // binder carried no path for them, so every surface read as smooth plastic. A texture named
    // <material>_n or <material>_normal in the model's folder or its textures/ is that material's
    // bump map. Nothing is invented: a material with no such file keeps a flat normal.
    // A map that is not albedo: normal, roughness/metalness, AO, specular. The binder skipped only
    // normal maps, so a "_rough" sheet was eligible as an ALBEDO - with Muse's kh_v7 pack installed
    // that would have painted the whole roost, its smoke and its gold with stone_wall_rough.png
    // (found 2026-12-31 17:17 EET by simulating the install before any run).
    static bool IsDataMap(string name){
        string l=name.ToLowerInvariant();
        return IsNormalTex(name)||l.Contains("rough")||l.Contains("metal")||l.Contains("_ao")||l.Contains("specular");
    }
    // Materials Muse lists as flat BY DESIGN in its own MATERIALS.txt - smoke, crystals, glows, bushes
    // and shadows. Binding a stone sheet to a smoke card is worse than leaving it flat, so the table
    // does not reach these at all (main, 2026-12-31 17:15 EET: they "stay flat").
    static bool IsFlatByDesign(string matName){
        string n=NormName(matName);
        // SmokePlume is NOT on this list (main, 2026-12-31 17:37 EET): Muse's SmokePlume carries
        // smoke_plume.png, so it is a textured material, and the only reason it draws flat in our
        // tree is that the sheet is in neither model's own textures folder. An exact-named sheet
        // binds before this list is consulted, so the list never blocked the file itself.
        // The exact names Muse lists as flat, not tokens: "glow" as a token would block LanternGlow
        // and InteriorGlow, which DO have sheets (window_glow.png and interiorglow_baked.png).
        string[] flat={"bush","bushdark","bushlight","caveshadow","crystal","crystalheart",
                       "emberglow","fireglow","gold","iron","recess","smoke","smokefade","smokemid",
                       "curedmeat","fat","material","rope","steel","flame","goldfinial",
                       // spy and doctor flats, from Muse's list (main, 2026-12-31 17:19 EET): no sheet
                       // exists for any of these, and the model is drawn with a solid colour.
                       "black","ivory","lips","brass","coingold","eyebrown","eyeblue","eyered",
                       "gemred","hairbrown","lootsack","spyvial","steel","steeld","armorblue",
                       "medicred","stretchercanvas","ch31hair","matbrass","matcork","matcorkdark",
                       "matblackeye","matbonetrim","matcageglow","matcagething","matsteel",
                       "matsteeldark","matirondark","matembereyes","matvoidface"};
        for(int i=0;i<flat.Length;i++) if(n==flat[i]) return true;
        // the doctor's five potion vials and the dark doctor's four are separate materials with
        // numbered names and no sheets; a numbered set cannot be listed one by one forever.
        if(n.StartsWith("matvial")||n.StartsWith("matdarkvial")) return true;
        return false;
    }
    static bool IsNormalTex(string name)
    {
        // the raw name, not the normalised one: "banner" ends in n and is cloth, while
        // "castle_stone_n" ends in _n and is the bump map
        string l=name.ToLowerInvariant();
        return l.EndsWith("_n")||l.EndsWith("-n")||l.Contains("_normal")||l.Contains("normalmap");
    }
    static Texture2D TempNormal(string folder,string matName)
    {
        var set=TempTextures(folder);
        if(set.Length==0) return null;
        string n=NormName(matName);
        foreach(var t in set){
            string tn=NormName(t.name);
            if(tn==n+"n"||tn==n+"normal") return t;
        }
        foreach(var t in set){
            string tn=NormName(t.name);
            if(tn.StartsWith(n)&&(tn.EndsWith("n")||tn.EndsWith("normal"))) return t;
        }
        return null;
    }
    // True when the model is lying on its back: its height is no greater than its width, and
    // its length runs along z. Measured from the renderers, so it holds for any asset.
    static bool LooksTipped(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if(rs.Length==0) return true;                 // nothing to measure: keep the old tip
        Bounds b = rs[0].bounds;
        for(int i=1;i<rs.Length;i++) b.Encapsulate(rs[i].bounds);
        return b.size.y <= b.size.x*1.15f;
    }
    // gate v1 is installed as its own per-team package. HasGate is the one test every call site
    // uses, so a missing package still falls back to the plain wall instead of an invisible piece.
    public static string GateName(int team){ return "gt_v1/gate-"+(team==0?"blue":"red")+"_LOD0"; }
    public static bool HasGate { get { return Resources.Load<GameObject>(GateName(0))!=null
                                          && Resources.Load<GameObject>(GateName(1))!=null; } }
    // building model name for team: 0=blue(player) 1=red(cpu)
    public static string Building(string kind, int team, int civ=0)
    {
        string c = team==0 ? "blue" : "red";
        if(civ==1){ // Dark faction buildings
            if(kind=="king") return "ca2/dark_castle_LOD0";
            if(kind=="archertower") return "dark_tower";
            // barracks dark v2 (Muse, installed on main's word 2026-12-31 01:29 EET): its own model
            // instead of the dark_barracks the dark side shared with nobody. Per-LOD files in
            // db_v2, 11.29 x 7.36 x 7.00, drawn to the dark barracks rect. If the pack is missing
            // the line below still answers with the old model rather than nothing.
            if(kind=="barracks" && Resources.Load<GameObject>("Models/db_v2/barracks-dark_LOD0")!=null)
                return "db_v2/barracks-dark_LOD0";
            if(kind=="barracks") return "dark_barracks";
            // archery dark v4 (Muse, approved through main 2026-12-30, delivered as
            // archery-dark-v4-20261230.zip): bone ribcage over a hide vault, skull-jaw entrance,
            // black stone and purple flame - the dark faction language, so the dark kingdom gets
            // its own range and the light one keeps archery v4 untouched. Per-LOD files in da_v4,
            // so the name carries the _LOD0 suffix; if the pack is missing the switch below still
            // answers with the light v4 range rather than leaving the site empty.
            if(kind=="archery" && Resources.Load<GameObject>("Models/da_v4/archery-dark_LOD0")!=null)
                return "da_v4/archery-dark_LOD0";
            // knighthall dark v3 (Muse, approved through main 2026-12-30 23:19 EET): its own hall
            // instead of the light v5 shared by both sides. Per-LOD files in khd_v3, 8.020 x 7.110 x
            // 8.000 measured from all three, facade on +z like every other Muse package. If the pack
            // is missing the switch below still answers with the light hall rather than nothing.
            if(kind=="knighthall" && Resources.Load<GameObject>("Models/khd_v3/knighthall-dark_LOD0")!=null)
                return "khd_v3/knighthall-dark_LOD0";
            // khawariq dark v2 (Muse, installed on main's word 2026-12-31 00:58 EET): the dark
            // side gets its own roost instead of the light kh_v7 shared by both. Per-LOD files in
            // dr_v2, 10.35 x 10.55 x 14.00 measured from every LOD, stone at the darkness grade
            // #392E40. If the pack is missing the switch below still answers with the light roost
            // rather than leaving the site empty.
            if(kind=="dragonroost" && Resources.Load<GameObject>("Models/dr_v2/khawariq-dark_LOD0")!=null)
                return "dr_v2/khawariq-dark_LOD0";
        }
        switch(kind){
            // dragon roost v7 (Kesho approved, 2026-12-29) replaces v6: the flat light strip across
            // the arch is gone and the embers are glossy domes. Per-LOD files in kh_v7, one model
            // for both sides, with the old per-team roost as the fallback.
            case "dragonroost": return Resources.Load<GameObject>("Models/kh_v7/khawariq-v7-red_LOD0")!=null
                ? "kh_v7/khawariq-v7-red_LOD0" : "dragon_roost_"+c;
            // barracks v4 (2026-12-29, Muse, Kesho approved): per-LOD files, one model for both
            // sides, and the team colour is swapped in code - the red cloth and the banner
            // take the blue sheets on the player's side (BlueBanner in GameBootstrap).
            // The name carries the _LOD0 suffix: a bare folder name loads nothing.
            case "barracks": return "brk_v4/barracks-v4-red_LOD0";
            // archery range v3 (2026-12-29, Muse, Kesho approved): per-LOD files, and the team
            // colour lives inside banner_archery.png and red_cloth.png, so each side keeps its own
            // folder and its own copy of the textures. The name carries the _LOD0 suffix - a bare
            // folder name loads nothing and the entity falls back to its label.
            // archery v4 (Kesho approved, 2026-12-30): per-LOD files in one folder, red cloth and
            // red banner only. The player's side takes the blue copies of those two sheets, made
            // from the pack's own red ones (main, 2026-12-30 07:52 EET), so both kingdoms keep a
            // real blue cloth rather than a tint over red. v3 stays as the fallback.
            case "archery":
                if(Resources.Load<GameObject>("Models/ar_v4/archery-v4-red_LOD0")!=null)
                    return "ar_v4/archery-v4-red_LOD0";
                return "ar_v3/"+c+"/archery-v3-"+c+"_LOD0";
            // knighthall v5 (2026-12-28, Muse, Kesho approved): one model for both sides, authored
            // in metres (8.00 x 7.06 x 8.05), team colour on the TeamBanner material only.
            // knighthall v5, cleaned (Muse 2026-12-31, main 00:07 EET): the same approved geometry
            // with the inherited origins baked out, so local now equals world and the hall measures
            // 8.015 x 7.111 instead of 13.24 across. Per-LOD files now, so the name carries the
            // _LOD0 suffix and AttachLods finds the other two beside it.
            case "knighthall": return "kh_v5/kh_v5_LOD0";
            case "archertower": return "building_tower_A_"+c;
            // castle v2 (2026-12-29, Muse, Kesho approved): per-LOD files, 34.01 x 30.08 x 28.30 m,
            // roof, brick variation and moss come from the pack textures in ca2/textures.
            case "king":     return "ca2/building_castle_"+c+"_LOD0";
            // hunter hut v2 (2026-12-29, Muse): per-LOD files in hh_v2/red, 16 Anim_ parts
            // (banners, pelts, door, drying rack, lantern, meat, chimney smoke) that BuildingIdle
            // drives by name. The pack ships one model for both sides.
            // dark hunter hut v1 (Muse, 2026-12-31, Kesho approved): the antler lodge, authored in
            // metres at 8.36 x 4.87 x 7.50 with the base on y=0 in all three LODs, 20 objects each
            // (13 merged Static_<material> + 7 Anim_), 14 materials named after their sheets. The
            // dark side gets it; the light side keeps hh_v2.
            case "hunterhut": return team==1 ? "hh_v3/red/hunter-hut-dark_LOD0"
                                             : "hh_v2/red/hunterhut-v2-red_LOD0";
            // hospital v3 (2026-12-29, Muse, Kesho approved): the atlas variant, per-LOD, and the
            // team ribbon is baked into atlases/atlas_cloth.png, so each side keeps its own folder.
            // Blue is the player/light side everywhere in the game; red is the dark side.
            // dark hospital v2 (Muse, 2026-12-31, Kesho approved): the black-stone and bone
            // rebuild, authored in metres at 12.60 x 18.09 x 9.00 with the base on y=0 in all
            // three LODs, 17 objects each (11 merged Static_<material> + 6 Anim_), 15 materials
            // whose names are their texture basenames. It replaces the v3 atlas model on the dark
            // side only; the light side keeps v3, which is the model its rect was measured off.
            case "hospital": return team==1 ? "hp_v4/red/hospital-dark_LOD0"
                                            : "hp_v3/blue/hospital-v3-atlas_LOD0";
            // wall dark v2 (Muse, approved by Kesho, installed 2026-12-31 09:37 EET): the last building
            // without its own dark model. One segment, 10.02 x 1.60 x 3.40 m in all three LODs, base
            // on y=0, 11 objects with 6 Anim_ (banner, two lanterns, two cages, a flame). Authored in
            // METRES like the other dark packs, so it imports at its own size and the build grid
            // (WallStep 10.025) leaves a 5 mm seam per joint - measured, not assumed. The light wall
            // is stone_wall, which is authored in centimetres and converted on import.
            case "wall":
                if(team==1 && Resources.Load<GameObject>("Models/wl_v2/red/wall-dark_LOD0")!=null)
                    return "wl_v2/red/wall-dark_LOD0";
                return "stone_wall";
            // gate v1 (2026-12-29, Muse, Kesho approved): a real gate that slots into a wall run.
            // 10.00 m across, the same strip width as the plain wall, so the run has no break. The
            // two door leaves and the banner are separate objects on hinge origins, which
            // BuildingIdle's Sway drives. One package per side: the team colour is in the textures.
            case "gate": return GateName(team);
            case "bowworkshop": return "bow_workshop_"+c;
            // sawmill v10 (2026-12-29, Muse, Kesho approved): one model for both sides, dark steel
            // blade disc with rim teeth and 15 large warm chips. The package ships per-LOD files,
            // so the name carries the _LOD0 suffix - a bare "sm_v10/sawmill-v10" loads nothing and
            // the entity falls back to its own label (that is what happened to the forge and port).
            // dark sawmill v1 (Muse, 2026-12-31, Kesho approved): the scapula A-frame mill,
            // authored in metres at 12.97 x 10.63 x 7.50 with the base on y=0 in all three LODs,
            // 17 objects each (10 merged Static_<material> + 7 Anim_), 10 materials named after
            // their sheets. The dark side gets it; the light side keeps sm_v10.
            case "sawmill": return team==1 ? "sm_v11/red/sawmill-dark_LOD0"
                                           : "sm_v10/sawmill-v10-atlas_LOD0";
            // forge v7 (2026-12-28, Muse, Kesho approved): replaces the kit model. The mesh carries
            // its own flagstone apron out front, which is scenery - the collision rect stays the
            // building body, the one placement spacing was tuned against.
            // forge v11 (2026-12-29, Muse, Kesho approved): the v10 shape, with all 41 textures
            // shipped in the package under the material names. Per-LOD files, so the name carries
            // the _LOD0 suffix.
            // dark forge v2 (Muse, 2026-12-31, Kesho approved): the black-stone and bone rebuild,
            // authored in metres at 10.35 x 13.42 x 9.00 with the base on y=0 in all three LODs,
            // 17 objects each (12 merged Static_<material> + 5 Anim_), 15 materials named after
            // their sheets. The dark side gets it; the light side keeps fg_v11.
            case "forge": return team==1 ? "fg_v12/red/forge-dark_LOD0" : "fg_v11/forge-v11_LOD0";
            case "hospital2": return "hp_v3/"+(team==0?"blue":"red")+"/hospital-v3-atlas_LOD0";
            // farm v5 (2026-12-28, Muse, Kesho approved): one model for both sides, authored in
            // metres (4.49 x 5.08 x 7.52), with the team cloth on a banner material the player's
            // side has swapped to blue. The v4 building_home_A_* files stay for the menu backdrop
            // homes, which are a different thing and keep their own look.
            // farm dark v2 (Muse, approved by Kesho, installed 2026-12-31 09:31 EET): the farm was the
            // last building sharing one model across both sides, so a dark player saw the light farm.
            // The dark farm is a bone-and-hide farmhouse with a hay crane, weathervane and crop rows.
            // 4.48 x 5.06 x 7.50 m in all three LODs, base on y=0, 17 objects (9 Static merged +
            // 8 Anim_), 12 materials = 12 textures, raw tris 25404 / 11735 / 6050. Its footprint is
            // 4.48 x 5.06, exactly the light farm's, so the two sides occupy the same land.
            case "farm":
                if(team==1 && Resources.Load<GameObject>("Models/farm_v6/red/farm-dark_LOD0")!=null)
                    return "farm_v6/red/farm-dark_LOD0";
                return "farm_v5/farm_v5";
            // waterworks v3 (2026-12-28, Muse, Kesho approved): replaces the windmill the station
            // used to borrow, which read as a farm building with a waterfall attached.
            // waterworks dark v2 (Muse, approved by Kesho, installed 2026-12-31 09:13 EET): the bone
            // waterworks - water wheel, bucket chain, sluice gate and a scrolling waterfall, under a
            // smoke vent. 6.32 x 4.39 x 8.00 m in all three LODs, base on y=0, 17 objects (8 Static
            // merged + 9 Anim_), 12 materials = 12 textures, raw tris 22500 / 10427 / 5436. Dark side
            // only; the light side keeps ww_v3.
            case "waterworks":
                if(team==1 && Resources.Load<GameObject>("Models/ww_v5/red/waterworks-dark_LOD0")!=null)
                    return "ww_v5/red/waterworks-dark_LOD0";
                return "ww_v3/ww_v3_LOD0";
            // fishery v5 (2026-12-29, Muse, Kesho approved): a real fish farm - two netted
            // ponds, boats, drying rack, hanging fish - instead of the plain house the
            // fishery used to borrow. Authored in metres to the existing code rect
            // (4.21 x 4.57, half 2.104 x 2.284) and per LOD, so the name carries the _LOD0
            // suffix. One package per side: the team colour is in the textures.
            // fishery dark v3 (Muse, approved by Kesho, installed 2026-12-31 08:38 EET): the fish
            // ribcage and skull the light side knows, with a banner redrawn to read at gameplay
            // distance (pale bone disc, border, stitch line, burnt jagged bottom) and the leaping fish
            // enlarged 44%. 4.465 x 5.075 x 5.106 m in all three LODs, base on y=0, 17 objects
            // (11 Static merged per material + 6 Anim_), 12 materials named after their sheets, raw
            // tris 23984 / 11042 / 5853. Dark side only; the light side keeps the v5 pair.
            case "fishery":
                if(team==1 && Resources.Load<GameObject>("Models/fy_v6/red/fishery-dark_LOD0")!=null)
                    return "fy_v6/red/fishery-dark_LOD0";
                return "fy_v5/fishery-v5-"+c+"_LOD0";
            // cookhouse v4 (2026-12-28, Muse, Kesho approved): its own model instead of the forge,
            // which it shared and which made the two buildings identical on screen.
            // cookhouse dark v2 (Muse, approved Instinct 194095/194098, installed 2026-12-31 07:42 EET):
            // the bone-roofed skull-oven kitchen, authored in metres at 9.20 x 7.95 x 8.32 with the base
            // on y=0 in all three LODs, 17 objects each (10 Static merged + 7 Anim_), 12 materials named
            // after their sheets. The dark side gets it; the light side keeps ck_v4. Its rect (4.600 x
            // 3.975 half = 9.20 x 7.95) is already the model's own, so no rect moves with it.
            case "cookhouse":
                if(team==1 && Resources.Load<GameObject>("Models/ck_v2/red/cookhouse-dark_LOD0")!=null)
                    return "ck_v2/red/cookhouse-dark_LOD0";
                return "ck_v4/ck_v4";
            // port v2 (2026-12-28, Muse, Kesho approved): the pier posts are modelled to stand in
            // the water, so it is placed at the sea edge (see CanBuildAt's port band).
            // port dark v3 (Muse, approved by Kesho on the gameplay shot, installed 2026-12-31 08:26
            // EET, replaces v2 in the same path): the bone port with a hull that reads from outside -
            // plank sides, two bone strake lines and seven ribs proud of the face, bow skull and stern
            // post clear of the deck, the sail smaller and raised so it sits above the hull instead of
            // replacing it, and a triangular streaming pennant where a flat red rectangle was. 6.74 x
            // 6.96 x 8.70 m in all three LODs, base on y=0, 17 objects (12 Static merged + 5 Anim_),
            // 12 materials named after their sheets, raw tris 23610 / 12674 / 6213. The dark side gets
            // it; the light side keeps the v3 atlas. No rect moves with it: the footprint is measured
            // from the body at build time (BodyHalfExtents) and lands on the pack's own 6.74 x 6.96.
            case "port":
                if(team==1 && Resources.Load<GameObject>("Models/pt_v4/red/port-dark_LOD0")!=null)
                    return "pt_v4/red/port-dark_LOD0";
                return "pt_v3/port-atlas_LOD0";   // v3 ships per-LOD atlas files
            // v3 elixir store (2026-12-28, Muse): one model for both sides, authored
            // in metres to the code rect (2.933 x 2.766). The red team cloth is
            // swapped to blue for the player's side in GameBootstrap.AddStructure.
            // The v2 gold_store_* files are still in the repo ON PURPOSE: they are the
            // fallback FallbackFor() swaps in if this v3 model fails to import, so a store
            // stays on the map instead of an invisible building. No building kind loads
            // them, and they are not a building of their own.
            // elixir store v4 (2026-12-29, Muse, Kesho approved): the split re-export. Its four
            // Anim_ parts (two valve wheels, the banner and the bubbles) are separate objects in
            // all three LODs, so the store can finally idle. ONE model for both sides, like the
            // mine and the knight hall: the player's banner is swapped to blue by ElixirBlueCloth,
            // which matches on the material name, and v4 calls that material ElixirStore_BannerRed.
            // The plain variant is installed, not the atlas one: the cloth swap replaces a
            // material's texture with banner_blue, and on an atlas material those UVs point into
            // the atlas, so the swap would smear.
            // elixir store dark v3 (Muse, approved by Kesho, installed 2026-12-31 08:50 EET): the
            // glowing purple tank in its iron cage under a giant bone claw, with the banner redrawn to
            // the fishery-v3 standard so both red banners read at gameplay distance, and LOD0 brought
            // under the 30,000 triangle ceiling. 9.729 x 7.603 x 6.536 m in all three LODs, base on
            // y=0, 14 objects (8 Static merged per material + 6 Anim_), 11 materials = 11 textures,
            // raw tris 29940 / 15142 / 7858. Dark side only; the light side keeps the v4 store, which
            // is the model its rect was measured off and the one ElixirBlueCloth swaps the banner on.
            case "elixirstore":
                if(team==1 && Resources.Load<GameObject>("Models/es_v6/red/elixir-store-dark_LOD0")!=null)
                    return "es_v6/red/elixir-store-dark_LOD0";
                return "es_v4/elixir-store-v4_LOD0";
            // elixirmine v2 (2026-12-28, Muse, Kesho approved): a real mine at last - entrance,
            // cart on its own siding spur, lantern, elixir veins and a team banner. The procedural
            // headframe BuildingArt used to build over the old rock is not added any more; the
            // model's banner, cart and lantern are separate objects with their own pivots and
            // BuildingIdle drives them by name (Sway, Roll, Swing).
            // elixir mine v5 (2026-12-29, Muse, Kesho approved): v4 with the smooth purple dome
            // replaced by a faceted crystal cluster on the peak; everything else identical. One
            // texture per material, shipped in the package's own textures/ folder. The v2 package
            // is gone (git history keeps it).
            // elixir mine v7 (2026-12-29, Muse, Kesho approved): the atlas variant, per-LOD. Same
            // approved geometry as v6, but the rock is 20 zoned chunks 2.3-7.8 m thick instead of
            // the old 15 m near-flat slab, and every material carries its texture inside the FBX
            // (7 materials, 7 images). The old slab mesh is replaced outright, not covered.
            // dark elixir mine v2 (Muse, 2026-12-31, Kesho approved): the bone-fortress mine,
            // authored in metres at 9.19 x 7.36 x 6.00 with the base on y=0 in all three LODs,
            // 36 objects each (13 merged Static_<material> + 23 Anim_), 15 materials named after
            // their sheets. The dark side gets it; the light side keeps gm_v7.
            case "elixirmine": return team==1 ? "em_v3/red/elixir-mine-dark_LOD0"
                                              : "gm_v7/elixir-mine-atlas-v7_LOD0";
            // meat store v3 (2026-12-29, Muse): per-LOD files in ms_v3/red, 10 Anim_ parts
            // (awning, banner, door, lantern, sign, carcass and joints, sausages, chimney smoke)
            // that BuildingIdle drives by name. The hanging meat still reads as onions - Muse is
            // redoing those parts, so this install does not wait for it.
            // meat store dark v2 (Muse, approved by Kesho, installed 2026-12-31 09:05 EET): the tall
            // narrow store carried on four femur pillars, with the banner redrawn to the fishery-v3
            // standard so every red banner reads at gameplay distance. 2.84 x 3.20 x 6.00 m in all
            // three LODs, base on y=0, 17 objects (7 Static merged + 10 Anim_), 11 materials = 11
            // textures, raw tris 18326 / 8519 / 4421. Dark side only; the light side keeps ms_v3.
            case "meatstore":
                if(team==1 && Resources.Load<GameObject>("Models/ms_v4/red/meatstore-dark_LOD0")!=null)
                    return "ms_v4/red/meatstore-dark_LOD0";
                return "ms_v3/red/meatstore-v3-red_LOD0";
            default: return "building_home_A_"+c;
        }
    }
    // Adam: the wall is stone_wall for both sides, so the side has to be told
    // apart by a mark, not by swapping in a house model. A pole and cloth in the
    // team colour sit above the wall; procedural, no new assets.
    public static void TeamMark(GameObject host, int team, float height)
    {
        TeamMark(host, team == 0 ? new Color(0.20f,0.55f,1f) : new Color(1f,0.24f,0.20f), height, 1f);
    }
    // Instinct 188292: the ten-base proof frame covers the whole 150x225
    // map, where the wall-scale cloth (0.52 m) is ~3 px and unreadable.
    // Castle banners use the same pole/cloth scaled up (king x8 = 4.2 m
    // cloth, central castle x10 gold = 5.2 m) so ten team flags and the
    // gold neutral flag read in that frame. Colour is explicit because
    // the central castle is team 2, which the team overload would paint
    // enemy red. Existing wall/hospital calls keep scale 1, unchanged.
    public static void TeamMark(GameObject host, Color c, float height, float scale)
    {
        if (host == null) return;
        var mat = SafeMaterial("Unlit/Color", c);
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pole.name = "TeamPole";
        var pc = pole.GetComponent<Collider>(); if (pc != null) Object.Destroy(pc);
        pole.transform.SetParent(host.transform, false);
        pole.transform.localPosition = new Vector3(0f, height, 0f);
        pole.transform.localScale = new Vector3(0.07f, 1.1f, 0.07f) * scale;
        pole.GetComponent<Renderer>().sharedMaterial = mat;
        var cloth = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cloth.name = "TeamCloth";
        var cc = cloth.GetComponent<Collider>(); if (cc != null) Object.Destroy(cc);
        cloth.transform.SetParent(host.transform, false);
        cloth.transform.localPosition = new Vector3(0.30f * scale, height + 0.34f * scale, 0f);
        cloth.transform.localScale = new Vector3(0.52f, 0.34f, 0.03f) * scale;
        cloth.GetComponent<Renderer>().sharedMaterial = mat;
    }
    // KayKit character FBX embed EVERY weapon variant as visible meshes.
    // Hide all of them except the one weapon this unit actually carries.
    static readonly string[] WeaponMeshes = {
        "1H_Sword","1H_Sword_Offhand","2H_Sword","Badge_Shield","Rectangle_Shield",
        "Round_Shield","Spike_Shield","1H_Axe","1H_Axe_Offhand","2H_Axe",
        "Barbarian_Round_Shield","Mug","1H_Crossbow","2H_Crossbow","Knife",
        "Knife_Offhand","Throwable","1H_Wand","2H_Staff","Spellbook","Spellbook_open"
    };
    public static void ConfigureWeapons(GameObject model, string kind)
    {
        if (model == null) return;
        string[] show;
        switch(kind){
            case "knight":    show = new[]{"1H_Sword","Round_Shield"}; break;
            case "shadowknight": show = new[]{"1H_Sword","Spike_Shield"}; break;
            case "archer":    show = new[]{"2H_Crossbow"}; break;
            case "magicarcher": show = new[]{"2H_Crossbow"}; break;
            case "firemage":  show = new[]{"2H_Staff"}; break;
            default:          show = new string[0]; break; // swordsman: external 2H sword attached to hand
        }
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
        {
            bool isWeapon = false;
            foreach (var w in WeaponMeshes) if (t.name == w) isWeapon = true;
            if (!isWeapon) continue;
            bool keep = false;
            foreach (var s in show) if (t.name == s) keep = true;
            t.gameObject.SetActive(keep);
        }
    }
    public static string KindForModel(string modelName)
    {
        switch(modelName){
            case "Barbarian": return "swordsman";
            case "RogueHooded": return "archer";
            case "Rogue": return "magicarcher";
            case "Mage": return "firemage";
            default: return "knight";
        }
    }
    // original king seated on his throne, built in Blender for this game
    public static string King(int team){ return team==0 ? "king_blue" : "king_red"; }
    // ---- Mixamo characters (Kesho 2026-12-29) -------------------------------------------
    // The four imported characters, wired by the role mapping in
    // Assets/Resources/Characters/Clips/README.md. A kind is only switched over when BOTH the
    // character prefab and its role controller are in the build, so a failed import can never
    // leave a T-posed unit on the field - the kit model stays instead and the log says why.
    public static string MixamoRole(string kind)
    {
        switch(kind){
            case "worker": case "builder": case "lumberjack": case "miner": case "hunter":
                return "worker";
            case "swordsman": return "soldier";
            // Kesho via main, 2026-12-29: the bodies are the approved Mixamo set, one per unit kind
            case "knight": return "knight";       // Knight_D_Pelegrini
            case "shadowknight": return "brute";  // Heraklios, standing: not the horse
            // second batch (29 Dec), from the README's unit-kind column
            case "archer": return "archer";
            case "magicarcher": return "magicarcher";
            case "firemage": return "firemage";
            case "hero": return "hero";
            case "spy": return "spy";
            case "medic": return "medic";
            // the light octopus is a Castle Guard body with the doc arms on it (2026-12-29); the
            // dark creature shares the kind and gets its own role from the model name
            case "octo": return "worker";   // the body is the peasant one: no helmet, tunic, four arms
            default: return null;
        }
    }
    // The one kind whose body differs by kingdom (Kesho via main, 2026-12-29): the hero is the
    // Paladin in the light and the demon in the dark.
    public static string MixamoRole(string kind,int team)
    {
        if(kind=="hero") return team==1?"demon":"hero";
        // Kesho via main, 2026-12-30 08:02 EET: no body is shared between the kingdoms any more.
        // The two pairs that used to wear one model are split here; the dark bodies carry the
        // light roles' controllers (same clips, same states), see MixamoCtrlRole.
        if(kind=="spy") return team==1?"spy_dark":"spy";
        if(kind=="medic") return team==1?"medic_dark":"medic";
        if(kind=="worker"||kind=="builder"||kind=="lumberjack"||kind=="miner"||kind=="hunter")
            return team==1?"worker_dark":"worker";
        return MixamoRole(kind);
    }
    // A dark body is driven by its light role's controller: the clip set is the same one the
    // README lists, so there is no mx_spy_dark or mx_worker_dark to build.
    public static string MixamoCtrlRole(string role)
    {
        if(role=="spy_dark") return "spy";
        if(role=="worker_dark") return "worker";
        if(role=="medic_dark") return "medic";
        return role;
    }
    public static string MixamoCharacter(string role)
    {
        switch(role){
            // Pete is the light worker and Brute the dark one (main, 2026-12-30 08:02 EET), both raw
            // Mixamo downloads, md5-checked before they entered the tree
            case "worker":  return "Characters/Pete_raw";
            case "worker_dark": return "Characters/Brute_raw";
            // raw Mixamo download with its three packed textures (main, 2026-12-30 07:58 EET): the
            // _Tpose copy was stripped and rewritten, and Unity rejects it as corrupted
            case "knight":  return "Characters/Knight_D_Pelegrini_raw";
            // the raw Mixamo download (main, 2026-12-30 10:59 EET), 11,908,080 bytes, sha256
            // d938e53aa28786d916602a91f9bf3faa69dfe032dd0ff7f52588095e47ebe2f3, dropped in
            // untouched: no re-export, no texture extraction. It is 79 joints, not the 65 the
            // doctor bodies carry, so the rig is whatever the file says and the importer reads it
            // as Humanoid from this model. No mx_demon controller exists yet (there are no demon
            // clips in Clips/), so MixamoReady is false and the dark hero still wears its kit
            // body until that controller is decided - the body itself now loads and renders.
            case "demon":   return "Characters/Demon_raw";
            // the soldier is the raw Mixamo file (main, 2026-12-30 07:56 EET): the _Tpose copy in the
            // tree had its embedded textures stripped and rewritten, and Unity rejects it as
            // corrupted, so the soldier reached the field with no renderer at all.
            case "soldier": return "Characters/Castle_Guard_01_raw";
            case "paladin": return "Characters/Paladin_J_Nordstrom";
            // raw Mixamo download, reassembled and md5-checked before it entered the tree
            // (1c27121f2dcf495f199c907efb97768a, 24,341,360 bytes) - main, 2026-12-30 08:01 EET
            case "brute":   return "Characters/Brute_raw";
            // raw Mixamo download, reassembled from main's two parts and md5-checked
            // (5cc66d39206dfc70e55be214dbce718e, 25,610,752 bytes) before it entered the tree
            case "archer":      return "Characters/Erika_Archer_raw";
            case "magicarcher": return "Characters/Nightshade_J_Friedrich";
            case "firemage":    return "Characters/Nightshade_J_Friedrich";
            // raw Mixamo download with three packed 2048 textures (main, 2026-12-30 07:59 EET); the
            // _Tpose copy is the stripped file Unity rejects
            case "hero":        return "Characters/Paladin_J_Nordstrom_raw";
            // Leonard is the light spy and Ninja the dark one (main, 2026-12-30 08:02 EET)
            // Echo's modelled spy (approved via main, 2026-12-30 09:15 EET): Leonard's face and rig,
            // hood, blue scarf at #2E3880 as Mat_Team_scarf_blue, dagger sheathed because the
            // shared clips have no weapon grip
            case "spy":         return "Characters/spy/spy_light_LOD0";
            // Echo's dark spy (approved via main, 2026-12-30 09:51 EET): the head mesh is gone, a
            // recessed void disc sits behind the hood rim and two ember eyes carry the read
            case "spy_dark":    return "Characters/spy_dark/spy_dark_LOD0";
            // the doctor is Chad (Kesho via main, 2026-12-30 08:01 EET): a human body of its own,
            // not the peasant every other worker wears. md5-checked on reassembly
            // (506e4ac0184d1af71a4278e2560ea341, 53,963,824 bytes).
            // the doctor is Echo's modelled body (Kesho via main, 2026-12-30 08:22 EET): 43 mixamorig
            // bones on the Peasant_Man skeleton, its own tabard material at #2E3880, no animation
            // baked - the shared clip set drives it. Chad stays in the tree as the dark fallback.
            case "medic":       return "Characters/doctor/doctor_light_LOD0";
            // the dark doctor (Echo, approved via main 2026-12-30 08:43 EET): its own body on a
            // 65-bone Maynard rig, red tabard and cuffs named Mat_Team_* so the tint leaves them
            case "medic_dark":  return "Characters/doctor/doctor_dark_LOD0";
            // Nightshade_Tpose is the stripped copy - 1.4 MB, no .meta, and it loads with zero
            // renderers exactly like the other _Tpose copies Unity rejects. Nightshade_J_Friedrich
            // is the raw download with its textures (16.1 MB, .meta present), so both mages wear
            // that (main's rule for every body: the raw Mixamo file, never the _Tpose copy).
            case "beast":       return "Models/wb_v1/Warrok_dark_beast";   // dark creature, 2026-12-29
            default: return null;
        }
    }
    // the heights the style shot judged them at, in metres
    public static float MixamoHeight(string role)
    {
        switch(role){
            case "worker":  return 1.65f;
            case "soldier": return 1.80f;
            case "paladin": return 1.95f;
            case "brute":   return 2.05f;   // Heraklios standing, not the horse (2026-12-29)
            case "knight":  return 1.90f;   // Knight_D_Pelegrini
            case "demon":   return 2.20f;   // Demon_T_Wiezzorek
            case "archer":      return 1.75f;
            case "magicarcher": return 1.80f;   // Nightshade now: the same body as the fire mage
            case "firemage":    return 1.80f;
            case "hero":        return 2.00f;
            case "spy":         return 1.60f;   // Leonard, the smallest human
            case "spy_dark":    return 1.72f;   // Ninja, hooded and a head taller
            case "worker_dark": return 2.05f;   // Brute, the same body the dark knight wears
            case "medic":       return 1.80f;
            // the two doctors are authored 2.04 m and 1.767 m; FitMixamo scales every body to this
            // number, so both sides stand the same height in game (main, 2026-12-30 08:43 EET)
            case "medic_dark":  return 1.80f;
            case "beast":       return 2.66f;   // measured on the pack in Idle; the soldier is 2.13 m
            default: return 1.80f;
        }
    }
    public static bool MixamoReady(string role)
    {
        if(string.IsNullOrEmpty(role)) return false;
        return Resources.Load<GameObject>(MixamoCharacter(role))!=null
            && Resources.Load<RuntimeAnimatorController>("Controllers/mx_"+MixamoCtrlRole(role))!=null;
    }
    static bool TryBounds(GameObject go,out Bounds b)
    {
        b=new Bounds(); bool has=false;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
            if(r==null||!r.enabled) continue;
            if(!has){ b=r.bounds; has=true; } else b.Encapsulate(r.bounds);
        }
        return has;
    }
    // A Mixamo character arrives at its own authored size and pivot height. Measured at spawn
    // and scaled to the role's target, then stood on the entity's ground point - the same way
    // the style-shot proof scaled them. targetHeight already carries the level growth.
    public static float FitMixamo(GameObject model,Transform owner,float targetHeight)
    {
        if(model==null||owner==null||targetHeight<=0.1f) return 1f;
        Bounds b;
        if(!TryBounds(model,out b)||b.size.y<0.01f) return 1f;
        float k=targetHeight/b.size.y;
        model.transform.localScale=Vector3.one*k;
        if(!TryBounds(model,out b)) return k;
        model.transform.localPosition+=new Vector3(0f,owner.position.y-b.min.y,0f);
        return k;
    }
    // Catapult v4 first, v2 second. The v4 package names its files per LOD, so the name carries
    // the _LOD0 suffix and AttachLods finds LOD1/LOD2 beside it; a build without cp_v4 falls back
    // to the two v2 folders rather than to a bare folder name that loads nothing.
    // The horse is two sets now (Echo, 2026-12-30): light in hr_v2/light, dark in hr_v2/dark.
    static string HorseModel(int civ)
    {
        return civ==1 ? "hr_v2/dark/arabian-horse-dark_LOD0" : "hr_v2/light/arabian-horse-light_LOD0";
    }
    public static string CatapultModel(int team)
    {
        if(Resources.Load<GameObject>("Models/cp_v4/catapult-v4_LOD0")!=null) return "cp_v4/catapult-v4_LOD0";
        return team==0?"ct_v2_blue/ct_v2":"ct_v2_red/ct_v2";
    }
    public static string UnitModel(string kind, int civ=0)
    {
        // the human units are motion-captured now (Kesho 2026-12-29); the kit model stays
        // whenever the character or its controller is missing from the build
        // the civ is the kingdom here: 1 is the dark side, and the hero body differs by kingdom
        string mxRole=MixamoRole(kind,civ);
        if(mxRole!=null&&MixamoReady(mxRole)) return MixamoCharacter(mxRole);
        // Light (civ 0) detailed units / Dark (civ 1) orc-goblin-undead-mage
        switch(kind){
            case "swordsman": return "light_swordsman";
            case "archer":    return "light_archer";
            case "knight":    return "dwarf_warsmith";
            case "firemage":  return "dark_mage";
            case "magicarcher": return "goblin_archer";
            case "shadowknight": return "orc_warrior";
            case "hero": return civ==1 ? "orc_hero" : "hero_king";
            case "worker": case "lumberjack": case "miner": case "hunter":
                return civ==1 ? "dark_worker" : "worker"; // v1.9 goblin worker
            case "octo": return "octo_warrior";
            case "spy": return "spy";
            // Arabian horse v2 with tack (Echo, 2026-12-30, delivered through main). Replaces v1
            // completely: the v1 single mesh is deleted, not left beside it, so the build cannot
            // ship two horses. Per-team sets, three LODs each, 26 skinned tack objects on the same
            // 53-bone skeleton, and Mat_Team_cloth is the one material that takes the team colour.
            // Arabian horse v1 (2026-12-29, Grab3D, CC0, Kesho approved). One horse for both
            // sides: the pack ships a horse only, so the game's own rider parts ride it
            // (CavalryHorse.cs), and the team tint is what makes the two sides read apart.
            // The old cavalry_blue/cavalry_dark files stay in Resources as the rider donors.
            case "cavalry": return HorseModel(0);
            case "medic": return civ==1?"medic_team_dark":"medic_team";
            // catapult v4 (2026-12-29, Muse, Kesho approved): one model with three LODs in the
            // package, shipped in BLUE team cloth with the Red pair beside it for the dark side
            // (measured: TeamBanner mean RGB 53,69,129 blue, TeamBannerRed 86,39,39 red). The v2
            // packages stay as the fallback, so a build that loses cp_v4 still has a catapult.
            case "catapult": return CatapultModel(0);
            case "darkcatapult": return CatapultModel(1);
            case "darkcavalry": return HorseModel(1);
            // dragon v4 (2026-12-29, Muse, Kesho approved): blue for the light civ, red for the
            // dark one, per-LOD files, front on the camera side like every other package
            // dragon v7 (Kesho approved, 2026-12-29): the light belly is the one change, and the
            // red zip arrived first. The dark dragon takes v7 as soon as it is in the build; the
            // light one stays on v4 until Muse ships the blue, rather than wearing the red model.
            case "dragon":
                // dragon v7, both colours from Muse (2026-12-29). Muse shipped the real blue model
                // with the same DragonArmature and the same three takes as the red, so the
                // recolour that stood in for it is gone.
                if(civ==0&&Resources.Load<GameObject>("Models/dr_v7/dragon-v7-blue_LOD0")!=null)
                    return "dr_v7/dragon-v7-blue_LOD0";
                if(Resources.Load<GameObject>("Models/dr_v7/dragon-v7-red_LOD0")!=null)
                    return "dr_v7/dragon-v7-red_LOD0";
                return civ==1 ? "dr_v4/dragon-v4-red_LOD0" : "dr_v4/dragon-v4-blue_LOD0";
            default: return "light_swordsman";
        }
    }
    // Adam: draw calls must not grow with the building count. Identical buildings
    // share their materials, so switching instancing on turns N copies into one
    // instanced draw per submesh. Idempotent and cheap.
    // A building's glow only reaches the screen when its material actually emits: the pipeline's
    // bloom (TKPost on the main camera) picks up anything brighter than 0.55, so a material named
    // for its emissive atlas is switched on here and its own map is bound to the emission slot.
    // Nothing else is touched, so no other model's look can drift.
    static bool emissiveLogged;
    public static void LightEmissive(GameObject go)
    {
        if(go==null) return;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
            if(r==null) continue;
            foreach(var m in r.sharedMaterials){
                if(m==null||m.name.IndexOf("Emissive",System.StringComparison.OrdinalIgnoreCase)<0) continue;
                if(m.HasProperty("_MainTex")&&m.mainTexture!=null&&m.HasProperty("_EmissionMap"))
                    m.SetTexture("_EmissionMap",m.mainTexture);
                m.EnableKeyword("_EMISSION");
                Color tint=m.HasProperty("_Color")?m.color:Color.white;
                m.SetColor("_EmissionColor",new Color(tint.r,tint.g,tint.b)*1.35f);
                if(!emissiveLogged){ emissiveLogged=true;
                    Debug.Log("[TKEMIS] emissive material switched on: "+m.name); }
            }
        }
    }
    public static void EnableInstancing(GameObject go)
    {
        LightEmissive(go);
        if(go==null) return;
        foreach(var r in go.GetComponentsInChildren<MeshRenderer>(true)){
            if(r==null) continue;
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++)
                if(mats[i]!=null) mats[i].enableInstancing=true;
        }
    }
    public static bool IsPivotModel(string name){
        return name.StartsWith("light_")||name.StartsWith("dark_")||name.StartsWith("dragon_")
            ||name=="dwarf_warsmith"||name=="hero_king"||name=="worker"
            ||name=="orc_warrior"||name=="orc_hero"||name=="goblin_archer"||name=="undead_swordsman"
            ||name.StartsWith("cavalry_")||name.StartsWith("medic_team")||name.StartsWith("catapult_")||name=="octo_warrior"||name=="soul_reaper"||name=="spy";
    }

    // ---- Trees v1 (pack trees-v1, Instinct 192409) ----
    // The pack ships three LOD files, each holding all three trees laid along X, so the loader
    // pulls one tree's parts out by name (Pine_*, Oak_*, Poplar_*) and builds a LODGroup from the
    // three files. Everything here is measured, not assumed: the pivot moves to the trunk's own
    // footprint, the lowest point of the tree sits on y=0, and the whole tree is fitted to the
    // height of the kit pine it replaces - that is the size the river clearance, the canopy fade
    // radius and the 85-tree budget were tuned against.
    static readonly Dictionary<string,GameObject> treeCache=new Dictionary<string,GameObject>();
    static readonly Dictionary<string,Material> treeMats=new Dictionary<string,Material>();
    public static string TreeKindFor(string name)
    {
        if(name=="pine_tree") return "Pine";
        if(name=="oak_tree") return "Oak";
        if(name=="poplar_tree") return "Poplar";
        return null;
    }
    static bool TreeBounds(GameObject go,out Bounds b)
    {
        b=new Bounds(); bool any=false;
        if(go==null) return false;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
            if(r==null) continue;
            if(!any){ b=r.bounds; any=true; } else b.Encapsulate(r.bounds);
        }
        return any;
    }
    static Material TreeBark(string kind)
    {
        string key="bark_"+kind;
        Material m;
        if(treeMats.TryGetValue(key,out m)) return m;
        m=SafeMaterial("Standard");
        m.name="tree_bark_"+kind.ToLowerInvariant();
        string albedo=kind=="Pine"?"tex_bark_albedo_pine":"tex_bark_albedo";
        var tex=Resources.Load<Texture2D>("Models/tv1/tex/"+albedo);
        if(tex==null) Debug.LogError("[TKTREE] bark albedo missing from the build: "+albedo);
        else { tex.wrapMode=TextureWrapMode.Repeat; m.mainTexture=tex; }
        var nrm=Resources.Load<Texture2D>("Models/tv1/tex/tex_bark_normal");
        if(nrm!=null&&m.HasProperty("_BumpMap")){
            nrm.wrapMode=TextureWrapMode.Repeat;
            m.SetTexture("_BumpMap",nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale",1.7f);
        }
        m.SetFloat("_Metallic",0f); m.SetFloat("_Glossiness",0.12f);
        m.color=Color.white;   // white: the albedo carries the colour, and DarkenVegetation tints on top
        treeMats[key]=m;
        return m;
    }
    static Material TreeLeaf(string kind,string layer)
    {
        string key="leaf_"+kind+"_"+layer;
        Material m;
        if(treeMats.TryGetValue(key,out m)) return m;
        m=SafeMaterial("Standard");
        string k=kind.ToLowerInvariant();
        m.name="tree_leaf_"+k+"_"+layer;
        var tex=Resources.Load<Texture2D>("Models/tv1/tex/tex_leaf_cluster_"+k+"_"+layer);
        if(tex==null) Debug.LogError("[TKTREE] leaf texture missing from the build: tex_leaf_cluster_"+k+"_"+layer);
        else m.mainTexture=tex;
        m.SetFloat("_Metallic",0f); m.SetFloat("_Glossiness",0.05f);
        m.color=Color.white;
        // The cards are alpha cut, and the pack builds every card as double-sided geometry (a
        // flipped back face), so backface culling cannot zero the canopy: the Standard shader
        // keeps its default cull and only needs the cutout.
        m.SetFloat("_Mode",1f);
        m.SetOverrideTag("RenderType","TransparentCutout");
        m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);
        m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.Zero);
        m.SetInt("_ZWrite",1);
        m.EnableKeyword("_ALPHATEST_ON");
        m.DisableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetFloat("_Cutoff",0.4f);
        m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        treeMats[key]=m;
        return m;
    }
    static void BindTreeMaterials(GameObject t,string kind)
    {
        int bound=0,unbound=0;
        foreach(var r in t.GetComponentsInChildren<MeshRenderer>(true)){
            if(r==null) continue;
            string n=r.name; Material m=null;
            if(n.Contains("Trunk")||n.Contains("Fork")||n.Contains("Branch")||n.Contains("Twig")) m=TreeBark(kind);
            else if(n.Contains("Canopy_Inner")) m=TreeLeaf(kind,"inner");
            else if(n.Contains("Canopy_Mid")) m=TreeLeaf(kind,"mid");
            else if(n.Contains("Canopy_Outer")) m=TreeLeaf(kind,"outer");
            if(m==null){ unbound++; continue; }
            r.sharedMaterials=new Material[]{m}; bound++;
        }
        if(!treeMats.ContainsKey("bind_"+kind)){
            treeMats["bind_"+kind]=null;
            Debug.Log("[TKTREE] bind "+kind+": meshes="+bound+" unbound="+unbound+
                      " bark="+TreeBark(kind).name+" leaf=inner/mid/outer");
        }
    }
    static GameObject ExtractTree(GameObject src,string kind)
    {
        var inst=Object.Instantiate(src);
        var root=new GameObject("tree_"+kind.ToLowerInvariant());
        var parts=new List<Transform>();
        foreach(var tr in inst.GetComponentsInChildren<Transform>(true)){
            if(tr==inst.transform) continue;
            if(tr.name.StartsWith(kind+"_")) parts.Add(tr);
        }
        if(parts.Count==0){ Object.Destroy(inst); Object.Destroy(root); return null; }
        foreach(var tr in parts.ToArray()){
            bool nested=false; var p=tr.parent;
            while(p!=null&&p!=inst.transform){ if(parts.Contains(p)){ nested=true; break; } p=p.parent; }
            if(nested) continue;                       // its parent already carries it
            tr.SetParent(root.transform,true);         // keep the world placement while measuring
        }
        Bounds b;
        if(!TreeBounds(root,out b)){ Object.Destroy(inst); Object.Destroy(root); return null; }
        float cx=b.center.x, cz=b.center.z;
        foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
            if(r==null) continue;
            if(r.name.IndexOf("Trunk",System.StringComparison.OrdinalIgnoreCase)>=0){
                cx=r.bounds.center.x; cz=r.bounds.center.z; break;
            }
        }
        Vector3 shift=new Vector3(-cx,-b.min.y,-cz);   // trunk under the pivot, base on the ground
        foreach(Transform ch in root.transform) ch.position+=shift;
        Object.Destroy(inst);
        return root;
    }
    public static GameObject TreePrefab(string kind)
    {
        GameObject cached;
        if(treeCache.TryGetValue(kind,out cached)) return cached;
        var root=new GameObject("tree_"+kind.ToLowerInvariant());
        var levels=new List<Renderer[]>();
        string tris="";
        float packH=0f,packW=0f;
        for(int i=0;i<3;i++){
            var src=Resources.Load<GameObject>("Models/tv1/trees-v1_LOD"+i);
            if(src==null){
                Debug.LogError("[TKTREE] "+kind+": Models/tv1/trees-v1_LOD"+i+" is not in the build - the kit tree stays");
                Object.Destroy(root); return null;
            }
            var t=ExtractTree(src,kind);
            if(t==null){
                Debug.LogError("[TKTREE] "+kind+": no '"+kind+"_*' parts in trees-v1_LOD"+i+" - the kit tree stays");
                Object.Destroy(root); return null;
            }
            BindTreeMaterials(t,kind);
            if(i==0){ Bounds b; if(TreeBounds(t,out b)){ packH=b.size.y; packW=Mathf.Max(b.size.x,b.size.z); } }
            int n=0;
            foreach(var mf in t.GetComponentsInChildren<MeshFilter>(true))
                if(mf!=null&&mf.sharedMesh!=null) n+=mf.sharedMesh.triangles.Length/3;
            tris+=(i==0?"":"/")+n;
            t.transform.SetParent(root.transform,false);
            levels.Add(t.GetComponentsInChildren<Renderer>(true));
        }
        float fit=1f,kitH=0f,kitW=0f;
        var kit=Resources.Load<GameObject>("Models/pine_tree");
        if(kit!=null){
            var ki=Object.Instantiate(kit); Bounds kb;
            if(TreeBounds(ki,out kb)){ kitH=kb.size.y; kitW=Mathf.Max(kb.size.x,kb.size.z); }
            Object.Destroy(ki);
            if(kitH>0.1f&&packH>0.1f) fit=kitH/packH;
        } else Debug.LogError("[TKTREE] kit pine_tree is not in the build, the pack trees keep their own height "+packH.ToString("F2")+" m");
        if(fit!=1f) foreach(Transform ch in root.transform) ch.localScale=ch.localScale*fit;
        var lg=root.AddComponent<LODGroup>();
        float t0,t1; LodThresholds("tree",out t0,out t1);
        var lods=new LOD[levels.Count];
        for(int i=0;i<levels.Count;i++) lods[i]=new LOD(i==0?t0:i==1?t1:0.06f,levels[i]);
        lg.SetLODs(lods); lg.RecalculateBounds();
        string lv="";
        for(int i=0;i<levels.Count;i++) lv+=" lod"+i+"="+levels[i].Length;
        Debug.Log("[TKTREE] "+kind+" lods="+levels.Count+lv+" tris="+tris+
                  " packHeight="+packH.ToString("F2")+" kitHeight="+kitH.ToString("F2")+
                  " fit="+fit.ToString("F3")+" finalHeight="+(packH*fit).ToString("F2")+
                  " packWidth="+packW.ToString("F2")+" kitWidth="+kitW.ToString("F2")+
                  " thr="+t0.ToString("F2")+"/"+t1.ToString("F2"));
        treeCache[kind]=root;
        return root;
    }

    // ---- Rock approved v1 (pack rock-approved-v1, Instinct 192414) ----
    // One hero rock with base shards, three LOD files (shards in LOD0/1 only, LOD2 is the hero
    // alone). The pack's rock is about 4.35 m tall at scale 1, while every rock on this map is
    // placed at 0.45-0.95 of the model it replaces, so the wrapper is fitted to the old rock's own
    // height: positions, obstacle radii and the camera's rock fade keep the size they were tuned
    // for, and the instance name the rest of the code keys on stays "rock_detailed_a".
    static GameObject rockCache;
    static bool rockTried;
    static Material rockMat;
    public static string RockSourceFor(string name)
    {
        if(name=="rock_detailed_a"||name=="rock_detailed_b") return "rk_v1/rock-approved_LOD0";
        return null;
    }
    static Material RockMaterial()
    {
        if(rockMat!=null) return rockMat;
        var m=SafeMaterial("Standard");
        m.name="rock_approved";
        var tex=Resources.Load<Texture2D>("Models/rk_v1/tex/tex_rock_albedo");
        if(tex==null) Debug.LogError("[TKROCK] albedo missing from the build: Models/rk_v1/tex/tex_rock_albedo");
        else { tex.wrapMode=TextureWrapMode.Repeat; m.mainTexture=tex; }
        var nrm=Resources.Load<Texture2D>("Models/rk_v1/tex/tex_rock_normal");
        if(nrm!=null&&m.HasProperty("_BumpMap")){
            nrm.wrapMode=TextureWrapMode.Repeat;
            m.SetTexture("_BumpMap",nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale",1.7f);
        }
        m.SetFloat("_Metallic",0f); m.SetFloat("_Glossiness",0.04f); // roughness 0.96: no gloss
        m.color=Color.white;
        rockMat=m;
        return m;
    }
    public static GameObject RockPrefab(string name)
    {
        if(rockTried) return rockCache;
        rockTried=true;
        var root=new GameObject("rock_detailed_a");
        var levels=new List<Renderer[]>();
        float packH=0f;
        string tris="";
        for(int i=0;i<3;i++){
            var src=Resources.Load<GameObject>("Models/rk_v1/rock-approved_LOD"+i);
            if(src==null){
                Debug.LogError("[TKROCK] Models/rk_v1/rock-approved_LOD"+i+" is not in the build - the old rock_detailed models stay");
                Object.Destroy(root); rockCache=null; return null;
            }
            var inst=Object.Instantiate(src);
            inst.transform.SetParent(root.transform,false);
            foreach(var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                if(r!=null) r.sharedMaterials=new Material[]{RockMaterial()};
            if(i==0){ Bounds b; if(TreeBounds(inst,out b)) packH=b.size.y; }
            int n=0;
            foreach(var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                if(mf!=null&&mf.sharedMesh!=null) n+=mf.sharedMesh.triangles.Length/3;
            tris+=(i==0?"":"/")+n;
            levels.Add(inst.GetComponentsInChildren<Renderer>(true));
        }
        float fit=1f,oldH=0f,oldW=0f;
        var old=Resources.Load<GameObject>("Models/rock_detailed_a");
        if(old!=null){
            var oi=Object.Instantiate(old); Bounds ob;
            if(TreeBounds(oi,out ob)){ oldH=ob.size.y; oldW=Mathf.Max(ob.size.x,ob.size.z); }
            Object.Destroy(oi);
            if(oldH>0.05f&&packH>0.05f) fit=oldH/packH;
        } else Debug.LogError("[TKROCK] rock_detailed_a is not in the build, the pack rock keeps its own height "+packH.ToString("F2")+" m");
        if(fit!=1f) foreach(Transform ch in root.transform) ch.localScale=ch.localScale*fit;
        var lg=root.AddComponent<LODGroup>();
        float t0,t1; LodThresholds("rock",out t0,out t1);
        var lods=new LOD[levels.Count];
        for(int i=0;i<levels.Count;i++) lods[i]=new LOD(i==0?t0:i==1?t1:0.06f,levels[i]);
        lg.SetLODs(lods); lg.RecalculateBounds();
        string lv="";
        for(int i=0;i<levels.Count;i++) lv+=" lod"+i+"="+levels[i].Length;
        Debug.Log("[TKROCK] rock-approved-v1 lods="+levels.Count+lv+" tris="+tris+
                  " packHeight="+packH.ToString("F2")+" oldHeight="+oldH.ToString("F2")+
                  " fit="+fit.ToString("F3")+" finalHeight="+(packH*fit).ToString("F2")+
                  " oldWidth="+oldW.ToString("F2")+" thr="+t0.ToString("F2")+"/"+t1.ToString("F2"));
        rockCache=root;
        return rockCache;
    }
}


// Instinct 188980: the sawmill/forge worker numbers live in ONE place.
// They changed several times and were written in two code spots plus the
// catalogue text, which is how the catalogue drifted from the code. Now
// Battle.UpdateEconomy and the bld.sawmill/bld.forge descriptions both
// read these constants: if Adam rules different numbers, change the three
// lines below and code + catalogue move together. Current rule (188714,
// confirmed 188980): 2 at level 1, +1 per building level, max 6 each.
public static class ResourceWorkerRule
{
    public const int BaseWorkers=2;     // workers at building level 1
    public const int WorkersPerLevel=1; // added per extra building level
    public const int MaxWorkers=6;      // cap per sawmill / per forge
    public static int WorkersForLevel(int level){
        int lvl=level<1?1:(level>3?3:level);
        int n=BaseWorkers+(lvl-1)*WorkersPerLevel;
        return n>MaxWorkers?MaxWorkers:n;
    }
    // catalogue Arabic text uses Arabic-Indic digits; derive them too
    public static string Ar(int n){
        string s=n.ToString(), r="";
        foreach(char c in s) r+=(c>='0'&&c<='9')?"٠١٢٣٤٥٦٧٨٩"[c-'0']:c;
        return r;
    }
}

// ==================== localization core (v3.7) ====================
// One table, two languages, every player-facing string addressed by key.
//
// Rules this enforces, from Muse:
//  - A key with no value in the ACTIVE language never falls back to the other
//    language. It returns the key itself, so it is visible on screen, and it
//    logs once with the key and the language. A mixed screen cannot ship quietly.
//  - Concatenated text becomes a template with slots, never joined words, because
//    word order differs between Arabic and English.
//  - Direction and alignment flip with the language; layout does not.
//  - Numbers, costs and timers are formatted by the caller and passed in as
//    slots, so they never flip.
public static class Loc
{
    public const string Ar="ar", En="en";
    static string lang=Ar;
    // -lang ar|en from the launch command line: a build's language is then decided by how it is
    // launched, not by the phone's locale and not by whatever a previous run saved.
    static string forced;
    static readonly System.Collections.Generic.Dictionary<string,string[]> table=
        new System.Collections.Generic.Dictionary<string,string[]>();
    static readonly System.Collections.Generic.HashSet<string> logged=
        new System.Collections.Generic.HashSet<string>();
    static bool ready;

    public static string Lang{ get{ Ensure(); return lang; } }
    public static void ForceLang(string l){ if(l==Ar||l==En) forced=l; }
    public static bool Rtl{ get{ return Lang==Ar; } }
    public static int MissingCount{ get{ return logged.Count; } }
    // Instinct 189457 + 189507: no ':' or '!' in either language.
    // Instinct 189711: no em dash in an Arabic sentence either; a label
    // splits from its value by a space, clauses by '،' or '.'. The lone
    // '—' of bld.none is a value, not a separator, and stays.
    // A banner is big and coloured, the mark adds nothing the type
    // does not say, and no separate glyph stands in for it anywhere.
    // Labels split from values by a space only (two colours where
    // label and value are separate labels; one string cannot carry
    // them through the Arabic shaper). '•' is a list mark and stays
    // between list items, never between a name and its value.
    // Meaning punctuation stays: '?'/'؟' and a sentence-final '.'.
    // Proof31 asserts this list stays empty.
    // Exemptions from the punctuation lint, each with the reason it is exempt (main, 2026-12-31
    // 16:28 EET: "where the lint and approved copy conflict, the copy wins and the lint gets an
    // exemption with a reason next to it. If it starts growing, that means the rule is wrong, not
    // the copy."). Keep it short enough to read at a glance.
    static readonly System.Collections.Generic.Dictionary<string,string> punctExempt=
        new System.Collections.Generic.Dictionary<string,string>{
            // The in-match HUD banner. Kesho approved the HUD as it is, and the em dash there is
            // doing real work - a statement, then the fix. Rewording approved copy to satisfy a
            // lint of our own is the tail wagging the dog.
            {"bld.sealed","approved HUD banner, signed off as it is; the em dash separates the statement from the fix"},
        };
    public static int PunctExemptCount{ get{ return punctExempt.Count; } }
    public static string PunctOffenders(){
        Ensure();
        string bad="";
        foreach(var kv in table){
            if(punctExempt.ContainsKey(kv.Key)) continue;
            foreach(string s in kv.Value){
                if(s!=null && (s.IndexOf(':')>=0 || s.IndexOf('!')>=0
                    || (s==kv.Value[0] && s!="—" && s.IndexOf('—')>=0))){
                    bad+=(bad.Length>0?",":"")+kv.Key;
                    break;
                }
            }
        }
        return bad;
    }

    // Instinct 189757: the proof line must carry how many keys were
    // actually scanned, not just the word for zero offenders.
    public static int PunctKeysChecked(){
        Ensure();
        return table.Count;
    }

    // Instinct 189760: every table string, both languages, keyed, so the
    // proof can check each character against the TK cmap. A symbol that
    // is not in TK draws as a square in the player's face, so the table
    // itself is scanned, not only the labels alive at capture time.
    public static System.Collections.Generic.List<string> EveryKeyedString(){
        Ensure();
        var all=new System.Collections.Generic.List<string>();
        foreach(var kv in table)
            foreach(string s in kv.Value)
                if(s!=null) all.Add(kv.Key+"\u0001"+s);
        return all;
    }

    static void Ensure(){
        if(ready) return;
        ready=true;
        if(forced!=null) lang=forced; // -lang on the command line wins over pref and device
        else {
            string saved=PlayerPrefs.GetString("lang","");
            if(saved==Ar||saved==En) lang=saved;
            else lang=Application.systemLanguage==SystemLanguage.Arabic?Ar:En; // device default
        }
        Add("ui.build","بناء","Build");
        Add("ui.upgrade","تطوير","Upgrade");
        Add("ui.cancel","إلغاء","Cancel");
        Add("ui.close","اقفل","Close");
        Add("ui.max_level","أقصى مستوى","Max level");
        Add("ui.under_construction","تحت الإنشاء","Under construction");
        Add("ui.seconds","{0}","{0}"); // {0} is a Loc.Seconds phrase
        Add("ui.unit_sec","ث","s"); // Instinct, 25 Dec: a bare rate unit for the HUD build cards. ui.seconds takes a Loc.Seconds phrase and bld.time is "{0} ث", and neither can give a bare "s" or "ث".
        Add("ui.gold","{0} ذهب","{0} gold");
        Add("ui.water_cap","سعة الماء {0} • التدفق {1}/ث","Water {0} • Flow {1}/s");
        Add("ui.language","اللغة","Language");
        Add("tab.soldiers","جنود","Soldiers");
        Add("tab.defense","دفاع","Defence");
        Add("tab.economy","اقتصاد","Economy");
        Add("tab.magic","خوارق","Magic");
        Add("b.barracks","جنود","Barracks");
        Add("b.archery","رماية","Archery");
        Add("b.knighthall","فرسان","Knight Hall");
        Add("b.forge","حدادة","Forge");
        Add("b.archertower","برج","Tower");
        Add("b.hospital","مستشفى","Hospital");
        Add("b.port","ميناء","Port");
        Add("b.farm","مزرعة","Farm");
        Add("b.elixirstore","مخزن إكسير","Elixir Store");
        Add("b.elixirmine","منجم إكسير","Elixir Mine");
        Add("b.meatstore","مخزن لحم","Meat Store");
        Add("b.waterworks","ماء","Water");
        Add("b.wall","سور","Wall"); // Instinct 186539: wall piece is player-buildable (defense tab), drag places a row
        Add("b.gate","بوابة","Gate"); // Instinct 188310: gate card beside the wall piece in the build menu
        // v3.9 result screen
        Add("res.win","انتصار","Victory");
        Add("res.lose","هزيمة","Defeat");
        Add("res.draw","تعادل","Draw");

        // v3.8 training and forge panels
        Add("tr.title","تدريب الجنود","Train soldiers");
        Add("tr.title_for","تدريب الجنود {0}","Train soldiers — {0}");
        Add("tr.hint","اختر الجندي وحرّك السلايدر لعدد الجنود، التكلفة والوقت بيتحسبوا على طول","Pick a soldier and move the slider for the count — cost and time update as you go");
        Add("tr.stats","صحة {0} • ضرر {1} • سرعة {2}","HP {0} • damage {1} • speed {2}");
        Add("tr.info.battalion","العدد {0} جندي\nالتكلفة {1} إكسير • الوقت {2} ث","Count {0} soldiers\ncost {1} elixir • time {2}s");
        Add("tr.info.single","منجنيق واحد\nالتكلفة {0} إكسير • الوقت {1} ث","One catapult\ncost {0} elixir • time {1}s");
        Add("tr.train_n","درّب العدد ده","Train this many");
        Add("tr.queued","بيتدرب {0} {1}، في الطابور","Training {0} {1}. In the queue.");
        Add("tr.no_res","إكسير أو إمداد مش كفاية","Not enough elixir or supply");
        Add("tr.whole","كتيبة كاملة 30","Full battalion 30");
        Add("tr.whole_queued","كتيبة كاملة بتتدرب، 30 جندي","A full battalion is training — 30 soldiers");
        Add("tr.whole_no_res","إكسير أو إمداد مش كفاية للكتيبة الكاملة","Not enough elixir or supply for a full battalion");
        Add("fg.title","الحدادة، تطويرات الجيش","Forge — army upgrades");
        Add("fg.armor","الدروع","Armour");
        Add("fg.armor.d","صحة الجنود +12% كل مستوى","Soldier HP +12% per level");
        Add("fg.sword","السيوف","Swords");
        Add("fg.sword.d","ضرر المشاة +12% كل مستوى","Infantry damage +12% per level");
        Add("fg.bow","الأقواس","Bows");
        Add("fg.bow.d","ضرر الرماة +12% كل مستوى","Archer damage +12% per level");
        Add("fg.shield","الدروع الواقية","Shields");
        Add("fg.shield.d","صحة إضافية +8% كل مستوى","Extra HP +8% per level");
        Add("fg.level","المستوى {0} من 3","Level {0} of 3");
        Add("fg.up","طوّر {0} إكسير + 30 حديد","Upgrade {0} elixir + 30 iron");
        Add("fg.need","محتاج إكسير وحديد أكتر","Needs more elixir and iron");

        // v3.8 selection panel + building full names
        Add("bn.king","قاعة المدينة","Town Hall");
        Add("bn.barracks","الثكنة","Barracks");
        Add("bn.archery","ميدان الرماية","Archery Range");
        Add("bn.knighthall","قاعة الفرسان","Knight Hall");
        Add("bn.hospital","المستشفى","Hospital");
        Add("bn.farm","مزرعة الإمداد","Supply Farm");
        Add("bn.archertower","برج الرماية","Archer Tower");
        Add("bn.dragonroost","مبنى الخوارق","Magic Roost");
        Add("bn.port","الميناء الحربي","War Port");
        Add("bn.elixirstore","مخزن الإكسير","Elixir Store");
        Add("bn.elixirmine","منجم الإكسير","Elixir Mine");
        Add("bn.meatstore","مخزن اللحمة","Meat Store");
        Add("bn.hunterhut","كوخ الصيادين","Hunters' Hut");
        Add("bn.sawmill","منشرة الخشب","Sawmill");
        Add("bn.waterworks","محطة الماء","Water Works");
        Add("bn.fishery","مبنى صيادين السمك","Fishery");
        Add("bn.cookhouse","المطبخ","Cookhouse");
        Add("bn.forge","الحدادة","Forge");
        Add("bn.wall","سور حجري","Stone Wall");
Add("bn.ship_launch","سفينة حربية أبحرت","A warship has set sail");
Add("bn.dragon","التنين وصل","The dragon has arrived");
Add("bn.octo","المحارب الأخطبوطي وصل","The octopus warrior has arrived");
Add("bn.reaper","حاصد الأرواح وصل","The soul reaper has arrived");
Add("bn.spy_killed_ours","لقد قتلنا جاسوساً داخل أسوار المدينة","We killed a spy inside the city walls");
Add("bn.spy_killed_theirs","انكشف جاسوسك وقتلوه داخل أسوار المدينة","Your spy was found and killed inside the city walls");
Add("bn.spy_stole","الجاسوس سرق قلب الكريستال، ارجع بيه","The spy stole the crystal heart — bring it back");
Add("bn.heart_home","وصل قلب الكريستال، درّب المحارب الأخطبوطي من مبنى الخوارق","The crystal heart is home — train the octopus warrior from the dragon roost");
        // Kesho via main, 2026-12-30 20:34 EET: five octopi is the sink, so the sixth heart has
        // nowhere to go and the player is told rather than left wondering why the counter stopped.
        Add("bn.heart_full","القلوب كاملة، الجاسوس رجع من غير قلب","Hearts are full, the spy came back with nothing");
Add("bn.chest_ours","فتحت الصندوق +{0} إكسير +{1} خشب","You opened the chest +{0} elixir +{1} wood");
Add("bn.chest_theirs","العدو فتح صندوق الكنز","The enemy opened the treasure chest");
Add("bn.middle_pile","الصراع على كومة الوسط العملاقة","The fight for the giant middle pile");
Add("bn.wood_tick","+{0} خشب","+{0} wood");
Add("bn.iron_tick","+{0} حديد +{1} إكسير","+{0} iron +{1} elixir");
Add("bn.bow_tier","أقواس معدنية، رماتك أقوى","Metal bows — your archers are stronger");
Add("bn.armor_tier","درع حديدي مستوى {0}، فرسانك أصلب","Iron armour level {0} — your knights are tougher");
Add("bn.castle_tier","القلعة بقت مستوى {0}، طعام وإنتاج أكبر","The castle is level {0} — more food and more output");
Add("bn.phase2","المرحلة الثانية، حرب شاملة، إنتاج أكبر وكتائب أكبر","Phase two — total war — more output and bigger battalions");
Add("bn.phase3","المرحلة الأخيرة، الملحمة، غضب الملك","The final phase — the saga — the king's wrath");
Add("bn.well_ours","استوليت على بئر مانا +مانا","You took the mana well +mana");
Add("bn.well_theirs","العدو استولى على بئر مانا","The enemy took the mana well");
Add("bn.golden_deer","غزال ذهبي ظهر، اللي يصيده يكسب {0} أضعاف","A golden deer appeared — whoever hunts it earns {0} times as much.");
Add("bn.magic_storm","عاصفة سحرية، ضرر حضارة السحر زاد","A magic storm — the magic civilization's damage is up");
Add("bn.king_exposed_ours","انكشف الملك، اقضي عليه واكسب","The king is exposed — finish him and win");
Add("bn.king_exposed_theirs","انكشف ملكك، احميه","Your king is exposed — protect him");
Add("bn.battalion_cap","الكتائب كملت {0}، دي السعة القصوى","Battalions are at {0}. That is the maximum.");
Add("bn.supply_full","الإمداد ممتلئ، ابن مزرعة","Supply is full — build a farm");
Add("bn.overtime","وقت إضافي، أول برج يكسب","Overtime — the first tower wins");
Add("bn.battalion_ready","{0} جاهزة، كتيبة {1} جندي","{0} ready. Battalion of {1} soldiers.");
Add("bn.army_hungry","جيشك جعان، ابنِ مطبخ واصطاد سمك ولحمة عشان الوجبات","Your army is hungry — build a cookhouse and hunt fish and meat for meals");
Add("bn.armor_up","الدروع اتطورت لمستوى {0}، جنودك أصلب","Armour upgraded to level {0} — your soldiers are tougher");
Add("bn.sword_up","السيوف اتطورت لمستوى {0}، ضرر أعلى","Swords upgraded to level {0} — more damage");
Add("bn.bow_up","الأقواس اتطورت لمستوى {0}، رماة أقوى","Bows upgraded to level {0} — stronger archers");
Add("bn.shield_up","الدروع الواقية اتطورت لمستوى {0}","Shields upgraded to level {0}");
Add("bn.garrison_up","الرماة طلعوا البرج، الحامية {0}، مدى البرج {1} أضعاف الرامي","The archers climbed the tower — garrison {0} — the tower reaches {1} times as far as an archer.");
Add("bn.garrison_out","الرماة نزلوا من البرج ({0})","The archers came down from the tower ({0})");
Add("bn.wounded_down","جندي جريح وقع، النقالة في الطريق، {0} قبل ما يموت","A soldier is down — a stretcher is on the way — {0} before he dies."); // {0} is a Loc.Seconds phrase
Add("bn.king_fell_ours","سقطت قاعة العدو، انتصار","The enemy hall has fallen — victory");
Add("bn.king_fell_theirs","سقطت قاعتك، هزيمة","Your hall has fallen — defeat");
Add("bn.tower_down_ours","دمرت برج +تاج","You destroyed a tower +crown");
Add("bn.tower_down_theirs","سقط برجك","Your tower has fallen");
Add("bn.train_bldg_ours","دمرت مبنى تدريب العدو","You destroyed an enemy training building");
Add("bn.train_bldg_theirs","خسرت مبنى تدريب","You lost a training building");
Add("bn.wave","موجة عدو جاية","An enemy wave is coming");
Add("bn.flank","فرسان العدو بيلفوا من الكوبري التاني","Enemy cavalry are swinging round the other bridge");
Add("bn.bleed_out","جندي مات من النزيف قبل ما النقالة توصله","A soldier bled out before the stretcher reached him");
Add("bn.healed","جندي اتعالج وخرج من المستشفى ورجع لكتيبته","A soldier was healed, left the hospital and rejoined his battalion");
Add("bn.in_bed","الجريح وصل المستشفى وبيتعالج على السرير","The wounded man reached the hospital and is being treated in a bed");
Add("bn.beds_full","أسِرّة المستشفى مليانة، طوّر المستشفى","The hospital beds are full — upgrade the hospital");
Add("bn.stretcher","النقالة شالت الجريح وفي الطريق للمستشفى","The stretcher picked up the wounded man and is on its way to the hospital");
Add("bn.channel_done","القناة وصلت للنهر، الماء بيتملى في الخزان","The channel reached the river — the tank is filling");
Add("bn.fish_tick","+{0} سمك","+{0} fish");
Add("bn.meal_tick","+{0} وجبة","+{0} meals");
Add("bn.hunters_attacked","بيهجموا على الصيادين بتوعك","They are attacking your hunters");
Add("bn.king_attacked","الملك تحت الهجوم","The king is under attack");
Add("bn.bldg_attacked","مبنى تحت الهجوم","A building is under attack");
        Add("ui.army_total","الكل {0}","All {0}");
        Add("ui.hero","البطل","Hero");
        Add("ui.hero_cd","البطل {0}","Hero {0}");
        Add("ui.hero_ready","قدرة البطل","Hero power");
        Add("ui.select_all","اختيار الكل","Select all"); // the accessible name of "ArmyAll", which is still the select-all action even though its visible label now shows supply.
        // HUD and the army bar
        Add("hud.map","الخريطة","Map");
        Add("hud.army","الجيش","Army");
        Add("hud.trophy","كأس","Cup");
        Add("hud.battalions","الكتائب {0}/{1}","Battalions {0}/{1}");
        Add("hud.army_all","الكل","All"); // final side bar (Instinct 189585, drawn over the top bar Adam wants; not in the next compile)
        Add("hud.army_select_all","كل الكتائب {0}","All battalions {0}");
        Add("hud.army_empty","لسه مفيش كتائب","No battalions yet");
        Add("hud.workers","عمال {0}","Workers {0}"); // Instinct 189760: a word over the building, never a unicode symbol TK cannot draw
        Add("hud.mine_rate","إكسير {0}/{1}","Elixir {0}/{1}"); // 189760: {1} is ui.unit_sec, same rate the pick symbol used to announce
        Add("hud.garrison","حامية {0}/{1}","Garrison {0}/{1}"); // 189760: word, not the arrow symbol
        Add("hud.supply","الإمداد","Supply"); // header word of the top-bar supply cell (Instinct 187464: Used/Cap + small +N reserved). Was orphaned until that cell landed; same token as bn.supply_full so it cannot drift.
        Add("hud.subset_title","حرّك جزء من الكتيبة","Move part of the battalion");
        Add("hud.subset_hint","اختر دول، بعدين المس مكان التحرك","Pick these, then tap where they should move");
        // civilization select screen
        Add("civ.how1","دمر قاعة مدينة العدو","Destroy the enemy town hall");
        Add("civ.mode_short","الوضع ماتش سريع 3 دقائق","Mode fast match, 3 minutes");
        Add("civ.mode_long","الوضع حرب ملحمية 30 دقيقة","Mode epic war, 30 minutes");
        Add("civ.xp","خبرة {0} / {1}","XP {0} of {1}");
        Add("civ.xp_cards","خبرة {0} / {1}  •  بطاقات فارس {2}","XP {0} of {1} • knight cards {2}");
        Add("civ.xp_pieces","خبرة {0} / {1}  •  قطع الفارس {2}","XP {0} of {1} • knight pieces {2}");
        Add("civ.card_stats","HP {0} • ضرر {1}\nقوي ضد {2} • ضعيف ضد {3}","HP {0} • damage {1}\nStrong vs {2} • Weak vs {3}");
        Add("civ.level","مستوى {0}","Level {0}");
        Add("civ.max_level","أقصى مستوى","Max level");
        Add("civ.upgrade_cost","طور {0}","Upgrade {0}");
        Add("civ.king_stats","الهدف الأخير محمي لحد ما أبراجك تقع\nHP {0} • ضربة النادي {1}\nقوي ضد {2} • ضعيف ضد {3}","The final target — protected until your towers fall\nHP {0} • mace strike {1}\nStrong vs {2} • Weak vs {3}");
        Add("civ.upgrade_king","طور الملك {0}","Upgrade the king {0}");
        // group 2: login, loading, pause, unlock, placeholders
        Add("login.hint","سجل دخولك عشان تحفظ تقدمك وفصيلك","Sign in to keep your progress and your faction");
        Add("login.name_label","اسم القائد","Commander name");
        Add("login.name_ph","اكتب اسمك","Type your name");
        Add("login.google","تسجيل الدخول بجوجل","Sign in with Google");
        Add("login.guest","العب كضيف","Play as a guest");
        Add("login.saved_local","حسابك وفصيلك بيتحفظوا على جهازك","Your account and faction are saved on this device");
        Add("load.tagline","النور ضد الظلام .. ابنِ قلعتك ودمّر قاعة مدينة العدو","Light against dark. Build your castle and destroy the enemy town hall.");
        Add("load.dark","الظلام","Dark");
        Add("load.light","النور","Light");
        Add("load.preparing","بنجهز المملكة","Preparing the kingdom");
        Add("load.tip2","بنبني القلاع والأسوار","Building the castles and walls");
        Add("load.tip3","بنجهز السفن الحربية","Getting the warships ready");
        Add("load.tip4","التنانين بتستعد","The dragons are getting ready");
        Add("load.tip5","جاهز للمعركة","Ready for battle");
        Add("civ.title","اختر فصيلك","Pick your faction");
        Add("civ.subtitle","ابنِ قاعدتك، اجمع الإكسير والخشب، ودمّر قاعدة العدو","Build your base, gather elixir and wood, and destroy the enemy base");
        Add("unlock.title","جندي جديد","New soldier");
        Add("unlock.body","{0}\n{1}\nقوي ضد {2}\nضعيف ضد {3}","{0}\n{1}\nstrong vs {2}\nweak vs {3}");
        Add("ui.back_home","ارجع للرئيسية","Back to home");
        Add("ui.pause","إيقاف مؤقت","Paused");
        Add("ui.resume","استئناف","Resume");
        Add("ui.restart","إعادة المعركة","Restart the battle");
        Add("ui.home","الرئيسية","Home");
        Add("credits.title","الكريدتس","Credits");
        Add("upd.title","فيه تحديث للعبة","Update available");
        Add("upd.now","حدّث دلوقتي","Update now");
        Add("upd.later","بعدين","Later");
        Add("credits.sound","أصوات مرخصة CC BY 3.0","Sounds licensed CC BY 3.0");
        Add("shop.title","المتجر","Shop");
        Add("shop.body","صناديق وذهب وجواهر قريباً\nالعب واكسب الكؤوس دلوقتي","Chests, gold and gems soon\nPlay and win cups now");
        Add("shop.box","صندوق قطع","Pieces box");
        Add("shop.box_owned","عندك {0} قطعة من {1}","You have {0} pieces for {1}");
        Add("shop.box_price","{0} ذهب مقابل {1} قطع","{0} gold for {1} pieces");
        Add("shop.box_buy","اشتري الصندوق","Buy the box");
        Add("shop.box_bought","+{0} قطعة {1}","+{0} {1} pieces");
        Add("shop.scroll","لفافة","Scroll");
        Add("shop.owned","عندك {0}","You own {0}");
        Add("shop.split","المجاني النهاردة {0} • المخزون {1}","Free today {0} • In stock {1}");
        Add("shop.coins","معاك {0} ذهب","You have {0} gold");
        Add("shop.price","{0} ذهب","{0} gold");
        Add("shop.buy","اشتري","Buy");
        Add("shop.bought","لفافة اتضافت، عندك {0}","Scroll bought. You now own {0}");
        Add("shop.no_coins","ذهب مش كفاية، محتاج {0}","Not enough gold. You need {0}");
        Add("clan.title","الكلان","Clan");
        Add("clan.body","انضم لكلان واتبرع بالبطاقات\nقريباً في التحديث الجاي","Join a clan and donate cards\nComing in the next update");
        // group 1a: campaign screen, buildings list, building detail
        Add("campaign.title","الحملة، حرب النور والظلام","The campaign — the war of light and dark");
        Add("campaign.done","تمت","Done");
        Add("campaign.play","العب الآن","Play now");
        Add("campaign.locked","مقفلة","Locked");
        Add("ui.back","رجوع","Back");
        Add("ui.details","التفاصيل","Details");
        Add("ui.improve","تحسين","Improve");
        Add("bld.title","المباني","Buildings");
        // 1897xx: the Level {6}/5 row is gone - a building has no out-of-match level.
        Add("bld.body","{0}\n\nالندرة {1}    العرق {2}\nالتكلفة {3}    وقت البناء {4}\nيحتاج قلعة مستوى {5}","{0}\n\nRarity {1}    Race {2}\nCost {3}    Build time {4}\nNeeds castle level {5}");
        Add("bld.improve_cost","تحسين مقابل {0} ذهب","Improve for {0} gold"); // Instinct 189189: currency name is ذهب/gold everywhere
        // building catalogue: names and descriptions, rarity and race vocabulary, and the
        // cost and time formats. The cost and time are NUMBERS in the table now, formatted
        // here, because they used to be baked into Arabic strings ("300 ذهب", "8 ث").
        Add("bld.king.name","قاعة المدينة","Town hall");
        Add("bld.king.desc","قلب مملكتك. لو وقعت خسرت الحرب. طورها لقلعة أكبر وطعام أكثر.","The heart of your kingdom. If it falls you lose the war. Upgrade it for a bigger castle and more food.");
        Add("bld.barracks.name","الثكنة","Barracks");
        Add("bld.barracks.desc","تدرب حامل السيف وكتائب المشاة، وساحر الظلام عند فريق الظلام.","Trains the swordsman and the infantry battalions, and the dark mage for the dark team.");
        Add("bld.archery.name","ميدان الرماية","Archery range");
        Add("bld.archery.desc","يدرب رماة السهام من بعيد.","Trains archers who strike from a distance.");
        Add("bld.forge.name","حدادة الأقزام","Dwarven forge");
        Add("bld.forge.desc","الحدادة بتطلّع "+ResourceWorkerRule.BaseWorkers+" معدنين يجيبوا الحديد، و"+ResourceWorkerRule.WorkersPerLevel+" زيادة مع كل مستوى، بحد أقصى "+ResourceWorkerRule.MaxWorkers+"، وبيعدّنوا أسرع 25%، وتصنع دروع الفرسان.","The forge fields "+ResourceWorkerRule.BaseWorkers+" miners who bring in iron, plus "+ResourceWorkerRule.WorkersPerLevel+" per level, up to "+ResourceWorkerRule.MaxWorkers+", mining 25% faster, and makes the knights' armour.");
        Add("bld.dragonroost.name","مبنى الخوارق","Dragon roost");
        Add("bld.dragonroost.desc","عش التنين. لمستنا الخاصة، درّب تنيناً يطير وينفث النار.","The dragon's nest. Train a dragon that flies and breathes fire.");
        Add("bld.hospital.name","المستشفى","Hospital");
        Add("bld.hospital.desc","يعالج جنودك القريبين أثناء المعركة.","Heals your nearby soldiers during the battle.");
        Add("bld.archertower.name","برج الرماية","Archery tower");
        Add("bld.archertower.desc","برج دفاعي يرمي السهام على الأعداء.","A defensive tower that shoots arrows at the enemy.");
        Add("bld.port.name","الميناء الحربي","War port");
        Add("bld.port.desc","حوض سفن على ضفة النهر. يبني سفناً حربية ترمي من بعيد.","A ship basin on the river bank. Builds warships that fire from a distance.");
        Add("bld.farm.name","مزرعة الإمداد","Supply farm");
        Add("bld.farm.desc","تزود طعام الجيش عشان تدرب جنود أكتر.","Feeds the army so you can train more soldiers.");
        Add("bld.rarity.common","عادي","Common");
        Add("bld.rarity.rare","نادر","Rare");
        Add("bld.rarity.legendary","أسطوري","Legendary");
        Add("bld.race.all","الكل","All");
        Add("bld.race.light","النور","Light");
        Add("bld.race.dwarves","الأقزام","Dwarves");
        Add("bld.cost","{0} إكسير","{0} elixir"); // Instinct 189495: in-battle build cost is elixir, account balance stays ذهب/gold
        Add("bld.time","{0} ث","{0}s");
        Add("bld.none","—","None");
        Add("ui.scrolls","لفافة ×{0}","Scroll ×{0}");
        Add("ui.scrolls_out","اللفائف خلصت","No scrolls left");
        Add("ui.scroll_place","المس مكان اللفافة على الخريطة","Tap where the scroll goes on the map");
        Add("sel.hp","صحة {0}","HP {0}");
        Add("sel.construct","بيتبني... {0} ث","Building... {0}s");
        Add("sel.training","في التدريب ×{0}","Training ×{0}");
        Add("sel.act.hospital","ادخل المستشفى، شوف الأسِرّة والجرحى","Enter the hospital to see the beds and the wounded");
        Add("sel.act.waterworks","كبّر خزان الماء {0} إكسير","Enlarge the water tank {0} elixir");
        Add("sel.act.port","ابنِ سفينة حربية {0} إكسير","Build a warship {0} elixir");
        Add("sel.act.octo","درّب المحارب الأخطبوطي قلب كريستال","Train the octopus warrior crystal heart");
        Add("sel.act.dragon","درّب تنين {0} إكسير + {1} مانا","Train a dragon {0} elixir + {1} mana");
        Add("sel.act.dragon_level","التنين بيفتح عند مستوى 2","Dragon opens at roost level 2");
        Add("sel.act.dragon_one","عندك تنين بالفعل","You already have a dragon");
        Add("sel.act.hero","استدعِ البطل {0} إكسير","Summon the hero {0} elixir");
        Add("sel.act.builder","درّب عامل بناء {0} إكسير ({1}/{2})","Train a builder {0} elixir ({1}/{2})");
        Add("sel.act.builder_max","عمال البناء {0}/{1} (الأقصى)","Builders {0}/{1} (max)");
        Add("sel.msg.builder_done","عامل بناء جديد جاهز ({0}/{1})","New builder ready ({0}/{1})");
        Add("sel.msg.builder_max","عندك {0} عمال بناء، ده الأقصى","You have {0} builders, that is the max");
        Add("sel.queued","في طابور البناء، مستني عامل","Queued — waiting for a builder");
        Add("sel.act.hutmax","الكوخ أقصى مستوى","The hut is at max level");
        Add("sel.act.hutup","طور الكوخ {0} إكسير","Upgrade the hut {0} elixir");
        Add("sel.act.archertower","ابعت رماة للبرج، الحامية {0}/{1}","Send archers to the tower — garrison {0}/{1}");
        Add("sel.act.release","إنزال","Release");
        Add("sel.act.archertower_full","الحامية مليانة {0}/{1}","Garrison full {0}/{1}");
        Add("sel.act.forge","طوّر الدروع والأسلحة + درّب منجنيق","Upgrade armour and weapons + train a catapult");
        Add("sel.act.fishery","الصيادين بيصطادوا سمك من المية","Fishermen catch fish from the water");
        Add("sel.act.cookhouse","الطباخين بيعملوا وجبات من السمك واللحمة","Cooks make meals from fish and meat");
        Add("sel.act.elixirmine","دخل {0} إكسير/ثانية • عمال {1} • السقف {2}","Income {0} elixir/s • workers {1} • cap {2}");
        Add("sel.act.elixirstore","سقف الإكسير {0} • المستوى {1}","Elixir cap {0} • level {1}");
        Add("sel.act.train","درّب جنود، اختر النوع والكمية","Train soldiers — pick the type and amount");
        Add("sel.max","{0} أقصى مستوى","{0} max level");
        Add("sel.under","تحت الإنشاء {0}","Under construction {0}"); // {0} is a Loc.Seconds phrase
        // selection panel: the action messages (OnSelAction). Numbers arrive as slots,
        // never glued into the sentence, so the word order belongs to each language.
        Add("sel.msg.water","سعة الماء {0} • التدفق {1}/ث • طوّر من زرار التطوير","Water capacity {0} • flow {1}/s • upgrade it from the upgrade button");
        Add("sel.msg.port_building","الميناء لسه بيتبني","The port is still under construction");
        Add("sel.msg.port_gold","محتاج {0} إكسير للسفينة الحربية","You need {0} elixir for a warship");
        Add("sel.msg.roost_building","مبنى الخوارق لسه بيتبني","The dragon roost is still under construction");
        Add("sel.msg.dragon_cost","محتاج {0} إكسير و{1} مانا للتنين","You need {0} elixir and {1} mana for a dragon");
        Add("sel.msg.dragon_level","مبنى الخوارق لازم يوصل المستوى 2 قبل ما التنين يطلع","The magic roost must reach level 2 before a dragon can be summoned");
        Add("sel.msg.dragon_one","عندك تنين بالفعل، وواحد بس في المرة","You already have a dragon, one at a time");
        Add("sel.msg.hero_cost","محتاج {0} إكسير للبطل","You need {0} elixir for the hero");
        Add("sel.msg.hut_gold","إكسير مش كفاية لتطوير الكوخ","Not enough elixir to upgrade the hut");
        Add("sel.msg.tower_full","البرج مليان رماة ({0})، طوّره لزيادة السعة","The tower is full of archers ({0}). Upgrade it to hold more.");
        Add("sel.msg.no_archers","مفيش رماة فاضيين، درّب رماة الأول وبعتهم البرج","No spare archers — train archers first, then send them to the tower");
        Add("sel.upgrade","طوّر {0} لمستوى {1} • {2} إكسير • {3}","Upgrade {0} to level {1} • {2} elixir • {3}"); // {3} is a Loc.Seconds phrase
        Add("sel.hut_spy","ابعت جاسوس يسرق قلب الكريستال {0} إكسير","Send a spy to steal the crystal heart {0} elixir");
        Add("sel.hearts","قلوب كريستال {0} • أخطبوطي {1}/{2}","Crystal hearts {0} • octopus {1}/{2}");
        Add("sel.castle_max","القلعة مستوى {0} (الأقصى)","Castle level {0} (max)");
        Add("sel.castle_up","طور القلعة لمستوى {0} {1}","Upgrade the castle to level {0} {1}");
        Add("cost.castle1","{0} إكسير + {1} خشب","{0} elixir + {1} wood");
        Add("cost.castle2","{0} إكسير + {1} خشب","{0} elixir + {1} wood");

        Add("b.sawmill","منشرة","Sawmill");
        Add("b.hunterhut","صيادين","Hunters");
        Add("b.fishery","مزرعة سمك","Fishery");
        Add("b.cookhouse","مطبخ","Kitchen");
        // HUD build-card unit words (Instinct, 25 Dec). The cards show a figure and a unit; the unit
        // words only existed inside longer sentences. The figure is read from the economy, never typed here.
        Add("card.unit.fish","سمك","fish");
        Add("card.unit.meat","لحمة","meat");
        Add("card.unit.meals","وجبة","meals");
        Add("card.unit.supply","إمداد","supply");
        Add("b.dragonroost","خوارق","Magic Roost");
        // group 3b: the unit table. Names, buildings, roles and the strong/weak line for all
        // ten units. These used to live as Arabic inside UnitDef, which meant the training card,
        // the unlock screen and every banner that names a unit could not be translated.
        Add("unit.swordsman.name","حامل السيف","Swordsman");
        Add("unit.swordsman.bldg","الثكنة","Barracks");
        Add("unit.swordsman.role","كتيبة سريعة","Fast battalion");
        Add("unit.swordsman.strong","المباني والأبراج","Buildings and towers");
        Add("unit.swordsman.weak","السحر الجماعي","Area magic");
        Add("unit.archer.name","رامي سهام","Archer");
        Add("unit.archer.bldg","ميدان الرماية","Archery range");
        Add("unit.archer.role","قناصة من بعيد","Long-range sniper");
        Add("unit.archer.strong","الوحدات والأبراج","Units and towers");
        Add("unit.archer.weak","الهجوم القريب","Close attacks");
        Add("unit.knight.name","القزم الحداد","Dwarf smith");
        Add("unit.knight.bldg","ورشة الأقزام","Dwarven workshop");
        Add("unit.knight.role","دبابة مدرعة","Armoured tank");
        Add("unit.knight.strong","أبراج الرماية والسحر","Archery and magic towers");
        Add("unit.knight.weak","الكتيبة السريعة","The fast battalion");
        Add("unit.cavalry.name","فارس الخيل","Horseman");
        Add("unit.cavalry.bldg","قاعة الفرسان","Knights' hall");
        Add("unit.cavalry.role","هجوم خاطف بالرمح","Lightning lance charge");
        Add("unit.cavalry.strong","الرماة والسحرة","Archers and mages");
        Add("unit.cavalry.weak","الأقزام المدرعون","Armoured dwarves");
        Add("unit.catapult.name","المنجنيق","Catapult");
        Add("unit.catapult.bldg","الحدادة","Forge");
        Add("unit.catapult.role","حصار بعيد المدى","Long-range siege");
        Add("unit.catapult.strong","المباني والأبراج","Buildings and towers");
        Add("unit.catapult.weak","الفرسان","Cavalry");
        Add("unit.firemage.name","ساحر الظلام","Dark mage");
        Add("unit.firemage.bldg","الثكنة","Barracks");
        Add("unit.firemage.role","انفجار جماعي","Area blast");
        Add("unit.firemage.strong","الكتائب المتجمعة","Clustered battalions");
        Add("unit.firemage.weak","الفرسان","Cavalry");
        Add("unit.magicarcher.name","رامي الجوبلن","Goblin archer");
        Add("unit.magicarcher.bldg","ميدان الجوبلن","Goblin range");
        Add("unit.magicarcher.role","سهام سحرية","Magic arrows");
        Add("unit.magicarcher.strong","الوحدات والأبراج","Units and towers");
        Add("unit.magicarcher.weak","الهجوم القريب","Close attacks");
        Add("unit.shadowknight.name","محارب الأورك","Orc warrior");
        Add("unit.shadowknight.bldg","ثكنة الأورك","Orc barracks");
        Add("unit.shadowknight.role","دبابة بدرع طاقة","Energy-shield tank");
        Add("unit.shadowknight.strong","أبراج الرماية","Archery towers");
        Add("unit.shadowknight.weak","الكتيبة السريعة","The fast battalion");
        Add("unit.darkcavalry.name","فارس الظلام","Dark horseman");
        Add("unit.darkcavalry.bldg","ثكنة الأورك","Orc barracks");
        Add("unit.darkcavalry.role","حصان أسود بقرون","Horned black horse");
        Add("unit.darkcavalry.strong","الرماة والسحرة","Archers and mages");
        Add("unit.darkcavalry.weak","الأقزام المدرعون","Armoured dwarves");
        Add("unit.darkcatapult.name","منجنيق الظلام","Dark catapult");
        Add("unit.darkcatapult.bldg","الحدادة","Forge");
        Add("unit.darkcatapult.role","حصار بعيد المدى","Long-range siege");
        Add("unit.darkcatapult.strong","المباني والأبراج","Buildings and towers");
        Add("unit.darkcatapult.weak","الفرسان","Cavalry");
        Add("hud.subset_of","حرّك جزء من كتيبة {0} ({1})","Move part of the {0} battalion ({1})");
        // group 4a: result screen, cards, civ picker, hero, hospital interior, level up, events
        Add("res.title","النتيجة","Result");
        Add("res.again","العب تاني","Play again");
        Add("cards.title","جنودك","Your soldiers");
        Add("cards.hero","البطل","Hero");
        // Instinct 189450: no summon button and no ability panel in the menu -
        // summoning and the ability live in battle only. The hero card's one
        // wide button upgrades the king.
        Add("cards.upgrade_king","طور الملك","Upgrade the king");
        Add("card.strong","قوي","Strong");
        Add("card.weak","ضعيف","Weak");
        Add("civ.pick","اختر","Pick");
        Add("civ.light_title","النور","Light");
        Add("civ.light_desc","حامل السيف • رامية إلف • قزم حداد. بطل ملك وتنين أزرق. قوة ودرع وصحة عالية.","Swordsman • elf archer • dwarf smith. A king hero and a blue dragon. Strength, armour and high health.");
        Add("civ.dark_title","الظلام","Dark");
        Add("civ.dark_desc","محارب أورك • رامي جوبلن • ساحر ظلام. بطل أورك وتنين عظمي. ضرر ناري ووحشية.","Orc warrior • goblin archer • dark mage. An orc hero and a skeletal dragon. Fire damage and savagery.");
        Add("civ.computer_note","الكمبيوتر هيلعب بالفصيل التاني، واختيارك بيتحفظ","The computer plays the other faction. Your choice is saved.");
        // v3.9 Muse: Adam's spec makes the faction permanent. Both notes stay on screen: one says
        // who plays the other side, the other says the choice cannot be changed. The two strings
        // are Muse's, verbatim; nothing here was translated or reworded.
        Add("civ.permanent_note","اختيار الفصيل نهائي ومش هيتغير بعد كده","Your faction choice is permanent");
        Add("unlock.continue","متابعة","Continue");
        Add("hero.no_hall","استدعِ البطل من قاعة المدينة الأول","Summon the hero from the town hall first");
        Add("hero.charging","قدرة البطل لسه بتشحن","The hero's power is still charging");
        Add("hero.cast","قدرة البطل، نور الشفاء والغضب","Hero power — light of healing and wrath");
        Add("hosp.title","داخل المستشفى","Inside the hospital");
        Add("hosp.sub","الجرحى على الأسِرّة بيتعالجوا، اللي يخف بيخرج ويرجع لكتيبته","The wounded are treated in the beds. Whoever heals leaves and rejoins his battalion.");
        Add("hosp.close","اقفل وارجع للمعركة","Close and return to the battle");
        Add("hosp.bed_free","سرير فاضي","Empty bed");
        Add("lvl.title","مستوى جديد","New level");
        Add("lvl.card","بطاقة تطوير الفارس الخاص\nطور فارسك مجاناً من صفحة البطاقات","A knight upgrade card. Upgrade your knight for free from the cards page.");
        Add("lvl.coin","ذهب","Gold");
        Add("lvl.claim","استلم الجائزة","Claim the reward");
        Add("ev.title","الفعاليات","Events");
        Add("ev.reward_card","الجائزة بطاقة تطوير الفارس الخاص","Reward a knight upgrade card");
        Add("ev.reward_coin","الجائزة {0} ذهب","Reward {0} gold");
        Add("ev.claimed","تم الاستلام","Claimed");
        Add("ev.ready","استلم","Claim");
        Add("ev.early","لسه بدري","Not yet");
        Add("lvl.title_n","مستوى جديد {0}","New level {0}");
        Add("up.busy","المبنى تحت الإنشاء، استنى لما يخلص","The building is still going up. Wait for it to finish.");
        Add("up.max","{0} أقصى مستوى","{0} is at its top level.");
        Add("up.nogold","محتاج {0} إكسير لتطوير {1}","You need {0} elixir to upgrade {1}");
        Add("up.start","{0} بيتطور لمستوى {1} {2}","{0} is upgrading to level {1} {2}"); // {2} is a Loc.Seconds phrase
        Add("spy.sent","الجاسوس في طريقه لقلب كريستال العدو... خلي بالك لا ينكشف","The spy is on his way to the enemy's crystal... Keep him from being seen.");
        Add("spy.nogold","محتاج {0} إكسير للجاسوس","The spy needs {0} elixir");
        Add("castle.max","القلعة أقصى مستوى","The castle is at its top level.");
        Add("castle.cost","محتاج {0} إكسير و{1} خشب","You need {0} elixir and {1} wood");
        Add("castle.none","مفيش قلعة","No castle");
        Add("castle.busy","القلعة تحت الإنشاء","The castle is still going up");
        Add("castle.start","القلعة بتتطور لمستوى {0} {1}","The castle is upgrading to level {0} {1}"); // {1} is a Loc.Seconds phrase
        Add("hosp.head","داخل المستشفى مستوى {0} • أسِرّة مشغولة {1}/{2}","Inside the hospital. Level {0} • beds in use {1}/{2}");
        Add("hosp.bed","{0} بيخف {1}%","{0} — healing {1}%");
        Add("res.win_reward","+{0} كأس   •   +{1} ذهب","+{0} cups • +{1} gold");
        Add("res.lose_reward","-{0} كأس   •   +{1} ذهب","-{0} cups • +{1} gold");
        Add("res.flat_reward","+{0} ذهب","+{0} gold");
        Add("res.chest","صندوق {4} {0} كأس، {1} ذهب، {2} جوهرة، {3} قطعة","{4} chest {0} cups, {1} gold, {2} gems, {3} pieces");
        // Kesho via main, 2026-12-30 20:38 EET: a chest pays no gems any more, so the line drops the
        // gem segment rather than printing a zero. Kept beside the old key so a chest queued before
        // the change, which still carries gems, reads correctly.
        Add("res.chest_nogem","صندوق {3} {0} كأس، {1} ذهب، {2} قطعة","{3} chest {0} cups, {1} gold, {2} pieces");
        Add("res.cups","+{0} كأس","+{0} cups");
        // the result screen credits nothing now: the chest pays once, when it opens on the main screen
        Add("res.chest_waiting","صندوق {0} في انتظارك، هيتفتح في الشاشة الرئيسية","{0} chest waiting, it opens on the main screen");
        Add("chest.title","صندوق {0}","{0} chest");
        Add("chest.t_wood","خشبي","Wooden");
        Add("chest.t_silver","فضي","Silver");
        Add("chest.t_gold","ذهبي","Gold");
        Add("chest.t_legendary","أسطوري","Legendary");
        Add("chest.gain","+{0} كأس   •   +{1} ذهب   •   +{2} جوهرة   •   +{3} قطعة","+{0} cups   •   +{1} gold   •   +{2} gems   •   +{3} pieces");
        Add("chest.gain_nogem","+{0} كأس   •   +{1} ذهب   •   +{2} قطعة","+{0} cups   •   +{1} gold   •   +{2} pieces");
        Add("chest.piece","+{0} قطعة {1}","+{0} {1} pieces");
        Add("res.crowns","تيجانك {0} • تيجان العدو {1}","Your crowns {0} • enemy crowns {1}");
        Add("bld.cap","وصلت للحد الأقصى {0} مبنى","You have reached the limit of {0} buildings");
        Add("bld.cap_type","وصلت للحد الأقصى {0} {1}","You have reached the limit of {0} — {1}");
        Add("bld.channel","العمال بيحفروا قناة من محطة الماء للنهر...","Workers are digging a channel from the water works to the river.");
        Add("bld.noelixir","إكسير مش كفاية للبناء","Not enough elixir to build");
        Add("bld.tap_ground","المس أرضك عشان تبني هنا","Tap your own ground to build here");
        Add("bld.wall.name","السور الحجري","Stone wall");
        Add("bld.wall.desc","قطعة سور حجرية. اسحب يمين أو شمال عشان تبني صف قطع مرة واحدة، والظل بيوريك مكان السور قبل ما يتبني.","A stone wall piece. Drag to build a row of pieces at once; the ghost shows where the wall will stand.");
        Add("bld.wall.drag","اسحب عشان تبني صف سور، المس بإصبع تاني للإلغاء","Drag to build a wall row - second finger cancels");
        Add("bld.wall.cost","سور ×{0} التكلفة {1} إكسير","Wall x{0} - cost {1} elixir");
        Add("bld.gate.name","بوابة السور","Wall gate");
        Add("bld.gate.desc","قطعة سور فيها بوابة، جنودك يعدّوا منها والعدو يقف برّه أو يكسرها.","A wall piece with a gate — your soldiers pass through, the enemy stays out or breaks it down.");
        Add("bld.gate.drag","اسحب عشان تحط البوابة في فتحة السور، المس بإصبع تاني للإلغاء","Drag to set the gate in the wall opening - second finger cancels");
        Add("bld.sealed","السور مقفول — ابني بوابة","Your wall is closed - build a gate");
        Add("bld.gate.cost","بوابة ×{0} التكلفة {1} إكسير","Gate x{0} - cost {1} elixir");
        Add("bld.river","محطة الماء لازم تكون قريبة من النهر عشان العمال يحفروا القناة","The water works must be near the river so the workers can dig the channel");
        Add("bld.bad_spot","مينفعش تبني هنا، لا في أرض العدو ولا في المية، ابنِ في أرضك","You cannot build here. Not on enemy ground, not in the water. Build on your own ground.");
        Add("bld.meteor","لفافة النار","Fire scroll");
        Add("sel.units","مختار {0} جندي، المس مكان للتحرك في تشكيل، أو عدو للهجوم","Selected {0} soldiers — tap a place to move in formation, or an enemy to attack.");
        Add("sub.count","هيتحرك {0} جندي من الكتيبة، الباقي يفضل مكانه","{0} soldiers will move from the battalion. The rest stay put.");
        Add("alert.tap","{0}  (المس للذهاب)","{0} (tap to go)");
        Add("card.new_battalion","كتيبة جديدة","New battalion");
        Add("lvl.coin_n","+{0} ذهب","+{0} gold");
        Add("time.left","باقي {0}","{0} left"); // {0} is a Loc.Days/Hours/Minutes/Seconds phrase
        Add("time.left2","باقي {0} و{1}","{0} and {1} left"); // {0}/{1} are Loc unit phrases
        Add("time.now","الآن","Now"); // Instinct 189584: both countdown parts zero prints الآن, never two zeroes
        Add("home.tab.events","الفعاليات","Events"); // Instinct 189407 tab name = screen name; 189669 key renamed too
        Add("home.tab.buildings","المباني","Buildings");
        Add("home.tab.heroes","الأبطال","Heroes");
        Add("home.tab.units","الجنود","Soldiers");
        Add("home.tab.home","الرئيسية","Home");
        Add("home.chip","الساحة 1 قرية التدريب","Arena 1 training village");
        Add("home.play","العب","Play");
        Add("home.vs_computer","ضد الكمبيوتر","Against the computer");
        Add("home.campaign","الحملة","Campaign");
        Add("home.campaign_sub","10 مراحل ضد الظلام","10 stages against the Dark");
        Add("home.change_civ","غير الفصيل","Change faction");
        Add("home.chest","صندوق","Chest");
        Add("home.chest_ready","جاهز","Ready");
        Add("home.chest_empty","فارغ","Empty");
        Add("start.banner","ابدأ بالقلعة والعمال، ابنِ مبانيك ودمر قاعة العدو","Start with the castle and the workers. Build your buildings and destroy the enemy hall.");
        Add("err.prefix","خطأ {0}","Error {0}");
        Add("detail.body","{0}\n\nقوي ضد {1}\nضعيف ضد {2}\n\nصحة {3}   ضرر {4}   مدى {5}\nتكلفة {6} إكسير   وقت تدريب {7} ث\nيُنتج في {8}   كتيبة ×{9}","{0}\n\nStrong vs {1}\nWeak vs {2}\n\nHP {3}   damage {4}   range {5}\nCost {6} elixir   training time {7} s\nProduced in {8}   battalion of {9}");
        Add("ev.wins.title","تحدي الانتصارات","Win streak challenge");
        Add("ev.wins.desc","اكسب {0} ماتشات","Win {0} matches");
        Add("ev.towers.title","محطم الأبراج","Tower breaker");
        Add("ev.towers.desc","دمّر {0} أبراج أميرات","Destroy {0} archer towers");
        Add("ev.king.title","قاتل الملوك","King slayer");
        Add("ev.king.desc","اقضي على ملك العدو مرة","Kill the enemy king once");
        Add("ev.train.title","جيش عظيم","Great army");
        Add("ev.train.desc","درب {0} جندي","Train {0} soldiers");
        Add("arena.green","مملكة الخضرة","Green kingdom");
        Add("arena.desert","الصحراء الذهبية","Golden desert");
        Add("arena.snow","قمة الثلج","Snow peak");
        Add("arena.magic","أرض السحر","Land of magic");
        Add("stage.1","بوابة الفجر","Dawn gate");
        Add("stage.2","غابة الهمس","Whispering forest");
        Add("stage.3","جسر النهرين","Bridge of two rivers");
        Add("stage.4","مناجم الحديد","Iron mines");
        Add("stage.5","برج الرماد","Tower of ash");
        Add("stage.6","وادي الظلال","Valley of shadows");
        Add("stage.7","حصن العظام","Fortress of bones");
        Add("stage.8","بحيرة المانا","Mana lake");
        Add("stage.9","قلعة الليل","Night castle");
        Add("stage.10","عرش التنين","Dragon throne");
        Add("bld.knighthall.name","ورشة الأقزام","Dwarven workshop");
        Add("bld.knighthall.desc","المكان اللي بيتدرّب فيه القزم الحداد. المبنى الوحيد اللي بيدرّبه.","Where the dwarf smith is trained. The only building that trains him.");
        Add("bld.elixirstore.name","مخزن الإكسير","Elixir store");
        Add("bld.elixirstore.desc","بيرفع سقف الإكسير اللي تقدر تحمله. ابنيه قبل ما المعدّنين يملاوا السقف.","Raises how much elixir you can hold. Build one before your miners fill the cap.");
        Add("bld.elixirmine.name","منجم الإكسير","Elixir mine");
        Add("bld.elixirmine.desc","المعدّنين بيطلعوا الإكسير من الصخر. الدخل بيفضل يجي من غير ما عامل يمشي ويرجع.","Miners dig elixir straight from the rock. The income keeps coming without a worker walking back.");
        Add("bld.meatstore.name","مخزن اللحمة","Meat store");
        Add("bld.meatstore.desc","بيخزّن اللحمة اللي الصيادين بيجيبوها، فمش بتضيع.","Stores the meat your hunters bring in, so it does not go to waste.");
        Add("bld.waterworks.name","محطة الماء","Water works");
        Add("bld.waterworks.desc","بتحفر القناة للنهر وبتملا الخزان. الجيش بيشرب منها.","Digs the channel to the river and fills the tank. Your army drinks from it.");
        Add("bld.sawmill.name","المنشرة","Sawmill");
        Add("bld.sawmill.desc","المنشرة بتطلّع "+ResourceWorkerRule.BaseWorkers+" حطابين يقطعوا الخشب ويكوّموه هنا، و"+ResourceWorkerRule.WorkersPerLevel+" زيادة مع كل مستوى، بحد أقصى "+ResourceWorkerRule.MaxWorkers+"، وبيقطعوا أسرع 25%.","The sawmill fields "+ResourceWorkerRule.BaseWorkers+" lumberjacks who cut wood and stack it here, plus "+ResourceWorkerRule.WorkersPerLevel+" per level, up to "+ResourceWorkerRule.MaxWorkers+", cutting 25% faster.");
        Add("bld.hunterhut.name","كوخ الصياد","Hunter's hut");
        Add("bld.hunterhut.desc","الكوخ بيطلع 3 صيادين يصطادوا الغزلان. كل مستوى زيادة بيضيف صياد.","The hut fields 3 hunters who hunt deer. Each extra level adds one more hunter.");
        Add("bld.fishery.name","مصايد السمك","Fishery");
        Add("bld.fishery.desc","الصيادين بيصطادوا سمك من النهر وبيوصلوه للمطبخ.","Fishermen catch fish from the river and bring it to the cookhouse.");
        Add("bld.cookhouse.name","المطبخ","Cookhouse");
        Add("bld.cookhouse.desc","الطبّاخين بيحوّلوا السمك واللحمة لوجبات. مفيش وجبات، مفيش جيش.","Cooks turn fish and meat into meals. No meals, no army.");
        Add("unit.king.strong","المشاة والفرسان","Infantry and cavalry");
        Add("unit.king.weak","أبراج الرماية والرماة","Archery towers and archers");
        Add("sel.water_max","الخزان أقصى مستوى","The water tank is at its top level");
        Add("stat.attack","هجوم {0}","ATK {0}");
        Add("stat.range","مدى {0}","RNG {0}");
        Add("stat.speed","سرعة {0}","SPD {0}");
        Add("stat.health","صحة {0}","HP {0}");
        Add("card.counters","قوي {0} • ضعيف {1}","Strong {0} • Weak {1}");
        Add("cards.back","رجوع","Back");
        Add("bld.page_prev","السابق","Previous");
        Add("bld.page_next","التالي","Next");
        Add("bld.page","{0}/{1}","{0}/{1}");
        AddSettings();
    }
    static void Add(string key,string ar,string en){ table[key]=new[]{ar,en}; }
    // settings screen (Kesho, 2026-12-29). No ':' and no '!' in either language.
    static void AddSettings(){
        Add("ui.settings","الإعدادات","Settings");
        Add("set.audio","الصوت","Sound");
        Add("set.music","الموسيقى","Music");
        Add("set.sfx","المؤثرات","Effects");
        Add("set.voice","التعليق","Voice");
        Add("set.graphics","الجرافيك","Graphics");
        Add("set.low","منخفض","Low");
        Add("set.medium","متوسط","Medium");
        Add("set.high","عالي","High");
        Add("set.quality_now","الجودة الحالية","Quality");
        Add("set.shadows","الظلال","Shadows");
        Add("set.particles","الجزيئات","Particles");
        Add("set.fps","الفريمات","Frame rate");
        Add("set.haptics","الاهتزاز","Haptics");
        Add("set.notify","الإشعارات","Notifications");
        Add("set.showfps","عرض عداد FPS","Show FPS counter");
        Add("set.clear","مسح التقدم","Clear progress");
        Add("set.clear_confirm","هيتشال كل تقدمك. متأكد؟","This erases all your progress. Are you sure؟");
        Add("set.clear_yes","امسح","Erase");
        Add("game.title","مملكة الأبراج","Tower Kingdom");
        Add("civ.light","النور","Light");
        Add("civ.dark","الظلام","Dark");
        Add("player.default","آدم","Adam");
        Add("civ.need_gold","محتاج {0} ذهب كمان","Need {0} more gold");
        Add("civ.need_pieces","محتاج {0} قطع {1} كمان","Need {0} more {1} pieces");
        // Kesho via main, 2026-12-30 20:13 EET: the upgrade waits. No ':' or '!' - the table rule.
        Add("civ.upg_running","{0} قيد التطوير، {1}","Upgrading {0}, {1}");
        Add("civ.upg_busy","{0} قيد التطوير بالفعل","{0} is already upgrading");
        Add("civ.upg_done","{0} وصل {1}","{0} reached {1}");
        Add("unit.king.name","الملك","King");
        // Kesho via main, 2026-12-30 20:30 EET: wood and iron are a cost on every building.
        Add("res.wood","خشب","wood");
        Add("res.iron","حديد","iron");
        Add("up.nomat","محتاج {0} كمان لتطوير {1}","Need more {0} to upgrade {1}");
        Add("set.on","مفعل","On");
        Add("set.off","مقفول","Off");
    }

    public static void SetLang(string l){ SetLang(l,true); }
    // Session-only: for the proof and recording drivers. They switch language to capture both
    // builds, and persisting that pins the device to whichever language a run ended in, with no
    // in-game way back. That is how a phone ends up showing Arabic in an English session.
    public static void SetLangSession(string l){ SetLang(l,false); }
    public static void SetLang(string l,bool persist)
    {
        Ensure();
        if(l!=Ar&&l!=En) return;
        lang=l;
        if(persist){ PlayerPrefs.SetString("lang",l); PlayerPrefs.Save(); }
        logged.Clear(); // a new language starts a fresh missing-key report
    }

    // Switch the language on UI that is already built: every label whose text is exactly one of
    // the table's values is replaced with the same key in the new language. Labels that carry a
    // number or a formatted value are rebuilt by the screen that owns them, so this returns how
    // many it changed and the run reports that number instead of claiming the whole UI flipped
    // (Kesho, 2026-12-29: "كل نصوص اللعبة تتغير، مش شاشة الإعدادات بس").
    public static int RelocalizeAll()
    {
        Ensure();
        int changed=0;
        var texts=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(UnityEngine.FindObjectsSortMode.None);
        foreach(var t in texts){
            if(t==null||string.IsNullOrEmpty(t.text)) continue;
            foreach(var kv in table){
                if(kv.Value[0]==t.text||kv.Value[1]==t.text){
                    string want=kv.Value[lang==Ar?0:1];
                    if(want!=t.text){ t.text=want; changed++; }
                    break;
                }
            }
        }
        return changed;
    }

    public static string T(string key)
    {
        Ensure();
        string[] v;
        if(table.TryGetValue(key,out v)){
            string s=Rtl?v[0]:v[1];
            if(!string.IsNullOrEmpty(s)) return s;
        }
        if(logged.Add(key+"/"+lang))
            Debug.LogWarning("LOC MISSING: '"+key+"' has no value in '"+lang+"'");
        return "["+key+"]"; // visible on screen, never the other language
    }

    // templates: the value goes in the slot, the sentence structure comes from the table
    public static string T(string key, params object[] args)
    {
        string pattern=T(key);
        // Adam: Western digits 0-9 in both languages. A phone set to Arabic would
        // otherwise format 250 as ٢٥٠ inside the template.
        try { return string.Format(System.Globalization.CultureInfo.InvariantCulture,pattern,args); }
        catch(System.Exception e){
            // A template whose slot count no longer matches its arguments is a
            // broken translation, not a broken screen: log it with the key and the
            // pattern, once per key and language, the same way a missing key is
            // logged. The pattern is still returned so the screen shows words.
            if(badTemplates.Add(key+"/"+lang))
                Debug.LogError("LOC TEMPLATE: '"+key+"' in '"+lang+"' does not match its arguments ("+e.GetType().Name+") pattern: "+pattern);
            return pattern;
        }
    }
    // Instinct 189259 + 189584: number+unit pluralization, both languages,
    // one place. Arabic: 1 = plain unit with no numeral (باقي يوم, باقي
    // ساعة), 2 = dual with no numeral (باقي ساعتين — the dual itself means
    // two, a numeral beside it is repetition), 3-10 = numeral + plural
    // (3 ساعات), 11+ = numeral + singular (11 ساعة). A standalone 0 keeps
    // the plural form (0 ساعات); the two-part countdown below drops a zero
    // part entirely instead of printing it, and both parts zero is الآن.
    // English: 1 singular, else plural.
    public static string Plural(int n,string arOne,string arTwo,string arFew,string arMany,string enOne,string enMany)
    {
        Ensure();
        if(Rtl){
            if(n==1) return arOne;
            if(n==2) return arTwo;
            string unit=(n==0||(n>=3&&n<=10)) ? arFew : arMany;
            return n.ToString(System.Globalization.CultureInfo.InvariantCulture)+" "+unit;
        }
        return n.ToString(System.Globalization.CultureInfo.InvariantCulture)+" "+(n==1 ? enOne : enMany);
    }
    public static string Days(int n)    { return Plural(n,"يوم","يومين","أيام","يوم","day","days"); }
    public static string Hours(int n)   { return Plural(n,"ساعة","ساعتين","ساعات","ساعة","hour","hours"); }
    public static string Minutes(int n) { return Plural(n,"دقيقة","دقيقتين","دقائق","دقيقة","minute","minutes"); }
    public static string Seconds(int n) { return Plural(n,"ثانية","ثانيتين","ثوانٍ","ثانية","second","seconds"); }
    // Instinct 189259: the event countdown. Two parts at most (days+hours,
    // else hours+minutes); a zero part is dropped whole, and the joining
    // و / and appears only when both parts are non-zero. Under an hour the
    // minutes stand alone, under a minute the seconds do.
    public static string TimeLeft(int days,int hours,int minutes,int seconds)
    {
        if(days>0)  return hours>0   ? T("time.left2",Days(days),Hours(hours))       : T("time.left",Days(days));
        if(hours>0) return minutes>0 ? T("time.left2",Hours(hours),Minutes(minutes)) : T("time.left",Hours(hours));
        if(minutes>0) return T("time.left",Minutes(minutes));
        if(seconds>0) return T("time.left",Seconds(seconds));
        return T("time.now"); // Instinct 189584: both parts zero is الآن, never two zeroes
    }
    static readonly System.Collections.Generic.HashSet<string> badTemplates=
        new System.Collections.Generic.HashSet<string>();

    // Arabic shaping only in Arabic mode, and English text is never shaped
    public static string Shape(string s)
    {
        if(string.IsNullOrEmpty(s)) return s;
        return Rtl?ArabicShaper.Shape(s):s;
    }
}

// The imported file a spawned model came from (main, 2026-12-30 10:48 EET). Every Mixamo FBX
// imports with its mesh object named after the armature, so every body is called "Fluid" and a
// check that compares that name compares nothing. Models.Spawn stamps this on the instance, and
// the proof reads the asset path back. Top-level on purpose: Unity will not AddComponent a
// MonoBehaviour that is nested inside another class.
public class ModelSource : MonoBehaviour
{
    public string path;
    public string requested;
}
