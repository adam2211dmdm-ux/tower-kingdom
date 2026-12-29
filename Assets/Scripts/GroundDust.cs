// GroundDust.cs — the ground effects Kesho asked for (2026-12-29):
//   dust under the hooves while cavalry gallops, dust under the feet while infantry walks, and a
//   puff where a hit lands.
//
// Why it is built this way:
//   * The disc is generated at runtime, not loaded from Resources. The one thing that has bitten
//     this project repeatedly is an effect whose material or texture is not in the build (the
//     arrow-hit dust cards drew ZERO pixels for exactly that reason, 191547). A generated texture
//     cannot go missing from a build.
//   * Fade is done with five shared materials rather than a MaterialPropertyBlock per quad: an MPB
//     makes every puff its own draw call, and 200 dust puffs would then cost 200 draw calls on a
//     phone. Five alpha steps cost five, and at 0.3-0.6 m across the stepping is not visible.
//   * Puffs are recycled from a fixed pool, so a long match cannot leak GameObjects - the same
//     class of bug as the 6,354 -> 87,470 material leak measured on 2026-12-25.
using System.Collections.Generic;
using UnityEngine;

public class GroundDust : MonoBehaviour
{
    // ---- shared pool ----
    const int MaxPuffs = 160;
    static Texture2D disc;
    static Material[] mats;              // five alpha steps, same texture
    static readonly float[] StepAlpha = { 0.50f, 0.40f, 0.30f, 0.20f, 0.10f };
    static readonly Color DustTint = new Color(0.78f, 0.74f, 0.64f, 1f);
    static Transform poolRoot;
    static readonly List<Card> live = new List<Card>(MaxPuffs);
    static readonly Stack<Transform> free = new Stack<Transform>();
    static int spawned;                  // proof: how many puffs this run has made
    public static int Spawned { get { return spawned; } }
    public static int Live { get { return live.Count; } }

    struct Card
    {
        public Transform t;
        public MeshRenderer r;
        public float born, life, size, rise;
        public int step;
    }

    static void Ensure()
    {
        if (mats != null) return;
        disc = MakeDisc(64);
        var sh = Resources.Load<Shader>("Shaders/TKDust");
        mats = new Material[StepAlpha.Length];
        for (int i = 0; i < StepAlpha.Length; i++)
        {
            // a shader that failed to load must not leave a null material: fall back to the
            // sprite-free unlit colour, which still draws (opaque) rather than nothing
            var m = sh != null ? new Material(sh) : new Material(Models.SafeMaterial("Unlit/Color"));
            if (m.HasProperty("_MainTex")) m.mainTexture = disc;
            var c = DustTint; c.a = StepAlpha[i];
            if (m.HasProperty("_Color")) m.color = c; else m.color = c;
            m.renderQueue = 3000;
            mats[i] = m;
        }
        var go = new GameObject("GroundDustPool");
        Object.DontDestroyOnLoad(go);
        poolRoot = go.transform;
        go.AddComponent<GroundDustPump>();   // the pool animates even when no unit is emitting
    }

