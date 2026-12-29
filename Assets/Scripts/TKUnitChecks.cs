// TKUnitChecks — six checks over the defects this project has actually shipped, three on state and
// three on behaviour. COVERAGE IN ONE LINE: discs and models agree, units stand on the real ground,
// the clamp stops a unit ordered past it (behavioural only), a move order completes, a unit in range attacks and
// lands damage while one out of range does not, and nobody ends up inside a building or in the water.
//
// The three behaviour checks were added because Adam's standard is that movement and combat have to
// be right, not only what a still frame shows. They run only when RunBehaviourChecks() is called,
// because they spawn units and move them: never call them during a proof capture.
//
// NONE OF THESE IS "PASSING" UNTIL IT HAS RUN ON A BUILD. Written here, never executed here: there
// is no Unity in the environment this file was written in, so every check below is a claim about
// what it will test, not a result. A check that has not run reports NOT RUN, and the first run is
// expected to fail CHECK2 and CHECK4 on the current tree - that is what they are for.
//
// Each check names its tolerance and what it does not cover. A check without both is a claim, and
// this evening has already had one round of "verified" that only meant a patch applied cleanly.

using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class TKUnitChecks : MonoBehaviour
{
    public const float GroundTolerance = 0.25f;   // metres, see the note above
    public const float VisibleScale = 0.5f;       // a model at half scale or more reads as present

    // Explicit only: auto-running in Start would spawn test units in a real match.

    public void RunAll()
    {
        var bm = Object.FindFirstObjectByType<BattleManager>();
        if (bm == null) { Debug.LogError("TKCHK: no BattleManager in the scene"); return; }
        Debug.Log(Run(bm));
    }

    public static string Run(BattleManager bm)
    {
        var sb = new StringBuilder();
        sb.AppendLine("TKCHK ===== unit checks =====");
        sb.AppendLine("TKCHK " + CheckDiscAndModel(bm));
        sb.AppendLine("TKCHK " + CheckGround(bm));
        // CHECK3 has no static form: comparing the clamp constant to itself proved
        // nothing (Instinct review 2026-12-25). It runs only as the behavioural
        // measurement in BehaviourRoutine (spawn outside clamp, order further out,
        // measure the stop point).
        sb.AppendLine("TKCHK ===== end =====");
        return sb.ToString();
    }

    // ---- 1. disc and model appear and disappear together, and a unit in its own base is visible
    public static string CheckDiscAndModel(BattleManager bm)
    {
        int units = 0, fail = 0, inBase = 0;
        var detail = new StringBuilder();
        foreach (var e in bm.entities)
        {
            if (e == null || !e.isUnit || e.model == null || e.team < 0) continue; // deer have no team disc by design
            units++;

            bool ringOn = (e.teamRing != null && e.teamRing.activeInHierarchy) || (e.selRing != null && e.selRing.activeInHierarchy);
            // 2026-12-25: fog hides renderers at full scale, so scale alone no
            // longer proves visibility - a model counts as on only if a renderer
            // is enabled, and a fogged model must still be at full scale.
            bool anyRendererOn = false;
            foreach (var r in e.model.GetComponentsInChildren<Renderer>(true))
                if (r != null && r.enabled && r.gameObject.activeInHierarchy) { anyRendererOn = true; break; }
            bool modelOn = e.model.activeInHierarchy && anyRendererOn
                && e.model.transform.localScale.x >= VisibleScale;
            if (e.model.transform.localScale.x < VisibleScale)
            {
                fail++;
                detail.Append(" [shrunk model " + e.kind + " team" + e.team
                    + " scale=" + e.model.transform.localScale.x.ToString("0.00") + "]");
            }

            // the invariant: never one without the other, in either direction
            if (ringOn != modelOn)
            {
                fail++;
                detail.Append(" [ring=" + ringOn + " model=" + modelOn + " " + e.kind + " team" + e.team
                    + " at " + e.transform.position.ToString("0.0") + "]");
            }

            // a unit inside its own base must never be faded out by the fog/fade path
            // Player units must never fog in their own base. Enemy units there stay
            // fogged by design; for them the invariant above (disc hides with model)
            // is the check, not forced visibility through fog of war.
            bool inOwnBase = e.team == 0 && IsInsideBase(e.transform.position, e.team);
            if (inOwnBase)
            {
                inBase++;
                if (e.fogT < 0.99f)
                {
                    fail++;
                    detail.Append(" [faded in own base " + e.kind + " team" + e.team
                        + " fogT=" + e.fogT.ToString("0.00") + "]");
                }
            }
        }
        return "CHECK1 disc+model: " + (fail == 0 ? "PASS" : "FAIL") + " units=" + units
            + " inBase=" + inBase + " failures=" + fail + detail;
    }

    // ---- 2. the game's ground height matches the terrain's real height, across both halves
    public static string CheckGround(BattleManager bm)
    {
        // a spread that covers what the castle frame showed and what it did not:
        // both castle plazas, both cluster backs, the river banks on both sides, the map edges
        var pts = new List<Vector3>();
        for (int i = -3; i <= 3; i++) pts.Add(new Vector3(i * 14f, 0, 58f));    // light plaza row
        for (int i = -3; i <= 3; i++) pts.Add(new Vector3(i * 14f, 0, -58f));   // dark plaza row
        for (int i = -3; i <= 3; i++) pts.Add(new Vector3(i * 14f, 0, 40f));    // light cluster
        for (int i = -3; i <= 3; i++) pts.Add(new Vector3(i * 14f, 0, -40f));   // dark cluster
        pts.Add(new Vector3(0, 0, 9.5f)); pts.Add(new Vector3(0, 0, -9.5f));    // both banks
        pts.Add(new Vector3(0, 0, 20f)); pts.Add(new Vector3(0, 0, -20f));
        pts.Add(new Vector3(40f, 0, 0)); pts.Add(new Vector3(-40f, 0, 0));      // across the river
        pts.Add(new Vector3(52f, 0, 30f)); pts.Add(new Vector3(-52f, 0, -30f)); // near the edges
        pts.Add(new Vector3(0, 0, 78f)); pts.Add(new Vector3(0, 0, -78f));

        int fail = 0, noHit = 0, pointFail = 0, slopeFail = 0;
        float worst = 0f; Vector3 worstAt = Vector3.zero;
        var detail = new StringBuilder();
        foreach (var p in pts)
        {
            float real;
            if (!BattleManager.RawFileHeightAt(p.x, p.z, out real)) { noHit++; continue; }
            float game = BattleManager.GroundHeightAt(p.x, p.z);   // what ClampToLand uses as ground
            float d = Mathf.Abs(game - real);
            if (d > worst) { worst = d; worstAt = p; }
            if (d > GroundTolerance)
            {
                fail++; pointFail++;
                if (fail <= 6) detail.Append(" [" + p.x.ToString("0") + "," + p.z.ToString("0")
                    + " game=" + game.ToString("0.00") + " terrain=" + real.ToString("0.00") + "]");
            }
        }
        // raw values Instinct asked for: game height beside terrain height, not only the diff
        foreach (var rp in new[]{ new Vector3(40f,0,0), new Vector3(0,0,-58f) })
        {
            float rt; bool okHit = BattleManager.RawFileHeightAt(rp.x, rp.z, out rt);
            float rg = BattleManager.GroundHeightAt(rp.x, rp.z);
            detail.Append(" [raw (" + rp.x.ToString("0") + "," + rp.z.ToString("0") + ") game="
                + rg.ToString("0.00") + " terrain=" + (okHit ? rt.ToString("0.00") : "nohit")
                + (okHit ? " diff=" + Mathf.Abs(rg-rt).ToString("0.00") : "") + "]");
        }
        // SLOPED points (Instinct 186103): flat 0.00 alone is not proof.
        // River-bank edge + channel slope: grid height vs independent
        // raycast, with the local slope printed so the point is provably
        // not flat. Bank cubes have no collider, so the ray hits terrain.
        foreach (var sp in new[]{ new Vector3(0,0,9.2f), new Vector3(0,0,-9.2f),
                                  new Vector3(14f,0,7.5f), new Vector3(-14f,0,-7.5f),
                                  new Vector3(20f,0,10.5f), new Vector3(-20f,0,-10.5f) })
        {
            float rt; bool okHit = BattleManager.RawFileHeightAt(sp.x, sp.z, out rt);
            float rg = BattleManager.GroundHeightAt(sp.x, sp.z);
            float slope = Mathf.Abs(BattleManager.GroundHeightAt(sp.x, sp.z+1.5f)
                                  - BattleManager.GroundHeightAt(sp.x, sp.z-1.5f))/3f;
            detail.Append(" [sloped (" + sp.x.ToString("0") + "," + sp.z.ToString("0.0")
                + ") grid=" + rg.ToString("0.00")
                + " ray=" + (okHit ? rt.ToString("0.00") : "nohit")
                + (okHit ? " diff=" + (rg-rt).ToString("+0.00;-0.00;0.00") : "")
                + " slope=" + slope.ToString("0.00") + "m/m]");
            // 2026-12-28 (run 26): the header's "worst" was only tracked over the flat grid points,
            // so a run could report worst=0.19 m against a 0.25 m tolerance and still say
            // failures=1, because the failure was a sloped point at 0.40 m that worst never saw. Every
            // measurement now feeds worst, and each group counts its own failures.
            if (okHit){
                float ds = Mathf.Abs(rg-rt);
                if (ds > worst) { worst = ds; worstAt = sp; }
                // The reference here is the file's NEAREST sample, the game's value is the file's
                // BILINEAR one. On a cell that steps h they differ by up to h/2 by construction, so
                // a flat tolerance was testing the grid's step, not the game: run 26 failed a bank
                // whose cell steps 0.78 m, which is exactly the 0.39 m it measured. The bound below
                // is that quantization limit, half a cell of the local slope, plus the ordinary
                // tolerance. It still fails a wrong height: a 1 m error at this bank exceeds it.
                float bound = 0.5f*BattleManager.HeightFileStep*slope + GroundTolerance;
                if (ds > bound) { fail++; slopeFail++; }
                if (slopeFail == 1 && ds > bound)
                    detail.Append(" [slope (" + sp.x.ToString("0") + "," + sp.z.ToString("0.0")
                        + ") diff=" + ds.ToString("0.00") + " over bound=" + bound.ToString("0.00") + "]");
            }
        }
        // REAL measurement (Instinct 2026-12-25): the analytic-vs-mesh comparison above
        // is the same function twice, so it cannot catch a unit floating or sunk.
        // For every placed ground unit: raw ground height at its position, the model
        // base (renderer bounds min.y, the lowest visible point of the model), diff.
        // |diff| > tolerance fails loudly, per unit, with all three numbers printed.
        int unitFail = 0, unitMeasured = 0, unitNoRenderer = 0;
        float unitWorst = 0f;
        foreach (var e in bm.entities)
        {
            if (e == null || !e.isUnit || e.team < 0 || !e.Alive || e.model == null) continue;
            if (e.kind == "ship" || e.kind == "dragon") continue; // float/fly by design
            var pos = e.transform.position;
            float ground = BattleManager.GroundHeightAt(pos.x, pos.z);
            var rends = e.model.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) { unitNoRenderer++; unitFail++;
                detail.Append(" [unit " + e.kind + " team" + e.team + " at (" + pos.x.ToString("0.0") + "," + pos.z.ToString("0.0")
                    + ") ground=" + ground.ToString("0.00") + " base=NO_RENDERER diff=FAIL]");
                continue; }
            float baseY = float.MaxValue, topY = float.MinValue;
            foreach (var r in rends) { if (r.bounds.min.y < baseY) baseY = r.bounds.min.y;
                                       if (r.bounds.max.y > topY) topY = r.bounds.max.y; }
            float diff = baseY - ground;
            // independent source: physics raycast on the terrain mesh collider
            // (GameBootstrap adds MeshCollider), vs GroundHeightAt's analytic
            // 0.6 m grid bilinear sample of the same mesh vertices.
            float rayY; bool rayOk = BattleManager.RawFileHeightAt(pos.x, pos.z, out rayY);
            unitMeasured++;
            if (Mathf.Abs(diff) > unitWorst) unitWorst = Mathf.Abs(diff);
            bool bad = Mathf.Abs(diff) > GroundTolerance;
            if (bad) unitFail++;
            detail.Append(" [unit " + e.kind + " team" + e.team + " at (" + pos.x.ToString("0.0") + "," + pos.z.ToString("0.0")
                + ") ground=" + ground.ToString("0.00") + " base=" + baseY.ToString("0.00")
                + " diff=" + diff.ToString("+0.00;-0.00;0.00")
                + " rayGround=" + (rayOk ? rayY.ToString("0.00") : "nohit")
                + " gridVsRay=" + (rayOk ? (ground - rayY).ToString("+0.00;-0.00;0.00") : "n/a")
                + " boundsH=" + (topY - baseY).ToString("0.00")
                + " modelScale=" + e.model.transform.lossyScale.x.ToString("0.00")
                + " innerPos=" + (e.model.transform.childCount > 0
                    ? e.model.transform.GetChild(0).localPosition.ToString("0.00") : "none")
                + (bad ? " FAIL" : "") + "]");
        }
        fail += unitFail;
        fail += noHit; // a point with no reference is not a pass: the survey used to skip these silently
        string head = "CHECK2 ground: " + (fail == 0 ? "PASS" : "FAIL") + " points=" + pts.Count
            + " unitsMeasured=" + unitMeasured + " unitFailures=" + unitFail
            + " unitWorstDiff=" + unitWorst.ToString("0.00") + "m"
            + (unitNoRenderer > 0 ? " NO_RENDERER=" + unitNoRenderer : "")
            + " failures=" + fail + " pointFailures=" + pointFail + " slopeFailures=" + slopeFail
            + " tolerance=" + GroundTolerance.ToString("0.00") + "m"
            + " worst=" + worst.ToString("0.00") + "m at " + worstAt.ToString("0") ;
        head += " reference=terrain_height.txt nearest sample (2 m grid)";
        if (noHit > 0) head += " NO_FILE_SAMPLE=" + noHit + " FAIL";
        return head + detail;
    }

    // =====================================================================================
    // BEHAVIOUR CHECKS. Call RunBehaviourChecks() explicitly. They spawn units, order them and
    // remove them again; never run them during a proof capture.
    // =====================================================================================

    public void RunBehaviourChecks()
    {
        var bm = Object.FindFirstObjectByType<BattleManager>();
        if (bm == null) { Debug.LogError("TKCHK: no BattleManager in the scene"); return; }
        StartCoroutine(BehaviourRoutine(bm));
    }

    static void Emit(StringBuilder sb, string line)
    {
        sb.AppendLine(line); Debug.Log(line);
        // Incremental file log (2026-12-25 v2): each behaviour result is flushed
        // to disk as it completes, so an OOM kill cannot eat checks already done.
        try
        {
            string p = System.IO.Path.Combine(Application.dataPath,
                "../../behaviour-checks-incremental-20261225.txt");
            System.IO.File.AppendAllText(p, line + "\n");
        }
        catch (System.Exception ex) { Debug.LogWarning("TKCHK incremental log failed: " + ex.Message); }
    }

    // CHECK6 alone, for graphics/proof runs that must not pay for CHECK3-5
    // (OOM history with the full behaviour routine + 4096 albedo).
    public static System.Collections.IEnumerator PassabilityOnlyRoutine(BattleManager bm)
    {
        var sb = new StringBuilder();
        float oldSpeed = bm.speedMul; bm.speedMul = 4f;
        yield return CheckPassability(bm, sb);
        bm.speedMul = oldSpeed;
    }

    public static System.Collections.IEnumerator BehaviourRoutine(BattleManager bm)
    {
        var sb = new StringBuilder();
        float oldSpeed = bm.speedMul; bm.speedMul = 4f; // sim runs 4x; timeouts below are real seconds
        Emit(sb, "TKCHK ===== behaviour checks =====");
        yield return CheckClampBehaviour(bm, sb);
        yield return CheckMoveOrder(bm, sb);
        yield return CheckAttack(bm, sb);
        yield return CheckPassability(bm, sb);
        Emit(sb, "TKCHK ===== end =====");
        bm.speedMul = oldSpeed;
    }

    // ---- 3b. CHECK3 measured by behaviour, not by comparing the clamp to itself:
    // spawn a unit at z=88 (outside the 86.5 clamp), order it further out, measure where it stops.
    static System.Collections.IEnumerator CheckClampBehaviour(BattleManager bm, StringBuilder sb)
    {
        var e = SpawnTestUnit(bm, new Vector3(40f, 0f, 88f));
        if (e == null) { Emit(sb, "TKCHK CHECK3 behaviour: NOT RUN (no unit spawned)"); yield break; }
        float spawnZ = e.transform.position.z;
        bm.OrderUnitForTest(e, new Vector3(40f, 0f, 120f));
        float t = 0f; Vector3 last = e.transform.position; float still = 0f;
        while (t < 20f && still < 2f)
        {
            t += Time.deltaTime; yield return null;
            if (Vector3.Distance(Flat(e.transform.position), Flat(last)) < 0.01f) still += Time.deltaTime; else still = 0f;
            last = e.transform.position;
        }
        float stopZ = e.transform.position.z;
        float clampZ = BattleManager.MapHalfZ - 3.5f;
        bool ok = stopZ <= clampZ + 0.6f && stopZ >= clampZ - 2.5f;
        float edgeZ = bm.WalkableEdgeZ(40f, 0, 88f, 0.5f);
        Emit(sb, "TKCHK CHECK3 grid: walkable z at x=40 ends at " + edgeZ.ToString("0.0")
            + " (expected clamp " + clampZ.ToString("0.0") + ")");
        Emit(sb, "TKCHK CHECK3 behaviour: " + (ok ? "PASS" : "FAIL")
            + " spawnZ=" + spawnZ.ToString("0.00") + " orderedZ=120 stoppedZ=" + stopZ.ToString("0.00")
            + " stoppedX=" + e.transform.position.x.ToString("0.00")
            + " clampZ=" + clampZ.ToString("0.00") + " waited=" + t.ToString("0.0") + "s");
        RemoveTestUnit(bm, e);
    }

    // ---- 4. a move order completes, including past the old clamp and beside the gold mine
    // TOLERANCE: 2.0 m from the ordered point, TIMEOUT: 25 s of sim per destination.
    // 2 m is four unit radii: it absorbs the formation slot offset and the arrival jitter, and it
    // still catches the 4 m shortfall at the gold mine and the 13.5 m shortfall past the old clamp.
    // NOT COVERED: a destination whose straight line is blocked by a building (a fail there is the
    // path failing to route, not the clamp), units in a group, and the river crossing itself.
    static System.Collections.IEnumerator CheckMoveOrder(BattleManager bm, StringBuilder sb)
    {
        const float tol = 2.0f, timeout = 25f;
        var dests = new[] {
            new Vector3(24f, 0f, 70f),                         // past the old 56.5 clamp, clear of castle
            new Vector3(24f, 0f, 60.5f),                       // beside the castle plaza (0,60.5 is inside 34x30)
            new Vector3(-50f, 0f, 20f), new Vector3(50f, 0f, -55f), // past old x clamp
            new Vector3(24f, 0f, -70f) };
        int fail = 0, done = 0;
        var detail = new StringBuilder();
        foreach (var d in dests)
        {
            var start = new Vector3(d.x * 0.4f, 0f, d.z * 0.4f);
            var e = SpawnTestUnit(bm, start);
            if (e == null) { detail.Append(" [no unit spawned]"); break; }
            bm.OrderUnitForTest(e, d);
            float t = 0f;
            while (t < timeout && Vector3.Distance(Flat(e.transform.position), d) > tol)
            { t += Time.deltaTime; yield return null; }
            float got = Vector3.Distance(Flat(e.transform.position), d);
            done++;
            if (got > tol) {
                fail++;
                // the reason, from the game's own grid, so "stopped short" is not the whole story
                var at = e.transform.position;
                detail.Append(" [" + d.ToString("0") + " stopped " + got.ToString("0.0") + "m short"
                    + " at " + at.x.ToString("0.0") + "," + at.z.ToString("0.0")
                    + " from " + start.x.ToString("0.0") + "," + start.z.ToString("0.0")
                    + " reason=" + bm.BlockedReason(at, e.team)
                    + " destCell=" + bm.BlockedReason(d, e.team)
                    + " alive=" + e.Alive + " hp=" + e.hp.ToString("0")
                    + " t=" + t.ToString("0.0") + "s"
                    + " leader=" + e.isLeader + " slot=" + e.slot + " bat=" + e.battalionId
                    + " joining=" + e.joining + " slotPos=" + e.hasSlotPos
                    + " order=" + e.hasOrder + " orderPos=" + e.orderPos.x.ToString("0.0") + "," + e.orderPos.z.ToString("0.0")
                    + " vel=" + e.vel.magnitude.ToString("0.00") + " speed=" + e.speed.ToString("0.00")
                    + " speedMul=" + bm.speedMul.ToString("0.0") + "]");
            }
            RemoveTestUnit(bm, e);
        }
        Emit(sb, "TKCHK CHECK4 move order: " + (done == 0 ? "NOT RUN" : fail == 0 ? "PASS" : "FAIL")
            + " destinations=" + done + " failures=" + fail + " tolerance=" + tol + "m timeout=" + timeout + "s" + detail);
    }

    // ---- 5. a unit in range attacks and lands damage, and one out of range does not
    // TICK: the sim step, Time.deltaTime. WINDOW: 6 s. TOLERANCE: one hit's damage on the total,
    // because the exact number of swings in a window depends on the frame the first one starts on.
    // NOT COVERED: projectiles still in flight when the window closes, splash, armour/buff
    // multipliers, and the 45% strike point inside the cycle.
    static System.Collections.IEnumerator CheckAttack(BattleManager bm, StringBuilder sb)
    {
        const float window = 6f;
        var atk = SpawnTestUnit(bm, new Vector3(-3f, 0f, -20f), 0, "archer");
        var near = SpawnTestUnit(bm, new Vector3(2f, 0f, -20f), 1);    // 5 m: inside an archer's range
        var far = SpawnTestUnit(bm, new Vector3(30f, 0f, -20f), 1);    // 33 m: outside it
        if (near != null) { near.fogSeen = true; near.fogT = 1f; near.speed = 0f; } if (far != null) far.speed = 0f; // isolate ranged damage from kiting
        if (atk == null || near == null || far == null) { Emit(sb, "TKCHK CHECK5 attack: NOT RUN (no unit spawned)"); yield break; }
        // isolate: battalion mates would fight/kite and move the measured pair
        foreach (var u in new[]{atk,near,far}) { var b=bm.BattalionOf(u);
            if (b!=null) foreach (var m in new List<Entity>(b.members)) if (m!=u) { b.members.Remove(m); bm.RemoveEntityForTest(m); } }
        float hpNear0 = near.hp, hpFar0 = far.hp, one = Mathf.Max(1f, atk.dmg);
        var list = new List<Entity>(); list.Add(atk);
        bm.OrderAttackUnits(list, near);
        float t = 0f; float firstHitDist = -1f; string firstHitTarget = "none"; float firstHitAt = -1f; float firstHitAmount = 0f;
        float firstHitFireDist = -1f;
        while (t < window)
        {
            t += Time.deltaTime; yield return null;
            if (firstHitDist < 0f && near.hp < hpNear0 - 0.01f)
            {
                firstHitDist = Vector3.Distance(Flat(atk.transform.position), Flat(near.transform.position));
                firstHitTarget = atk.target == null ? "null" : atk.target.kind + " team" + atk.target.team;
                if (bm.lastFireFrom == atk && bm.lastFireTarget == near) firstHitFireDist = bm.lastFireDist;
                firstHitAt = t; firstHitAmount = hpNear0 - near.hp;
            }
        }
        float dropped = hpNear0 - near.hp, farDropped = hpFar0 - far.hp;
        // WHAT THIS MEASURES, exactly: an archer ordered onto a target inside its range
        // lands damage on THAT target within the window (first hit recorded with the
        // attacker-target distance, target identity, time and amount at that moment),
        // and a second enemy far outside range takes zero damage in the same window.
        // PASS iff all three printed facts hold: inRangeDropped > 0, firstHitDist >= 0
        // and <= range + 1.0 (1m slack for movement during projectile flight), and
        // outOfRangeDropped == 0. No other condition is hidden in the verdict.
        bool hitLanded = dropped > 0f && firstHitDist >= 0f;
        bool firstHitInRange = firstHitDist >= 0f && firstHitDist <= atk.range + 1.0f;
        bool farQuiet = farDropped <= 0.01f;
        bool ok = hitLanded && firstHitInRange && farQuiet;
        Emit(sb, "TKCHK CHECK5 attack: " + (ok ? "PASS" : "FAIL")
            + " measures=in-range archer damages ordered target in window, out-of-range enemy takes zero"
            + " window=" + window + "s tick=frame range=" + atk.range.ToString("0.00")
            + " atkPos=" + atk.transform.position.ToString("0.0") + " nearPos=" + near.transform.position.ToString("0.0")
            + " farPos=" + far.transform.position.ToString("0.0")
            + " inRangeDropped=" + dropped.ToString("0.0")
            + " firstHitDistCentre=" + firstHitDist.ToString("0.00")
            + " firstHitDistSurface=" + (firstHitDist - near.radius).ToString("0.00")
            + " targetRadius=" + near.radius.ToString("0.00")
            + " launchDistCentre=" + firstHitFireDist.ToString("0.00")
            + " launchDistSurface=" + (firstHitFireDist - near.radius).ToString("0.00")
            + " damageDistCentre=" + firstHitDist.ToString("0.00")
            + " damageDistSurface=" + (firstHitDist - near.radius).ToString("0.00")
            + " firstHitTarget=" + firstHitTarget
            + " firstHitAt=" + firstHitAt.ToString("0.00") + "s firstHitAmount=" + firstHitAmount.ToString("0.0")
            + " outOfRangeDropped=" + farDropped.ToString("0.0") + " oneHit=" + one.ToString("0.0")
            + " passIff=inRangeDropped>0 && 0<=firstHitDistCentre<=range+1.0 && outOfRangeDropped==0"
            + " note=range test in game is SurfaceDistance=centre-targetRadius; firstHitDistCentre is measured at damage frame, after pending-hit delay rate*0.45 plus projectile flight, not at launch"
            + (hitLanded ? "" : " [NO DAMAGE LANDED ON ORDERED TARGET]")
            + (firstHitInRange ? "" : " [FIRST HIT OUTSIDE RANGE+1.0]")
            + (farQuiet ? "" : " [OUT-OF-RANGE ENEMY TOOK DAMAGE]"));
        RemoveTestUnit(bm, atk); RemoveTestUnit(bm, near); RemoveTestUnit(bm, far);
    }

    // ---- 6. nobody walks through the castle, and nobody ends in the river away from a bridge
    // TOLERANCE: 0.5 m outside the castle rectangle (half extents 17 x 15 at z = +-castleZ), and
    // the water test is |z| >= RiverHalf - 0.1, i.e. a unit may touch the bank but not be in the
    // channel. TIMEOUT: 25 s per order.
    // NOT COVERED: a unit shoved into the water by another unit's push-out, the bridge deck itself
    // and its rails, and flying units.
    static System.Collections.IEnumerator CheckPassability(BattleManager bm, StringBuilder sb)
    {
        const float timeout = 25f, rectTol = 0.5f, waterTol = 0.1f;
        float castleZ = BattleManager.BaseDist + 6f;          // the king's own expression: 46 + BaseShift
        int fail = 0, done = 0;
        var detail = new StringBuilder();

        // across the castle, from the river side to the back
        foreach (float side in new[] { -1f, 1f })
        {
            float z0 = side * (castleZ - 26f), z1 = side * (castleZ + 20f);
            var e = SpawnTestUnit(bm, new Vector3(0f, 0f, z0));
            if (e == null) break;
            bm.OrderUnitForTest(e, new Vector3(0f, 0f, z1));
            float t = 0f;
            while (t < timeout) { t += Time.deltaTime; yield return null; }
            var p = e.transform.position;
            bool inside = Mathf.Abs(p.x) < 17f - rectTol && Mathf.Abs(Mathf.Abs(p.z) - castleZ) < 15f - rectTol;
            done++;
            detail.Append(" [castle side=" + side.ToString("0") + " orderedTo=(0," + z1.ToString("0.0")
                + ") ended=" + p.ToString("0.0") + " insideRect=" + inside + "]");
            if (inside) fail++;
            RemoveTestUnit(bm, e);
        }

        // across the river at x = 0, away from both bridges at plus or minus 27
        foreach (float sx in new[] { -1f, 1f })
        {
            var e = SpawnTestUnit(bm, new Vector3(0f, 0f, -12f));
            if (e == null) break;
            bm.OrderUnitForTest(e, new Vector3(0f, 0f, 12f));
            float t = 0f;
            while (t < timeout) { t += Time.deltaTime; yield return null; }
            var p = e.transform.position;
            bool wet = Mathf.Abs(p.z) < BattleManager.RiverHalf - waterTol && Mathf.Abs(Mathf.Abs(p.x) - BattleManager.BridgeX) > 7f;
            done++;
            detail.Append(" [river orderedTo=(0,12.0) ended=" + p.ToString("0.0")
                + " riverHalf=" + BattleManager.RiverHalf.ToString("0.0") + " inChannel=" + wet + "]");
            if (wet) fail++;
            RemoveTestUnit(bm, e);
        }
        Emit(sb, "TKCHK CHECK6 passability: " + (done == 0 ? "NOT RUN" : fail == 0 ? "PASS" : "FAIL")
            + " orders=" + done + " failures=" + fail + " rectTol=" + rectTol + "m waterTol=" + waterTol + "m" + detail);
    }

    static Vector3 Flat(Vector3 p) { return new Vector3(p.x, 0f, p.z); }

    static Entity SpawnTestUnit(BattleManager bm, Vector3 at, int team = 0, string kind = "swordsman")
    {
        var def = UnitDef.Get(kind);
        var bat = bm.SpawnBattalion(team, def, 1, at, 1);
        if (bat == null) return null;
        foreach (var e in bm.entities)
            if (e != null && e.isUnit && e.battalionId == bat.id) return e;
        return null;
    }

    static void RemoveTestUnit(BattleManager bm, Entity e)
    {
        if (e == null) return;
        // SpawnBattalion(1) also creates the leader; remove the whole test battalion
        var gone = new List<Entity>();
        foreach (var x in bm.entities) if (x != null && x.battalionId == e.battalionId) gone.Add(x);
        foreach (var x in gone) { bm.entities.Remove(x); if (x.gameObject != null) Object.Destroy(x.gameObject); }
    }

    static bool IsInsideBase(Vector3 p, int team)
    {
        float z = team == 0 ? -BattleManager.BaseDist : BattleManager.BaseDist;
        return Mathf.Abs(p.x) < 30f && Mathf.Abs(p.z - z) < 26f;
    }

    // 2026-12-28: TerrainHeight (a collider ray) is gone on purpose. It answered nothing in the
    // built player - no terrain collider, unreadable mesh - so the survey silently measured
    // nothing for weeks and still passed. The reference is BattleManager.RawFileHeightAt now.

}
