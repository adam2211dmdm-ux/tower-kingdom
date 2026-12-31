// TKWoundedTest — one wounded unit, through the hospital and through a garrison tower, and back out.
// Written for Muse to install in TestDriver himself. Install is one line, running is one call:
//
//     gameObject.AddComponent<TKWoundedTest>().RunWounded();      // install + run, one line
//
// It prints lines starting TKWND that can be pasted whole. Every assertion is separate and prints
// its own number, so a failure names which of the four broke rather than failing as one verdict:
// visible, at its own scale, on the ground, and ring and model together.
//
// NOT COVERED, stated here because a test that quietly covers less than the reader assumes is
// worse than no test:
//   - the medic's walk to the wounded unit and the carry animation; the test forces the state the
//     game sets at Battle.cs:3110 and :3343 instead of waiting for a medic to reach it
//   - the real healing duration; the test does not wait out the heal, it forces the release the
//     game performs at :3317 and :3133
//   - a garrison tower's archer count, its fire, and the tower being destroyed with a unit inside
//   - two wounded units at once, and anything in a running match with an enemy attacking
//   - anything visual beyond presence, scale and ground contact: no animation, no clip, no material
//
// TOLERANCES: scale within 0.02 of the unit's own modelInnerScale; ground within 0.25 m of the
// terrain height at its position (same figure as TKUnitChecks CHECK2, for the same reason: a
// quarter metre is under a sixth of a 1.5 m model and reads as standing on the ground).

using System.Text;
using UnityEngine;

public class TKWoundedTest : MonoBehaviour
{
    public const float ScaleTolerance = 0.02f;
    public const float GroundTolerance = 0.25f;

    public void RunWounded() { StartCoroutine(Routine()); }

    System.Collections.IEnumerator Routine()
    {
        var bm = Object.FindFirstObjectByType<BattleManager>();
        if (bm == null) { Debug.LogError("TKWND: no BattleManager in the scene"); yield break; }
        var sb = new StringBuilder();
        sb.AppendLine("TKWND ===== wounded unit, hospital and garrison =====");

        var e = Spawn(bm, new Vector3(0f, 0f, -30f));
        if (e == null) { Debug.Log("TKWND NOT RUN: could not spawn a unit"); yield break; }

        yield return null;
        AssertAll(sb, "A baseline before any wound", e);

        // ---- hospital: the states the game itself sets
        e.hp = 1f; e.downed = true; e.bleedT = 60f; e.vel = Vector3.zero; e.target = null; e.hasOrder = false;
        yield return new WaitForSeconds(2f);
        AssertAll(sb, "B downed, waiting for a medic", e);

        e.inHospital = true; e.downed = false;                    // Battle.cs medic admit
        if (e.model != null) e.model.SetActive(false);            // same hide the game does
        yield return new WaitForSeconds(1f);
        AssertAll(sb, "C admitted to the hospital", e, false); // inside: model+ring hidden by design

        e.inHospital = false; e.downed = false; e.bleedT = 0f;     // Battle.cs hospital release
        if (e.model != null) e.model.SetActive(true);             // same show the game does
        yield return new WaitForSeconds(1.5f);
        AssertAll(sb, "D released from the hospital", e);

        // ---- garrison: enter a tower and come back out
        var tower = FindTower(bm, e.team);
        if (tower == null) sb.AppendLine("TKWND E garrison: NOT RUN (no archer tower standing)");
        else
        {
            e.garrisonTower = tower; tower.garrison++;
            // stand where SendArchersToTower puts archers - on the
            // measured tower top in a footprint-sized ring (scale-fix) -
            // so E tests the real visible-on-top state.
            float ang = tower.garrison * 1.7f;
            float ringR = 0.45f * Mathf.Min(tower.footprintHalfX, tower.footprintHalfZ);
            e.transform.position = tower.Pos + new Vector3(Mathf.Cos(ang) * ringR, tower.modelTopY, Mathf.Sin(ang) * ringR);
            e.holdPosition = true; e.hasOrder = false; e.vel = Vector3.zero;
            yield return new WaitForSeconds(1f);
            AssertAll(sb, "E inside the garrison", e, true, tower);
            // renderer-level visibility (model GO active is not enough: the
            // old bug hid renderers+ring while the GO stayed active)
            int rendsOn = 0, rendsTotal = 0;
            if (e.model != null) foreach (var r in e.model.GetComponentsInChildren<Renderer>(true))
            { rendsTotal++; if (r.enabled && r.gameObject.activeInHierarchy) rendsOn++; }
            sb.AppendLine("TKWND   renderers    " + (rendsOn > 0 ? "PASS" : "FAIL")
                + "  enabled=" + rendsOn + "/" + rendsTotal);

            e.garrisonTower = null; tower.garrison = Mathf.Max(0, tower.garrison - 1);
            e.transform.position = new Vector3(0f, 0f, -30f); // back to ground for F
            yield return new WaitForSeconds(1.5f);
            AssertAll(sb, "F back out of the garrison", e);
        }

        sb.AppendLine("TKWND ===== end =====");
        Debug.Log(sb.ToString());
        bm.entities.Remove(e);
        if (e != null && e.gameObject != null) Object.Destroy(e.gameObject);
    }

