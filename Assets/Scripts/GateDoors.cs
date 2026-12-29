using System.Collections.Generic;
using UnityEngine;

// Gate doors (Kesho via main, 2026-12-29): the gate's two leaves are separate parts with their own
// hinge origins, and the leaves are why he approved the model - a gate that opens and closes.
// BuildingIdle still refuses gates, so nothing in the wall run moves under the men standing on it;
// this drives ONLY the leaves, and only on a gate.
//
// The trigger is the game's own rule: BattleManager.GatePassableFor already says a gate opens for
// its own side and never the enemy, so a friendly soldier at the gateway is what opens it. Nothing
// about collision, pathing or the wall's hit points changes - the leaves are decoration, and a unit
// walks through the corridor whether they are open or shut.
public class GateDoors : MonoBehaviour
{
    const float OpenAngle = 82f;      // degrees, about the leaf's own hinge
    const float Speed     = 210f;     // degrees per second
    const float Reach     = 6.5f;     // how close a friendly unit has to be, in the corridor
    const float Near      = 4.0f;     // or this close to the gate at all, so it is open as they arrive

    struct Leaf { public Transform t; public Quaternion baseRot; public float sign; }
    Leaf[] leaves = new Leaf[0];
    Entity gate; BattleManager battle;
    float scanT;

    public bool IsOpen { get; private set; }
    public float Angle { get; private set; }
    public int LeafCount { get { return leaves.Length; } }
    public int Opens { get; private set; }

    public void Init(Entity e, BattleManager bm)
    {
        gate = e; battle = bm;
        var list = new List<Leaf>();
        var all = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            var t = all[i];
            if (t == null || t == transform) continue;
            if (t.name.IndexOf("door", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
            var lf = new Leaf();
            lf.t = t;
            lf.baseRot = t.localRotation;
            // the leaf's own origin is the hinge (the package puts them at -1.58 and +1.58 on x),
            // so the side of the hinge decides which way the leaf parts
            lf.sign = t.localPosition.x >= 0f ? 1f : -1f;
            list.Add(lf);
        }
        leaves = list.ToArray();
        string names = "";
        for (int i = 0; i < leaves.Length; i++)
            names += (names.Length > 0 ? "," : "") + leaves[i].t.name +
                     (leaves[i].sign > 0f ? "(+)" : "(-)");
        Debug.Log("[TKGATE] gate at " + transform.position.x.ToString("F1") + "," +
                  transform.position.z.ToString("F1") + " leaves=" + leaves.Length +
                  (names.Length > 0 ? " " + names : "") + " open angle " + OpenAngle.ToString("F0") + " deg");
    }

    bool FriendlyAtGateway()
    {
        if (battle == null || battle.entities == null) return false;
        for (int i = 0; i < battle.entities.Count; i++)
        {
            var u = battle.entities[i];
            if (u == null || !u.isUnit || !u.Alive || u.team != gate.team) continue;
            float d = Vector3.Distance(u.Pos, gate.Pos);
            if (d <= Near) return true;
            if (d <= Reach && BattleManager.InGateCorridor(u.Pos, gate, 1.2f)) return true;
        }
        return false;
    }

    void Update()
    {
        if (gate == null || !gate.Alive) return;
        scanT -= Time.deltaTime;
        if (scanT <= 0f)
        {
            scanT = 0.12f;
            bool open = FriendlyAtGateway();
            if (open && !IsOpen) Opens++;
            IsOpen = open;
        }
        float target = IsOpen ? OpenAngle : 0f;
        if (Angle != target) Angle = Mathf.MoveTowards(Angle, target, Speed * Time.deltaTime);
        for (int i = 0; i < leaves.Length; i++)
        {
            var lf = leaves[i];
            if (lf.t == null) continue;
            lf.t.localRotation = lf.baseRot * Quaternion.Euler(0f, lf.sign * Angle, 0f);
        }
    }
}
