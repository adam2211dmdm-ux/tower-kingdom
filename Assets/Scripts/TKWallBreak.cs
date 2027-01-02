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
    // The ring is a rectangle, so "inside" is its own outer bounding box, not a radius: a radius test
    // at the corner distance calls a soldier pressed against the outside of a side wall "inside",
    // which is a green on the wrong subject. The box can only under-count (a soldier inside the ring
    // is always inside the box), so it never invents a pass.
    static bool InRing(Vector3 p, float minX, float maxX, float minZ, float maxZ)
    {
        return p.x > minX && p.x < maxX && p.z > minZ && p.z < maxZ;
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
        Vector3 ringCentre = centre;   // the ring stands on open ground, so it has its own centre
        float ringR = 0f;
        float wallWait = 0f; int lastCount = -1;
        while (wallWait < 25f)
        {
            walls.Clear(); ringR = 0f;
            foreach (var e in g.battle.entities)
                if (e != null && e.Alive && e.team == 0 && e.kind == "wall")
                {
                    walls.Add(e);
                    float d = Vector3.Distance(new Vector3(e.Pos.x, 0f, e.Pos.z), new Vector3(ringCentre.x, 0f, ringCentre.z));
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
                // Built the way a player builds one: four drags through the game's own wall tool
                // (WallDragBegin/Update/Release), each leg starting a touch behind the corner so the
                // tool's own magnetic corner snap closes the L at its zero-gap offsets. The previous
                // version placed pieces directly at th+90 and produced 16 radial spokes with 9.7 m of
                // open ground between them, so the sealed check read 13 of 13 soldiers inside a ring
                // that was never a ring (run 53182913755, main 2027-01-01 22:28 EET). Nothing here is
                // geometry a player could not build, so a hole in the ring is the player's hole and
                // the sealing probe below names it by angle and width.
                // The ring stands on OPEN GROUND, not around the castle. A ring 8 m outside a 34x30
                // castle runs through the base: the north leg at z=-38 was refused by the base's own
                // buildings, the leg stopped, and the next leg's corner snap inherited the shift - 18
                // pieces went up out of 24 and the sealing probe found a 1.6 m opening at 261 degrees
                // (run 53196183044, main 2027-01-02 00:07 EET). What gate 2 has to prove is that a
                // sealed wall stops a battalion and a destroyed segment lets it through, and that is
                // cleaner with nothing inside the ring to confuse it.
                const float S = 10.025f;      // one wall piece
                const float Perp = 5.8125f;   // the tool's L-corner offset: depth half + length half
                // The ring shrinks before the search gives up: 5 pieces a side is 40.1 m of wall per
                // side, and run 53268936636 showed that no 40 m ring has a legal home in this band -
                // 72 of 117 centres were rejected and the search then fell back to the king's own
                // position, which built 12 of 20 pieces around the base and produced a false green
                // on the sealing probe because the castle blocked the rays (main, 2027-01-02 11:30
                // EET: a false green is worse than the red it replaced). The fallback is gone. The
                // search tries 5, then 4, then 3 pieces a side, and if none of the three has a legal
                // home anywhere in the band it fails with the numbers instead of building a ring.
                int perLeg = 5;               // 40.1 m of wall per side
                Vector3 rc = centre; float rcBest = -1f;
                string lastReject = ""; int rejected = 0, tried = 0;
                bool ringFound = false;
                int[] ringSizes = { 5, 4, 3 };
                foreach (int pl in ringSizes)
                {
                for (int ix = -4; ix <= 4; ix++)
                    for (int iz = -6; iz <= 6; iz++)
                    {
                        Vector3 c = new Vector3(ix * 9f, 0f, iz * 9f);
                        if (Mathf.Abs(c.x) > 42f || Mathf.Abs(c.z) > 68f) continue;
                        if (Mathf.Abs(c.z) < BattleManager.RiverHalf + 12f) continue;
                        tried++;
                        float d = 999f;
                        foreach (var e in g.battle.entities)
                        {
                            if (e == null || e.isUnit || !e.Alive) continue;
                            Vector3 q = e.Pos - c; q.y = 0f; d = Mathf.Min(d, q.magnitude);
                        }
                        // Every piece of every leg has to be legal, not just the four corners: run
                        // 53218451242 picked a centre whose corners all passed and whose leg 0 was
                        // then refused at piece 4, "too close to king (gap -1.96m, needs 1.7m)", so
                        // the ring went up 17 of 20 with a 6.7 m opening at 300 degrees and the
                        // sealed check read 13 soldiers inside through that hole (Instinct,
                        // 2027-01-02 09:52 EET). The corners are only the cheapest four of the
                        // twenty spots the player's own rule is asked about.
                        float cx0 = Mathf.Round((c.x - 2f * S) / S) * S, cz0 = Mathf.Round(c.z - 2f * S);
                        float ca = cx0 + (pl - 1) * S, cb = cz0 + Perp + (pl - 1) * S;
                        Vector3[] candAt = {
                            new Vector3(cx0, 0f, cz0),
                            new Vector3(ca, 0f, cz0 + Perp),
                            new Vector3(ca - Perp, 0f, cb),
                            new Vector3(ca - Perp, 0f, cb - Perp)
                        };
                        Vector3[] candDir = {
                            new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f),
                            new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, -1f)
                        };
                        string badWhy = "";
                        for (int li = 0; li < 4 && badWhy.Length == 0; li++)
                            for (int pi = 0; pi < pl; pi++)
                            {
                                Vector3 pp = candAt[li] + candDir[li] * (pi * S);
                                string why = g.PlacementRefusal(0, "wall", pp, candDir[li].x != 0f ? 0f : 90f);
                                if (why.Length > 0) { badWhy = "leg" + li + " piece" + pi + " " + why; break; }
                            }
                        if (badWhy.Length > 0) { lastReject = "piecesPerSide" + pl + " " + badWhy; rejected++; continue; }
                        if (d > rcBest) { rcBest = d; rc = c; perLeg = pl; ringFound = true; }
                    }
                if (ringFound) break;
                }
                // How the centre was chosen, said out loud: a ring with no legal spot anywhere is a
                // finding about the map, not a harness accident (main, 2027-01-02 09:54 EET).
                Debug.Log("[TKWALLBREAK] ring search tried=" + tried + " rejectedByRules=" + rejected
                    + (lastReject.Length > 0 ? " lastRefusal=" + lastReject : "")
                    + " found=" + ringFound + " piecesPerSide=" + perLeg
                    + " chosen=" + rc.x.ToString("F1") + "," + rc.z.ToString("F1")
                    + " nearestBuilding=" + rcBest.ToString("F1") + "m");
                if (!ringFound)
                {
                    // No 5, 4 or 3-piece ring has a legal home in the searched band. That is a
                    // statement about the map, and it is the answer the check now gives instead of
                    // building a ring around the king and calling the castle a sealed wall.
                    float side5 = 4f * (5 - 1) * S, side4 = 4f * (4 - 1) * S, side3 = 4f * (3 - 1) * S;
                    Debug.Log("[TKWALLBREAK] NO LEGAL RING tried=" + tried + " rejected=" + rejected
                        + " sidesTried=5,4,3 piecesPerSide sideMetres=" + side5.ToString("F1") + "/"
                        + side4.ToString("F1") + "/" + side3.ToString("F1")
                        + " band=x+-42m z+-68m riverClear=" + (BattleManager.RiverHalf + 12f).ToString("F1") + "m"
                        + " lastRefusal=" + lastReject);
                    Check("a legal ring exists on this map", false,
                        "tried=" + tried + " rejected=" + rejected + " sidesMetres=" + side5.ToString("F1") +
                        "/" + side4.ToString("F1") + "/" + side3.ToString("F1") + " lastRefusal=" + lastReject);
                    Debug.Log("[TKWALLBREAK] RESULT fails=" + fails);
                    yield break;
                }
                float xW = Mathf.Round((rc.x - 2f * S) / S) * S;   // on the drag's piece grid
                float zS = Mathf.Round(rc.z - 2f * S);             // on the drag's 1 m grid
                rc = new Vector3(xW + 2f * S, 0f, zS + 2f * S);     // the ring's own centre
                ringCentre = rc;
                float endA = xW + (perLeg - 1) * S;
                float endB = zS + Perp + (perLeg - 1) * S;
                Vector3[] legAt = {
                    new Vector3(xW, 0f, zS),              // south, +X
                    new Vector3(endA, 0f, zS + Perp),     // east, +Z
                    new Vector3(endA - Perp, 0f, endB),   // north, -X
                    new Vector3(endA - Perp, 0f, endB - Perp) // west, -Z, closing on the south leg
                };
                Vector3[] legDir = {
                    new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f),
                    new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, -1f)
                };
                int built = 0;
                for (int li = 0; li < 4; li++)
                {
                    // StartPlacing refuses without all three pools, so the leg is funded first: a leg
                    // that silently built nothing would read as a hole in the ring, not as a dry pool.
                    g.battle.FundMaterialsForTest();
                    g.BeginPlacingForTest("wall");
                    g.WallDragBegin(legAt[li] - legDir[li] * 0.4f);
                    g.WallDragUpdate(legAt[li] + legDir[li] * ((perLeg - 1) * S));
                    int n = g.WallDragRelease();
                    built += n;
                    // A leg that stops early says how far it got and why, from the same rule function
                    // the drag asked, so a short leg is a named refusal rather than a smaller number.
                    string why = "";
                    for (int pi = n; pi < perLeg; pi++)
                    {
                        Vector3 pp = legAt[li] + legDir[li] * (pi * S);
                        string r = g.PlacementRefusal(0, "wall", pp, legDir[li].x != 0f ? 0f : 90f);
                        if (r.Length > 0) { why = " firstRefusalAt=" + pi + " reason=" + r; break; }
                    }
                    Debug.Log("[TKWALLBREAK] leg " + li + " placed=" + n + "/" + perLeg + why);
                }
                foreach (var e in g.battle.entities)
                    if (e != null && e.team == 0 && e.kind == "wall") { e.constructT = 0f; e.hp = e.maxHp; }
                Debug.Log("[TKWALLBREAK] ring built pieces=" + built + " legs=4x" + perLeg
                    + " piece=" + S.ToString("F3") + "m corner=" + Perp.ToString("F3") + "m"
                    + " centre=" + rc.x.ToString("F1") + "," + rc.z.ToString("F1")
                    + " nearestBuilding=" + rcBest.ToString("F1") + "m");
            }
            if (walls.Count >= 8 && walls.Count == lastCount) break;
            lastCount = walls.Count;
            yield return new WaitForSeconds(0.5f); wallWait += 0.5f;
        }
        Debug.Log("[TKWALLBREAK] ring waited=" + wallWait.ToString("F1") + "s");
        Debug.Log("[TKWALLBREAK] SETUP king=" + centre.x.ToString("F1") + "," + centre.z.ToString("F1")
            + " wallPieces=" + walls.Count + " ringRadius=" + ringR.ToString("F1") + "m");
        if (walls.Count == 0) { Debug.Log("[TKWALLBREAK] FATAL no wall pieces on team 0"); yield break; }

        // A sealed ring is a claim about the grid the soldiers walk, so prove it on that grid before
        // the check reads it. Cast a ray out from the king at every degree and count the ones that
        // reach the open field without crossing a blocked cell: a ring with a hole then fails with the
        // hole's angle and width, instead of the bare "units got in" that run 53182913755 printed
        // against a ring that had no ring in it (main, 2027-01-01 22:28 EET).
        g.battle.InvalidatePaths();
        var pg = g.battle.Grid;
        // March each ray OUT from the ring's own centre: the first blocked cell it meets is the wall,
        // and a ray that reaches the open field without meeting one crossed an opening. Marching out
        // works for any ring shape and needs no assumption about what is inside, because the ring now
        // stands on open ground with nothing inside it but the ground itself.
        float rayOuter = ringR + 6f;
        bool[] open = new bool[360];
        for (int a = 0; a < 360; a++)
        {
            float th = a * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(th), 0f, Mathf.Cos(th));
            bool hit = false;
            for (float d = 2f; d <= rayOuter; d += 0.3f)
            {
                int cx, cz; pg.WorldToCell(ringCentre + dir * d, out cx, out cz);
                if (pg.Blocked(cx, cz)) { hit = true; break; }
            }
            open[a] = !hit;
        }
        int unblockedRays = 0;
        for (int a = 0; a < 360; a++) if (open[a]) unblockedRays++;
        int widestRun = 0; float widestAt = 0f;
        for (int a = 0; a < 360; a++)
        {
            if (!open[a] || open[(a + 359) % 360]) continue;   // only start at the first degree of a run
            int len = 0, b = a;
            while (open[b % 360] && len < 360) { len++; b++; }
            if (len > widestRun) { widestRun = len; widestAt = a + len * 0.5f; }
        }
        float widestMetres = ringR * widestRun * Mathf.Deg2Rad;
        Debug.Log("[TKWALLBREAK] SEALING rays=360 open=" + unblockedRays + " widestOpeningDeg=" + widestRun
            + " widestOpeningMetres=" + widestMetres.ToString("F1") + " atAngle=" + widestAt.ToString("F0")
            + " ring=" + ringR.ToString("F1") + "m centre=" + ringCentre.x.ToString("F1") + "," + ringCentre.z.ToString("F1"));
        float inMinX = 1e9f, inMaxX = -1e9f, inMinZ = 1e9f, inMaxZ = -1e9f;
        foreach (var w in walls)
        {
            Vector2 wh = BattleManager.BuildingHalfExtents(w);
            inMinX = Mathf.Min(inMinX, w.Pos.x - wh.x); inMaxX = Mathf.Max(inMaxX, w.Pos.x + wh.x);
            inMinZ = Mathf.Min(inMinZ, w.Pos.z - wh.y); inMaxZ = Mathf.Max(inMaxZ, w.Pos.z + wh.y);
        }
        Debug.Log("[TKWALLBREAK] RINGBOX x=" + inMinX.ToString("F1") + ".." + inMaxX.ToString("F1")
            + " z=" + inMinZ.ToString("F1") + ".." + inMaxZ.ToString("F1")
            + " pieces=" + walls.Count);

        // the segment nearest the enemy side, i.e. the one a CPU battalion would reach first
        Entity seg = null; float best = -1f;
        foreach (var w in walls)
        {
            float d = Vector3.Distance(new Vector3(w.Pos.x, 0f, w.Pos.z), new Vector3(ringCentre.x, 0f, ringCentre.z));
            if (d > best) { best = d; seg = w; }
        }
        Vector3 outward = (seg.Pos - ringCentre); outward.y = 0f; outward.Normalize();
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
            if (InRing(m.Pos, inMinX, inMaxX, inMinZ, inMaxZ)) insideCount++;
            float d = Vector3.Distance(new Vector3(m.Pos.x, 0f, m.Pos.z), new Vector3(ringCentre.x, 0f, ringCentre.z));
            if (deepest < 0f || d < deepest) deepest = d;
        }
        Debug.Log("[TKWALLBREAK] SEALED pathReachedInside=" + pathIn
            + " pathPoints=" + (probe == null ? -1 : probe.Count)
            + " unitsInside=" + insideCount + "/" + (bat != null ? bat.AliveCount : 0)
            + " closestToRing=" + deepest.ToString("F1") + "m ring=" + ringR.ToString("F1") + "m");
        int sealedInside = insideCount;
        Check("a sealed ring refuses passage", unblockedRays == 0 && !pathIn && insideCount == 0,
            "unblockedRays=" + unblockedRays + "/360 widestOpening=" + widestMetres.ToString("F1") + "m at"
            + widestAt.ToString("F0") + "deg pathReachedInside=" + pathIn + " unitsInside=" + insideCount
            + " closestToRing=" + deepest.ToString("F1") + "m ring=" + ringR.ToString("F1") + "m");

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
            if (m != null && m.Alive && InRing(m.Pos, inMinX, inMaxX, inMinZ, inMaxZ)) through++;
        Debug.Log("[TKWALLBREAK] BREACH pathReachedInside=" + pathIn2
            + " pathPoints=" + (probe2 == null ? -1 : probe2.Count)
            + " unitsInside=" + through + "/" + (bat != null ? bat.AliveCount : 0));
        // The breach only means something against a ring that held: a leak in the sealed state makes
        // this check read green on soldiers who were already inside, which is what run 53182913755 did.
        Check("the breach lets the unit through", sealedInside == 0 && pathIn2 && through > 0,
            "sealedInside=" + sealedInside + " pathReachedInside=" + pathIn2 + " unitsInside=" + through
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