    // four separate assertions, each printing its own number
    void AssertAll(StringBuilder sb, string stage, Entity e, bool expectVisible = true, Entity towerTop = null)
    {
        var p = e.transform.position;
        float scale = e.model != null ? e.model.transform.localScale.x : -1f;
        bool modelOn = e.model != null && e.model.activeInHierarchy;
        bool ringOn = e.teamRing != null && e.teamRing.activeInHierarchy; // team disc, not selRing (selection only)
        float terrain; bool hasTerrain = TerrainHeight(p.x, p.z, out terrain);
        // garrison stage: ground is the measured tower top
        if (towerTop != null) { terrain = towerTop.Pos.y + towerTop.modelTopY; hasTerrain = true; }
        float groundGap = hasTerrain ? Mathf.Abs(p.y - terrain) : -1f;

        sb.AppendLine("TKWND " + stage);
        sb.AppendLine("TKWND   visible      " + (modelOn == expectVisible ? "PASS" : "FAIL")
            + "  expectVisible=" + expectVisible
            + "  modelActive=" + modelOn + " scale=" + scale.ToString("0.000"));
        // e.model is the fluid WRAPPER: its scale is modelBaseScale (1.00, or 1.16
        // for a battalion leader - SpawnBattalion(1) makes this unit the leader).
        // modelInnerScale (0.95) is the child model's scale. Comparing wrapper to
        // inner was the old FAIL; both layers are printed now.
        float innerScale = (e.model != null && e.model.transform.childCount > 0)
            ? e.model.transform.GetChild(0).localScale.x : -1f;
        sb.AppendLine("TKWND   own scale    " + (Mathf.Abs(scale - e.modelBaseScale) <= ScaleTolerance
                && Mathf.Abs(innerScale - e.modelInnerScale) <= ScaleTolerance ? "PASS" : "FAIL")
            + "  wrapperScale=" + scale.ToString("0.000") + " expectedWrapper=" + e.modelBaseScale.ToString("0.000")
            + " innerScale=" + innerScale.ToString("0.000") + " expectedInner=" + e.modelInnerScale.ToString("0.000")
            + " leader=" + e.isLeader + " tol=" + ScaleTolerance);
        sb.AppendLine("TKWND   on ground    " + (!hasTerrain ? "NOT RUN" : groundGap <= GroundTolerance ? "PASS" : "FAIL")
            + "  unitY=" + p.y.ToString("0.00") + (hasTerrain ? " terrainY=" + terrain.ToString("0.00") : " terrainY=no hit")
            + " gap=" + (hasTerrain ? groundGap.ToString("0.00") : "n/a") + " tol=" + GroundTolerance);
        sb.AppendLine("TKWND   ring+model   " + (ringOn == modelOn ? "PASS" : "FAIL")
            + "  ring=" + ringOn + " model=" + modelOn);
        Debug.Log("TKWND stage=" + stage + " modelActive=" + modelOn + " ring=" + ringOn
            + " wrapperScale=" + scale.ToString("0.000")); // incremental, OOM cannot eat it
    }

    static Entity Spawn(BattleManager bm, Vector3 at)
    {
        var bat = bm.SpawnBattalion(0, UnitDef.Get("swordsman"), 1, at, 1);
        if (bat == null) return null;
        foreach (var e in bm.entities) if (e != null && e.isUnit && e.battalionId == bat.id) return e;
        return null;
    }

    static Entity FindTower(BattleManager bm, int team)
    {
        foreach (var b in bm.entities)
            if (b != null && b.kind == "archertower" && b.team == team && b.Alive) return b;
        return null;
    }

    static bool TerrainHeight(float x, float z, out float y)
    {
        y = 0f;
        RaycastHit hit;
        if (!Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out hit, 200f)) return false;
        if (hit.collider.GetComponentInParent<Entity>() != null) return false;
        y = hit.point.y;
        return true;
    }
}
