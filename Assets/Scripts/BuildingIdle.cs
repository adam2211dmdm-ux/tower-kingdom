using UnityEngine;
using System.Collections.Generic;

// Instinct 1897xx (Kesho): ONE cheap idle-motion system for every building and store, driven by
// the NAMES of the model's own child objects. No renderer, no clip, no Animator: a placed
// building gets one component, a small struct array built once at spawn, and Update writes
// rotation / position / material properties on those transforms only.
//
// THE CONVENTION (Muse's elixir mine, standard from here on): every moving part is a separate
// object named Anim_<Part>, never material-joined, pivots preserved in LOD0. The suffix decides
// the motion:
//   Anim_Cart          roll along the track (its Anim_CartWheel_* children spin themselves)
//   Anim_CartWheel_FL  spin about local +Y
//   Anim_CraneJib      slew (slow yaw sweep about +Y)
//   Anim_CraneHook     swing from the jib tip (pivot is the hook's own origin)
//   Anim_CraneWinch    drum spin about local +Y
//   Anim_Door_L/R      hinge about local +Y, small angle
//   Anim_Banner_L/R    sway about local X from the rod
//   Anim_Flag_L/R      flap about local Z, faster and wider than a banner
//   Anim_Lantern       swing about local X
//   Anim_ValveWheel    spin about local +Y
//   Anim_Glow_*        emission pulse through a material property block (never a shader swap)
// Spin always uses local +Y as the axle; glow only modulates an emission colour that is already
// there. A building with no Anim_* (and no legacy word below) gets NO component at all.
//
// Cost: one component per building, at most MaxParts transforms, updated on every other frame,
// with zero allocation inside Update.
public class BuildingIdle : MonoBehaviour
{
    const int Roll = 0, Spin = 1, Slew = 2, Swing = 3, Hinge = 4, Sway = 5, Flap = 6, Glow = 7;
    const int Bob = 8, Jump = 9, Rise = 10;
    const int MaxParts = 96;      // LOD0 + LOD1: the cookhouse alone ships 28 parts per level
    const float TwoPi = Mathf.PI * 2f;
    static readonly int TexSt = Shader.PropertyToID("_MainTex_ST");
    static readonly int Emis = Shader.PropertyToID("_EmissionColor");
    static readonly int ColId = Shader.PropertyToID("_Color");

    struct Part
    {
        public Transform t;
        public int mode;
        public Vector3 basePos;
        public Quaternion baseRot;
        public Vector3 axis;
        public float amp, freq, phase;
        public Renderer r;
        public MaterialPropertyBlock mpb;
        public Color baseCol;      // glow only: the emission the model already carries
        public bool scroll;        // legacy fallback: UV scroll instead of emission
        public bool flicker;       // glow only: two summed sines (a flame), not one
        public Vector3 baseScale;  // glow only: the scale the model shipped with
        public float scaleUp, scaleSide;  // glow only: scale-pulse depth, 0 = emission only
    }

    Part[] parts;
    public int PartCount { get { return parts != null ? parts.Length : 0; } }
    // A building is always "moving"; a catapult unit sets this from its own velocity, and while it
    // is false every Spin part holds still. Sway/pulse/rise parts keep going: a parked catapult's
    // banner and lantern still move, only the wheels stop.
    public bool motionGate = true;

    // The catapult's throw arm is HELD at idle (the Hold list below) and swings when the machine
    // fires. Nothing drove it before: the hold comment said "holds at idle, moves on fire" and no
    // code moved it on fire, so the arm stood still through every shot (Kesho 2026-12-29: a
    // catapult whose arm does not move while it throws is wrong). ThrowPulse() runs a 0.7 s
    // swing - wind back, release past rest, settle - and the catapult fires every 4.2 s, so the
    // arm is always back at rest before the next shot. The hinge is X: the arm's own mesh lies in
    // the YZ plane (measured on catapult-v4_LOD0: 0.9 wide in X, 1.9 in Y, 1.9 in Z), so X is the
    // only axis that swings it rather than spinning it like a propeller.
    Transform[] throwArms;
    Quaternion[] throwArmsBase;
    Vector3 throwArmAxis = Vector3.right;
    float throwT = -1f;
    public const float ThrowDuration = 0.7f;
    public bool HasThrowArm { get { return throwArms != null && throwArms.Length > 0; } }
    public float ThrowArmAngle { get { return throwT < 0f ? 0f : ThrowAngle(throwT / ThrowDuration); } }
    static float ThrowAngle(float p)
    {
        if (p <= 0f) return 0f;
        if (p >= 1f) return 0f;
        if (p < 0.18f) return -10f * (p / 0.18f);                                   // wind back
        if (p < 0.40f) return Mathf.Lerp(-10f, 58f, (p - 0.18f) / 0.22f);           // release
        return Mathf.Lerp(58f, 0f, Mathf.SmoothStep(0f, 1f, (p - 0.40f) / 0.60f));  // settle
    }
    public void ThrowPulse() { if (throwArms != null && throwArms.Length > 0) throwT = 0f; }

