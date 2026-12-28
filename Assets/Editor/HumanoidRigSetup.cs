// HumanoidRigSetup.cs — Tower Kingdom
// EDITOR ONLY. Put this file in Assets/Editor/.
//
// What it does:
//   1. Converts the model assets (FBX/GLB) under a folder to Humanoid rigs with
//      "Create From This Model", which is the step that gives a KayKit model a
//      usable Avatar and bone mapping.
//   2. Same pass over every prefab that uses those models (the "all units" pass).
//   3. Prints the resolved bone mapping per model: which human bones Unity matched
//      and which it left empty.
//   4. Builds a shared Animator Controller ASSET (Idle/Walk/Run/Attack/Die) from the
//      clips found in the folder. This runs at EDIT time and writes an asset;
//      nothing is generated at runtime.
//
// Safety rules built in:
//   * idempotent: a model that is already Human + CreateFromThisModel is skipped
//   * a model with no skinned mesh is never touched (nothing to map)
//   * every action and every skip is reported with the reason
//   * the report is written to <project>/RigReport.txt as well as the console

#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class HumanoidRigSetup
{
    const string PrefFolders = "TK_RigFolders";
    const string StateParam = "State";
    static readonly string[] StateNames = { "Idle", "Walk", "Run", "Attack", "Die" };
    static readonly string[] AttackHints = { "attack", "hit", "shoot", "punch", "slash" };
    static readonly string[] DieHints = { "die", "death", "dead", "fall" };

    // ------------------------------------------------------------------ menu

    [MenuItem("Tools/Tower Kingdom/Animation/1 - Convert Folder To Humanoid", false, 10)]
    static void ConvertPickedFolder()
    {
        string abs = EditorUtility.OpenFolderPanel("Pick the folder with the KayKit models", "Assets", "");
        if (string.IsNullOrEmpty(abs)) return;
        string rel = ToProjectPath(abs);
        if (string.IsNullOrEmpty(rel)) { Debug.LogError("[Rig] Folder must be inside this project: " + abs); return; }

        RememberFolder(rel);
        var log = new StringBuilder();
        log.AppendLine("=== Convert to Humanoid: " + rel + " ===");
        ConvertModels(new[] { rel }, log);
        Flush(log);
    }

    [MenuItem("Tools/Tower Kingdom/Animation/2 - Convert Every Unit Prefab", false, 11)]
    static void ConvertAllUnits()
    {
        var folders = LoadFolders();
        if (folders.Count == 0)
        {
            Debug.LogWarning("[Rig] No folders remembered yet. Run item 1 once first.");
            return;
        }
        var log = new StringBuilder();
        log.AppendLine("=== Convert every unit prefab in " + folders.Count + " folder(s) ===");
        ConvertModels(folders.ToArray(), log);
        ConvertPrefabModels(folders.ToArray(), log);
        Flush(log);
    }

    [MenuItem("Tools/Tower Kingdom/Animation/3 - Print Bone Mapping Report", false, 12)]
    static void PrintBones()
    {
        var folders = LoadFolders();
        if (folders.Count == 0) { Debug.LogWarning("[Rig] No folders remembered yet."); return; }
        var log = new StringBuilder();
        log.AppendLine("=== Bone mapping report ===");
        foreach (var path in FindModels(folders.ToArray()))
            AppendBoneMapping(path, log);
        Flush(log);
    }

    [MenuItem("Tools/Tower Kingdom/Animation/4 - Build Unit Animator Controller", false, 13)]
    static void BuildController()
    {
        string abs = EditorUtility.OpenFolderPanel("Pick the folder with the KayKit animation clips", "Assets", "");
        if (string.IsNullOrEmpty(abs)) return;
        string rel = ToProjectPath(abs);
        if (string.IsNullOrEmpty(rel)) { Debug.LogError("[Rig] Folder must be inside this project."); return; }

        string outPath = rel.TrimEnd('/') + "/TK_UnitAnimator.controller";
        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(outPath) != null)
        {
            Debug.LogWarning("[Rig] " + outPath + " already exists. Delete it first if you want it rebuilt.");
            return;
        }

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(outPath);
        if (ctrl == null) { Debug.LogError("[Rig] Could not create the controller asset."); return; }
        ctrl.AddParameter(StateParam, AnimatorControllerParameterType.Int);

        var sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = null;
        var log = new StringBuilder();
        log.AppendLine("=== Building " + outPath + " ===");

        foreach (var stateName in StateNames)
        {
            var clip = FindClip(rel, stateName);
            if (clip == null)
            {
                log.AppendLine("  " + stateName.PadRight(7) + " : NO CLIP FOUND (state left out)");
                continue;
            }
            var st = sm.AddState(stateName);
            st.motion = clip;
            st.writeDefaultValues = true;
            if (stateName == "Idle") idle = st;
            log.AppendLine("  " + stateName.PadRight(7) + " : " + clip.name + "  (" + clip.length.ToString("0.00") + "s)");
        }
        if (idle != null) sm.defaultState = idle;

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        log.AppendLine("Done. Assign this controller to the unit prefab's Animator, then press Play.");
        Flush(log);
    }

    // ------------------------------------------------------------- conversion

    static void ConvertModels(string[] folders, StringBuilder log)
    {
        var paths = FindModels(folders);
        log.AppendLine("Model assets found: " + paths.Count);
        int changed = 0, skipped = 0, failed = 0;

        foreach (var path in paths)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) { log.AppendLine("  SKIP  " + path + "  (not a model importer)"); skipped++; continue; }

            if (!HasSkinnedMesh(path))
            {
                log.AppendLine("  SKIP  " + path + "  (no SkinnedMeshRenderer: nothing to map, left untouched)");
                skipped++;
                continue;
            }

            bool already = imp.animationType == ModelImporterAnimationType.Human
                        && imp.avatarSetup == ModelImporterAvatarSetup.CreateFromThisModel;
            if (already)
            {
                log.AppendLine("  OK    " + path + "  (already Humanoid + CreateFromThisModel, untouched)");
                skipped++;
                AppendBoneMapping(path, log);
                continue;
            }

            string before = imp.animationType + "/" + imp.avatarSetup;
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.sourceAvatar = null;                 // never copy from another model
            try
            {
                imp.SaveAndReimport();
                var after = AssetImporter.GetAtPath(path) as ModelImporter;
                string now = after != null ? after.animationType + "/" + after.avatarSetup : "?";
                log.AppendLine("  CHANGED " + path + "  " + before + " -> " + now);
                changed++;
                AppendBoneMapping(path, log);
            }
            catch (System.Exception ex)
            {
                log.AppendLine("  FAILED  " + path + "  " + ex.GetType().Name + ": " + ex.Message);
                failed++;
            }
        }

        log.AppendLine("Summary: " + changed + " changed, " + skipped + " skipped, " + failed + " failed.");
        if (failed > 0) log.AppendLine("A failed import means Unity refused the rig. Do not use that model until it is fixed.");
    }

    // Prefabs are not what carries the rig: the model asset inside them is.
    // This pass finds the prefabs, resolves the model they depend on, and converts that.
    static void ConvertPrefabModels(string[] folders, StringBuilder log)
    {
        var guids = AssetDatabase.FindAssets("t:Prefab", folders);
        log.AppendLine("Prefabs found: " + guids.Length);
        var models = new HashSet<string>();

        foreach (var g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            foreach (var dep in AssetDatabase.GetDependencies(p, true))
            {
                if (!IsModelPath(dep)) continue;
                models.Add(dep);
                log.AppendLine("  PREFAB " + p + " -> model " + dep);
            }
        }
        if (models.Count == 0) { log.AppendLine("  (no prefab references a model asset)"); return; }
        var arr = new string[models.Count];
        models.CopyTo(arr);
        ConvertModels(arr, log);
    }

    static void AppendBoneMapping(string path, StringBuilder log)
    {
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) return;
        var hd = imp.humanDescription;
        var hb = hd.human;
        if (hb == null || hb.Length == 0)
        {
            log.AppendLine("        bones: none (no human description: the model did not import as Humanoid)");
            return;
        }

        int mapped = 0, empty = 0;
        var emptyNames = new List<string>();
        foreach (var b in hb)
        {
            if (string.IsNullOrEmpty(b.boneName)) { empty++; emptyNames.Add(b.humanName); }
            else mapped++;
        }

        log.AppendLine("        bones: " + mapped + " mapped, " + empty + " empty of " + hb.Length +
                       "  (skeleton bones found: " + (hd.skeleton != null ? hd.skeleton.Length : 0) + ")");
        if (empty > 0)
        {
            log.AppendLine("        EMPTY: " + string.Join(", ", emptyNames.ToArray()));
            log.AppendLine("        An empty bone means the clip will not move that limb. Fix the bone names in the FBX,");
            log.AppendLine("        or map them by hand in the Avatar inspector before using the clips.");
        }
    }

    // ------------------------------------------------------------------ helpers

    static bool HasSkinnedMesh(string path)
    {
        var all = AssetDatabase.LoadAllAssetsAtPath(path);
        if (all == null) return false;
        foreach (var o in all)
        {
            var go = o as GameObject;
            if (go != null && go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) return true;
        }
        return false;
    }

    static List<string> FindModels(string[] folders)
    {
        var list = new List<string>();
        var guids = AssetDatabase.FindAssets("t:Model", folders);
        foreach (var g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (IsModelPath(p) && !list.Contains(p)) list.Add(p);
        }
        return list;
    }

    static bool IsModelPath(string p)
    {
        string e = Path.GetExtension(p).ToLowerInvariant();
        return e == ".fbx" || e == ".glb" || e == ".gltf" || e == ".dae" || e == ".obj";
    }

    static AnimationClip FindClip(string folder, string stateName)
    {
        var guids = AssetDatabase.FindAssets("t:AnimationClip", new[] { folder });
        string want = stateName.ToLowerInvariant();
        AnimationClip best = null;
        int bestScore = -1;

        foreach (var g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(p);
            if (clip == null) continue;
            string n = clip.name.ToLowerInvariant();

            int score = -1;
            if (n == want) score = 100;
            else if (n.Contains(want)) score = 60;
            else if (stateName == "Attack") { foreach (var h in AttackHints) if (n.Contains(h)) { score = 40; break; } }
            else if (stateName == "Die") { foreach (var h in DieHints) if (n.Contains(h)) { score = 40; break; } }
            else if (stateName == "Walk" && n.Contains("walk")) score = 40;
            else if (stateName == "Run" && (n.Contains("run") || n.Contains("sprint"))) score = 40;

            if (score > bestScore) { bestScore = score; best = clip; }
        }
        return bestScore > 0 ? best : null;
    }

    static string ToProjectPath(string abs)
    {
        abs = abs.Replace('\\', '/');
        string data = Application.dataPath.Replace('\\', '/');   // .../Assets
        if (!abs.StartsWith(data)) return null;
        return "Assets" + abs.Substring(data.Length);
    }

    static void RememberFolder(string rel)
    {
        var list = LoadFolders();
        if (!list.Contains(rel)) list.Add(rel);
        EditorPrefs.SetString(PrefFolders, string.Join("|", list.ToArray()));
    }

    static List<string> LoadFolders()
    {
        var list = new List<string>();
        string raw = EditorPrefs.GetString(PrefFolders, "");
        if (string.IsNullOrEmpty(raw)) return list;
        foreach (var s in raw.Split('|')) if (!string.IsNullOrEmpty(s)) list.Add(s);
        return list;
    }

    static void Flush(StringBuilder log)
    {
        string text = log.ToString();
        Debug.Log("[Rig]\n" + text);
        try
        {
            string outPath = Path.Combine(Application.dataPath, "../RigReport.txt");
            File.WriteAllText(outPath, text);
            Debug.Log("[Rig] Report written to " + Path.GetFullPath(outPath));
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[Rig] Could not write RigReport.txt: " + ex.Message);
        }
    }
}
#endif
