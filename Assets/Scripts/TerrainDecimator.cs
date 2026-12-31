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
        MeshFilter best = null;
        int bestTris = 0;
        foreach (var mf in terrain.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf == null || mf.sharedMesh == null) continue;
            int n = mf.sharedMesh.triangles.Length / 3;
            if (n > bestTris) { bestTris = n; best = mf; }
        }
        if (best == null)
        {
            Debug.Log("[TKTERRAIN] the terrain has no mesh filter to decimate - original ground kept");
            return;
        }
        int after = mesh.triangles.Length / 3;
        if (after <= 0 || after >= bestTris)
        {
            Debug.Log("[TKTERRAIN] decimated ground is not smaller (" + after + " vs " + bestTris +
                      " triangles) - the original ground mesh is drawn");
            return;
        }
        string objectName = best.gameObject.name;
        best.sharedMesh = mesh;
        var col = best.GetComponent<MeshCollider>();
        if (col != null) col.sharedMesh = mesh;
        Debug.Log("[TKTERRAIN] ground decimated: " + objectName + " " + bestTris + " -> " + after +
                  " triangles, verts " + mesh.vertexCount);
    }
}