    // Proof surface: what the driver decided for this building, part by part - mode, amplitude,
    // period, phase. The run log carries it, so the spec reconciliation can be read off a build
    // instead of argued from a diff. Also lets the proof check that a part the spec says must hold
    // still is genuinely not being driven.
    public bool Drives(Transform tr)
    {
        if (parts == null || tr == null) return false;
        for (int i = 0; i < parts.Length; i++) if (parts[i].t == tr) return true;
        return false;
    }
    public int ModeOf(Transform tr)
    {
        if (parts == null || tr == null) return -1;
        for (int i = 0; i < parts.Length; i++) if (parts[i].t == tr) return parts[i].mode;
        return -1;
    }
    public const int SpinMode = Spin;
    public static bool IsHeldName(string nm)
    {
        return !string.IsNullOrEmpty(nm) && IsHold(nm.ToLowerInvariant());
    }
    static string ModeName(int m)
    {
        switch (m)
        {
            case Roll: return "roll"; case Spin: return "spin"; case Slew: return "slew";
            case Swing: return "swing"; case Hinge: return "hinge"; case Sway: return "sway";
            case Flap: return "flap"; case Glow: return "glow"; case Bob: return "bob";
            case Jump: return "jump"; case Rise: return "rise"; default: return "?";
        }
    }
    public string Describe()
    {
        if (parts == null) return "no parts";
        var sb = new System.Text.StringBuilder(parts.Length * 28);
        for (int i = 0; i < parts.Length; i++)
        {
            if (i > 0) sb.Append(' ');
            sb.Append(parts[i].t != null ? parts[i].t.name : "gone").Append('=')
              .Append(ModeName(parts[i].mode)).Append('/')
              .Append(parts[i].amp.ToString("F2")).Append('/');
            if (parts[i].freq > 0f) sb.Append((1f / parts[i].freq).ToString("F2")); else sb.Append('-');
            sb.Append('/').Append(parts[i].phase.ToString("F2"));
        }
        return sb.ToString();
    }
    float seed;
    int parity;

    // Anim_<suffix>: longest first, so CartWheel_* never matches Cart
    static readonly string[] Suffix = {
        "cartwheel","cranewinch","cranejib","cranehook","valvewheel",
        "door","banner","flag","lantern","glow","cart"
    };
    static readonly int[] SuffixMode = { Spin, Spin, Slew, Swing, Spin, Hinge, Sway, Flap, Swing, Glow, Roll };

    // legacy word table, for parts the game builds itself (BuildingArt) and for models that
    // predate the Anim_ convention. Checked only when the name has no Anim_ prefix.
    static readonly string[][] Words = {
        new[]{"wheel","blade","saw","fan","mill","gear","roller","paddle","turbine"},
        new[]{"bellows","lantern","torch","valve","banner","flag"},
        new[]{"hook","net","sack","pot","boat","rack","meat","cage","bucket"},
        new[]{"cart","trolley","log","crate","barrel"},
        new[]{"smoke","water","fire","flame","bubble","glow","steam","dust"},
    };
    static readonly string[] FlatSpin = { "blade", "saw", "fan", "paddle" };

    // IDLE-ANIMATION-SPEC-20261229 (Muse, 29 Dec) names parts that must HOLD STILL, and their
    // names invite exactly the motion that would look wrong: a drying rack that "sways", a torch
    // holder that "sways" while only its flame flickers, a parked cart wheel that "spins", the
    // catapult's wheels. Matched by exact lower-case name, before every table, and never driven -
    // which also leaves them in the static merge, where they belong.
    static readonly string[] Hold = {
        "anim_bob_boatdry",        // fishery v5: on trestles, must not bob
        "anim_sway_dryingrack",    // fishery v5: the whole rack is structure
        "anim_dryingrack",         // hunter hut v1: same
        "anim_sway_torchleft",     // knighthall v5 / cookhouse v4: fixed holder, only the flame moves
        "anim_sway_torchright",
        "throw_arm",               // catapult, old unprefixed model: holds at idle
        "anim_sway_throwarm",      // catapult, Muse's renamed parts: holds at idle, moves on fire
        // The wheels are NOT held any more (Kesho, 2026-12-29): a catapult unit really travels, so
        // they should turn while it moves and stop when it stops. That is what motionGate does -
        // every Spin part stops when the owner is parked - so a parked catapult never has wheels
        // turning, and a moving one does.
    };

