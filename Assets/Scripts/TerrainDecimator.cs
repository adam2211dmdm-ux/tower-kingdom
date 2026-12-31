// TerrainDecimator.cs — Tower Kingdom
// The ground mesh the camera draws (main, 2026-12-31 21:55 EET): the build step TerrainDecimate
// merges the flat interior of the terrain from 0.6 m cells to 2.4 m blocks and leaves the cliffs,
// the shoreline and the river banks on their original triangles. This puts that mesh in place,
// before BattleManager.RegisterTerrainMesh reads the ground heights, so a unit stands on the surface
// the camera sees and the two can never disagree.
//
// If the asset is not in the build - a machine that never ran the editor step - the original mesh
// stays and the log says so. Nothing here can make the map worse than it is today.

using UnityEngine;

public static class TerrainDecimator
{
    public const string AssetPath = "ModelsGenerated/terrain_ground_decimated";

    public static void SwapIn(GameObject terrain)
    {
        if (terrain == null) return;
        var mesh = Resources.Load<Mesh>(AssetPath);
        if (mesh == null)
        {
            Debug.Log("[TKTERRAIN] no decimated ground in the build (" + AssetPath +
                      ") - the original ground mesh is drawn");
            return;
        }
        // The ground is found by the SIZE OF WHAT IT DRAWS, not by its triangle count (Instinct,
        // 2026-12-31 22:40 EET). Run 53028669259 measured this the hard way: terrain.fbx's ground
        // mesh is not readable in the player, so mesh.triangles comes back empty, the old code
        // picked the 10,350-triangle LOD1 clone as "the biggest", decided 60,114 was not smaller,
        // and drew the original 187,500-triangle ground. Bounds need no readable mesh.
        MeshFilter best = null;
        float bestVol = 0f;
        foreach (var mf in terrain.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf == null || mf.sharedMesh == null) continue;
            var mr = mf.GetComponent<MeshRenderer>();
            if (mr == null) continue;
            Vector3 sz = mr.bounds.size;
            float vol = sz.x * sz.y * sz.z;
            if (vol > bestVol) { bestVol = vol; best = mf; }
        }
        if (best == null)
        {
            Debug.Log("[TKTERRAIN] the terrain has no mesh renderer to decimate - original ground kept");
            return;
        }
        int beforeVerts = best.sharedMesh.vertexCount;
        if (mesh.vertexCount <= 0 || mesh.vertexCount >= beforeVerts)
        {
            Debug.Log("[TKTERRAIN] decimated ground is not smaller (" + mesh.vertexCount + " vs " +
                      beforeVerts + " vertices) - the original ground mesh is drawn");
            return;
        }
        string objectName = best.gameObject.name;
        best.sharedMesh = mesh;
        var col = best.GetComponent<MeshCollider>();
        if (col != null) col.sharedMesh = mesh;
        Debug.Log("[TKTERRAIN] ground decimated: " + objectName + " verts " + beforeVerts + " -> " +
                  mesh.vertexCount + ", triangles " + (mesh.triangles.Length / 3) +
                  " (size " + bestVol.ToString("F0") + " m3, found by bounds because the imported " +
                  "ground mesh is not readable)");
    }
}
