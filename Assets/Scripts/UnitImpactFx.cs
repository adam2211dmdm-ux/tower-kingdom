using System.Collections.Generic;
using UnityEngine;

// Unit impact pack fx_v1 (Echo, delivered via main 2026-12-30 18:56 EET). Six hit effects for the
// six units that had no attack impact of their own: swordsman, archer, knight, cavalry,
// shadowknight, darkcavalry.
//
// The pack's own contract, from its CHANGES.md, and this class follows it rather than inventing
// anything: origin = the impact point on the target, built at a 1.80 m unit scale, no .mat files,
// and the material NAME on each part is what says which texture it wears. Parts are named
// Anim_<Type>_<Part>, the same prefix rule the wizard pack used.
//
// Frames and alpha keys are the pack's table, unchanged:
//   swordsman     12f   f1 0 / f3 1 / f9 0.6  / f12 0
//   archer        18f   f1 0 / f5 1 / f14 0.5 / f18 0
//   knight        16f   f1 0 / f4 1 / f13 0.65/ f16 0
//   cavalry       18f   f1 0 / f4 1 / f14 0.5 / f18 0
//   shadowknight  18f   f1 0 / f5 1 / f18 0
//   darkcavalry   18f   f1 0 / f4 1 / f14 0.5 / f18 0
public class UnitImpactFxInstance : MonoBehaviour
{
    public const float Fps = 60f;

    struct Part
    {
        public Transform t; public Vector3 p0; public Vector3 s0;
        public Material m; public bool spark, dust, card;
    }
    Part[] parts = new Part[0];
    readonly List<Material> mats = new List<Material>();
    float t;
    float frames = 18f, peak = 4f, mid = 14f, midA = 0.5f;
    bool playing;
    public int PartCount { get { return parts.Length; } }
    public int MissingTexture { get; private set; }

    static Texture2D Tex(string matName)
    {
        string n = (matName ?? "").ToLowerInvariant().Replace(" ", "").Replace("_", "");
        if (n.Contains("shadow") && n.Contains("trail")) return Resources.Load<Texture2D>("Fx/tex_shadow_trail");
        if (n.Contains("shadow")) return Resources.Load<Texture2D>("Fx/tex_shadow_strike");
        if (n.Contains("flash")) return Resources.Load<Texture2D>("Fx/tex_flash_strike");
        if (n.Contains("darkdust") || (n.Contains("dust") && n.Contains("dark"))) return Resources.Load<Texture2D>("Fx/tex_dark_dust");
        if (n.Contains("dust")) return Resources.Load<Texture2D>("Fx/tex_ground_dust");
        // Archer impact material fix v2 (Echo, Instinct 194129, installed 2026-12-31 07:36 EET): five
        // of the archer's thirteen parts had a material slot but no texture file, so this lookup
        // found nothing and the parts counted as missing. The pack now ships a PNG named exactly
        // after each material, so the name is the whole binding - no .mat files and no table.
        if (n.Contains("fletchingwhite")) return Resources.Load<Texture2D>("Fx/Mat_FletchingWhite");
        if (n.Contains("fletching")) return Resources.Load<Texture2D>("Fx/Mat_Fletching");
        if (n.Contains("steel")) return Resources.Load<Texture2D>("Fx/Mat_Steel");
        if (n.Contains("woodlight")) return Resources.Load<Texture2D>("Fx/Mat_WoodLight");
        if (n.Contains("wood")) return Resources.Load<Texture2D>("Fx/Mat_Wood");
        return null;
    }

    // flat parts keep the pack's material names; the colour is what reads at gameplay distance
    static Color FlatColour(string matName)
    {
        string n = (matName ?? "").ToLowerInvariant();
        if (n.Contains("sparkhot")) return new Color(1f, 0.86f, 0.42f);
        if (n.Contains("sparkmid")) return new Color(1f, 0.66f, 0.22f);
        if (n.Contains("sparkcold")) return new Color(0.62f, 0.76f, 1f);
        if (n.Contains("ember")) return new Color(1f, 0.45f, 0.16f);
        if (n.Contains("woodlight")) return new Color(0.76f, 0.62f, 0.42f);
        if (n.Contains("wood")) return new Color(0.55f, 0.40f, 0.25f);
        if (n.Contains("steel")) return new Color(0.82f, 0.84f, 0.88f);
        if (n.Contains("fletchingwhite")) return new Color(0.95f, 0.95f, 0.90f);
        if (n.Contains("fletching")) return new Color(0.85f, 0.25f, 0.20f);
        return new Color(1f, 0.9f, 0.75f);
    }

