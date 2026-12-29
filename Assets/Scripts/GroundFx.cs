// GroundFx.cs — the authored ground effects (Echo, approved 2026-12-29): hoof dust, walk dust and
// the ground strike. These replace the procedural quads in GroundDust for the visual, and keep
// that class's job (when a step happens) exactly as it was.
//
// Why it drives the model rather than the model driving itself: the FBX carries the scale and
// position animation as baked curves, but the ALPHA is explicitly engine-side per CHANGES.md
// (hoof: f1=0, f4=1.0, f14=0.88, f24=0; strike puff f1=0, f4=0.95, f16=0.80, f30=0). Nothing in
// the file fades a card, so a card left at full alpha pops in and pops out. The envelope below is
// that spec, normalised to the effect's own lifetime so a different frame count cannot desync it.
//
// LOD is by camera distance, the same idea as ArrowHitFx: the far level has two objects, the near
// one nine, and at 68 m the difference is invisible while the draw calls are not.
using System.Collections.Generic;
using UnityEngine;

public class GroundFx : MonoBehaviour
{
    const string Dir = "Models/gfx_dust/";
    static readonly Dictionary<string, GameObject[]> prefab = new Dictionary<string, GameObject[]>();
    static readonly Dictionary<string, List<GameObject>> pool = new Dictionary<string, List<GameObject>>();
    static Transform root;

    static void EnsureRoot()
    {
        if (root != null) return;
        var go = new GameObject("GroundFxPool");
        Object.DontDestroyOnLoad(go);
        root = go.transform;
    }

    static int LodFor(float camDist)
    {
        if (camDist < 34f) return 0;
        if (camDist < 70f) return 1;
        return 2;
    }

    static GameObject Prefab(string name, int lod)
    {
        GameObject[] arr;
        if (!prefab.TryGetValue(name, out arr)) { arr = new GameObject[3]; prefab[name] = arr; }
        if (arr[lod] == null)
        {
            arr[lod] = Resources.Load<GameObject>(Dir + name + "_LOD" + lod);
            if (arr[lod] == null && lod > 0) arr[lod] = Prefab(name, 0);   // a missing level falls back to LOD0
        }
        return arr[lod];
    }

    // play one burst at a ground point. scale 1 = the authored size.
    public static GameObject Play(string name, Vector3 pos, float scale, float life)
    {
        EnsureRoot();
        int lod = LodFor(Camera.main != null ? Vector3.Distance(Camera.main.transform.position, pos) : 60f);
        string key = name + "#" + lod;
        List<GameObject> list;
        if (!pool.TryGetValue(key, out list)) { list = new List<GameObject>(); pool[key] = list; }
        GameObject go = null;
        for (int i = 0; i < list.Count; i++)
            if (list[i] != null && !list[i].activeSelf) { go = list[i]; break; }
        if (go == null)
        {
            var p = Prefab(name, lod);
            if (p == null) { Debug.LogError("[TKGFX] ground effect missing: " + Dir + name + "_LOD" + lod); return null; }
            go = (GameObject)Object.Instantiate(p, root);
            go.name = "GroundFx_" + name;
            list.Add(go);
        }
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        go.SetActive(true);
        var an = go.GetComponentInChildren<Animation>();
        if (an != null) an.Play();
        var fade = go.GetComponent<GroundFxFade>();
        if (fade == null) fade = go.AddComponent<GroundFxFade>();
        fade.Begin(life);
        return go;
    }
}

// The alpha envelope, on its own component so a pooled instance can restart it.
public class GroundFxFade : MonoBehaviour
{
    float t0, life;
    Renderer[] rs;
    MaterialPropertyBlock mpb;
    static readonly int ColId = Shader.PropertyToID("_Color");

    public void Begin(float seconds)
    {
        t0 = Time.time; life = Mathf.Max(0.05f, seconds);
        if (rs == null) rs = GetComponentsInChildren<Renderer>(true);
        if (mpb == null) mpb = new MaterialPropertyBlock();
        Apply(0f);
    }

    void Update()
    {
        float f = (Time.time - t0) / life;
        Apply(f);
        if (f >= 1f) gameObject.SetActive(false);
    }

    // spec curves, expressed as one shape: quick in over the first 12%, hold, out over the last 35%
    static float Envelope(float f)
    {
        if (f <= 0f) return 0f;
        if (f >= 1f) return 0f;
        if (f < 0.12f) return Mathf.Lerp(0f, 1f, f / 0.12f);
        if (f < 0.65f) return Mathf.Lerp(1f, 0.88f, (f - 0.12f) / 0.53f);
        return Mathf.Lerp(0.88f, 0f, (f - 0.65f) / 0.35f);
    }

    void Apply(float f)
    {
        float a = Envelope(f);
        if (rs == null) return;
        for (int i = 0; i < rs.Length; i++)
        {
            if (rs[i] == null) continue;
            var mat = rs[i].sharedMaterial;
            if (mat == null || !mat.HasProperty(ColId)) continue;
            var c = mat.GetColor(ColId);
            c.a = a;
            rs[i].GetPropertyBlock(mpb);
            mpb.SetColor(ColId, c);
            rs[i].SetPropertyBlock(mpb);
        }
    }
}
