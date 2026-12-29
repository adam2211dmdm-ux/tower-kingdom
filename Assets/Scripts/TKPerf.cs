// TKPerf.cs — Tower Kingdom
// Measured numbers from the running build, nothing else. This component reads what the match
// is doing (frames per second, how many renderers and triangles are on screen at the peak of
// the biggest wave, which kinds carry that weight) and prints it. It changes no setting and
// optimises nothing: Kesho asked for the picture before any optimisation (2026-12-29).
using System.Collections.Generic;
using UnityEngine;

public class TKPerf : MonoBehaviour
{
    public static TKPerf I;

    bool on;
    float t, worstDt, sumDt, nextLog, nextSnap;
    int frames, hitches;
    int peakUnits = -1;
    string peakLine = "", heavyLine = "";

    // mesh -> (vertices, triangles). Counting a mesh is not free, so each mesh is counted once.
    static readonly Dictionary<EntityId, Vector2Int> meshCache = new Dictionary<EntityId, Vector2Int>();

    void Awake() { I = this; }

    public void Begin(string stage)
    {
        on = true; t = 0f; frames = 0; sumDt = 0f; worstDt = 0f; hitches = 0;
        peakUnits = -1; peakLine = ""; heavyLine = "";
        nextLog = 30f; nextSnap = 0f;
        Debug.Log("[TKPERF] begin stage=" + stage + " screen=" + Screen.width + "x" + Screen.height +
                  " quality=" + QualitySettings.GetQualityLevel() +
                  " vSync=" + QualitySettings.vSyncCount +
                  " targetFrameRate=" + Application.targetFrameRate +
                  " graphics=" + SystemInfo.graphicsDeviceName);
    }

    void Update()
    {
        if (!on) return;
        float dt = Time.unscaledDeltaTime;
        t += dt; frames++; sumDt += dt;
        // a capture or a scene load is a one-frame stall, not gameplay: counted, not averaged in
        if (dt > 0.25f) hitches++;
        else if (dt > worstDt) worstDt = dt;
        if (t >= nextLog) { nextLog = t + 30f; LogNow("t=" + t.ToString("F0")); }
        if (t >= nextSnap) { nextSnap = t + 1f; Sample(); }
    }

    float AvgFps() { return sumDt > 0f ? frames / sumDt : 0f; }
    float MinFps() { return worstDt > 0f ? 1f / worstDt : 0f; }

    int lastScans; float lastScanT;

    void LogNow(string tag)
    {
        // the counters the optimisation work is judged on: real target scans per second, and how
        // many minimap pixels one refresh writes (both used to be a full pass every frame)
        int scans = BattleManager.TargetScans;
        float dts = t - lastScanT;
        float rate = dts > 0.01f ? (scans - lastScans) / dts : 0f;
        lastScans = scans; lastScanT = t;
        int units = UnitCount();
        Debug.Log("[TKPERF] " + tag + " fps avg=" + AvgFps().ToString("F1") +
                  " min=" + MinFps().ToString("F1") + " frames=" + frames +
                  " hitches=" + hitches + " units=" + units +
                  " targetScans=" + scans + " scansPerSec=" + rate.ToString("F1") +
                  " scansIfEveryUnitEveryFrame=" + (units * AvgFps()).ToString("F0") +
                  " minimapPixelsPerRefresh=" + GameBootstrap.MmPixelsTouched +
                  " poolReused=" + BattleManager.PoolReused + " poolReturned=" + BattleManager.PoolReturned +
                  " poolRejected=" + BattleManager.PoolRejected);
    }

    int UnitCount()
    {
        var g = GameBootstrap.Instance;
        if (g == null || g.battle == null) return 0;
        int n = 0;
        foreach (var e in g.battle.entities) if (e != null && e.Alive) n++;
        return n;
    }

    void Sample()
    {
        int units = UnitCount();
        if (units <= peakUnits) return;
        peakUnits = units;
        Snapshot();
    }

    // ---- one reading of the whole scene: renderers, triangles, vertices, materials ----
    struct Count { public int renderers, tris, verts, mats, subs, casters; }

    static Vector2Int MeshSize(Mesh m)
    {
        Vector2Int v;
        if (meshCache.TryGetValue(m.GetEntityId(), out v)) return v;
        int tris = 0;
        for (int i = 0; i < m.subMeshCount; i++)
            tris += (int)(m.GetIndexCount(i) / 3);
        v = new Vector2Int(m.vertexCount, tris);
        meshCache[m.GetEntityId()] = v;
        return v;
    }