    public void Setup(float framesIn, float peakIn, float midIn, float midAlphaIn)
    {
        frames = framesIn; peak = peakIn; mid = midIn; midA = midAlphaIn;
    }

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
            p.spark = n.Contains("Spark") || n.Contains("Ember");
            p.dust = n.Contains("Dust");
            p.card = n.Contains("Streak") || n.Contains("Glint") || n.Contains("Strike") || n.Contains("Trail")
                  || n.Contains("Arrow") || n.Contains("Fletching");
            var r = tr.GetComponent<Renderer>();
            if (r != null)
            {
                var orig = r.sharedMaterial;
                string matName = orig != null ? orig.name : n;
                var tex = Tex(matName);
                var m = sh != null ? new Material(sh) : Models.SafeMaterial("Unlit/Transparent");
                if (tex != null) { m.mainTexture = tex; m.color = Color.white; }
                else
                {
                    // a flat part: the pack's own colour, opaque enough to read
                    m.color = FlatColour(matName);
                    if (p.card) MissingTexture++;
                }
                m.renderQueue = 3090;
                r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                p.m = m;
                mats.Add(m);
            }
            list.Add(p);
        }
        parts = list.ToArray();
    }

    public void Begin() { t = 0f; playing = true; Apply(0f); }

    void Update()
    {
        if (!playing) return;
        t += Time.deltaTime;
        float f = t * Fps;
        Apply(f);
        if (f >= frames) { playing = false; Destroy(gameObject); }
    }

    float AlphaAt(float f)
    {
        if (f <= 1f) return 0f;
        if (f <= peak) return Mathf.Clamp01((f - 1f) / Mathf.Max(0.01f, peak - 1f));
        if (f <= mid) return Mathf.Lerp(1f, midA, Mathf.Clamp01((f - peak) / Mathf.Max(0.01f, mid - peak)));
        return Mathf.Lerp(midA, 0f, Mathf.Clamp01((f - mid) / Mathf.Max(0.01f, frames - mid)));
    }

    void Apply(float f)
    {
        float a = AlphaAt(f);
        for (int i = 0; i < mats.Count; i++)
        {
            if (mats[i] == null) continue;
            var c = mats[i].color; c.a = a; mats[i].color = c;
        }
        for (int i = 0; i < parts.Length; i++)
        {
            var p = parts[i];
            if (p.t == null) continue;
            if (p.spark) p.t.localPosition = p.p0 + Vector3.up * (0.55f * Mathf.Clamp01(f / Mathf.Max(1f, frames * 0.6f)));
            else if (p.dust)
            {
                p.t.localPosition = p.p0 + Vector3.up * (0.35f * Mathf.Clamp01(f / Mathf.Max(1f, frames * 0.7f)));
                p.t.localScale = p.s0 * Mathf.Lerp(1f, 1.35f, Mathf.Clamp01(f / Mathf.Max(1f, frames)));
            }
        }
    }
}

public static class UnitImpactFx
{
    // kind -> the pack's model, frames and alpha keys, exactly as its CHANGES.md lists them
    struct Spec { public string model; public float frames, peak, mid, midA; }

    static bool SpecFor(string kind, out Spec s)
    {
        s = new Spec();
        switch (kind)
        {
            case "swordsman": s.model = "fx_v1/swordsman_impact_LOD0"; s.frames = 12f; s.peak = 3f; s.mid = 9f; s.midA = 0.6f; return true;
            case "archer": s.model = "fx_v1/archer_impact_LOD0"; s.frames = 18f; s.peak = 5f; s.mid = 14f; s.midA = 0.5f; return true;
            case "knight": s.model = "fx_v1/knight_impact_LOD0"; s.frames = 16f; s.peak = 4f; s.mid = 13f; s.midA = 0.65f; return true;
            case "cavalry": s.model = "fx_v1/cavalry_impact_LOD0"; s.frames = 18f; s.peak = 4f; s.mid = 14f; s.midA = 0.5f; return true;
            case "shadowknight": s.model = "fx_v1/shadowknight_impact_LOD0"; s.frames = 18f; s.peak = 5f; s.mid = 18f; s.midA = 0f; return true;
            case "darkcavalry": s.model = "fx_v1/darkcavalry_impact_LOD0"; s.frames = 18f; s.peak = 4f; s.mid = 14f; s.midA = 0.5f; return true;
        }
        return false;
    }

    public static int Played;   // proof: how many impacts this run actually spawned on the hit path
    public static bool Has(string kind) { Spec s; return SpecFor(kind, out s); }

    // Where the existing impacts already play: the attack's own hit point on the target.
    public static UnitImpactFxInstance Spawn(string kind, Vector3 pos, Quaternion rot, Transform parent)
    {
        Spec s;
        if (!SpecFor(kind, out s)) return null;
        var go = Models.Spawn(s.model, parent, Vector3.zero, 0f, 1f);
        if (go == null) { Debug.LogError("[TKIMPACT] " + kind + " model missing: Models/" + s.model); return null; }
        // The pack is authored in centimetres and was being spawned at scale 1, so the effect stood
        // about a hundred metres tall. That is the beige panel in the archer frame of run 52911657144:
        // it is one of the pack's cards, and at 100x it reads as a board the height of a building.
        // Measured on the files: swordsman_impact_LOD0 is 104 x 98 units, archer_impact_LOD0 is 91 x 92.
        // At 0.01 they stand about a metre, which is an impact on a 1.8 m soldier (main, 2026-12-31
        // 09:12 EET: a card that reads as a solid panel is worse than no effect at all).
        go.transform.localScale = Vector3.one * 0.01f;
        go.transform.position = pos;
        go.transform.rotation = rot;
        var fx = go.AddComponent<UnitImpactFxInstance>();
        fx.Setup(s.frames, s.peak, s.mid, s.midA);
        fx.Build();
        fx.Begin();
        Played++;
        float fh = 0f;
        foreach (var rr in go.GetComponentsInChildren<Renderer>(true)) if (rr != null) fh = Mathf.Max(fh, rr.bounds.size.y);
        Debug.Log("[TKIMPACT] " + kind + " played at " + pos.x.ToString("F1") + "," + pos.y.ToString("F1") + "," + pos.z.ToString("F1") +
                  " parts=" + fx.PartCount + " missingTexture=" + fx.MissingTexture +
                  " onScreenHeight=" + fh.ToString("F2") + "m");
        return fx;
    }
}
