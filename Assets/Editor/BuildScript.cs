using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;

// Headless pipeline: prepare assets -> create scene -> build Android APK.
// Run: Unity -batchmode -projectPath <p> -executeMethod BuildScript.BuildAndroid -quit
public static class BuildScript
{
    static string[] Characters = { "Knight", "Barbarian", "RogueHooded", "Rogue", "Mage" };
    static string[] KingModels = { "king_blue", "king_red" };
    // Blender pivot-rigged models: single baked timeline split by frame range @24fps
    static string[] PivotModels = { "light_swordsman","light_archer","light_mage","dwarf_warsmith",
        "hero_king","worker","orc_warrior","orc_hero","goblin_archer","undead_swordsman","dark_mage",
        "dragon_blue","dragon_red","dragon_skeletal","cavalry_blue","cavalry_dark","octo_warrior","soul_reaper","spy","medic_team","medic_team_dark","catapult_blue","catapult_dark" };
    static bool IsPivot(string path){ foreach(var m in PivotModels) if(path.EndsWith("/"+m+".fbx")) return true; return false; }

    // Instinct 189513: if TK is not in the tree the build fails here, with
    // an error -- never a shipped screen of squares from a fallback face.
    // The raw Noto Kufi builds are removed from the tree entirely.
    // Instinct 189767: allowlist the whole folder, not a banned-name list --
    // a raw face returning under any other name must still fail the gate.
    // Only TK-Bold/TK-Regular (and their .meta) may exist under
    // Assets/Resources/Fonts, at any depth; anything else is a build error.
    static void RequireTkFonts()
    {
        string[] required = { "Assets/Resources/Fonts/TK-Bold.ttf",
                              "Assets/Resources/Fonts/TK-Regular.ttf" };
        string[] allowed  = { "TK-Bold.ttf", "TK-Bold.ttf.meta",
                              "TK-Regular.ttf", "TK-Regular.ttf.meta" };
        string bad = "";
        foreach(var p in required)
            if(!File.Exists(p) || AssetDatabase.LoadAssetAtPath<Font>(p)==null)
                bad += " missing TK font: "+p;
        if(Directory.Exists("Assets/Resources/Fonts"))
            foreach(var p in Directory.GetFiles("Assets/Resources/Fonts", "*",
                                                SearchOption.AllDirectories)){
                string name = Path.GetFileName(p);
                bool ok = false;
                foreach(var a in allowed) if(name==a) ok = true;
                if(!ok) bad += " only TK-Bold/TK-Regular may be in Resources/Fonts: "+p;
            }
        if(bad.Length>0){
            Debug.LogError("[TK] FONT GATE FAILED (Instinct 189513/189767):"+bad);
            if(Application.isBatchMode) EditorApplication.Exit(1);
            throw new System.Exception("FONT GATE FAILED (Instinct 189513/189767):"+bad);
        }
        Debug.Log("[TK] Font gate ok: only TK-Bold + TK-Regular in Resources/Fonts");
    }

    public static void Prepare()
    {
        RequireTkFonts();
        // The update check compares a constant with the store's number, so the constant has to be
        // this APK's own versionCode. Logged on every build: a mismatch is one line in the run log
        // instead of a popup that never fires on a phone (Kesho, 2026-12-29).
        if (UpdateCheck.VersionCode != PlayerSettings.Android.bundleVersionCode)
            Debug.LogError("[TKVER] UpdateCheck.VersionCode=" + UpdateCheck.VersionCode +
                           " but PlayerSettings.Android.bundleVersionCode=" +
                           PlayerSettings.Android.bundleVersionCode +
                           " - the update check would compare the wrong number");
        else
            Debug.Log("[TKVER] versionCode " + UpdateCheck.VersionCode + " matches the player settings");
        ConfigureImporters();
        CreateAnimators();
        CreatePivotAnimators();
        // the four Mixamo characters' controllers (Kesho 2026-12-29): Idle/Walk/Run/Attack/Die
        // per role, from the clips in Assets/Resources/Characters/Clips
        MixamoControllers.CreateAll();
        LodGenerator.GenerateAll();   // decimated LOD1/LOD2 for the kit models, which ship none
        // The ground is 187,500 triangles on a 0.6 m grid and 62% of them are on flat interior
        // (main, 2026-12-31 21:55 EET: terrain decimation on the flat parts, cliffs and shoreline
        // kept). This writes Resources/ModelsGenerated/terrain_ground_decimated and logs what it
        // removed and the largest height change it caused.
        TerrainDecimate.Build();
        CreateKingAnimator();
        CreateScene();
        ConfigurePlayer();
        AssetDatabase.SaveAssets();
        Debug.Log("[TK] Prepare done");
    }

