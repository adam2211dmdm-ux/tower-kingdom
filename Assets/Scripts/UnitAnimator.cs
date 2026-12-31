// UnitAnimator.cs — Tower Kingdom
// Runtime humanoid animation driver for units built on the KayKit standard skeleton.
//
// Contract (see MUSE-ANIM-SETUP-AR.md):
//   * imported clips only, played through the Animator that already sits on the model
//   * no AnimatorController is created at runtime, no IK, no runtime retargeting
//   * the attack clip is time-scaled so it finishes exactly one damage cycle
//     (Battle.cs lands the first hit at rate*0.45 and then one hit per rate)
//   * if a model has no Animator, no valid Avatar or no controller, Attach() returns
//     null, every hook in Battle.cs skips, and the existing procedural pivot
//     animation keeps running exactly as it does today
//
// States come from explicit state names when the controller has all five
// (Idle / Walk / Run / Attack / Die). If any is missing, it falls back to the
// legacy integer parameter "State" (0 idle, 1 moving, 2 attack, 3 die) that the
// rest of the game already drives.

using UnityEngine;

[DisallowMultipleComponent]
public class UnitAnimator : MonoBehaviour
{
    public const int StIdle = 0, StWalk = 1, StRun = 2, StAttack = 3, StDie = 4, StBuild = 5;
    // 2.2667 s clip at 1.4x = one swing every 1.62 s (main, 2026-12-30 19:25 EET: between 1.2x and
    // 1.6x, one swing landing between 1.4 s and 1.9 s).
    public const float BuildSpeed = 1.4f;

    // One field per unit, overridable from the Inspector, for clips whose contact
    // frame is not where Battle.cs lands the hit.
    [Tooltip("Where the clip's contact happens, as a fraction of the clip. Battle.cs lands the first hit at rate*0.45.")]
    public float impactFraction = 0.45f;

    [Header("Crossfade seconds")]
    public float fadeIdle = 0.18f;
    public float fadeWalk = 0.12f;
    public float fadeRun = 0.10f;
    public float fadeAttack = 0.06f;
    public float fadeDie = 0.20f;

    [Header("Locomotion thresholds (units per second)")]
    public float walkEnter = 0.15f;
    public float runEnter = 1.60f;

    [Header("Clip lookup")]
    [Tooltip("Name of the attack state in the controller. Leave as is to use 'Attack'.")]
    public string attackStateName = "Attack";

    static readonly string[] StateNames = { "Idle", "Walk", "Run", "Attack", "Die", "Build" };

    Animator anim;
    Entity owner;
    bool ready;              // animator + valid avatar + controller
    bool named;              // controller exposes all five named states
    int current = -1;        // current logical state (StIdle..StDie)
    int currentLoco = -1;    // Idle/Walk/Run actually playing while current == StRun
    float attackClipLength = -1f;
    float cycleRate = 1f;
    bool warnedNoAttackClip;

    /// <summary>
    /// Builds the driver for an entity, or returns null when the model cannot be driven.
    /// Called from Battle.cs at spawn and after a model swap.
    /// </summary>
    public static UnitAnimator Attach(Entity e)
    {
        if (e == null || e.model == null) return null;
        if (e.anim == null || e.anim.avatar == null || !e.anim.avatar.isValid) return null;
        if (e.anim.runtimeAnimatorController == null) return null;

        var ua = e.gameObject.GetComponent<UnitAnimator>();
        if (ua == null) ua = e.gameObject.AddComponent<UnitAnimator>();
        ua.Init(e);
        return ua.ready ? ua : null;
    }

    void Init(Entity e)
    {
        owner = e;
        anim = e.anim;
        ready = false;
        if (anim == null) return;

        anim.applyRootMotion = false;                 // root motion on = the clip slides the unit
        // CullUpdateTransforms, not AlwaysAnimate (main, 2026-12-31 19:31 EET): every unit kept
        // animating when the camera could not see it, and a match can hold 140 of them. This mode
        // keeps the last pose and skips the work off screen, so a unit that walks back into view
        // does not snap to a T-pose.
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        named = true;
        for (int i = 0; i < StateNames.Length; i++)
            if (!anim.HasState(0, Animator.StringToHash(StateNames[i]))) { named = false; break; }

        attackClipLength = FindAttackClipLength();
        current = -1; currentLoco = -1;
        anim.speed = 1f;
        ready = true;
    }

    float FindAttackClipLength()
    {
        var rac = anim != null ? anim.runtimeAnimatorController : null;
        if (rac == null || rac.animationClips == null) return -1f;
        string w = (string.IsNullOrEmpty(attackStateName) ? "attack" : attackStateName).ToLowerInvariant();
        for (int i = 0; i < rac.animationClips.Length; i++)
        {
            var c = rac.animationClips[i];
            if (c == null) continue;
            string n = c.name.ToLowerInvariant();
            // chop/slash: the Mixamo worker's attack is worker_chop (the README's stand-in for a
            // swing), so the impact timing must still find it
            if (n == w || n.Contains(w) || n.Contains("attack") || n.Contains("hit")
                || n.Contains("shoot") || n.Contains("chop") || n.Contains("slash"))
                return c.length;
        }
        return -1f;
    }

    /// <summary>Battle.cs calls this when an attack cycle starts, with the unit's rate.</summary>
    public void SetCycleRate(float rate)
    {
        cycleRate = Mathf.Max(0.05f, rate);
        ApplyAttackSpeed();
    }