    // A LOD1 copy is either an instantiated twin (Unity may add ".001") or a generated clone
    // named "<part>_lod1". Stripped before any name rule, so a twin resolves to the same answer
    // as the part it copies - the same hold, the same family, the same phase.
    static string Normalize(string lower)
    {
        if (lower.EndsWith("_lod1") || lower.EndsWith("_lod2")) lower = lower.Substring(0, lower.Length - 5);
        int dot = lower.LastIndexOf('.');
        if (dot > 0 && dot < lower.Length - 1)
        {
            bool digits = true;
            for (int i = dot + 1; i < lower.Length; i++)
                if (lower[i] < '0' || lower[i] > '9') { digits = false; break; }
            if (digits) lower = lower.Substring(0, dot);
        }
        return lower;
    }

    static bool IsHold(string lower)
    {
        lower = Normalize(lower);
        for (int i = 0; i < Hold.Length; i++) if (lower == Hold[i]) return true;
        return false;
    }

    // Twins are driven by ONE value: a lantern and its glow, a cauldron and its stew, a net and
    // its floats, a winch drum and its crank/rope, a spit roast and its rod. The family key drops
    // the type token and the twin-only tail, so both halves of a pair hash to the same phase.
    static readonly string[] Types = { "spin", "sway", "bob", "pulse", "rise", "jump", "scroll", "glow" };
    static string Family(string lower)
    {
        string s = Normalize(lower);
        if (s.StartsWith("anim_")) s = s.Substring(5);
        int us = s.IndexOf('_');
        if (us > 0)
        {
            string tok = s.Substring(0, us);
            for (int i = 0; i < Types.Length; i++)
                if (tok == Types[i]) { s = s.Substring(us + 1); break; }
        }
        string[] tails = { "stew", "floats", "iron", "crank", "rope", "rod", "roast", "glow" };
        for (int i = 0; i < tails.Length; i++)
            if (s.Length > tails[i].Length && s.EndsWith(tails[i]))
            { s = s.Substring(0, s.Length - tails[i].Length); break; }
        if (s == "forge") s = "bellows";   // the forge glow peaks with the bellows stroke
        return s;
    }

    // Spec rule, and the line Muse draws: a glow core is its own object and may breathe by scale;
    // a glow joined across the whole building may only modulate emission, because scaling it
    // drags the glow off the thing it is glowing on. Named explicitly, and the joined three are
    // the only exceptions in the whole set.
    static bool JoinedGlow(string lower)
    {
        return lower.Contains("crystalveins") || lower.Contains("barreltops") || lower.Contains("tunnelcore");
    }
    static void GlowScale(string lower, out float up, out float side)
    {
        up = 0f; side = 0f;
        if (JoinedGlow(lower)) return;                      // emission only, never a transform
        bool flame = lower.Contains("fire") || lower.Contains("flame") || lower.Contains("brazier");
        if (flame) { up = 0.11f; side = 0.05f; }            // spec: Z 1+-0.11, XY 1+-0.05
        else if (lower.Contains("forgeglow")) { up = 0.07f; side = 0.07f; }
        else { up = 0.05f; side = 0.05f; }
    }

    static float Hash01(string s)
    {
        unchecked
        {
            int h = 17;
            for (int i = 0; i < s.Length; i++) h = h * 31 + s[i];
            return (h & 0x7fffffff) % 997 / 997f;
        }
    }

    static readonly HashSet<string> logged = new HashSet<string>();
    static int instances;   // per-instance seed/parity; see Build()

