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
    const int MaxParts = 32;      // the elixir mine alone ships 22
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
    }

    Part[] parts;
    public int PartCount { get { return parts != null ? parts.Length : 0; } }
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

    static readonly HashSet<string> logged = new HashSet<string>();
    static int instances;   // per-instance seed/parity; see Build()

    public static void Attach(Entity e)
    {
        if (e == null || e.model == null) return;
        // wall, gate and tower are excluded: soldiers stand on them, and a moving wall reads as
        // the ground shifting under the men.
        if (e.kind == "wall" || e.kind == "princess" || e.isGate) return;
        if (e.model.GetComponent<BuildingIdle>() != null) return;
        var go = new GameObject("BuildingIdle");
        go.transform.SetParent(e.model.transform, false);
        var bi = go.AddComponent<BuildingIdle>();
        bi.Build(e);
        if (bi.parts == null || bi.parts.Length == 0) Destroy(go); // nothing to drive: no component
    }

    // ---- motion table ----
    // The spec (IDLE-LOOP-SPEC-20261229) types every part as Anim_<Type>_<Part>. The type is
    // read first and wins over the legacy suffix table, so Anim_Rise_Sparks and
    // Anim_Scroll_ChutePlank move even though neither word was ever in that table.
    static int ModeForType(string lower, out bool scroll)
    {
        scroll = false;
        if (!lower.StartsWith("anim_")) return -1;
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
            case "scroll": scroll = true; return Glow;
            default: return -1;
        }
    }

    static int ModeForAnim(string lower, out bool scroll)
    {
        scroll = false;
        int typed = ModeForType(lower, out scroll);
        if (typed >= 0) return typed;
        for (int i = 0; i < Suffix.Length; i++)
            if (lower.Contains(Suffix[i])) return SuffixMode[i];
        // Muse names a part Anim_<Verb>_<Part>, so when the part itself is not in the table the
        // verb still says what it does. fishery v5 (2026-12-29) is what needs this: boats and a
        // buoy bob, a fish jumps, and the nets, drying rack, hoist load and hanging fish sway.
        if (lower.Contains("bob")) return Bob;
        if (lower.Contains("jump")) return Jump;
        if (lower.Contains("sway")) return Sway;
        return -1;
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
        return kind == "wall" || kind == "princess" || isGate;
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
        var m = r.sharedMaterial;
        return m != null && m.HasProperty(Emis) && m.GetColor(Emis).maxColorComponent > 0.01f;
    }

    static int ModeForWord(string lower, out bool scroll)
    {
        scroll = false;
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
        var all = e.model.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length && list.Count < MaxParts; i++)
        {
            var tr = all[i];
            if (tr == null || tr == transform) continue;
            string nm = tr.name;
            string lower = nm.ToLowerInvariant();
            if (names.Count < 32) names.Add(nm);

            // the LOD1/LOD2 clones carry the same Anim_ parts; driving them too would give the
            // same building two different phases and pop at every LOD switch, so only LOD0 moves
            bool inLodClone = false;
            for (var pt2 = tr; pt2 != null; pt2 = pt2.parent)
                if (pt2.GetComponent<Models.LodChild>() != null) { inLodClone = true; break; }
            if (inLodClone) continue;

            bool isAnim = lower.StartsWith("anim_");
            bool scroll;
            int mode = isAnim ? ModeForAnim(lower, out scroll) : ModeForWord(lower, out scroll);
            if (mode < 0) continue;

            // A part that lives inside another driven part would be moved twice, because the
            // parent already carries it. Skipped so a nested piece (a lantern's glass, a boat's
            // own fittings) cannot drift away from what it belongs to.
            bool nested = false;
            for (var pt = tr.parent; pt != null && pt != e.model.transform; pt = pt.parent)
                for (int q = 0; q < list.Count; q++) if (list[q].t == pt) { nested = true; break; }
            if (nested) continue;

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
                if (!ok && !scroll) continue;                  // nothing to pulse, nothing to scroll
                list.Add(new Part{
                    t = tr, mode = Glow, basePos = tr.localPosition, baseRot = tr.localRotation,
                    axis = Vector3.up, amp = 1f, freq = scroll ? 0.10f : 0.35f,
                    phase = 0.37f * list.Count, r = r, mpb = mpb, baseCol = baseCol, scroll = scroll
                });
                continue;
            }

            // parameters straight from the spec table: rate and amplitude per type, with the
            // part's own word picking the row (banner vs lantern, smoke vs sparks, ...)
            string part = lower;
            if (mode == Rise)
            {
                float rt = part.Contains("spark") ? 1.2f : part.Contains("sawdust") ? 1.0f
                         : part.Contains("bubble") ? 2.0f : part.Contains("ember") ? 2.4f : 3.0f;
                float ra = part.Contains("spark") ? 0.5f : 0.8f;
                list.Add(new Part{ t = tr, mode = Rise, basePos = tr.localPosition, baseRot = tr.localRotation,
                    axis = Vector3.up, amp = ra, freq = 1f / rt, phase = 0.37f * list.Count,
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
                    axis = Vector3.up;                       // convention: spin is always local +Y
                    // spec: blade 240 deg/s, waterwheel 45, valve 30, winch 60
                    float dps = part.Contains("blade") ? 240f : part.Contains("waterwheel") ? 45f
                              : part.Contains("valve") ? 30f : part.Contains("winch") ? 60f
                              : part.Contains("cartwheel") ? 90f : (flat ? 240f : 90f);
                    amp = 0f; freq = dps / 360f;
                    break;
                case Slew:
                    axis = Vector3.up; amp = 28f; freq = 0.05f; break;   // slow yaw sweep
                case Swing:
                    axis = Vector3.right; amp = 9f; freq = 0.28f; break; // hook / lantern swing
                case Hinge:
                    axis = Vector3.up; amp = 22f; freq = 0.12f; break;   // door
                case Sway:
                    axis = Vector3.right;
                    // spec: banner/flag 6 deg / 2.4 s, lantern 4 / 2.0, meat/net 5 / 2.8, door 2 / 3.5
                    if (part.Contains("banner") || part.Contains("flag")) { amp = 6f; freq = 1f / 2.4f; }
                    else if (part.Contains("lantern")) { amp = 4f; freq = 1f / 2.0f; }
                    else if (part.Contains("door")) { amp = 2f; freq = 1f / 3.5f; }
                    else { amp = 5f; freq = 1f / 2.8f; }
                    break;
                case Flap:
                    axis = Vector3.forward; amp = 11f; freq = 0.55f; break; // flag
                case Bob:
                    axis = Vector3.up;
                    // spec: boat 0.06 m / 3.2 s, buoy 0.08 / 2.6, bellows a scale pulse 1+-0.08 / 1.8
                    if (part.Contains("buoy")) { amp = 0.08f; freq = 1f / 2.6f; }
                    else if (part.Contains("bellows")) { amp = 0.08f; freq = 1f / 1.8f; }
                    else { amp = 0.06f; freq = 1f / 3.2f; }
                    break;
                case Jump:
                    axis = Vector3.up;
                    // spec: fish T 3.6 s, arc 0.35 m
                    amp = 0.35f; freq = 1f / 3.6f;
                    break;
                default: // Roll
                    axis = Vector3.forward; amp = 0.28f; freq = 0.10f; break; // cart along its track
            }
            list.Add(new Part{
                t = tr, mode = mode, basePos = tr.localPosition, baseRot = tr.localRotation,
                axis = axis, amp = amp, freq = freq, phase = 0.37f * list.Count,
                r = null, mpb = null, baseCol = Color.black, scroll = false
            });
        }
        parts = list.Count > 0 ? list.ToArray() : null;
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
                      (matched.Length > 0 ? " parts=" + matched : ""));
        }
    }

    void Update()
    {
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
                        // spec: fire/flame A 0.25 T 0.9 s (two sines summed for flicker),
                        // glow/window A 0.15 T 2.2 s
                        float k;
                        if (p.t.name.ToLowerInvariant().Contains("fire") || p.t.name.ToLowerInvariant().Contains("flame")
                            || p.t.name.ToLowerInvariant().Contains("forgeglow"))
                        {
                            float s2 = Mathf.Sin((t * (1f / 0.9f) + p.phase) * TwoPi);
                            float s3 = Mathf.Sin((t * (1f / 0.37f) + p.phase * 1.7f) * TwoPi);
                            k = 1f + 0.25f * (s2 * 0.7f + s3 * 0.3f);
                        }
                        else
                        {
                            float s4 = Mathf.Sin((t * (1f / 2.2f) + p.phase) * TwoPi);
                            k = 1f + 0.15f * s4;
                        }
                        p.mpb.SetColor(Emis, p.baseCol * k);
                    }
                    p.r.SetPropertyBlock(p.mpb);
                    break;
            }
        }
    }
}
