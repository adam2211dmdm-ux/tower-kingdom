using System.Collections.Generic;
using UnityEngine;

// Wizard effects v1 (Echo, approved via main 2026-12-30 10:51 EET). Three effects that escalate:
// a cast in the hand, a projectile with a graded tail, and an impact that bursts outward. Each one
// is a model, not a billboard and not a ground decal, so it reads from any camera angle.
//
// The frame keys are the pack's own CHANGES.md, unchanged:
//   cast       18f @60fps  scale f1 0.35 / f7 1.00 / f13 1.12 / f18 0.55
//                          alpha f1 0 / f5 1 / f14 1 / f18 0
//   projectile 30f @60fps  alpha 1 while flying, fade on hit
//   impact     24f @60fps  alpha f1 0.90 / f6 1.00 / f16 0.55 / f24 0
//                          shards out to their reach by f8, then falling; sparks rise to f16
//
// The pack is normalised to a 1.80 m unit, so nothing here scales it: the numbers are the ones
// that were approved. Materials are the ones every other effect in this build uses (Sprites/
// Default, the only one proven present in a player build), and the pack's three textures are bound
// by name from Resources/Fx. The parts are named Anim_<Type>_<Part>; BuildingIdle would read
// "Jump" as an unknown type and skip every one of them, which is why this class drives them itself.
public class WizardFxInstance : MonoBehaviour
{
    public enum Kind { Cast, Projectile, Impact }
    public Kind kind = Kind.Cast;

    public const float Fps = 60f;
    public static float FramesFor(Kind k) { return k == Kind.Cast ? 18f : (k == Kind.Projectile ? 30f : 24f); }
    public static float LifeFor(Kind k) { return FramesFor(k) / Fps; }

    struct Part
    {
        public Transform t; public Vector3 p0; public Vector3 s0;
        public Renderer r; public Material m; public Vector3 dir;
        public bool shard, spark, card;
    }
    Part[] parts = new Part[0];
    readonly List<Material> mats = new List<Material>();
    float t; bool playing; float fadeAt = -1f;

    public int PartCount { get { return parts.Length; } }
    public int ShardCount { get; private set; }
    public int SparkCount { get; private set; }
    public int MissingTexture { get; private set; }
    public float Frame { get { return t * Fps; } }

    public void Build()
    {
        var sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Unlit/Transparent");
        if (sh == null) sh = Shader.Find("Standard");
        var list = new List<Part>();
        foreach (var tr in GetComponentsInChildren<Transform>(true))
        {
            string n = tr.name;
            if (!n.StartsWith("Anim_")) continue;
            var p = new Part();
            p.t = tr; p.p0 = tr.localPosition; p.s0 = tr.localScale;
            p.r = tr.GetComponent<Renderer>();
            p.shard = n.Contains("Shard");
            p.spark = n.Contains("Spark");
            p.card = n.Contains("Card") || n.Contains("Glow") || n.Contains("Core") || n.Contains("Trail") || n.Contains("Mote");
            if (p.shard) ShardCount++;
            if (p.spark) SparkCount++;
            p.dir = p.p0.sqrMagnitude > 1e-4f ? p.p0.normalized : new Vector3(Random.Range(-1f, 1f), Random.Range(0.2f, 1f), Random.Range(-1f, 1f)).normalized;
            if (p.r != null)
            {
                var orig = p.r.sharedMaterial;
                var tex = WizardFx.TexFor(orig != null ? orig.name : n);
                var m = sh != null ? new Material(sh) : Models.SafeMaterial("Unlit/Transparent");
                m.color = Color.white;
                if (tex != null) m.mainTexture = tex;
                else if (p.card) MissingTexture++;
                m.renderQueue = 3090;
                p.r.sharedMaterial = m;
                p.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                p.r.receiveShadows = false;
                p.m = m;
                mats.Add(m);
            }
            list.Add(p);
        }
        parts = list.ToArray();
    }

    public void Begin()
    {
        t = 0f; playing = true;
        Apply(0f);
    }

    // the projectile keeps its alpha until it lands; the caller says when
    public void Hit() { fadeAt = t; }

    void Update()
    {
        if (!playing) return;
        // unscaled, so a slow-mo or paused capture cannot freeze an effect on the field
        t += Time.unscaledDeltaTime;
        // A spell effect that outlives its spell is a leak (main, 2026-12-30 20:56 EET): one hard
        // ceiling on the wall clock ends it whatever the frame path did.
        if (t > LifeFor(kind) + 1f) { playing = false; Destroy(gameObject); return; }
        float f = t * Fps;
        Apply(f);
        float frames = FramesFor(kind);
        bool fade = kind == Kind.Projectile && fadeAt >= 0f && (t - fadeAt) * Fps > 7f;
        if (f >= frames || fade)
        {
            playing = false;
            Destroy(gameObject);
        }
    }

