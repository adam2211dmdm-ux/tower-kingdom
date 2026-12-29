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
        CreateDarkBeast();
        AssetDatabase.SaveAssets();
        Debug.Log("[TKMX] controllers done");
    }

    // The Arabian horse (Grab3D pack) imports with its own takes but NO legacy Animation
    // component, so CavalryHorse found no clips at all and the horse stood still:
    //   [TKHORSE] ... player=False clips idle=NONE move=NONE
    // It gets the same treatment as the characters - one controller with a state per clip, the
    // state named after the clip - so the horse can be driven by an Animator instead.
    const string HorseModel = "Assets/Resources/Models/hr_v1/arabian-horse-30k_LOD0.fbx";
    const string HorseCtrl = "Assets/Resources/Controllers/mx_horse.controller";

    // The dark kingdom's creature (Kesho via main, 2026-12-29): a rigged beast on the mixamorig
    // skeleton with Idle, Attack and Hit takes of its own. It gets the same treatment as the
    // characters - one controller, the integer State parameter every unit already drives - so the
    // game can play its recorded clips instead of turning parts. No walk take exists, so state 1
    // (move) plays Idle: it walks on the ground with its own clips or not at all.
    const string BeastModel = "Assets/Resources/Models/dark_beast/dark_beast_LOD0.fbx";
    const string BeastCtrl = "Assets/Resources/Controllers/mx_darkbeast.controller";

    static void CreateDarkBeast()
    {
        if (!File.Exists(BeastModel))
        {
            Debug.LogWarning("[TKMX] beast model not found: " + BeastModel + " - no beast controller built");
            return;
        }
        AnimationClip idle = null, attack = null, hit = null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(BeastModel))
        {
            var c = o as AnimationClip;
            if (c == null || c.name.StartsWith("__preview")) continue;
            string n = c.name.ToLowerInvariant();
            if (n.EndsWith("idle")) idle = c;
            else if (n.EndsWith("attack")) attack = c;
            else if (n.EndsWith("hit") && hit == null) hit = c;   // Hit.001/.002 are duplicates per LOD
        }
        if (idle == null && attack == null && hit == null)
        {
            Debug.LogWarning("[TKMX] " + BeastModel + " carries no idle/attack/hit take - no beast controller built");
            return;
        }
        if (File.Exists(BeastCtrl)) AssetDatabase.DeleteAsset(BeastCtrl);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(BeastCtrl);
        ctrl.AddParameter("State", AnimatorControllerParameterType.Int);
        var sm = ctrl.layers[0].stateMachine;
        AnimatorState stIdle = null, stAttack = null, stHit = null;
        if (idle != null) { stIdle = sm.AddState("Idle"); stIdle.motion = idle; sm.defaultState = stIdle; }
        if (attack != null) { stAttack = sm.AddState("Attack"); stAttack.motion = attack; }
        if (hit != null) { stHit = sm.AddState("Hit"); stHit.motion = hit; }
        System.Action<AnimatorState, int> wire = (st, code) =>
        {
            if (st == null) return;
            var tr = sm.AddAnyStateTransition(st);
            tr.hasExitTime = false;
            tr.duration = 0.12f;
            tr.AddCondition(AnimatorConditionMode.Equals, code, "State");
            tr.canTransitionToSelf = false;
        };
        wire(stIdle, 0);
        wire(stIdle, 1);     // no walk take: moving plays the idle cycle
        wire(stAttack, 2);
        wire(stHit, 3);
        EditorUtility.SetDirty(ctrl);
        Debug.Log("[TKMX] " + BeastCtrl + " -> idle=" + (idle != null ? idle.name : "NONE") +
                  ", attack=" + (attack != null ? attack.name : "NONE") +
                  ", hit=" + (hit != null ? hit.name : "NONE"));
    }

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
