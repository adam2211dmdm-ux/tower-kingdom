#if UNITY_EDITOR
// MixamoControllers.cs — Tower Kingdom
// EDITOR ONLY (runs inside the build, through BuildScript.Prepare).
//
// The four Mixamo characters and their single-motion clips are imported; this turns them
// into the one asset the game can actually drive: an AnimatorController per role, with the
// five named states UnitAnimator looks for (Idle, Walk, Run, Attack, Die) and the legacy
// integer parameter "State" so either driving path works.
//
// Roles and clips follow Assets/Resources/Characters/Clips/README.md exactly:
//   soldier_  -> Castle_Guard_01 and Paladin_J_Nordstrom (the README's heavy knight)
//   brute_    -> Warrok_W_Kurniawan
//   worker_   -> Peasant_Man
//   archer_   -> no character installed yet, so no controller is built for it
// The worker has no attack clip; the README says the chop is the melee swing, so Attack is
// worker_chop. Nothing is invented: a missing clip leaves that state out and says so.

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class MixamoControllers
{
    const string ClipDir = "Assets/Resources/Characters/Clips/";
    const string CtrlDir = "Assets/Resources/Controllers/";
    static readonly string[] States = { "Idle", "Walk", "Run", "Attack", "Die" };

    // role -> the clip prefix it plays, and the file for each state
    struct Role
    {
        public string ctrl;        // controller asset name, mx_<ctrl>
        public string prefix;      // clip file prefix
        public string attack;      // state name -> clip suffix (attack differs for the worker)
    }

    static readonly Role[] Roles = new Role[]{
        new Role{ ctrl="soldier", prefix="soldier", attack="attack" },
        new Role{ ctrl="paladin", prefix="soldier", attack="attack" },   // the README: same clip set
        new Role{ ctrl="brute",   prefix="brute",   attack="attack" },
        new Role{ ctrl="worker",  prefix="worker",  attack="chop"   },   // README: the chop is the swing
        // second batch (29 Dec): the clip names ARE the role names here, and each role's swing
        // is the one clip the delivery calls its attack
        new Role{ ctrl="archer",      prefix="archer",      attack="shoot" },
        new Role{ ctrl="magicarcher", prefix="magicarcher", attack="shoot" },
        new Role{ ctrl="firemage",    prefix="firemage",    attack="cast"  },
        new Role{ ctrl="hero",        prefix="hero",        attack="attack" },
        new Role{ ctrl="spy",         prefix="spy",         attack="work"  },
        new Role{ ctrl="medic",       prefix="medic",       attack="kneel" },
    };

    [MenuItem("Tools/Tower Kingdom/Animation/Create Mixamo Controllers", false, 30)]
    public static void CreateAll()
    {
        Directory.CreateDirectory(CtrlDir);
        foreach (var r in Roles) Create(r);
        CreateHorse();
        CreateBeast();
        CreateShared();
        AssetDatabase.SaveAssets();
        Debug.Log("[TKMX] controllers done");
    }

    // The Arabian horse (Grab3D pack) imports with its own takes but NO legacy Animation
    // component, so CavalryHorse found no clips at all and the horse stood still:
    //   [TKHORSE] ... player=False clips idle=NONE move=NONE
    // It gets the same treatment as the characters - one controller with a state per clip, the
    // state named after the clip - so the horse can be driven by an Animator instead.
    // v2 (Echo, 2026-12-30): the horse moved to hr_v2/light and hr_v2/dark. The light file builds the
    // controller; the dark file carries the same take names, so one controller drives both. The old
    // path pointed at a file that no longer exists, the controller was never built, and the horse in
    // the 13:27 run logged "driver=none clips idle=NONE move=NONE" - it stood still all run.
    const string HorseModel = "Assets/Resources/Models/hr_v2/light/arabian-horse-light_LOD0.fbx";
    const string HorseCtrl = "Assets/Resources/Controllers/mx_horse.controller";

    static void CreateHorse()
    {
        if (!File.Exists(HorseModel))
        {
            Debug.LogWarning("[TKMX] horse model not found: " + HorseModel + " - no horse controller built");
            return;
        }
        var clips = new List<AnimationClip>();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(HorseModel))
        {
            var c = o as AnimationClip;
            if (c != null && !c.name.StartsWith("__preview")) clips.Add(c);
        }
        if (clips.Count == 0)
        {
            Debug.LogWarning("[TKMX] " + HorseModel + " carries no animation clip - no horse controller built");
            return;
        }
        if (File.Exists(HorseCtrl)) AssetDatabase.DeleteAsset(HorseCtrl);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(HorseCtrl);
        var sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = null;
        foreach (var c in clips)
        {
            var st = sm.AddState(c.name);
            st.motion = c;
            if (idle == null || c.name.ToLowerInvariant().Contains("idle")) idle = st;
        }
        sm.defaultState = idle;
        EditorUtility.SetDirty(ctrl);
        var names = new List<string>();
        foreach (var c in clips) names.Add(c.name);
        Debug.Log("[TKMX] " + HorseCtrl + " -> " + string.Join(", ", names.ToArray()));
    }

    // The nine shared clips (Kesho via main, 2026-12-29): one Humanoid clip set retargeted onto
    // every approved body, so each role's controller is built from the same files and only the
    // attack differs. A body and a clip retarget through the avatar, not through the file, which is
    // why the clip import is Humanoid with no avatar of its own.
    const string SharedDir = "Assets/Resources/Characters/Anim9/";

    static void CreateShared()
    {
        var roles = new[]{
            new[]{ "soldier",     "attack_sword" },   // swordsman, light
            new[]{ "knight",      "attack_sword" },   // Knight_D_Pelegrini
            new[]{ "hero",        "attack_sword" },   // the Paladin
            new[]{ "brute",       "attack_sword" },   // Heraklios, the dark shadow knight
            new[]{ "demon",       "attack_sword" },   // the dark hero
            new[]{ "archer",      "shoot_arrow" },    // Erika
            new[]{ "magicarcher", "cast_spell" },     // Nightshade
            new[]{ "firemage",    "cast_spell" },     // Nightshade
            new[]{ "worker",      "attack" },         // Peasant_Man
            new[]{ "medic",       "attack" },
        };
        foreach (var r in roles) CreateFromShared(r[0], r[1]);
    }

    static AnimationClip SharedClip(string file)
    {
        string path = SharedDir + file + ".fbx";
        if (!File.Exists(path)) return null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            var c = o as AnimationClip;
            if (c != null && !c.name.StartsWith("__preview")) return c;
        }
        return null;
    }

    static void CreateFromShared(string role, string attackFile)
    {
        string ctrlPath = CtrlDir + "mx_" + role + ".controller";
        var map = new[]{
            new[]{ "Idle", "idle" }, new[]{ "Walk", "walk" }, new[]{ "Run", "run" },
            new[]{ "Attack", attackFile }, new[]{ "Die", "death" }, new[]{ "Hit", "hit" },
            // 2026-12-30 (main, 19:25 EET): the builder's own loop. Mixamo has no hammering clip;
            // what we have is "Standing Melee Attack Downward", an overhead two-handed strike, and
            // it gets its own state so Attack keeps meaning attack for every role.
            new[]{ "Build", "build" },
        };
        var clips = new List<AnimationClip>();
        var states = new List<string>();
        var names = new List<string>();
        foreach (var m in map)
        {
            var c = SharedClip(m[1]);
            if (c == null) { Debug.LogWarning("[TKMX] " + role + ": no clip " + m[1] + " - that state is left out"); continue; }
            clips.Add(c); states.Add(m[0]); names.Add(m[0] + "<-" + m[1]);
        }
        if (clips.Count == 0) { Debug.LogWarning("[TKMX] " + role + ": no shared clips at all, no controller"); return; }
        if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        var sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = null;
        for (int i = 0; i < clips.Count; i++)
        {
            var st = sm.AddState(states[i]);
            st.motion = clips[i];
            if (states[i] == "Idle") idle = st;
        }
        if (idle != null) sm.defaultState = idle;
        EditorUtility.SetDirty(ctrl);
        Debug.Log("[TKMX] " + ctrlPath + " -> " + string.Join(", ", names.ToArray()));
    }

    // The dark beast (2026-12-29, Kesho approved): Warrok ships its six takes in one file, so it
    // gets the horse's treatment - one controller, a state per action, the state named the way
    // UnitAnimator asks for it. The take names arrive as "Warrok_Rig|Idle"; the importer strips the
    // rig prefix, and the mapping here also matches on the words so a prefix that survives still
    // lands on the right state.
    const string BeastModel = "Assets/Resources/Models/wb_v1/Warrok_dark_beast.fbx";
    const string BeastCtrl = "Assets/Resources/Controllers/mx_beast.controller";

    static void CreateBeast()
    {
        if (!File.Exists(BeastModel))
        {
            Debug.LogWarning("[TKMX] dark beast model not found: " + BeastModel + " - no beast controller built");
            return;
        }
        var clips = new List<AnimationClip>();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(BeastModel))
        {
            var c = o as AnimationClip;
            if (c != null && !c.name.StartsWith("__preview")) clips.Add(c);
        }
        if (clips.Count == 0)
        {
            Debug.LogWarning("[TKMX] " + BeastModel + " carries no animation clip - no beast controller built");
            return;
        }
        if (File.Exists(BeastCtrl)) AssetDatabase.DeleteAsset(BeastCtrl);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(BeastCtrl);
        var sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = null;
        var made = new List<string>();
        foreach (var c in clips)
        {
            string n = c.name.ToLowerInvariant();
            string state = n.Contains("idle") ? "Idle"
                         : n.Contains("walk") ? "Walk"
                         : n.Contains("run") ? "Run"
                         : n.Contains("attack") ? "Attack"
                         : n.Contains("death") ? "Die"
                         : n.Contains("hit") ? "Hit"
                         : c.name;
            var st = sm.AddState(state);
            st.motion = c;
            made.Add(state + "<-" + c.name);
            if (state == "Idle") idle = st;
        }
        if (idle != null) sm.defaultState = idle;
        EditorUtility.SetDirty(ctrl);
        Debug.Log("[TKMX] " + BeastCtrl + " -> " + string.Join(", ", made.ToArray()));
    }

    static AnimationClip Clip(string path)
    {
        if (!File.Exists(path)) return null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            var c = o as AnimationClip;
            if (c != null && !c.name.StartsWith("__preview")) return c;
        }
        return null;
    }

    static void Create(Role r)
    {
        string[] suffix = { "idle", "walk", "run", r.attack, "death" };
        var clips = new AnimationClip[States.Length];
        var missing = new List<string>();
        for (int i = 0; i < States.Length; i++)
        {
            clips[i] = Clip(ClipDir + r.prefix + "_" + suffix[i] + ".fbx");
            if (clips[i] == null) missing.Add(r.prefix + "_" + suffix[i]);
        }
        if (missing.Count > 0)
            Debug.LogWarning("[TKMX] " + r.ctrl + " is missing clips: " + string.Join(", ", missing.ToArray()) +
                             " - those states are left out and the character still stands and renders");

        string path = CtrlDir + "mx_" + r.ctrl + ".controller";
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("State", AnimatorControllerParameterType.Int);
        var sm = ctrl.layers[0].stateMachine;
        var made = new AnimatorState[States.Length];
        for (int i = 0; i < States.Length; i++)
        {
            if (clips[i] == null) continue;
            made[i] = sm.AddState(States[i]);
            made[i].motion = clips[i];
        }
        if (made[0] != null) sm.defaultState = made[0];
        // the integer path the rest of the game already drives: 0 idle, 1 move, 2 attack, 3 die
        int[] codes = { 0, 1, 1, 2, 3 };
        for (int i = 0; i < States.Length; i++)
        {
            if (made[i] == null) continue;
            var tr = sm.AddAnyStateTransition(made[i]);
            tr.hasExitTime = false;
            tr.duration = 0.14f;
            tr.AddCondition(AnimatorConditionMode.Equals, codes[i], "State");
            tr.canTransitionToSelf = false;
        }
        EditorUtility.SetDirty(ctrl);
        var names = new List<string>();
        foreach (var c in clips) names.Add(c != null ? c.name : "NONE");
        Debug.Log("[TKMX] " + path + " -> " + string.Join(", ", names.ToArray()));
    }
}
#endif
