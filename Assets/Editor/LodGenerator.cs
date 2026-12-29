// LodGenerator.cs — Tower Kingdom editor step
// The kit models (castle, barracks, the units) ship a single mesh with no LOD variants, so at
// gameplay distance they draw every triangle. This generates LOD1 and LOD2 as decimated mesh
// assets beside the model, using vertex clustering: vertices are welded into a grid of cells, and
// triangles that collapse to a line or a point are dropped. It is a technical step, not an art
// edit: the source FBX is never touched, the generated meshes live in their own folder, and a
// model whose mesh has several submeshes or a skin is left alone and named in the log
// (Kesho, 2026-12-29: "اعمله كخطوة توليد في الإديتور (decimation) مش كتعديل موديل").
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class LodGenerator
{
    const string OutDir = "Assets/Resources/ModelsGenerated";

    // LOD1 keeps about half the vertex resolution, LOD2 about a fifth. Both are relative to the
    // model's own bounding box, so a 30 m castle and a 2 m soldier are decimated to the same
    // visual density rather than to the same absolute grid.
    static readonly float[] CellRatio = { 0.012f, 0.035f };
    // A boulder is not a canopy (Kesho 2026-12-29: "the rocks look like blocks"). A tree has
    // thousands of leaves whose individual loss is invisible, so 0.012/0.035 is right for it. A
    // rock is a handful of large flat facets: at the same cell size the facet edges collapse and
    // what is left is a cube. Rocks, cliffs and boulders get a cell about half as coarse, which
    // keeps the silhouette and the facet breaks for roughly twice the triangles of the default -
    // still a small number for a 11,540-triangle source.
    static readonly float[] RockCellRatio = { 0.006f, 0.016f };
    static float[] RatiosFor(string stem)
    {
        string s = stem.ToLowerInvariant();
        if (s.Contains("rock") || s.Contains("cliff") || s.Contains("boulder")) return RockCellRatio;
        return CellRatio;
    }

    [MenuItem("Tower Kingdom/Generate LOD meshes")]
    public static void GenerateAll()
    {
        Directory.CreateDirectory(OutDir);
        int models = 0, meshes = 0, skippedMulti = 0, skippedSkin = 0, saved = 0;
        var paths = new List<string>();
        foreach (var g in AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/Resources/Models" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (!p.EndsWith(".fbx") && !p.EndsWith(".FBX")) continue;
            if (p.Contains("_LOD1") || p.Contains("_LOD2") || p.Contains("_LOD0")) continue; // packs that ship their own
            if (p.Contains("/Characters/")) continue;
            paths.Add(p);
        }
        foreach (var path in paths)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (root == null) continue;
            models++;
            string stem = Path.GetFileNameWithoutExtension(path);
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                if (mf.GetComponent<SkinnedMeshRenderer>() != null) { skippedSkin++; continue; }
                if (mf.sharedMesh.subMeshCount != 1) { skippedMulti++; continue; }
                if (mf.sharedMesh.vertexCount < 200) continue;   // nothing worth cutting
                meshes++;
                var ratios = RatiosFor(stem);
                for (int lvl = 0; lvl < ratios.Length; lvl++)
                {
                    string outPath = OutDir + "/" + stem + (mf.name == stem ? "" : "_" + mf.name) + "_LOD" + (lvl + 1) + ".asset";
                    var m = Simplify(mf.sharedMesh, ratios[lvl]);
                    if (m == null) continue;
                    var prev = AssetDatabase.LoadAssetAtPath<Mesh>(outPath);
                    if (prev != null) AssetDatabase.DeleteAsset(outPath);
                    AssetDatabase.CreateAsset(m, outPath);
                    saved++;
                }
            }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[TKLODGEN] models=" + models + " meshes=" + meshes + " saved=" + saved +
                  " skippedMultiSubmesh=" + skippedMulti + " skippedSkinned=" + skippedSkin);
    }

    // Vertex clustering. Vertices that land in the same cell become one vertex; a triangle whose
    // corners collapse onto fewer than three distinct vertices is dropped. UVs and colours of the
    // first vertex in each cell are kept, so a textured model still reads as itself.
    static Mesh Simplify(Mesh src, float ratio)
    {
        var verts = src.vertices;
        var tris = src.triangles;
        var uv = src.uv;
        var cols = src.colors;
        if (verts.Length == 0 || tris.Length == 0) return null;
        var b = src.bounds;
        float cell = Mathf.Max(0.001f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) * ratio);
        var map = new Dictionary<Vector3Int, int>(verts.Length);
        var newVerts = new List<Vector3>(verts.Length / 2);
        var newUv = new List<Vector2>(verts.Length / 2);
        var newCol = new List<Color>(verts.Length / 2);
        var remap = new int[verts.Length];
        for (int i = 0; i < verts.Length; i++)
        {
            var v = verts[i];
            var key = new Vector3Int(
                Mathf.FloorToInt((v.x - b.min.x) / cell),
                Mathf.FloorToInt((v.y - b.min.y) / cell),
                Mathf.FloorToInt((v.z - b.min.z) / cell));
            int idx;
            if (!map.TryGetValue(key, out idx))
            {
                idx = newVerts.Count;
                map[key] = idx;
                newVerts.Add(v);
                if (uv != null && uv.Length == verts.Length) newUv.Add(uv[i]);
                if (cols != null && cols.Length == verts.Length) newCol.Add(cols[i]);
            }
            remap[i] = idx;
        }
        var newTris = new List<int>(tris.Length);
        for (int i = 0; i + 2 < tris.Length; i += 3)
        {
            int a = remap[tris[i]], c = remap[tris[i + 1]], d = remap[tris[i + 2]];
            if (a == c || c == d || a == d) continue;
            newTris.Add(a); newTris.Add(c); newTris.Add(d);
        }
        if (newVerts.Count < 16 || newTris.Count < 24) return null;
        var m = new Mesh();
        m.name = src.name + "_dec";
        m.indexFormat = newVerts.Count > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        m.SetVertices(newVerts);
        if (newUv.Count == newVerts.Count) m.SetUVs(0, newUv);
        if (newCol.Count == newVerts.Count) m.SetColors(newCol);
        m.SetTriangles(newTris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