    void Apply(float f)
    {
        float a = AlphaAt(kind, f);
        if (kind == Kind.Projectile && fadeAt >= 0f)
        {
            float fd = (t - fadeAt) * Fps;            // 7 frames to disappear after the hit
            a = Mathf.Clamp01(1f - fd / 7f);
        }
        for (int i = 0; i < mats.Count; i++)
        {
            var c = mats[i].color; c.a = a; mats[i].color = c;
        }
        float sc = kind == Kind.Cast ? ScaleAt(f) : 1f;
        for (int i = 0; i < parts.Length; i++)
        {
            var p = parts[i];
            if (p.t == null) continue;
            if (kind == Kind.Cast) p.t.localScale = p.s0 * sc;
            else if (kind == Kind.Impact)
            {
                if (p.shard)
                {
                    float reach = Mathf.Max(0.35f, p.p0.magnitude + 0.85f);
                    if (f <= 8f) p.t.localPosition = p.p0 + p.dir * (reach * Mathf.Clamp01(f / 8f));
                    else p.t.localPosition = p.p0 + p.dir * reach + Vector3.down * (0.5f * Mathf.Clamp01((f - 8f) / 16f));
                }
                else if (p.spark)
                {
                    p.t.localPosition = p.p0 + Vector3.up * (0.6f * Mathf.Clamp01(f / 16f));
                }
            }
        }
    }

    public static float AlphaAt(Kind k, float f)
    {
        if (k == Kind.Cast)
        {
            if (f <= 1f) return 0f;
            if (f < 5f) return (f - 1f) / 4f;
            if (f < 14f) return 1f;
            if (f < 18f) return 1f - (f - 14f) / 4f;
            return 0f;
        }
        if (k == Kind.Projectile) return 1f;
        if (f <= 1f) return 0.9f;
        if (f < 6f) return Mathf.Lerp(0.9f, 1f, (f - 1f) / 5f);
        if (f < 16f) return Mathf.Lerp(1f, 0.55f, (f - 6f) / 10f);
        if (f < 24f) return Mathf.Lerp(0.55f, 0f, (f - 16f) / 8f);
        return 0f;
    }

    public static float ScaleAt(float f)
    {
        if (f <= 1f) return 0.35f;
        if (f < 7f) return Mathf.Lerp(0.35f, 1f, (f - 1f) / 6f);
        if (f < 13f) return Mathf.Lerp(1f, 1.12f, (f - 7f) / 6f);
        if (f < 18f) return Mathf.Lerp(1.12f, 0.55f, (f - 13f) / 5f);
        return 0.55f;
    }
}

public static class WizardFx
{
    // The three textures the pack ships, by the material names the FBX carries
    // (tex_wizard2_glow / tex_wizard2_trail / tex_wizard2_burst).
    static Texture2D tGlow, tTrail, tBurst;

    public static Texture2D TexFor(string matName)
    {
        string n = (matName ?? "").ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace(".", "");
        if (n.Contains("burst")) { if (tBurst == null) tBurst = Resources.Load<Texture2D>("Fx/tex_wizard2_burst"); return tBurst; }
        if (n.Contains("trail")) { if (tTrail == null) tTrail = Resources.Load<Texture2D>("Fx/tex_wizard2_trail"); return tTrail; }
        if (n.Contains("glow") || n.Contains("core") || n.Contains("mote")) { if (tGlow == null) tGlow = Resources.Load<Texture2D>("Fx/tex_wizard2_glow"); return tGlow; }
        if (tGlow == null) tGlow = Resources.Load<Texture2D>("Fx/tex_wizard2_glow");
        return tGlow;
    }

    public static string ModelFor(WizardFxInstance.Kind k)
    {
        return k == WizardFxInstance.Kind.Cast ? "wz_v1/wizard_cast_LOD0"
             : k == WizardFxInstance.Kind.Projectile ? "wz_v1/wizard_projectile_LOD0"
             : "wz_v1/wizard_impact_LOD0";
    }

    // A spell effect that outlives its spell is a leak (main, 2026-12-30 20:56 EET). Whatever
    // spawned one, this ends it, and says how many it had to end so a run can show the number.
    public static int KillAll()
    {
        int n = 0;
        foreach (var fx in Object.FindObjectsByType<WizardFxInstance>(FindObjectsSortMode.None))
        {
            if (fx == null) continue;
            n++;
            Object.Destroy(fx.gameObject);
        }
        if (n > 0) Debug.LogWarning("[TKWIZ] swept " + n + " live wizard fx instance(s) that outlived their spell");
        else Debug.Log("[TKWIZ] swept 0 live wizard fx instances");
        return n;
    }

    public static WizardFxInstance Spawn(WizardFxInstance.Kind k, Vector3 pos, Quaternion rot, Transform parent)
    {
        var go = Models.Spawn(ModelFor(k), parent, Vector3.zero, 0f, 1f);
        if (go == null) { Debug.LogError("[TKWIZ] " + k + " model missing: Models/" + ModelFor(k)); return null; }
        go.transform.position = pos;
        go.transform.rotation = rot;
        var fx = go.AddComponent<WizardFxInstance>();
        fx.kind = k;
        fx.Build();
        fx.Begin();
        return fx;
    }
}