    public static void Attach(Entity e)
    {
        if (e == null || e.model == null) return;
        // wall, gate and tower are excluded: soldiers stand on them, and a moving wall reads as
        // the ground shifting under the men.
        if (e.kind == "wall" || e.kind == "archertower" || e.isGate)
        {
            if (idleAttachLogged.Add(e.kind + "|optout"))
                Debug.Log("[TKIDLE] " + e.kind + " opts out of the idle driver (wall, tower or gate)");
            return;
        }
        if (e.model.GetComponentInChildren<BuildingIdle>(true) != null) return;
        var go = new GameObject("BuildingIdle");
        go.transform.SetParent(e.model.transform, false);
        var bi = go.AddComponent<BuildingIdle>();
        bi.Build(e);
        // One line per kind saying the driver was built at all. The archery range reports "has no
        // driver" in every run and nothing so far says whether Attach was never called for it or
        // was called and kept nothing, so this splits the two (2026-12-30 23:33 EET).
        if (idleAttachLogged.Add(e.kind + "|built"))
            Debug.Log("[TKIDLE] " + e.kind + " driver built with " + (bi.parts == null ? 0 : bi.parts.Length) + " part(s)");
        if (bi.parts == null || bi.parts.Length == 0)
        {
            // A building that carries Anim_ parts and gets no driver stands dead, and until now it
            // said nothing: every run since 2026-12-30 logs "archery has no driver" and the log
            // never says why (found in the overnight review, 22:21 EET). Build keeps a part only
            // when its type word is known, it is not LOD2, it is not nested inside another driven
            // part, and a glow part has emission or a glow scale to pulse. This line names the
            // kind and how many Anim_ parts it was looking at, so the next run answers it.
            int animNamed = 0;
            foreach (var tr in e.model.GetComponentsInChildren<Transform>(true))
                if (tr != null && tr.name.ToLowerInvariant().StartsWith("anim_")) animNamed++;
            if (animNamed > 0)
                Debug.LogWarning("[TKIDLE] " + e.kind + " carries " + animNamed +
                                 " Anim_ part(s) but Build kept none, so the building has no idle motion");
            Destroy(go); // nothing to drive: no component
        }
    }

    static readonly System.Collections.Generic.HashSet<string> idleAttachLogged =
        new System.Collections.Generic.HashSet<string>();
    // ---- motion table ----
    // The spec (IDLE-LOOP-SPEC-20261229) types every part as Anim_<Type>_<Part>. The type is
    // read first and wins over the legacy suffix table, so Anim_Rise_Sparks and
    // Anim_Scroll_ChutePlank move even though neither word was ever in that table.
    static int ModeForType(string lower, out bool scroll)
    {
        scroll = false;
        if (!lower.StartsWith("anim_")) return -1;
        if (IsHold(lower)) return -1;
        string rest = lower.Substring(5);
        int us = rest.IndexOf('_');
        string type = us > 0 ? rest.Substring(0, us) : rest;
        switch (type)
        {
            case "spin": return Spin;
            case "sway": return Sway;
            case "bob": return Bob;
            case "pulse": return Glow;
            case "rise": return Rise;
            case "jump": return Jump;
            // Muse's forge names its bellows Anim_Pump_Bellows, and "pump" was not a verb this
            // driver knew, so the bellows would have stood dead while the check reported it as a
            // part that exists. It is the hinge pump the spec already describes: Bob, corrected to
            // Sway for a bellows below (dark forge v2, 2026-12-31).
            case "pump": return Bob;
            case "scroll": scroll = true; return Glow;
            default: return -1;
        }
    }

    static int ModeForAnim(string lower, out bool scroll)
    {
        scroll = false;
        if (IsHold(lower)) return -1;
        int typed = ModeForType(lower, out scroll);
        if (typed >= 0) return Correct(lower, typed, scroll);
        for (int i = 0; i < Suffix.Length; i++)
            if (lower.Contains(Suffix[i])) return Correct(lower, SuffixMode[i], scroll);
        // Muse names a part Anim_<Verb>_<Part>, so when the part itself is not in the table the
        // verb still says what it does. fishery v5 (2026-12-29) is what needs this: boats and a
        // buoy bob, a fish jumps, and the nets, drying rack, hoist load and hanging fish sway.
        if (lower.Contains("bob")) return Correct(lower, Bob, scroll);
        if (lower.Contains("jump")) return Correct(lower, Jump, scroll);
        if (lower.Contains("sway")) return Correct(lower, Sway, scroll);
        return -1;
    }

    // The spec's Motion column beats the word in the name. "Spin" in a part name is sometimes a
    // lie: a parked wheel rocks and never spins, a valve is worked back and forth, a weathervane
    // wanders, a log rocks on its rollers, a sluice gate breathes, a bellows is a hinge pump, an
    // egg wobbles in the nest "despite the name". Corrected here, once, so IsAnimatedName and
    // WillDrive (the static-combine pass) see the same answer Build does.
    static int Correct(string part, int mode, bool scroll)
    {
        if (scroll) return mode;
        if (mode == Spin)
        {
            if (part.Contains("cartwheel") || part.Contains("cart")) return Sway;
            if (part.Contains("log") || part.Contains("valve") || part.Contains("weathervane")
                || part.Contains("haycrane") || part.Contains("cranejib") || part.Contains("jib"))
                return Slew;
        }
        if (mode == Jump && part.Contains("egg")) return Sway;
        if (mode == Rise && part.Contains("sluice")) return Bob;
        if (mode == Bob && part.Contains("bellows")) return Sway;
        if (mode == Roll && part.Contains("cart")) return Sway;
        return mode;
    }