    // a soft round disc with a hard-ish core: a linear falloff alone reads as a smudge at 0.4 m
    static Texture2D MakeDisc(int n)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[n * n];
        float h = (n - 1) * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x - h) / h, dy = (y - h) / h;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);          // smoothstep edge, no ring
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return tex;
    }

    static Transform Take()
    {
        if (free.Count > 0) return free.Pop();
        if (live.Count >= MaxPuffs) return null;         // hard cap: never grow past the pool
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(poolRoot, false);
        go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.GetComponent<MeshRenderer>().receiveShadows = false;
        return go.transform;
    }

    // worldPos is the point on the ground the dust comes off
    public static void Emit(Vector3 worldPos, float size, float life, float rise, int count)
    {
        Ensure();
        for (int i = 0; i < count; i++)
        {
            var t = Take();
            if (t == null) return;
            float jx = Random.Range(-0.18f, 0.18f), jz = Random.Range(-0.18f, 0.18f);
            t.position = new Vector3(worldPos.x + jx, worldPos.y + 0.04f, worldPos.z + jz);
            float s = size * Random.Range(0.8f, 1.25f);
            t.localScale = new Vector3(s, s, 1f);
            t.gameObject.SetActive(true);
            var p = new Card
            {
                t = t, r = t.GetComponent<MeshRenderer>(),
                born = Time.time, life = life * Random.Range(0.85f, 1.15f),
                size = s, rise = rise * Random.Range(0.8f, 1.2f), step = 0
            };
            p.r.sharedMaterial = mats[0];
            live.Add(p);
            spawned++;
        }
    }

    // ---- the driver on a unit ----
    Entity e;
    float stride;            // metres travelled between puffs
    float travelled;

    public static GroundDust Attach(Entity e)
    {
        if (e == null || e.model == null) return null;
        var d = e.model.GetComponent<GroundDust>();
        if (d == null) d = e.model.AddComponent<GroundDust>();
        d.e = e;
        d.stride = Hoofed(e.kind) ? 1.15f : 0.95f;   // a horse throws dust less often per metre
        d.travelled = 0f;
        return d;
    }

    static bool Hoofed(string k)
    {
        return k == "cavalry" || k == "darkcavalry";
    }

    void Update()
    {
        if (e == null || !e.Alive) return;
        float speed = e.vel.magnitude;
        if (speed < 0.35f) { travelled = 0f; return; }   // standing still: nothing under the feet
        travelled += speed * Time.deltaTime;
        if (travelled < stride) return;
        travelled = 0f;
        bool hoof = Hoofed(e.kind);
        // the footstep lands with the dust, on the same stride (Kesho, 2026-12-29: "every unit has
        // a sound" - unt_footsteps arrived with the audio fill and nothing played it). The horse
        // keeps its own gallop cue, played elsewhere, so it is not doubled here.
        if (!hoof) AudioManager.PlayId("unt_footsteps", 0.8f);
        // the puff sits behind the unit, where the foot or hoof actually left the ground
        Vector3 back = e.transform.forward * -0.35f;
        Vector3 at = e.transform.position + back;
        at.y = Mathf.Max(at.y, 0f);
        // Echo's authored effect first (hoof 0.4 s / 3.0 m card, walk 0.5 s / 1.7 m card); the
        // procedural puff stays as the fallback so a build that loses the FBX still shows dust
        var fx = GroundFx.Play(hoof ? "hoof_dust" : "walk_dust", at, 1f, hoof ? 0.40f : 0.50f);
        if (fx == null) Emit(at, hoof ? 0.62f : 0.36f, hoof ? 1.35f : 0.95f, hoof ? 0.30f : 0.20f, hoof ? 2 : 1);
    }

    // a hit that lands on the ground, or on a unit's feet
    public static void Puff(Vector3 worldPos, float strength)
    {
        // the authored ground strike (0.5 s: dust puff 3.2 x 2.8 m + ring 4.2 m + clay clumps)
        var fx = GroundFx.Play("ground_strike", worldPos, 0.75f + 0.35f * Mathf.Clamp01(strength), 0.50f);
        if (fx != null) { spawned++; return; }
        Emit(worldPos, 0.30f + 0.28f * Mathf.Clamp01(strength), 0.85f + 0.35f * Mathf.Clamp01(strength),
             0.22f + 0.18f * Mathf.Clamp01(strength), 2 + Mathf.RoundToInt(strength * 2f));
    }

    // driven by GroundDustPump on the pool root, not by the unit component: a puff made by an
    // impact must still rise and fade after the unit that made it is gone
    public static void Tick()
    {
        if (mats == null || live.Count == 0) return;
        var cam = Camera.main;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var p = live[i];
            if (p.t == null) { live.RemoveAt(i); continue; }
            float age = Time.time - p.born;
            if (age >= p.life)
            {
                p.t.gameObject.SetActive(false);
                free.Push(p.t);
                live.RemoveAt(i);
                continue;
            }
            float f = age / p.life;
            // rise and swell while it fades: dust spreads as it lifts
            p.t.position += Vector3.up * (p.rise * Time.deltaTime);
            float s = p.size * (1f + f * 0.9f);
            p.t.localScale = new Vector3(s, s, 1f);
            if (cam != null) p.t.rotation = cam.transform.rotation;   // billboard
            int step = Mathf.Clamp(Mathf.FloorToInt(f * StepAlpha.Length), 0, StepAlpha.Length - 1);
            if (step != p.step)
            {
                p.step = step;
                if (p.r != null) p.r.sharedMaterial = mats[step];
            }
            live[i] = p;
        }
    }
}
