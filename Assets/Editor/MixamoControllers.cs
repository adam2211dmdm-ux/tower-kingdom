#if UNITY_EDITOR
// MixamoControllers.cs — Tower Kingdom
// EDITOR ONLY (runs inside the build, through BuildScript.Prepare).
//
// One AnimatorController per role, with the six named states UnitAnimator looks for
// (Idle, Walk, Run, Attack, Die, Build) and the legacy integer parameter "State" as a belt
// and braces, so a missing state can never leave a unit frozen again.
//
// The clip sets live in Assets/Resources/Characters/Clips/, one set per role. Where a role has
// no set of its own the nearest set is borrowed - knight on soldier, paladin on hero, demon on
// brute - and each controller's [TKMX] line says which set it was built from.
// The worker's swing is worker_chop and its work loop is worker_work; Build is the Mixamo
// overhead strike in worker_build.fbx, used for every role's Build state.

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

    // role -> the clip set it plays. Every role that has a set of its own uses it; where none
    // exists the nearest set is borrowed, and the borrowing is named here and in the run log so
    // nobody wonders later why a knight swings with soldier clips (main, 2026-12-31 20:20 EET).
    struct Role
    {
        public string ctrl;     // controller asset name, mx_<ctrl>
        public string prefix;   // clip file prefix in Clips/
        public string attack;   // the clip that plays in the Attack state
        public string note;     // whose set this is
    }

    static readonly Role[] Roles = new Role[]{
        new Role{ ctrl="worker",      prefix="worker",      attack="chop",   note="own set" },
        new Role{ ctrl="soldier",     prefix="soldier",     attack="attack", note="own set" },
        new Role{ ctrl="knight",      prefix="soldier",     attack="attack", note="borrows the soldier set - no knight clips exist" },
        new Role{ ctrl="archer",      prefix="archer",      attack="shoot",  note="own set" },
        new Role{ ctrl="hero",        prefix="hero",        attack="attack", note="own set" },
        new Role{ ctrl="paladin",     prefix="hero",        attack="attack", note="borrows the hero set - no paladin clips exist" },
        new Role{ ctrl="brute",       prefix="brute",       attack="attack", note="own set" },
        new Role{ ctrl="demon",       prefix="brute",       attack="attack", note="borrows the brute set - no demon clips exist" },
        new Role{ ctrl="spy",         prefix="spy",         attack="work",   note="own set" },
        new Role{ ctrl="medic",       prefix="medic",       attack="kneel",  note="own set" },
        new Role{ ctrl="magicarcher", prefix="magicarcher", attack="shoot",  note="own set" },
        new Role{ ctrl="firemage",    prefix="firemage",    attack="cast",   note="own set" },
    };

    // The six states UnitAnimator looks for, with the clip suffix each one wants. ALL SIX must
    // exist in every controller: UnitAnimator turns its named-state path off when one is missing
    // and falls back to an integer parameter, and on 2026-12-31 the Build state was missing
    // because no build clip existed, so no clip played on any unit at all and every rig measured
    // a still arm. A state that cannot find its clip is filled from the nearest one that exists
    // and the substitution is logged, because a missing state is never a small thing here.
    static readonly string[][] StateMap = new[]{
        new[]{"Idle","idle"}, new[]{"Walk","walk"}, new[]{"Run","run"},
        new[]{"Attack",null},                      // per role: r.attack
        new[]{"Die","death"},
        new[]{"Build","build"},
    };

    // the build loop: the Mixamo overhead strike, wherever it lives. Two paths because the clip
    // was first dropped in beside the bodies and the Anim9 folder is the other obvious home.
    static readonly string[] BuildClipPaths = {
        "Assets/Resources/Characters/Anim9/build.fbx",
        "Assets/Resources/Characters/worker_build.fbx",
    };

    [MenuItem("Tools/Tower Kingdom/Animation/Create Mixamo Controllers", false, 30)]
    public static void CreateAll()
    {
        Directory.CreateDirectory(CtrlDir);
        foreach (var r in Roles) Create(r);
        CreateHorse();
        CreateBeast();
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

    static AnimationClip BuildClip()
    {
        foreach (var p in BuildClipPaths)
        {
            var c = Clip(p);
            if (c != null) return c;
        }
        Debug.LogError("[TKMX] no build clip found - tried " + string.Join(", ", BuildClipPaths));
        return null;
    }

    // The nearest clip this role actually has, so a state never disappears from the controller.
    static AnimationClip FallbackClip(Role r, string state)
    {
        if (state == "Build") return BuildClip();
        string[] order = { "idle", "walk", "run", r.attack, "attack", "work", "chop", "shoot",
                           "cast", "kneel", "death" };
        foreach (var s in order)
        {
            if (string.IsNullOrEmpty(s)) continue;
            var c = Clip(ClipDir + r.prefix + "_" + s + ".fbx");
            if (c != null) return c;
        }
        return null;
    }

    static void Create(Role r)
    {
        var states = new List<string>();
        var clips = new List<AnimationClip>();
        var notes = new List<string>();
        foreach (var m in StateMap)
        {
            string state = m[0];
            string suffix = m[1] == null ? r.attack : m[1];
            AnimationClip c = state == "Build" ? BuildClip() : Clip(ClipDir + r.prefix + "_" + suffix + ".fbx");
            if (c == null)
            {
                c = FallbackClip(r, state);
                if (c == null)
                {
                    Debug.LogError("[TKMX] " + r.ctrl + ": state " + state + " has no clip at all (" +
                                   r.prefix + "_" + suffix + ") - the controller will lack it and " +
                                   "UnitAnimator's named path turns off for this role");
                    notes.Add(state + "=MISSING");
                    continue;
                }
                Debug.LogWarning("[TKMX] " + r.ctrl + ": no " + r.prefix + "_" + suffix +
                                 " for state " + state + ", using " + c.name);
                notes.Add(state + "<-" + c.name + " (no " + r.prefix + "_" + suffix + ")");
            }
            else notes.Add(state + "<-" + c.name);
            states.Add(state);
            clips.Add(c);
        }
        if (clips.Count == 0)
        {
            Debug.LogError("[TKMX] " + r.ctrl + ": no clips found under " + ClipDir + r.prefix + "_* - no controller built");
            return;
        }
        string path = CtrlDir + "mx_" + r.ctrl + ".controller";
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        // Declared even though the named-state path should never need it: if a state is ever
        // missing again, UnitAnimator's legacy fallback finds this parameter and the unit still
        // moves instead of standing frozen with nothing in the log.
        ctrl.AddParameter("State", AnimatorControllerParameterType.Int);
        var sm = ctrl.layers[0].stateMachine;
        AnimatorState idle = null;
        for (int i = 0; i < clips.Count; i++)
        {
            var st = sm.AddState(states[i]);
            st.motion = clips[i];
            if (states[i] == "Idle") idle = st;
        }
        if (idle != null) sm.defaultState = idle;
        // the integer path the rest of the game already drives: 0 idle, 1 move, 2 attack, 3 die
        int[] codes = { 0, 1, 1, 2, 3 };
        string[] codeStates = { "Idle", "Walk", "Run", "Attack", "Die" };
        for (int i = 0; i < codeStates.Length; i++)
        {
            int si = states.IndexOf(codeStates[i]);
            if (si < 0) continue;
            var tr = sm.AddAnyStateTransition(sm.states[si].state);
            tr.hasExitTime = false;
            tr.duration = 0.14f;
            tr.AddCondition(AnimatorConditionMode.Equals, codes[i], "State");
            tr.canTransitionToSelf = false;
        }
        EditorUtility.SetDirty(ctrl);
        Debug.Log("[TKMX] " + path + " [" + r.note + "] -> " + string.Join(", ", notes.ToArray()));
    }

}

#endif