    // Does this object name mean BuildingIdle will drive it? Same rule Build() uses, exposed so
    // the static-combine pass can leave those renderers out of the merge: a combined mesh is one
    // static object, and moving a child transform of a mesh that is no longer drawn moves
    // nothing on screen. Cheap, allocation-free, called once per renderer at spawn.
    public static bool IsAnimatedName(string nm)
    {
        if (string.IsNullOrEmpty(nm)) return false;
        string lower = nm.ToLowerInvariant();
        bool scroll;
        if (lower.StartsWith("anim_")) return ModeForAnim(lower, out scroll) >= 0;
        return ModeForWord(lower, out scroll) >= 0;
    }

    // Kinds Attach refuses, so the static combine must not reserve anything for them.
    public static bool OptsOut(string kind, bool isGate)
    {
        return kind == "wall" || kind == "archertower" || isGate;
    }

    // Would Build() actually end up driving this renderer? Mirrors Build's own decision, so a
    // renderer is only kept out of the static merge when the idle system will really move it.
    // A glow part with no emission to modulate and nothing to scroll is skipped by Build, and
    // must therefore be merged like any other static geometry.
    public static bool WillDrive(Renderer r)
    {
        if (r == null) return false;
        string nm = r.gameObject.name;
        if (!IsAnimatedName(nm)) return false;
        string lower = nm.ToLowerInvariant();
        bool scroll;
        int mode = lower.StartsWith("anim_") ? ModeForAnim(lower, out scroll) : ModeForWord(lower, out scroll);
        if (mode != Glow) return true;
        if (scroll) return true;
        float su, ss;
        GlowScale(Normalize(lower), out su, out ss);
        if (su > 0f || ss > 0f) return true;   // it scale-pulses: it must not be merged
        var m = r.sharedMaterial;
        return m != null && m.HasProperty(Emis) && m.GetColor(Emis).maxColorComponent > 0.01f;
    }

    static int ModeForWord(string lower, out bool scroll)
    {
        scroll = false;
        if (IsHold(lower)) return -1;
        for (int m = 0; m < Words.Length; m++)
            for (int w = 0; w < Words[m].Length; w++)
                if (lower.Contains(Words[m][w]))
                {
                    switch (m)
                    {
                        case 0: return Spin;
                        case 1: return Swing;
                        case 2: return Swing;
                        case 3: return Roll;
                        default: scroll = true; return Glow;
                    }
                }
        return -1;
    }

