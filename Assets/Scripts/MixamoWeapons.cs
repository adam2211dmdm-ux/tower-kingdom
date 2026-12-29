// MixamoWeapons.cs — Tower Kingdom
//
// Mixamo ships no weapons (README, 29 Dec: "Mixamo ships no sword or shield"). The only
// weapons we own are the KayKit Adventurers meshes, which sit inside Knight.fbx as children
// of that rig's hand slots (handslot.r / handslot.l): 1H_Sword, 2H_Sword, Round_Shield,
// Badge_Shield, Spike_Shield, Rectangle_Shield.
//
// This lifts one named mesh off the kit rig once, and hangs it on a Mixamo character's hand.
// The transfer is done in WORLD space - the offset from the kit hand's position and the
// rotation relative to the kit hand's frame - because the two rigs' hand bones do not share a
// local axis convention, and copying local transforms would point the blade somewhere random.
// The kit body is destroyed; only the weapon meshes survive as templates.

using UnityEngine;

public static class MixamoWeapons
{
    struct Grip { public GameObject mesh; public Vector3 offset; public Quaternion relRot; }

    static bool built;
    static Grip sword, shield;

    static void Build()
    {
        if (built) return;
        built = true;
        var holder = new GameObject("MixamoWeaponSource");
        Object.DontDestroyOnLoad(holder);
        var kit = Models.Spawn("Knight", holder.transform, Vector3.zero, 0f, 1f);
        if (kit == null)
        {
            Debug.LogError("[TKMXW] Knight.fbx did not load: there are no weapon meshes to lift");
            return;
        }
        sword = Lift(kit, "1H_Sword");
        shield = Lift(kit, "Round_Shield");
        Object.Destroy(kit);   // the meshes were detached above; the body is not needed
        Debug.Log("[TKMXW] lifted sword=" + (sword.mesh != null) + " shield=" + (shield.mesh != null));
    }

    static Grip Lift(GameObject kit, string meshName)
    {
        var g = new Grip();
        foreach (var t in kit.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != meshName) continue;
            Transform hand = t.parent;
            if (hand == null) continue;
            g.offset = t.position - hand.position;
            g.relRot = Quaternion.Inverse(hand.rotation) * t.rotation;
            t.SetParent(null, true);                 // keep this mesh, drop the kit body
            Object.DontDestroyOnLoad(t.gameObject);
            g.mesh = t.gameObject;
            return g;
        }
        Debug.LogError("[TKMXW] " + meshName + " not found in Knight.fbx");
        return g;
    }

    // The sword-and-shield unit only, for now: the swordsman's clips are sword-and-shield
    // motions, so an empty hand reads wrong. Every other Mixamo kind keeps its hands free.
    public static void Dress(GameObject model, string kind)
    {
        if (model == null) return;
        if (kind != "swordsman") return;
        Build();
        if (sword.mesh == null) return;
        Attach(model, "righthand", sword);
        if (shield.mesh != null) Attach(model, "lefthand", shield);
    }

    static void Attach(GameObject model, string handContains, Grip g)
    {
        Transform hand = null;
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant().Replace(":", "");
            if (n.Contains(handContains)) { hand = t; break; }
        }
        if (hand == null)
        {
            Debug.LogWarning("[TKMXW] " + model.name + " has no " + handContains + " bone: " + g.mesh.name + " stays off");
            return;
        }
        float k = model.transform.lossyScale.x;      // the character's fitted scale
        var w = Object.Instantiate(g.mesh, hand, false);
        w.name = g.mesh.name;
        w.transform.position = hand.position + g.offset * k;
        w.transform.rotation = hand.rotation * g.relRot;
        w.transform.localScale = Vector3.one * k;
        Debug.Log("[TKMXW] " + g.mesh.name + " on " + hand.name + " of " + model.name +
                  " (scale " + k.ToString("F3") + ")");
    }
}