    // The kinds whose "attack" state is really a WORK LOOP - mine, chop, cast net, kneel - rather
    // than a swing that has to land on a damage tick. A work loop fitted to the unit's cycle
    // (clipLength/cycleRate) plays in slow motion and parks the man mid-stroke: that is the
    // "standing bent forward" Kesho saw on the Mixamo workers (2026-12-29). Work loops run at
    // their own speed; combat units keep the exact sync below.
    static bool IsWorkKind(string kind)
    {
        switch (kind)
        {
            case "builder": case "lumberjack": case "miner": case "hunter":
            case "fisherman": case "cook": case "spy": case "medic":
                return true;
            default:
                return false;
        }
    }

    void ApplyAttackSpeed()
    {
        if (!ready || anim == null || current != StAttack) return;
        if (IsWorkKind(owner != null ? owner.kind : null))
        {
            anim.speed = 1f;
            return;
        }
        if (attackClipLength <= 0f)
        {
            if (!warnedNoAttackClip)
            {
                warnedNoAttackClip = true;
                Debug.LogWarning("[UnitAnimator] " + name + ": no attack clip found in the controller. " +
                                 "The attack plays at normal speed and will drift from the damage cycle.", this);
            }
            return;
        }
        // The clip plays once in cycleRate seconds, so its contact at impactFraction
        // happens at impactFraction * cycleRate, which is where Battle.cs lands the hit.
        anim.speed = attackClipLength / cycleRate;
    }

    /// <summary>Battle.cs calls this from Entity.SetAnim with the same 0..3 codes it already uses.</summary>
    public void Play(int state)
    {
        if (!ready || anim == null) return;

        int logical = state == 1 ? StRun          // SetAnim(1) means "moving": Update splits walk/run by speed
                    : state == 2 ? StAttack
                    : state == 3 ? StDie
                    : state == 4 ? StBuild        // the builder at a site (main, 2026-12-30 19:25 EET)
                    : StIdle;

        if (logical == current)
        {
            // Same state: never restart the clip, only keep locomotion in sync.
            if (logical == StRun) Loco();
            return;
        }

        current = logical;
        // The build loop is one overhead strike, 2.2667 s at natural speed. 1.4x lands a swing every
        // 1.62 s: fast enough to read as work, slow enough that it is not a woodpecker. Everything
        // else runs at 1x, and Attack keeps its own timing below.
        anim.speed = logical == StBuild ? BuildSpeed : 1f;
        if (logical == StAttack) anim.speed = 1f;

        if (logical == StRun) { currentLoco = -1; Loco(); return; }

        Cross(StateNames[logical]);
        if (logical == StAttack) ApplyAttackSpeed();
    }

    void Loco()
    {
        int want = StRun;
        float sp = owner != null ? owner.vel.magnitude : 0f;
        if (sp < walkEnter) want = StIdle;
        else if (sp < runEnter) want = StWalk;
        if (want == currentLoco) return;
        currentLoco = want;
        Cross(StateNames[want]);
    }

    string missingState;   // the last state a controller was found not to carry
    void Cross(string stateName)
    {
        if (!ready || anim == null) return;

        if (!named)
        {
            // Legacy controllers: drive the integer parameter the game already sets.
            int legacy = stateName == StateNames[StDie] ? 3
                       : stateName == StateNames[StAttack] ? 2
                       : stateName == StateNames[StBuild] ? 2   // an old controller has no build clip; the swing is the nearest
                       : (stateName == StateNames[StWalk] || stateName == StateNames[StRun]) ? 1 : 0;
            if (anim.HasParameter("State")) anim.SetInteger("State", legacy);
            return;
        }

        int hash = Animator.StringToHash(stateName);
        if (!anim.HasState(0, hash))
        {
            // Cross used to return here in silence, so a controller without the state froze the
            // unit with nothing in the log to say why (2026-12-30, found while reviewing the unit
            // animation paths). One line per distinct missing state, naming the controller and the
            // unit kind, so a run explains a still unit instead of leaving it to be guessed at.
            if (missingState != stateName)
            {
                missingState = stateName;
                Debug.LogWarning("[TKANIM] state " + stateName + " is not in controller " +
                                 (anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "none") +
                                 (owner != null ? " (kind=" + owner.kind + ")" : "") +
                                 " - the unit holds its previous pose");
            }
            return;
        }
        float fade = stateName == StateNames[StAttack] ? fadeAttack
                   : stateName == StateNames[StDie] ? fadeDie
                   : stateName == StateNames[StRun] ? fadeRun
                   : stateName == StateNames[StWalk] ? fadeWalk : fadeIdle;
        // Instinct 188457: walk/run start at the soldier's own phase of
        // the cycle, not 0 for the whole battalion on the same frame.
        // Attack/idle/die still start at 0 (impact timing untouched).
        float startAt=(stateName==StateNames[StWalk]||stateName==StateNames[StRun])&&owner!=null?owner.gaitOffset:0f;
        anim.CrossFade(hash, fade, 0, startAt);
    }

    void Update()
    {
        if (!ready || anim == null || owner == null) return;
        if (current != StRun) return;      // only the moving state is speed-driven
        Loco();
    }
}

// Animator has no public "has parameter" test; this is the standard safe lookup.
public static class AnimatorParamCheck
{
    public static bool HasParameter(this Animator a, string paramName)
    {
        if (a == null || a.runtimeAnimatorController == null) return false;
        var ps = a.parameters;
        if (ps == null) return false;
        for (int i = 0; i < ps.Length; i++)
            if (ps[i].name == paramName) return true;
        return false;
    }
}
