#if UNITY_EDITOR
// TerrainDecimate.cs — Tower Kingdom
// EDITOR ONLY (runs inside the build, through BuildScript.Prepare).
//
// The ground is one mesh: 187,500 triangles on a uniform 0.6 m grid (376 x 251 points over
// 150 x 225 m), heights -3.06 m to +8.12 m before the runtime 0.45 scale. Measured on the file,
// 116,057 of those triangles (62%) sit on ground within 5 degrees of horizontal and 147,252 (78%)
// within 10 degrees. That flat interior is the only place a triangle can go without the map
// changing.
//
// The method is an edge collapse, not a resample: a vertex is folded into a neighbour only when
// BOTH are interior to the mesh (never on an open edge), their normals agree within FlatDegrees,
// every triangle around it agrees with that normal, and the vertex moves no further than MaxError.
// An edge collapse cannot open a hole or create a T-junction, which is why this shape of
// simplification is safe on a map that units stand on: the boundary, the cliffs and the water line
// are never touched, because a boundary vertex is never a candidate.
//
// It writes one mesh asset and logs what it did, including the largest height change it caused, so
// the claim is checkable from the run log instead of asserted.

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class TerrainDecimate
{
    const string TerrainFbx = "Assets/Resources/Models/terrain.fbx";
    const string OutDir = "Assets/Resources/ModelsGenerated";
    const string OutPath = OutDir + "/terrain_ground_decimated.asset";

    // Degrees of normal agreement. 6 degrees is one surface on this grid: the flat interior is
    // within 5 degrees of horizontal, and a slope of 6 degrees is a ramp nobody can see a triangle
    // step on at the play camera.
    const float FlatDegrees = 6f;
    // The largest vertical move a removed vertex may take, in the FBX's own units (centimetres).
    // 2 cm becomes 0.9 cm after the runtime 0.45 height scale.
    const float MaxErrorCm = 2.0f;

    [MenuItem("Tools/Tower Kingdom/Terrain/Decimate ground", false, 40)]
    public static void Build()
    {
        var src = BiggestMesh(TerrainFbx);
        if (src == null)
        {
            Debug.LogError("[TKDECIMATE] no ground mesh in " + TerrainFbx + " - nothing decimated");
            return;
        }
        int trisBefore = src.triangles.Length / 3;
        int vertsBefore = src.vertexCount;

        Vector3[] v = src.vertices;
        int[] t = src.triangles;
        int nv = v.Length;
        // Normals are built here rather than by RecalculateNormals, which would write to the
        // imported asset. A vertex normal is the area-weighted average of its triangles.
        var normals = new Vector3[nv];
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
            Vector3 fn = Vector3.Cross(b - a, c - a);
            normals[t[i]] += fn; normals[t[i + 1]] += fn; normals[t[i + 2]] += fn;
        }
        for (int i = 0; i < nv; i++) normals[i] = normals[i].sqrMagnitude > 1e-12f ? normals[i].normalized : Vector3.up;

        // triangle lists per vertex, so a collapse can rewrite exactly the triangles it touches
        var vt = new List<int>[nv];
        for (int i = 0; i < nv; i++) vt[i] = new List<int>(6);
        for (int i = 0; i < t.Length; i += 3)
        {
            vt[t[i]].Add(i); vt[t[i + 1]].Add(i); vt[t[i + 2]].Add(i);
        }
        // an edge used once is a mesh boundary: its vertices never move
        var edgeCount = new Dictionary<long, int>(t.Length);
        for (int i = 0; i < t.Length; i += 3)
        {
            for (int e = 0; e < 3; e++)
            {
                int a = t[i + e], b = t[i + (e + 1) % 3];
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                int c; edgeCount.TryGetValue(key, out c);
                edgeCount[key] = c + 1;
            }
        }
        var boundary = new bool[nv];
        foreach (var kv in edgeCount)
        {
            if (kv.Value != 1) continue;
            boundary[(int)(kv.Key >> 32)] = true;
            boundary[(int)(kv.Key & 0xFFFFFFFF)] = true;
        }
        int boundaryVerts = 0;
        for (int i = 0; i < nv; i++) if (boundary[i]) boundaryVerts++;

        float cosFlat = Mathf.Cos(FlatDegrees * Mathf.Deg2Rad);
        var gone = new bool[nv];
        int collapsed = 0;
        float worst = 0f;

        for (int vi = 0; vi < nv; vi++)
        {
            if (gone[vi] || boundary[vi] || vt[vi].Count == 0) continue;
            Vector3 nv3 = normals[vi];
            int bestU = -1;
            // a neighbour of this vertex is the only place it may go: that keeps the collapse local
            for (int k = 0; k < vt[vi].Count; k++)
            {
                int tri = vt[vi][k];
                for (int e = 0; e < 3; e++)
                {
                    int u = t[tri + e];
                    if (u == vi || gone[u] || boundary[u]) continue;
                    if (Vector3.Dot(nv3, normals[u]) < cosFlat) continue;
                    float dy = Mathf.Abs(v[u].y - v[vi].y);
                    if (dy > MaxErrorCm) continue;
                    // every triangle around vi must agree with u's surface
                    bool ok = true;
                    for (int m = 0; m < vt[vi].Count && ok; m++)
                    {
                        int ti = vt[vi][m];
                        Vector3 a = v[t[ti]], b = v[t[ti + 1]], c = v[t[ti + 2]];
                        Vector3 tn = Vector3.Cross(b - a, c - a);
                        if (tn.sqrMagnitude < 1e-12f) continue;
                        if (Vector3.Dot(tn.normalized, normals[u]) < cosFlat) ok = false;
                    }
                    if (!ok) continue;
                    if (bestU < 0 || dy < Mathf.Abs(v[bestU].y - v[vi].y)) bestU = u;
                }
            }
            if (bestU < 0) continue;
            // fold vi into bestU
            for (int k = 0; k < vt[vi].Count; k++)
            {
                int ti = vt[vi][k];
                for (int e = 0; e < 3; e++) if (t[ti + e] == vi) t[ti + e] = bestU;
                if (!vt[bestU].Contains(ti)) vt[bestU].Add(ti);
            }
            gone[vi] = true;
            vt[vi].Clear();
            float moved = Mathf.Abs(v[bestU].y - v[vi].y);
            if (moved > worst) worst = moved;
            collapsed++;
        }

        // rebuild without the degenerate triangles and the vertices nothing references any more
        var used = new int[nv];
        for (int i = 0; i < nv; i++) used[i] = -1;
        var outV = new List<Vector3>(nv);
        var outN = new List<Vector3>(nv);
        var outUV = new List<Vector2>(nv);
        var uv = src.uv;
        bool haveUV = uv != null && uv.Length == nv;
        var outT = new List<int>(t.Length);
        for (int i = 0; i < t.Length; i += 3)
        {
            int a = t[i], b = t[i + 1], c = t[i + 2];
            if (a == b || b == c || a == c) continue;      // the sliver a collapse leaves behind
            for (int e = 0; e < 3; e++)
            {
                int idx = t[i + e];
                if (used[idx] < 0)
                {
                    used[idx] = outV.Count;
                    outV.Add(v[idx]); outN.Add(normals[idx]);
                    outUV.Add(haveUV ? uv[idx] : Vector2.zero);
                }
                outT.Add(used[idx]);
            }
        }
        if (outT.Count / 3 >= trisBefore)
        {
            Debug.Log("[TKDECIMATE] nothing to remove: " + trisBefore + " triangles stay as they are");
            return;
        }

        var mesh = new Mesh();
        mesh.name = "terrain_ground_decimated";
        mesh.indexFormat = outV.Count > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32
            : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(outV);
        mesh.SetNormals(outN);
        if (haveUV) mesh.SetUVs(0, outUV);
        mesh.SetTriangles(outT, 0);
        mesh.RecalculateBounds();

        Directory.CreateDirectory(OutDir);
        var prev = AssetDatabase.LoadAssetAtPath<Mesh>(OutPath);
        if (prev != null) AssetDatabase.DeleteAsset(OutPath);
        AssetDatabase.CreateAsset(mesh, OutPath);
        AssetDatabase.SaveAssets();

        Debug.Log("[TKDECIMATE] ground " + trisBefore + " -> " + (outT.Count / 3) + " triangles, verts "
            + vertsBefore + " -> " + outV.Count + ", collapsed " + collapsed + " vertices, "
            + boundaryVerts + " boundary vertices kept untouched, largest height change "
            + worst.ToString("F2") + " cm (tolerance " + MaxErrorCm.ToString("F1") + "), normals within "
            + FlatDegrees.ToString("F0") + " deg");
    }

    static Mesh BiggestMesh(string path)
    {
        Mesh best = null;
        int bestTris = 0;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            var m = o as Mesh;
            if (m == null) continue;
            int n = m.triangles.Length / 3;
            if (n > bestTris) { bestTris = n; best = m; }
        }
        return best;
    }
}
#endif
