using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// -tkWallBreak (Kesho via main, gate 2 of the end-to-end order): the wall has to be a wall.
// Four things, in this order, each printed with its numbers:
//  1. A sealed ring refuses passage: a unit outside ordered to a point inside does not get in.
//  2. A real battalion attacking a segment takes its hp down - the damage comes from the attack
//     path (WallDamageMultiplier), not from a proof-only shortcut.
//  3. The segment is destroyed, and the kill line carries the hits and the seconds it took.
//  4. With the breach open, a unit ordered to the same inside point gets through it.
// Inert without its argument.
public class TKWallBreak : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        bool on = false;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkWallBreak") on = true;
        if (!on) return;
        var go = new GameObject("TKWallBreak");
        DontDestroyOnLoad(go);
        go.AddComponent<TKWallBreak>();
    }

    GameBootstrap g;
    int fails;
    void Check(string name, bool ok, string nums)
    {
        if (!ok) fails++;
        Debug.Log("[TKWALLBREAK] " + (ok ? "PASS " : "FAIL ") + name + " | " + nums);
    }
    IEnumerator Advance(float gameSeconds)
    {
        float t0 = g.battle.matchElapsed;
        while (g.battle.matchElapsed - t0 < gameSeconds && !g.battle.over)
        {
            float real = Mathf.Max(Time.deltaTime, 0.0001f);
            g.battle.speedMul = Mathf.Clamp(0.08f / real, 1f, 12f);
            g.battle.elixirC = 0f;
            yield return null;
        }
        g.battle.speedMul = 1f;
    }
    // distance from the point to the base centre, along the wall's own axis: negative = inside
    float Side(Vector3 p, Vector3 centre)
    {
        return Vector3.Dot(p - centre, Vector3.forward) * (centre.z < 0f ? 1f : -1f);
    }
    bool Inside(Vector3 p, Vector3 centre, float ringRadius)
    {
        return Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(centre.x, 0f, centre.z)) < ringRadius;
    }

    IEnumerator Start()
    {
        for (int i = 0; i < 600 && g == null; i++) { g = GameBootstrap.Instance; yield return null; }
        if (g == null) { Debug.Log("[TKWALLBREAK] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        g.playerCiv = 0;
        g.StartBattle();
        for (int i = 0; i < 5; i++) yield return null;
        g.battle.fogOff = true;
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        if (g.Cam != null) g.Cam.enabled = false;
        g.battle.running = true;
        g.battle.over = false;
        g.battle.elixirP = 1000000f;
        g.battle.elixirC = 1000000f;
        yield return null;

        // the player's own ring and its centre (the king sits at the middle of it)
        var king = g.battle.FindBuilding(0, "king");
        if (king == null) { Debug.Log("[TKWALLBREAK] FATAL no player king"); yield break; }
        Vector3 centre = king.Pos;
        // The ring is built by the arena coroutine that StartBattle kicks off, not inside it, so at
        // the fifth frame after the call there can be no wall pieces yet - run 53140423527 read
        // wallPieces=0 ringRadius=0.0m and gave up before doing anything. Wait for the ring instead
        // of assuming it is already standing, and say how long it took.
        var walls = new List<Entity>();
        float ringR = 0f;
        float wallWait = 0f; int lastCount = -1;
        while (wallWait < 25f)
        {
            walls.Clear(); ringR = 0f;
            foreach (var e in g.battle.entities)
                if (e != null && e.Alive && e.team == 0 && e.kind == "wall")
                {
                    walls.Add(e);
                    float d = Vector3.Distance(new Vector3(e.Pos.x, 0f, e.Pos.z), new Vector3(centre.x, 0f, centre.z));
                    if (d > ringR) ringR = d;
                }
            // A sealed ring, not the first piece: wait until the count stops growing, so the test
            // runs against a ring the arena finished building rather than one still going up.
            // Nothing builds a wall ring at match start: the player builds walls by dragging, and
            // the arena's perimeter is decorative stone_wall models, not Entities. Run 53148657201
            // waited the full 25 s and still read wallPieces=0, which is the truth about a fresh
            // match, not a timing problem. So the ring is built here, once, out of real wall pieces
            // at the size the game uses (10.025 m long), and then the same wait applies.
            if (wallWait == 0f && walls.Count == 0)
            {
                // The ring has to stand OUTSIDE the castle, not around a number I picked. The castle
                // footprint is 34x30 m, so a ring at 16 m runs through it: run 53167680057 built one
                // and every piece that overlapped was refused, which is why the sealed check passed on
                // a ring that was not there and the breach check could never reach "inside" - the
                // probe point 7 m in from the wall sat inside the castle itself.
                Vector2 kh = BattleManager.BuildingHalfExtents(king);
                float R = Mathf.Max(kh.x, kh.y) + 8f;
                int n = Mathf.CeilToInt(2f * Mathf.PI * R / 10.025f);
                if (n > 40) n = 40;                        // the game's own wall cap
                if (n < 8) n = 8;
                for (int i = 0; i < n; i++)
                {
                    float th = i * 2f * Mathf.PI / n;
                    Vector3 p = new Vector3(centre.x + Mathf.Sin(th) * R, 0f, centre.z + Mathf.Cos(th) * R);
                    var w = g.PlaceBuilding(0, "wall", p, th * Mathf.Rad2Deg + 90f, false);
                    if (w != null) { w.constructT = 0f; w.hp = w.maxHp; }
                }
                Debug.Log("[TKWALLBREAK] ring built pieces=" + n + " radius=" + R.ToString("F1") + "m");
            }
            if (walls.Count >= 8 && walls.Count == lastCount) break;
            lastCount = walls.Count;
            yield return new WaitForSeconds(0.5f); wallWait += 0.5f;
        }
        Debug.Log("[TKWALLBREAK] ring waited=" + wallWait.ToString("F1") + "s");
        Debug.Log("[TKWALLBREAK] SETUP king=" + centre.x.ToString("F1") + "," + centre.z.ToString("F1")
            + " wallPieces=" + walls.Count + " ringRadius=" + ringR.ToString("F1") + "m");
        if (walls.Count == 0) { Debug.Log("[TKWALLBREAK] FATAL no wall pieces on team 0"); yield break; }

        // the segment nearest the enemy side, i.e. the one a CPU battalion would reach first
        Entity seg = null; float best = -1f;
        foreach (var w in walls)
        {
            float d = Vector3.Distance(new Vector3(w.Pos.x, 0f, w.Pos.z), new Vector3(centre.x, 0f, centre.z));
            if (d > best) { best = d; seg = w; }
        }
        Vector3 outward = (seg.Pos - centre); outward.y = 0f; outward.Normalize();
        Vector3 outside = seg.Pos + outward * 7f; outside.y = 0f;
        // 5 m in from the wall, not 7: the probe has to land between the wall and the castle, and at
        // a ring radius of half-extent+8 that leaves 3 m of clear ground for it to stand on.
        Vector3 inside = seg.Pos - outward * 5f; inside.y = 0f;
        var def = UnitDef.Get("swordsman");
        var bat = g.battle.SpawnBattalion(1, def, 1, outside, 12);
        yield return null;
        Debug.Log("[TKWALLBREAK] SEGMENT piece=" + seg.Pos.x.ToString("F1") + "," + seg.Pos.z.ToString("F1")
            + " hp=" + Mathf.CeilToInt(seg.hp) + " outward=" + outward.x.ToString("F2") + "," + outward.z.ToString("F2")
            + " outside=" + outside.x.ToString("F1") + "," + outside.z.ToString("F1")
            + " inside=" + inside.x.ToString("F1") + "," + inside.z.ToString("F1")
            + " battalion=" + (bat != null ? bat.AliveCount.ToString() : "null"));

        // 1. sealed ring refuses passage
        bool pathIn = false;
        var probe = g.battle.FindPathRaw(outside, inside, 1);
        if (probe != null && probe.Count > 0)
        {
            Vector3 last = probe[probe.Count - 1];
            pathIn = Vector3.Distance(new Vector3(last.x, 0f, last.z), new Vector3(inside.x, 0f, inside.z)) < 4f;
        }
        if (bat != null) g.battle.OrderBattalion(bat, inside);
        yield return StartCoroutine(Advance(12f));
        int insideCount = 0; float deepest = -1f;
        if (bat != null) foreach (var m in bat.members)
        {
            if (m == null || !m.Alive) continue;
            if (Inside(m.Pos, centre, ringR - 1f)) insideCount++;
            float d = Vector3.Distance(new Vector3(m.Pos.x, 0f, m.Pos.z), new Vector3(centre.x, 0f, centre.z));
            if (deepest < 0f || d < deepest) deepest = d;
        }
        Debug.Log("[TKWALLBREAK] SEALED pathReachedInside=" + pathIn
            + " pathPoints=" + (probe == null ? -1 : probe.Count)
            + " unitsInside=" + insideCount + "/" + (bat != null ? bat.AliveCount : 0)
            + " closest=" + deepest.ToString("F1") + "m ring=" + ringR.ToString("F1") + "m");
        Check("a sealed ring refuses passage", !pathIn && insideCount == 0,
            "pathReachedInside=" + pathIn + " unitsInside=" + insideCount
            + " closest=" + deepest.ToString("F1") + "m ring=" + ringR.ToString("F1") + "m");

        // 2. a real attack takes the segment's hp down
        float hp0 = seg.hp;
        if (bat != null) g.battle.OrderAttack(bat, seg);
        yield return StartCoroutine(Advance(15f));
        float hp1 = seg.hp;
        Debug.Log("[TKWALLBREAK] DAMAGE hp=" + Mathf.CeilToInt(hp0) + "->" + Mathf.CeilToInt(hp1)
            + " lost=" + Mathf.CeilToInt(hp0 - hp1)
            + " multiplierSwordsman=" + BattleManager.WallDamageMultiplier("swordsman").ToString("F2")
            + " attackers=" + (bat != null ? bat.AliveCount : 0));
        Check("a battalion attacking the wall takes its hp down", hp1 < hp0,
            "hpBefore=" + Mathf.CeilToInt(hp0) + " hpAfter=" + Mathf.CeilToInt(hp1)
            + " lost=" + Mathf.CeilToInt(hp0 - hp1));

        // 3. the segment is destroyed
        float t0 = g.battle.matchElapsed;
        int guard = 0;
        while (seg.Alive && guard++ < 40)
        {
            if (bat != null) g.battle.OrderAttack(bat, seg);
            yield return StartCoroutine(Advance(10f));
        }
        Debug.Log("[TKWALLBREAK] DESTROYED alive=" + seg.Alive + " gameSeconds="
            + (g.battle.matchElapsed - t0).ToString("F0") + " hp=" + Mathf.CeilToInt(seg.hp)
            + " attackers=" + (bat != null ? bat.AliveCount : 0));
        Check("the segment is destroyed by the attack", !seg.Alive,
            "alive=" + seg.Alive + " seconds=" + (g.battle.matchElapsed - t0).ToString("F0")
            + " attackers=" + (bat != null ? bat.AliveCount : 0));

        // 4. the breach lets a unit through
        bool pathIn2 = false;
        var probe2 = g.battle.FindPathRaw(outside, inside, 1);
        if (probe2 != null && probe2.Count > 0)
        {
            Vector3 last = probe2[probe2.Count - 1];
            pathIn2 = Vector3.Distance(new Vector3(last.x, 0f, last.z), new Vector3(inside.x, 0f, inside.z)) < 4f;
        }
        if (bat != null) g.battle.OrderBattalion(bat, inside);
        yield return StartCoroutine(Advance(15f));
        int through = 0;
        if (bat != null) foreach (var m in bat.members)
            if (m != null && m.Alive && Inside(m.Pos, centre, ringR - 1f)) through++;
        Debug.Log("[TKWALLBREAK] BREACH pathReachedInside=" + pathIn2
            + " pathPoints=" + (probe2 == null ? -1 : probe2.Count)
            + " unitsInside=" + through + "/" + (bat != null ? bat.AliveCount : 0));
        Check("the breach lets the unit through", pathIn2 || through > 0,
            "pathReachedInside=" + pathIn2 + " unitsInside=" + through
            + "/" + (bat != null ? bat.AliveCount : 0));

        Debug.Log("[TKWALLBREAK] RESULT fails=" + fails);
        Debug.Log("[TKWALLBREAK] DONE");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#else
        Application.Quit();
#endif
    }
}