    // Models that ship recorded animation of their own and are not character files.
    // the dark beast (2026-12-29, Kesho approved): Warrok ships six takes in one file on a
    // mixamorig skeleton, so it imports with animation on like the horse
    // v2 horse names (Echo, 2026-12-30). Without these the pack imports with animation OFF and the
    // clips never reach the build - the same failure the v1 name was added to fix.
    static readonly string[] AnimatedModels = {
        "arabian-horse-light_LOD0", "arabian-horse-light_LOD1", "arabian-horse-light_LOD2",
        "arabian-horse-dark_LOD0", "arabian-horse-dark_LOD1", "arabian-horse-dark_LOD2",
        "Warrok_dark_beast" };

    static void ConfigureImporters()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[]{"Assets/Resources/Models"}))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) continue;
            bool isChar = false;
            foreach (var c in Characters) if (path.EndsWith("/"+c+".fbx")) isChar = true;
            foreach (var c in KingModels) if (path.EndsWith("/"+c+".fbx")) isChar = true;
            // Animated pack models. Instinct 2026-12-29, on the rig standard that came through
            // main that day: the Arabian horse ships its own
            // takes - idle, walk, run, canter, jump - on a 54-bone skeleton, but it lives under
            // Models/hr_v1, which this rule imported with animation OFF: no clips reached the
            // build, no controller could be made, and the game logged "clips idle=NONE move=NONE"
            // while the horse slid with stiff legs. Any future creature model that carries its
            // own takes belongs on this list too, or the same thing happens to it.
            foreach (var c in AnimatedModels) if (path.EndsWith("/"+c+".fbx")) isChar = true;
            bool isPivot = IsPivot(path);
            if (isPivot) isChar = true;
            // VFX packs (Kesho, 2026-12-29): the approved chest opening is a 60-frame object
            // animation inside the FBX. Without this it imports as a still and every card sits at
            // frame 1, which reads as a pile of shapes rather than an opening. Only the clip is
            // imported; nothing else about the importer changes.
            bool isVfx = path.Contains("chest_open") || path.Contains("chest-open");
            imp.animationType = (isChar||isVfx) ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            imp.importAnimation = isChar || isVfx;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.External;
            imp.materialSearch = ModelImporterMaterialSearch.RecursiveUp;
            imp.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            // perf (a) 2026-12-25: static building combine (GameBootstrap.
            // CombineStaticBuilding) needs readable source meshes in the
            // player; characters/terrain/trees stay unreadable.
            bool isBuildingModel =
                path.Contains("building_") || path.Contains("dark_barracks") ||
                path.Contains("dark_tower") || path.Contains("dragon_roost") ||
                path.Contains("/forge_") || path.Contains("/sawmill_") ||
                path.Contains("/hospital_") || path.Contains("hunter_hut") ||
                path.Contains("bow_workshop") || path.Contains("stone_wall") ||
                path.Contains("/port_") || path.Contains("gold_store") ||
                path.Contains("elixir_store") ||
                path.Contains("meat_store") || path.Contains("rock_detailed");
            imp.isReadable = isBuildingModel && !isChar;
            // Blender FBX are in centimetres: without this pivot models import 100x too small
            if ((isPivot || path.Contains("dark_") || path.Contains("dragon_roost")) && !path.EndsWith("/dark_castle.fbx")) // castle34 authored in metres: useFileScale=false made it 3400m
            { imp.useFileScale = false; imp.globalScale = 1f; }
            else { imp.useFileScale = true; imp.globalScale = 1f; }
            imp.optimizeMeshPolygons = true;
            if (isPivot)
            {
                bool dragon = path.Contains("dragon_");
                var defs = dragon
                    ? new[]{ new[]{"Idle","1","48"}, new[]{"Run","1","48"}, new[]{"Attack","58","94"}, new[]{"Death","104","140"} }
                    : new[]{ new[]{"Idle","1","40"}, new[]{"Run","50","74"}, new[]{"Attack","84","108"}, new[]{"Death","118","142"} };
                var list = new List<ModelImporterClipAnimation>();
                foreach (var d in defs)
                {
                    var c = new ModelImporterClipAnimation();
                    c.name = d[0]; c.firstFrame = float.Parse(d[1]); c.lastFrame = float.Parse(d[2]);
                    c.loopTime = d[0] != "Death";
                    list.Add(c);
                }
                imp.clipAnimations = list.ToArray();
            }
            else if (isChar)
            {
                // loop locomotion/idle/attack; death and poses play once and hold
                var clips = imp.defaultClipAnimations;
                // An empty list here means the previous import had animation off (a restored
                // Library cache does that), and writing it back would strip every take. Only
                // rewrite the clip list when there is one to rewrite.
                if (clips != null && clips.Length > 0)
                {
                    for (int i = 0; i < clips.Length; i++)
                    {
                        // a take arrives as "<Rig>|<Action>" (Warrok_Rig|Idle). The state the game
                        // looks for is the action, so the prefix is stripped here, not in code.
                        int bar = clips[i].name.LastIndexOf('|');
                        if (bar >= 0 && bar + 1 < clips[i].name.Length)
                            clips[i].name = clips[i].name.Substring(bar + 1);
                        string n = clips[i].name.ToLower();
                        clips[i].loopTime = !(n.Contains("death") || n.Contains("pose") || n.Contains("t-pose"));
                    }
                    imp.clipAnimations = clips;
                }
            }
            imp.SaveAndReimport();
        }
        // Normal maps (Kesho, 2026-12-29): a bump map only works when the texture is imported as
        // one. The default import makes it a colour texture, the shader ignores it, and the
        // surface keeps the smooth plastic highlight it was meant to break up.
        int nrmCount=0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[]{"Assets/Resources/Models"}))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string file = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            bool isN = file.EndsWith("_n") || file.EndsWith("-n") || file.Contains("_normal") || file.Contains("normalmap");
            if (!isN) continue;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null || ti.textureType == TextureImporterType.NormalMap) continue;
            ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
            nrmCount++;
        }
        if (nrmCount > 0) UnityEngine.Debug.Log("NORMALS: " + nrmCount + " texture(s) imported as normal maps");
        // The approved Mixamo bodies and the shared clips (Kesho via main, 2026-12-29) live under
        // Characters/, which this importer never walked, so they would arrive with defaults: no
        // Humanoid avatar (and then no retargeting of the shared clips), materials not searched
        // for, and the textures sitting beside them ignored - which reads as a white model.
        // 2026-12-31: Clips/ is on the clip branch now. It was not, so every file the per-role
        // controllers are built from imported with animation off, the controllers came out with
        // no states, and no unit animated at all.
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[]{"Assets/Resources/Characters"}))
        {
            string cpath = AssetDatabase.GUIDToAssetPath(guid);
            // the doctor (Echo, approved 2026-12-30) is a modelled body with its own rig, built on the
            // Peasant_Man skeleton: it needs the same Humanoid avatar so the shared clips retarget
            bool body = cpath.EndsWith("_Tpose.fbx") || cpath.EndsWith("_raw.fbx")
                || cpath.Contains("/Characters/doctor/") || cpath.Contains("/Characters/spy/")
                || cpath.Contains("/Characters/spy_dark/");
            // the two clips that sit beside the bodies rather than in Clips/: the builder's own
            // loop. They were on neither branch, so their takes kept the Mixamo name and the Build
            // state read "Build<-mixamo.com" in the run log (2026-12-31 21:12).
            bool clip = cpath.Contains("/Anim9/") || cpath.Contains("/Characters/Clips/")
                || cpath.Contains("/Characters/worker_build") || cpath.Contains("/Characters/worker_dig");
            if (!body && !clip) continue;
            var cimp = AssetImporter.GetAtPath(cpath) as ModelImporter;
            if (cimp == null) continue;
            // materials are left to Unity's defaults: forcing External + ImportStandard here
            // produced assets that loaded with no renderer at all (run 52581282365: every card
            // reported "no renderer on Characters/<body>_Tpose"), so the pass now changes the
            // animation settings only.
            // 3 is Humanoid in the serialized importer (the installed characters carry
            // animationType: 3). The enum member is not named Humanoid in this Unity, so the
            // value is cast rather than guessed at.
            cimp.animationType = (ModelImporterAnimationType)3;
            // 1 creates the avatar from this model, 0 leaves the clip without one: same reason
            // as above, the member names are not relied on
            cimp.avatarSetup = (ModelImporterAvatarSetup)(body ? 1 : 0);
            cimp.importAnimation = clip;
            // Every Mixamo take is called "mixamo.com", so the imported clips were all named
            // mixamo.com: the controller states read as mixamo.com in the log, and
            // UnitAnimator.FindAttackClipLength looks for attack/hit/shoot/chop in the clip name
            // and never found one, so no attack was ever fitted to its damage cycle. Each clip
            // takes its own file name instead (worker_build, soldier_attack, ...), which is what
            // the state names and the proof lines already say.
            if (clip)
            {
                string takeName = System.IO.Path.GetFileNameWithoutExtension(cpath);
                var cis = cimp.defaultClipAnimations;
                if (cis == null || cis.Length == 0) cis = cimp.clipAnimations;
                if (cis != null && cis.Length > 0)
                {
                    bool renamed = false;
                    for (int i = 0; i < cis.Length; i++)
                        if (cis[i].name != takeName) { cis[i].name = takeName; renamed = true; }
                    if (renamed) cimp.clipAnimations = cis;
                }
            }
            cimp.importCameras = false;
            cimp.importLights = false;
            cimp.SaveAndReimport();
        }
        UnityEngine.Debug.Log("CHARACTERS: bodies and shared clips configured");
        // DIAGNOSTIC (Instinct, 2026-12-30, Kesho via main): the eight T-pose bodies come into the
        // build with "ImportFBX Errors: File is corrupted", and four of them reach the game with
        // no renderer at all (run 52681847230: card fit "no renderer" on Castle_Guard_01,
        // Erika_Archer, Knight_D_Pelegrini and Paladin_J_Nordstrom; CHECK2 ground NO_RENDERER=39).
        // This answers two questions with numbers instead of a guess: what Unity actually holds for
        // each body file (bytes, md5, meshes, renderers), and whether a copy imported with plain
        // Unity defaults (no Humanoid, no avatar) carries the mesh. The copies live in
        // Assets/_diag_bodies and are deleted again, so the shipped assets are not touched.
        try { ReportBodies(); } catch (System.Exception ex) {
            UnityEngine.Debug.Log("MESHREPORT FAILED " + ex.GetType().Name + ": " + ex.Message); }
        AssetDatabase.Refresh();
    }

    static void ReportBodies()
    {
        var files = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[]{"Assets/Resources/Characters"}))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.EndsWith("_Tpose.fbx") || p.EndsWith("_raw.fbx")) files.Add(p);
        }
        files.Sort();
        foreach (var p in files)
        {
            int meshes = 0;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(p)) if (a is Mesh) meshes++;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            int rends = go != null ? go.GetComponentsInChildren<Renderer>(true).Length : -1;
            long bytes = 0; string md5 = "-";
            try {
                bytes = new FileInfo(p).Length;
                using (var m = System.Security.Cryptography.MD5.Create())
                using (var fs = File.OpenRead(p)) {
                    var h = m.ComputeHash(fs);
                    var sb = new System.Text.StringBuilder();
                    foreach (var b in h) sb.Append(b.ToString("x2"));
                    md5 = sb.ToString();
                }
            } catch (System.Exception ex) { md5 = "ERR " + ex.GetType().Name; }
            UnityEngine.Debug.Log("MESHREPORT " + Path.GetFileName(p) + " bytes=" + bytes
                + " md5=" + md5 + " meshes=" + meshes + " renderers=" + rends
                + " root=" + (go != null ? go.name : "-")
                + " children=" + (go != null ? go.transform.childCount : -1));
        }
        // the same files imported with plain Unity defaults, in a throwaway folder
        string diag = "Assets/_diag_bodies";
        if (AssetDatabase.IsValidFolder(diag)) AssetDatabase.DeleteAsset(diag);
        AssetDatabase.CreateFolder("Assets", "_diag_bodies");
        foreach (var p in files)
        {
            string dst = diag + "/" + Path.GetFileName(p);
            try { File.Copy(p, dst, true); } catch (System.Exception ex) {
                UnityEngine.Debug.Log("DIAGDEFAULT " + Path.GetFileName(p) + " COPYFAILED "
                    + ex.GetType().Name); continue; }
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
            int meshes = 0;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(dst)) if (a is Mesh) meshes++;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(dst);
            int rends = go != null ? go.GetComponentsInChildren<Renderer>(true).Length : -1;
            UnityEngine.Debug.Log("DIAGDEFAULT " + Path.GetFileName(p) + " meshes=" + meshes
                + " renderers=" + rends + " root=" + (go != null ? go.name : "-")
                + " children=" + (go != null ? go.transform.childCount : -1));
        }
        AssetDatabase.DeleteAsset(diag);
        AssetDatabase.Refresh();
    }

    static AnimationClip PickClip(List<AnimationClip> clips, params string[] keys)
    {
        // exact clip names only (suffix after last '|'), so Idle never resolves
        // to 2H_Melee_Idle and Death_A never to Death_A_Pose
        foreach (var k in keys)
            foreach (var c in clips)
            {
                string n = c.name;
                int bar = n.LastIndexOf('|');
                if (bar >= 0) n = n.Substring(bar + 1);
                if (n == k) return c;
            }
        Debug.LogWarning("[TK] exact clip not found: " + string.Join("/", keys));
        return clips.Count > 0 ? clips[0] : null;
    }
    // per-character attack clip + attack period (s) + move speed (u/s), matching Battle UnitDef
    static void AnimSpec(string name, out string attack, out float rate, out float speed)
    {
        switch (name)
        {
            case "Barbarian":   attack = "2H_Melee_Attack_Chop"; rate = 1.0f; speed = 2.7f;  break;
            case "RogueHooded": attack = "2H_Ranged_Shoot";      rate = 1.1f; speed = 2.8f;  break;
            case "Rogue":       attack = "2H_Ranged_Shoot";      rate = 1.0f; speed = 2.9f;  break;
            case "Mage":        attack = "Spellcast_Shoot";      rate = 1.5f; speed = 2.5f;  break;
            default:            attack = "1H_Melee_Attack_Chop"; rate = 1.3f; speed = 2.25f; break;
        }
    }

    static void CreateAnimators()
    {
        Directory.CreateDirectory("Assets/Resources/Controllers");
        foreach (var name in Characters)
        {
            string fbx = "Assets/Resources/Models/" + name + ".fbx";
            if (!File.Exists(fbx)) { Debug.LogWarning("[TK] missing character " + fbx); continue; }
            var clips = new List<AnimationClip>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                var clip = obj as AnimationClip;
                if (clip != null && !clip.name.StartsWith("__preview")) clips.Add(clip);
            }
            Debug.Log("[TK] " + name + " clips: " + string.Join(", ", clips.ConvertAll(c => c.name).ToArray()));
            string attackName; float rate, speed;
            AnimSpec(name, out attackName, out rate, out speed);
            var idle = PickClip(clips, "Idle");
            var run = PickClip(clips, "Running_A");
            var attack = PickClip(clips, attackName);
            var death = PickClip(clips, "Death_A");
            Debug.Log("[TK] " + name + " chosen idle=" + idle.name + " run=" + run.name +
                      " attack=" + attack.name + " (" + attack.length.ToString("0.00") + "s) death=" + death.name);
            string ctrlPath = "Assets/Resources/Controllers/" + name + ".controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("State", AnimatorControllerParameterType.Int);
            var sm = ctrl.layers[0].stateMachine;
            var states = new AnimatorState[4];
            var chosen = new[]{ idle, run, attack, death };
            var names = new[]{ "Idle", "Run", "Attack", "Death" };
            for (int i = 0; i < 4; i++)
            {
                states[i] = sm.AddState(names[i]);
                states[i].motion = chosen[i];
                // run cycle matched to ground speed (no foot-sliding);
                // attack cycle matched to the unit's attack period (damage sync)
                states[i].speed = i == 1 ? speed / 2.7f
                                : i == 2 ? Mathf.Max(0.4f, attack.length / rate)
                                : 1f;
            }
            sm.defaultState = states[0];
            for (int i = 0; i < 4; i++)
            {
                var tr = sm.AddAnyStateTransition(states[i]);
                tr.hasExitTime = false;
                tr.duration = 0.12f;
                tr.AddCondition(AnimatorConditionMode.Equals, i, "State");
                tr.canTransitionToSelf = false;
            }
            EditorUtility.SetDirty(ctrl);
        }
        AssetDatabase.SaveAssets();
    }

    static void CreatePivotAnimators()
    {
        Directory.CreateDirectory("Assets/Resources/Controllers");
        foreach (var name in PivotModels)
        {
            string fbx = "Assets/Resources/Models/" + name + ".fbx";
            if (!File.Exists(fbx)) { Debug.LogWarning("[TK] missing pivot model " + fbx); continue; }
            var clips = new List<AnimationClip>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbx))
            {
                var clip = obj as AnimationClip;
                if (clip != null && !clip.name.StartsWith("__preview")) clips.Add(clip);
            }
            Debug.Log("[TK] pivot " + name + " clips: " + string.Join(", ", clips.ConvertAll(c => c.name).ToArray()));
            string ctrlPath = "Assets/Resources/Controllers/" + name + ".controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("State", AnimatorControllerParameterType.Int);
            var sm = ctrl.layers[0].stateMachine;
            string[] names = { "Idle", "Run", "Attack", "Death" };
            var states = new AnimatorState[4];
            for (int i = 0; i < 4; i++)
            {
                states[i] = sm.AddState(names[i]);
                states[i].motion = PickClip(clips, names[i]);
            }
            sm.defaultState = states[0];
            for (int i = 0; i < 4; i++)
            {
                var tr = sm.AddAnyStateTransition(states[i]);
                tr.hasExitTime = false; tr.duration = 0.30f; // fluid blend, no robotic snapping
                tr.AddCondition(AnimatorConditionMode.Equals, i, "State");
                tr.canTransitionToSelf = false;
            }
            EditorUtility.SetDirty(ctrl);
        }
        AssetDatabase.SaveAssets();
    }

    static void CreateKingAnimator()
    {
        string fbx = "Assets/Resources/Models/king_blue.fbx";
        if (!File.Exists(fbx)) { Debug.LogWarning("[TK] king model missing"); return; }
        var clips = new List<AnimationClip>();
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbx))
        {
            var clip = obj as AnimationClip;
            if (clip != null && !clip.name.StartsWith("__preview")) clips.Add(clip);
        }
        Debug.Log("[TK] King clips: " + string.Join(", ", clips.ConvertAll(c => c.name).ToArray()));
        // part-animation clips: pick the longest clip whose name ends with the state
        System.Func<string,AnimationClip> pick = (suffix) => {
            AnimationClip best = null;
            foreach (var c in clips)
                if (c.name.EndsWith(suffix) && (best == null || c.length > best.length)) best = c;
            return best != null ? best : (clips.Count > 0 ? clips[0] : null);
        };
        var idle = pick("Idle"); var attack = pick("Attack"); var death = pick("Death");
        Debug.Log("[TK] King chosen idle=" + idle.name + " attack=" + attack.name +
                  " (" + attack.length.ToString("0.00") + "s) death=" + death.name);
        Directory.CreateDirectory("Assets/Resources/Controllers");
        string ctrlPath = "Assets/Resources/Controllers/King.controller";
        if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("State", AnimatorControllerParameterType.Int);
        var sm = ctrl.layers[0].stateMachine;
        var chosen = new[]{ idle, idle, attack, death };
        var names = new[]{ "Idle", "Run", "Attack", "Death" };
        var states = new AnimatorState[4];
        for (int i = 0; i < 4; i++)
        {
            states[i] = sm.AddState(names[i]);
            states[i].motion = chosen[i];
            states[i].speed = i == 2 ? Mathf.Max(0.4f, attack.length / 1.6f) : 1f;
        }
        sm.defaultState = states[0];
        for (int i = 0; i < 4; i++)
        {
            var tr = sm.AddAnyStateTransition(states[i]);
            tr.hasExitTime = false; tr.duration = 0.22f;
            tr.AddCondition(AnimatorConditionMode.Equals, i, "State");
            tr.canTransitionToSelf = false;
        }
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
    }

    static void CreateScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("GameBootstrap");
        go.AddComponent<GameBootstrap>();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorBuildSettings.scenes = new[]{ new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
    }

    static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "Adam";
        PlayerSettings.productName = "Tower Kingdom";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.adam.towerkingdom");
        PlayerSettings.bundleVersion = "3.0";
        PlayerSettings.Android.bundleVersionCode = 21;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; // immersive, edge-to-edge
        PlayerSettings.Android.renderOutsideSafeArea = true; // draw into notch/cutout area
        PlayerSettings.Android.startInFullscreen = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        PlayerSettings.stripEngineCode = false;
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Minimal);
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]{ GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.useCustomKeystore = true;
        string ks = Path.GetFullPath(Path.Combine(Application.dataPath, "../../keystore/tower_kingdom.keystore"));
        string pwFile = Path.GetFullPath(Path.Combine(Application.dataPath, "../../keystore/keystore-password.txt"));
        PlayerSettings.Android.keystoreName = ks;
        PlayerSettings.Android.keyaliasName = "tower_kingdom";
        if (File.Exists(pwFile))
        {
            string pw = File.ReadAllText(pwFile).Trim();
            PlayerSettings.Android.keystorePass = pw;
            PlayerSettings.Android.keyaliasPass = pw;
        }
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/icon_512.png");
        if (icon != null)
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new[]{ icon });
        // lean quality for phone
        QualitySettings.SetQualityLevel(2, true);
        QualitySettings.shadows = ShadowQuality.HardOnly;
        QualitySettings.shadowDistance = 45f;
        QualitySettings.antiAliasing = 2;
    }

    // Instinct 189724: AndroidExternalToolsSettings lives in the Android build-support module.
    // A Linux CI editor has no Android module, so the direct references below stopped the whole
    // project compiling there - CS0234, 27 errors - and the Linux proof player could not be
    // built at all. The same four settings are now set by reflection when the type exists, and
    // the absence is logged instead of breaking the compile. Behaviour on an Android editor is
    // unchanged: same four paths, plus the JDK read-back line.
    static void SetAndroidTools(string jdk,string sdk,string ndk,string gradle)
    {
        System.Type t=null;
        foreach(var a in System.AppDomain.CurrentDomain.GetAssemblies()){
            t=a.GetType("UnityEditor.Android.AndroidExternalToolsSettings");
            if(t!=null) break;
        }
        if(t==null){
            Debug.LogWarning("[TK] Android build support is not installed in this editor - Android external tool paths not set");
            return;
        }
        var flags=System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static;
        var pairs=new[]{
            new System.Collections.Generic.KeyValuePair<string,string>("jdkRootPath",jdk),
            new System.Collections.Generic.KeyValuePair<string,string>("sdkRootPath",sdk),
            new System.Collections.Generic.KeyValuePair<string,string>("ndkRootPath",ndk),
            new System.Collections.Generic.KeyValuePair<string,string>("gradlePath",gradle)};
        foreach(var kv in pairs){
            var p=t.GetProperty(kv.Key,flags);
            if(p!=null&&p.CanWrite) p.SetValue(null,kv.Value);
        }
        var readBack=t.GetProperty("jdkRootPath",flags);
        Debug.Log("[TK] JDK="+(readBack!=null?System.Convert.ToString(readBack.GetValue(null)):jdk));
    }

    public static void BuildAndroid()
    {
        string ap = System.IO.Path.Combine(EditorApplication.applicationContentsPath,"PlaybackEngines/AndroidPlayer");
        EditorPrefs.SetString("JdkPath", System.IO.Path.Combine(ap,"OpenJDK"));
        EditorPrefs.SetString("AndroidSdkRoot", System.IO.Path.Combine(ap,"SDK"));
        EditorPrefs.SetString("AndroidNdkRoot", System.IO.Path.Combine(ap,"NDK"));
        EditorPrefs.SetString("GradlePath", System.IO.Path.Combine(ap,"Tools/gradle"));
        SetAndroidTools(System.IO.Path.Combine(ap,"OpenJDK"),System.IO.Path.Combine(ap,"SDK"),
            System.IO.Path.Combine(ap,"NDK"),System.IO.Path.Combine(ap,"Tools/gradle"));
        BuildAndroidReal();
    }
    public static void BuildAndroidReal()
    {
        Prepare();
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../TowerKingdom-v3.0-unity.apk"));
        var opts = new BuildPlayerOptions
        {
            scenes = new[]{ "Assets/Scenes/Main.unity" },
            locationPathName = outPath,
            target = BuildTarget.Android,
            options = BuildOptions.None // v2.4 no Development Build watermark
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[TK] Build result: " + report.summary.result + " size=" + report.summary.totalSize +
                  " errors=" + report.summary.totalErrors);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    public static void ExportAndroid()
    {
        string ap = System.IO.Path.Combine(EditorApplication.applicationContentsPath,"PlaybackEngines/AndroidPlayer");
        SetAndroidTools(System.IO.Path.Combine(ap,"OpenJDK"),System.IO.Path.Combine(ap,"SDK"),
            System.IO.Path.Combine(ap,"NDK"),System.IO.Path.Combine(ap,"Tools/gradle"));
        Prepare();
        EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../export-v30"));
        var opts = new BuildPlayerOptions
        {
            scenes = new[]{ "Assets/Scenes/Main.unity" },
            locationPathName = outPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[TK] Export result: " + report.summary.result + " errors=" + report.summary.totalErrors);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    // Enter play mode for TestDriver captures (run under xvfb, without -nographics, with -tkTest)
    public static void RunTests()
    {
        bool skip=false;
        foreach(var a in System.Environment.GetCommandLineArgs()) if(a=="-tkSkipPrepare") skip=true;
        RequireTkFonts();
        if(!skip) Prepare();
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        EditorApplication.EnterPlaymode();
    }
}
