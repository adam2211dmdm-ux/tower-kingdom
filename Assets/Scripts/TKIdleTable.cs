using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// -tkIdleTable (main, 2026-01-01 14:08 EET): every building kind, both kingdoms, one line each -
// how many Anim_ parts the model carries, how many the idle driver actually moves, the names of
// the ones that do not move and why. The bar is Kesho's: "a simple working idle", so a mill whose
// sails turn is done and a building whose only moving part is a flag is not.
// The four reasons a part can stand still are different answers, so they are named separately:
//   name-not-matched - the driver refused the name (the binder did not match it)
//   lod2             - the part is tagged LOD2 and the driver skips it
//   nested           - the part sits inside another driven part and moves with it
//   accepted-still   - the driver took it and its rule produced no motion: the real defect
// Inert without its argument.
public class TKIdleTable : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        bool on = false;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkIdleTable") on = true;
        if (!on) return;
        var go = new GameObject("TKIdleTable");
        DontDestroyOnLoad(go);
        go.AddComponent<TKIdleTable>();
    }

    GameBootstrap g;
    static readonly string[] Kinds = {
        "king","archertower","barracks","archery","knighthall","hunterhut","hospital",
        "wall","bowworkshop","sawmill","forge","farm","waterworks","fishery","cookhouse","port",
        "elixirstore","meatstore","dragonroost","elixirmine","gate"
    };
    // a part that is only cloth or light does not make a building look like it is working
    static bool IsDressing(string n)
    {
        string s = (n ?? "").ToLowerInvariant();
        return s.Contains("flag") || s.Contains("banner") || s.Contains("lantern") || s.Contains("cloth");
    }

    IEnumerator Start()
    {
        for (int i = 0; i < 600 && g == null; i++) { g = GameBootstrap.Instance; yield return null; }
        if (g == null) { Debug.Log("[TKIDLE] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        g.StartBattle();
        for (int i = 0; i < 5; i++) yield return null;
        g.battle.running = true;
        g.battle.over = false;
        g.battle.fogOff = true;
        g.battle.speedMul = 1f;
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        if (g.Cam != null) g.Cam.enabled = false;

        int totalKinds = 0, kindsMoving = 0, kindsFlagOnly = 0, kindsDead = 0;
        for (int civ = 0; civ < 2; civ++)
        {
            int placed = 0;
            for (int ki = 0; ki < Kinds.Length; ki++)
            {
                string kind = Kinds[ki];
                Entity e = null;
                if (kind == "king")
                {
                    e = g.battle.FindBuilding(civ, "king");   // the castle is already on the field
                }
                else
                {
                    // A legal spot, not a slot in a fixed row. The row at z=-74 ran straight through
                    // the player's own castle, it sat on the wrong side of the map for civ 1, and
                    // 7.6 m apart is closer than the passage the rules require - so 11 of 14 subjects
                    // were refused and the table fell from 35 kinds to 3 (run 53196183044, main
                    // 2027-01-02 00:07 EET). The wanted slot is only the first guess: the subject
                    // stands at the first position the placement rules accept, nearest first, and a
                    // kind that finds nowhere says PLACE-FAILED with the reason the rules printed.
                    float zSide = civ == 0 ? -1f : 1f;
                    Vector3 want = new Vector3(-46f + (ki % 12) * 7.6f, 0f,
                                               zSide * (74f + (ki / 12) * 9f));
                    // the two kinds whose rules name a band of their own: the fishery lives on the
                    // river, the waterworks behind the castle on the sea side
                    if (kind == "fishery") want = new Vector3(want.x, 0f, zSide * (BattleManager.RiverHalf + 5f));
                    if (kind == "waterworks") want = new Vector3(want.x, 0f, zSide * (46f + BattleManager.BaseShift + 12f));
                    Vector3 pos = want; bool found = false;
                    for (float rr = 0f; rr <= 100f && !found; rr += 5f)
                        for (int a = 0; a < 24 && !found; a++)
                        {
                            float th = a * 15f * Mathf.Deg2Rad;
                            Vector3 c = want + new Vector3(Mathf.Sin(th) * rr, 0f, Mathf.Cos(th) * rr);
                            if (Mathf.Abs(c.x) > 68f || Mathf.Abs(c.z) > 104f) continue;
                            if (!g.CanBuildAt(civ, kind, c)) continue;
                            pos = c; found = true;
                        }
                    e = g.PlaceBuilding(civ, kind, pos);
                }
                if (e == null) { Debug.Log("[TKIDLE] table civ=" + civ + " kind=" + kind + " PLACE-FAILED"); continue; }
                placed++;
                e.constructT = 0f; e.hp = e.maxHp;
                yield return null;

                var anim = new List<Transform>();
                if (e.model != null)
                    foreach (var t in e.model.GetComponentsInChildren<Transform>(true))
                        if (t != null && t.name.ToLowerInvariant().StartsWith("anim_")) anim.Add(t);
                var drv = e.model != null ? e.model.GetComponentInChildren<BuildingIdle>(true) : null;

                // sample every part, wait, and measure what actually moved
                var p0 = new List<Vector3>(); var r0 = new List<Quaternion>();
                foreach (var t in anim) { p0.Add(t.localPosition); r0.Add(t.localRotation); }
                yield return new WaitForSeconds(0.9f);
                int moved = 0, works = 0; string still = "";
                for (int i = 0; i < anim.Count; i++)
                {
                    var t = anim[i];
                    if (t == null) continue;
                    bool didMove = Vector3.Distance(t.localPosition, p0[i]) > 0.0005f
                                || Quaternion.Angle(t.localRotation, r0[i]) > 0.05f;
                    if (didMove)
                    {
                        moved++;
                        if (!IsDressing(t.name)) works++;
                        continue;
                    }
                    // why it did not move, from the same three checks Build makes
                    var r = t.GetComponent<Renderer>();
                    int lod = 0;
                    for (var pt = t; pt != null; pt = pt.parent)
                    {
                        var lc = pt.GetComponent<Models.LodChild>();
                        if (lc != null) { lod = lc.level; break; }
                    }
                    bool nested = false;
                    for (var pt = t.parent; pt != null && pt != e.model.transform; pt = pt.parent)
                        if (pt.name.ToLowerInvariant().StartsWith("anim_")) { nested = true; break; }
                    string why = (r == null || !BuildingIdle.WillDrive(r)) ? "name-not-matched"
                               : lod >= 2 ? "lod2"
                               : nested ? "nested"
                               : "accepted-still";
                    still += " " + t.name + "=" + why;
                }
                string verdict = anim.Count == 0 ? "no-anim-parts"
                               : works > 0 ? "works"
                               : moved > 0 ? "flag-only"
                               : "dead";
                if (anim.Count > 0) totalKinds++;
                if (verdict == "works") kindsMoving++;
                else if (verdict == "flag-only") kindsFlagOnly++;
                else if (verdict == "dead") kindsDead++;
                Debug.Log("[TKIDLE] table civ=" + civ + " kind=" + kind + " animParts=" + anim.Count
                    + " driver=" + (drv != null ? "yes" : "no")
                    + " moved=" + moved + " workingParts=" + works
                    + " verdict=" + verdict
                    + " still:" + (still.Length > 0 ? still : " none"));
            }
            Debug.Log("[TKIDLE] civ=" + civ + " placed=" + placed + "/" + Kinds.Length);
        }
        Debug.Log("[TKIDLE] RESULT kindsWithAnim=" + totalKinds + " works=" + kindsMoving
            + " flagOnly=" + kindsFlagOnly + " dead=" + kindsDead);
        Debug.Log("[TKIDLE] DONE");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#else
        Application.Quit();
#endif
    }
}