    void Build(Entity e)
    {
        var list = new List<Part>(MaxParts);
        var names = new List<string>(32);
        // Every part Build refuses is named with its reason. A check that says "45 of 51 driven"
        // names a count and leaves the six to be guessed; the log now says which six and why
        // (main, 2026-12-31 05:48 EET: name the six that stand still).
        var refused = new List<string>(16);
        var all = e.model.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length && list.Count < MaxParts; i++)
        {
            var tr = all[i];
            if (tr == null || tr == transform) continue;
            string nm = tr.name;
            string lower = nm.ToLowerInvariant();
            if (names.Count < 32) names.Add(nm);

            // LOD0 and LOD1 both move (Kesho, 2026-12-29); LOD2 may freeze. The old version froze
            // every clone because the phase came from the part's position in the list, so the two
            // levels ran out of step and popped at the switch. The phase now hashes from the
            // family name, which Normalize() reduces to the same key for a part and its LOD1 twin,
            // so the levels land on the same value and cannot pop.
            int lodLevel = 0;
            for (var pt2 = tr; pt2 != null; pt2 = pt2.parent)
            {
                var lc2 = pt2.GetComponent<Models.LodChild>();
                if (lc2 != null) { lodLevel = lc2.level; break; }
            }
            if (lodLevel >= 2) { if (refused.Count < 24) refused.Add(nm + "=lod2"); continue; }

            bool isAnim = lower.StartsWith("anim_");
            bool scroll;
            int mode = isAnim ? ModeForAnim(lower, out scroll) : ModeForWord(lower, out scroll);
            if (mode < 0) { if (refused.Count < 24) refused.Add(nm + "=no-mode"); continue; }

            // A part that lives inside another driven part would be moved twice, because the
            // parent already carries it. Skipped so a nested piece (a lantern's glass, a boat's
            // own fittings) cannot drift away from what it belongs to.
            bool nested = false;
            for (var pt = tr.parent; pt != null && pt != e.model.transform; pt = pt.parent)
                for (int q = 0; q < list.Count; q++) if (list[q].t == pt) { nested = true; break; }
            if (nested) { if (refused.Count < 24) refused.Add(nm + "=nested"); continue; }

            if (mode == Glow)
            {
                var r = tr.GetComponent<Renderer>();
                if (r == null) continue;
                var mpb = new MaterialPropertyBlock();
                Color baseCol = Color.black;
                bool ok = false;
                if (r.sharedMaterial != null && r.sharedMaterial.HasProperty(Emis))
                {
                    baseCol = r.sharedMaterial.GetColor(Emis);
                    ok = baseCol.maxColorComponent > 0.01f;   // already emissive: only modulate
                }
                float sUp, sSide;
                GlowScale(Normalize(lower), out sUp, out sSide);
                if (!ok && !scroll && sUp <= 0f && sSide <= 0f) {
                    if (refused.Count < 24) refused.Add(nm + "=glow-nothing");
                    continue;   // nothing to pulse, nothing to scroll
                }
                // emission only, never a transform: three elixir-mine glows are single joined
                // meshes spanning the building, so any scale or translate drags the glow across it
                bool isFire = lower.Contains("fire") || lower.Contains("flame");
                float gAmp = scroll ? 1f : lower.Contains("forgeglow") ? 0.20f : isFire ? 0.25f : 0.15f;
                float gFreq = scroll ? 0.10f : lower.Contains("forgeglow") ? 1f / 2.2f
                            : isFire ? 1f / 0.95f : 1f / 2.8f;
                list.Add(new Part{
                    t = tr, mode = Glow, basePos = tr.localPosition, baseRot = tr.localRotation,
                    axis = Vector3.up, amp = gAmp, freq = gFreq,
                    phase = Hash01(Family(lower)), r = r, mpb = mpb, baseCol = baseCol,
                    scroll = scroll, flicker = !scroll && isFire,
                    baseScale = tr.localScale, scaleUp = sUp, scaleSide = sSide
                });
                continue;
            }

            // parameters straight from the spec table: rate and amplitude per type, with the
            // part's own word picking the row (banner vs lantern, smoke vs sparks, ...)
            string part = lower;
            if (mode == Rise)
            {
                // spec: sparks 0.55 m / 1.4 s, embers 0.55 / 1.4, sawdust 0.25 / 2.2, smoke 0.9 / 4.5
                float rt = part.Contains("spark") || part.Contains("ember") ? 1.4f
                         : part.Contains("sawdust") ? 2.2f : part.Contains("bubble") ? 2.0f : 4.5f;
                float ra = part.Contains("sawdust") ? 0.25f
                         : part.Contains("spark") || part.Contains("ember") ? 0.55f : 0.9f;
                list.Add(new Part{ t = tr, mode = Rise, basePos = tr.localPosition, baseRot = tr.localRotation,
                    axis = Vector3.up, amp = ra, freq = 1f / rt, phase = Hash01(Family(lower)),
                    r = tr.GetComponent<Renderer>(), mpb = new MaterialPropertyBlock(),
                    baseCol = Color.white, scroll = false });
                continue;
            }
            bool flat = false;
            for (int f = 0; f < FlatSpin.Length; f++) if (lower.Contains(FlatSpin[f])) { flat = true; break; }
            Vector3 axis;
            float amp, freq;
            switch (mode)
            {
                case Spin:
                    // continuous rotation only; a parked wheel, a valve, a weathervane and a log
                    // never reach here (see Correct). spec: saw blade 360 deg / 1.1 s,
                    // water wheel 360 / 6.0, winch drum 360 / 9.0
                    axis = Vector3.up;
                    float dps = part.Contains("saw") || part.Contains("blade") ? 360f / 1.1f
                              : part.Contains("waterwheel") ? 60f
                              : part.Contains("winch") ? 40f : (flat ? 240f : 90f);
                    amp = 0f; freq = dps / 360f;
                    break;
                case Slew:
                    // yaw: crane jib 6 deg / 9 s, hay crane 8 / 8, weathervane 30 / 7,
                    // valve worked back and forth 18 / 5, log rocking on its rollers 8 / 4
                    axis = Vector3.up;
                    if (part.Contains("weathervane")) { amp = 30f; freq = 1f / 7.0f; }
                    else if (part.Contains("haycrane")) { amp = 8f; freq = 1f / 8.0f; }
                    else if (part.Contains("valve")) { amp = 18f; freq = 1f / 5.0f; }
                    else if (part.Contains("log")) { amp = 8f; freq = 1f / 4.0f; }
                    else { amp = 6f; freq = 1f / 9.0f; }
                    break;
                case Swing:
                    axis = Vector3.right; amp = 4f; freq = 1f / 2.8f; break;  // hook / hanging load
                case Hinge:
                    axis = Vector3.up; amp = 1f; freq = 1f / 5.5f; break;     // door: stays shut
                case Sway:
                    axis = Vector3.right;
                    // spec, part by part: banner 4.5 deg / 3.4 s, flag 5 / 2.9, lantern 6 / 2.4,
                    // door 1 / 5.5, awning+sail+canopy 2.5 / 3.6, net 2 / 3.6, cauldron 3.5 / 3.0,
                    // hanging loads 4 / 2.8, parked cart + its wheels 1.5 / 4.5, egg 2.5 / 3.8,
                    // bellows hinge 4 / 2.2
                    if (part.Contains("cart")) { amp = 1.5f; freq = 1f / 4.5f; }
                    else if (part.Contains("egg")) { amp = 2.5f; freq = 1f / 3.8f; }
                    else if (part.Contains("bellows")) { amp = 4f; freq = 1f / 2.2f; }
                    else if (part.Contains("banner")) { amp = 4.5f; freq = 1f / 3.4f; }
                    else if (part.Contains("flag") || part.Contains("pennant")) { amp = 5f; freq = 1f / 2.9f; }
                    else if (part.Contains("lantern")) { amp = 6f; freq = 1f / 2.4f; }
                    else if (part.Contains("door")) { amp = 1f; freq = 1f / 5.5f; }
                    else if (part.Contains("awning") || part.Contains("sailcloth") || part.Contains("canopy"))
                    { amp = 2.5f; freq = 1f / 3.6f; }
                    else if (part.Contains("net")) { amp = 2f; freq = 1f / 3.6f; }
                    else if (part.Contains("cauldron")) { amp = 3.5f; freq = 1f / 3.0f; }
                    else { amp = 4f; freq = 1f / 2.8f; }
                    break;
                case Flap:
                    axis = Vector3.forward; amp = 5f; freq = 1f / 2.9f; break;   // flag cloth
                case Bob:
                    axis = Vector3.up;
                    // spec: boat 0.05 m / 3.2 s, buoy 0.06 / 2.6, sluice gate 0.04 / 6.0
                    if (part.Contains("buoy")) { amp = 0.06f; freq = 1f / 2.6f; }
                    else if (part.Contains("sluice")) { amp = 0.04f; freq = 1f / 6.0f; }
                    else { amp = 0.05f; freq = 1f / 3.2f; }
                    break;
                case Jump:
                    axis = Vector3.up;
                    // spec: fish leaves the pond once per 4.0 s, arc 0.45 m, airborne 35%
                    amp = 0.45f; freq = 1f / 4.0f;
                    break;
                default: // Roll - legacy game-built parts only
                    axis = Vector3.forward; amp = 0.28f; freq = 0.10f; break;
            }
            list.Add(new Part{
                t = tr, mode = mode, basePos = tr.localPosition, baseRot = tr.localRotation,
                axis = axis, amp = amp, freq = freq, phase = Hash01(Family(lower)),
                r = null, mpb = null, baseCol = Color.black, scroll = false
            });
        }
        parts = list.Count > 0 ? list.ToArray() : null;
        // the throw arm is held, so it never became a Part: keep its transforms and rest pose here
        var arms = new List<Transform>(); var armBases = new List<Quaternion>();
        foreach (var tr3 in e.model.GetComponentsInChildren<Transform>(true))
        {
            string ln3 = Normalize(tr3.name.ToLowerInvariant());
            if (ln3 != "anim_sway_throwarm" && ln3 != "throw_arm") continue;
            var lc3 = tr3.GetComponent<Models.LodChild>();
            if (lc3 != null && lc3.level >= 2) continue;   // LOD2 is never on screen at arm scale
            arms.Add(tr3); armBases.Add(tr3.localRotation);
        }
        throwArms = arms.Count > 0 ? arms.ToArray() : null;
        throwArmsBase = armBases.Count > 0 ? armBases.ToArray() : null;
        // GetInstanceID is obsolete-as-error in this Unity build (CS0619, run 11), and the
        // numbers only have to differ per instance: a counter does that without an API that
        // keeps being replaced.
        seed = (instances & 1023) * 0.031f;
        parity = instances & 1;
        instances++;
        // One line per KIND, once per session: this is the art side's rename list. It reports what
        // the model exposes and what the system found to drive.
        if (logged.Add(e.kind))
        {
            string matched = "";
            if (parts != null)
                foreach (var p in parts)
                    matched += (matched.Length > 0 ? "," : "") + p.t.name;
            Debug.Log("[TKIDLE] kind=" + e.kind + " children=" + string.Join(",", names.ToArray()) +
                      " matched=" + (parts != null ? parts.Length : 0) +
                      (matched.Length > 0 ? " parts=" + matched : "") +
                      (refused.Count > 0 ? " refused=" + string.Join(",", refused.ToArray()) : ""));
        }
    }

    void Update()
    {
        // the throw arm runs every frame: it is a 0.7 s event and the parity skip below would
        // make it stutter
        if (throwT >= 0f)
        {
            throwT += Time.deltaTime;
            float a = ThrowAngle(throwT / ThrowDuration);
            if (throwArms != null && throwArmsBase != null)
                for (int i = 0; i < throwArms.Length; i++)
                    if (throwArms[i] != null)
                        throwArms[i].localRotation = throwArmsBase[i] * Quaternion.AngleAxis(a, throwArmAxis);
            if (throwT >= ThrowDuration) throwT = -1f;
        }
        if (parts == null || parts.Length == 0) return;
        if (((Time.frameCount + parity) & 1) != 0) return;   // every other frame, offset per instance
        float t = Time.time + seed;
        for (int i = 0; i < parts.Length; i++)
        {
            var p = parts[i];
            if (p.t == null) continue;
            float s = Mathf.Sin((t * p.freq + p.phase) * TwoPi);
            switch (p.mode)
            {
                case Spin:
                    if (!motionGate) break;      // parked: the wheel stops where it is
                    p.t.localRotation = p.baseRot * Quaternion.AngleAxis(t * p.freq * 360f, p.axis);
                    break;
                case Slew: case Swing: case Hinge: case Sway: case Flap:
                    p.t.localRotation = p.baseRot * Quaternion.AngleAxis(s * p.amp, p.axis);
                    break;
                case Roll:
                    p.t.localPosition = p.basePos + p.axis * (s * p.amp);
                    break;
                case Bob:
                    p.t.localPosition = p.basePos + Vector3.up * (s * p.amp);
                    break;
                case Jump:
                {
                    // one hop per cycle rather than a sine: a fish leaves the water and falls back
                    float j = Mathf.Max(0f, s);
                    p.t.localPosition = p.basePos + Vector3.up * (j * j * p.amp);
                    break;
                }
                case Rise:
                {
                    // sawtooth: p goes 0..1 and wraps; the piece rises with p and is invisible at
                    // both ends (scale to nothing, plus material alpha when the material has one),
                    // so the wrap cannot be seen (IDLE-LOOP-SPEC, Rise)
                    float rp = t * p.freq + p.phase; rp -= Mathf.Floor(rp);
                    p.t.localPosition = p.basePos + Vector3.up * (p.amp * rp);
                    float vis = Mathf.Sin(rp * Mathf.PI);
                    p.t.localScale = Vector3.one * Mathf.Max(0.001f, vis);
                    if (p.r != null && p.mpb != null)
                    {
                        var mat = p.r.sharedMaterial;
                        if (mat != null && mat.HasProperty(ColId))
                        {
                            var c = mat.GetColor(ColId); c.a = vis;
                            p.mpb.SetColor(ColId, c);
                            p.r.SetPropertyBlock(p.mpb);
                        }
                    }
                    break;
                }
                case Glow:
                    if (p.r == null) break;
                    if (p.scroll)
                    {
                        p.mpb.SetVector(TexSt, new Vector4(1f, 1f, 0f, t * p.freq));
                    }
                    else
                    {
                        // the period and the depth come from the part (set once in Build): a flame
                        // flickers on two summed sines, everything else breathes on one. The forge
                        // glow carries the bellows' own period and phase, so its peak lands on the
                        // bellows stroke instead of drifting against it.
                        float k;
                        if (p.flicker)
                        {
                            float s2 = Mathf.Sin((t * p.freq + p.phase) * TwoPi);
                            float s3 = Mathf.Sin((t * p.freq * 2.7f + p.phase * 1.7f) * TwoPi);
                            k = 1f + p.amp * (s2 * 0.7f + s3 * 0.3f);
                        }
                        else
                        {
                            k = 1f + p.amp * Mathf.Sin((t * p.freq + p.phase) * TwoPi);
                        }
                        p.mpb.SetColor(Emis, p.baseCol * k);
                    }
                    // a small glow core breathes by scale as well as by light; the joined meshes
                    // carry 0 here and only ever change colour
                    if (p.scaleUp > 0f || p.scaleSide > 0f)
                    {
                        float sv = Mathf.Sin((t * p.freq + p.phase) * TwoPi);
                        float up = 1f + p.scaleUp * sv, side = 1f + p.scaleSide * sv;
                        p.t.localScale = new Vector3(p.baseScale.x * side, p.baseScale.y * up, p.baseScale.z * side);
                    }
                    p.r.SetPropertyBlock(p.mpb);
                    break;
            }
        }
    }
}