    static Count CountOf(GameObject root)
    {
        var c = new Count();
        if (root == null) return c;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            c.renderers++;
            if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) c.casters++;
            var mats = r.sharedMaterials;
            c.mats += mats.Length;
            if (r is MeshRenderer || r is SkinnedMeshRenderer)
            {
                Mesh m = null;
                var mf = r.GetComponent<MeshFilter>();
                if (r is SkinnedMeshRenderer) m = ((SkinnedMeshRenderer)r).sharedMesh;
                else if (mf != null) m = mf.sharedMesh;
                if (m != null)
                {
                    var s = MeshSize(m);
                    c.verts += s.x; c.tris += s.y;
                    c.subs += Mathf.Max(1, m.subMeshCount);
                }
            }
            else c.subs++;   // particles/trails: one submission per renderer
        }
        return c;
    }

    static Count Add(Count a, Count b)
    {
        a.renderers += b.renderers; a.tris += b.tris; a.verts += b.verts;
        a.mats += b.mats; a.subs += b.subs; a.casters += b.casters;
        return a;
    }

    void Snapshot()
    {
        var g = GameBootstrap.Instance;
        if (g == null || g.battle == null) return;
        var total = new Count();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            total.renderers++;
            if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) total.casters++;
            var mats = r.sharedMaterials;
            total.mats += mats.Length;
            if (r is MeshRenderer || r is SkinnedMeshRenderer)
            {
                Mesh m = null;
                var mf = r.GetComponent<MeshFilter>();
                if (r is SkinnedMeshRenderer) m = ((SkinnedMeshRenderer)r).sharedMesh;
                else if (mf != null) m = mf.sharedMesh;
                if (m != null)
                {
                    var s = MeshSize(m);
                    total.verts += s.x; total.tris += s.y;
                    total.subs += Mathf.Max(1, m.subMeshCount);
                }
            }
            else total.subs++;
        }
        // group the scene by what carries it: every live entity by kind (units and buildings
        // share the list), and the rest as one world group
        var groups = new Dictionary<string, Count>();
        int units = 0, buildings = 0;
        var seen = new HashSet<EntityId>();
        foreach (var e in g.battle.entities)
        {
            if (e == null || !e.Alive || e.model == null) continue;
            if (!seen.Add(e.model.GetEntityId())) continue;
            string k = (string.IsNullOrEmpty(e.kind) ? "entity" : e.kind) + (e.isUnit ? " (unit)" : " (building)");
            Count c = CountOf(e.model);
            Count prev; if (groups.TryGetValue(k, out prev)) c = Add(prev, c);
            groups[k] = c;
            if (e.isUnit) units++; else buildings++;
        }
        var rest = new Count();
        rest.renderers = total.renderers; rest.tris = total.tris; rest.verts = total.verts;
        rest.mats = total.mats; rest.subs = total.subs; rest.casters = total.casters;
        foreach (var kv in groups)
        {
            rest.renderers -= kv.Value.renderers; rest.tris -= kv.Value.tris; rest.verts -= kv.Value.verts;
            rest.mats -= kv.Value.mats; rest.subs -= kv.Value.subs; rest.casters -= kv.Value.casters;
        }
        groups["world (terrain, walls, gates, decor, effects)"] = rest;

        var list = new List<KeyValuePair<string, Count>>(groups);
        list.Sort((a, b) => b.Value.tris.CompareTo(a.Value.tris));

        peakLine = "units=" + units + " buildings=" + buildings +
                   " renderers=" + total.renderers + " triangles=" + total.tris +
                   " vertices=" + total.verts + " materialSlots=" + total.mats +
                   " submissions=" + total.subs + " shadowCasters=" + total.casters +
                   " fpsAtPeak=" + AvgFps().ToString("F1");
        Debug.Log("[TKPERF] PEAK " + peakLine);

        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < list.Count && i < 5; i++)
        {
            if (i > 0) sb.Append(" | ");
            sb.Append((i + 1) + ") " + list[i].Key + " renderers=" + list[i].Value.renderers +
                      " tris=" + list[i].Value.tris + " verts=" + list[i].Value.verts +
                      " mats=" + list[i].Value.mats);
        }
        heavyLine = sb.ToString();
        Debug.Log("[TKPERF] HEAVY " + heavyLine);
    }

    public void Report()
    {
        if (!on) return;
        on = false;
        LogNow("END");
        Debug.Log("[TKPERF] RESULT fps avg=" + AvgFps().ToString("F1") +
                  " min=" + MinFps().ToString("F1") + " frames=" + frames +
                  " seconds=" + t.ToString("F1") + " hitches=" + hitches);
        if (peakLine != "") Debug.Log("[TKPERF] RESULT-PEAK " + peakLine);
        if (heavyLine != "") Debug.Log("[TKPERF] RESULT-HEAVY " + heavyLine);
    }
}
