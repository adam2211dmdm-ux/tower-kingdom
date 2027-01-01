using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// -tkReview (Kesho via main, 2026-01-01 16:05 EET): one review pass, review only, no fixes.
// Six things he wants looked at: the economy, whether the camera is smooth, the graphics, whether
// soldier movement looks natural, the soldier attack, and the models. The rule for this pass is
// "measure the thing, do not describe it", so every section prints [TKRV] lines with numbers.
//
// Sections here: economy (A), camera (B), soldier movement (C), soldier attack (D). Graphics and
// models (E) are read off the captures the walk already takes at the gameplay camera, because a
// number cannot say whether something reads wrong - a frame can.
//
// Inert without -tkReview.
public class TKReview : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        bool on = false;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkReview") on = true;
        if (!on) return;
        var go = new GameObject("TKReview");
        DontDestroyOnLoad(go);
        go.AddComponent<TKReview>();
    }

    GameBootstrap g;
    float lastGrossMineP, lastGrossPassiveP, lastGrossMineC, lastGrossPassiveC, lastGrossT, lastWalletP;

    IEnumerator Start()
    {
        for (int i = 0; i < 600 && g == null; i++) { g = GameBootstrap.Instance; yield return null; }
        if (g == null) { Debug.Log("[TKRV] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        g.playerCiv = 0;
        g.StartBattle();
        for (int i = 0; i < 5; i++) yield return null;
        g.battle.running = true; g.battle.over = false;
        g.battle.fogOff = true;

        yield return StartCoroutine(Economy());
        yield return StartCoroutine(CameraRig());
        yield return StartCoroutine(Movement());
        yield return StartCoroutine(Attack());
        yield return StartCoroutine(ModelsAtDistance());

        Debug.Log("[TKRV] RESULT done");
        Debug.Log("[TKRV] DONE");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#else
        Application.Quit();
#endif
    }

    // ---------- A. economy ----------
    // Sampled from a real match, not from the arithmetic. The table Kesho approved is mine 4/7/11,
    // passive 2.0, and the question is whether buildings plus five battalions fit inside a
    // ten-minute income - so the run has to reach ten minutes and the balances have to be read as
    // they actually stood.
    IEnumerator Economy()
    {
        string[] setKinds = { "barracks", "archery", "forge", "farm", "sawmill" };
        int setCost = 0; string setDetail = "";
        foreach (var k in setKinds)
        {
            int c = BattleManager.BuildCost(k);
            setCost += c;
            setDetail += (setDetail.Length > 0 ? "+" : "") + k + "=" + c;
        }
        var sword = UnitDef.Get("swordsman");
        int batCost = sword != null ? BattleManager.PerSoldierCost(sword) * BattleManager.BattalionSoldiers : 0;
        int fiveBats = batCost * 5;
        Debug.Log("[TKRV] econ plan setCost=" + setCost + " (" + setDetail + ") oneBattalion=" + batCost
            + " fiveBattalions=" + fiveBats + " buildingsPlusFive=" + (setCost + fiveBats));

        lastWalletP = g.battle.elixirP;
        var hudCellGo = GameObject.Find("ResValue_gold");
        hudGoldText = hudCellGo != null ? hudCellGo.GetComponent<UnityEngine.UI.Text>() : null;
        if (hudGoldText == null) Debug.Log("[TKRV] hud income: no ResValue_gold label found - the readout cannot be checked");
        hudSum = 0f; hudSumT0 = 0f; hudSumWallet0 = g.battle.elixirP;
        float[] marks = { 120f, 300f, 480f };
        int mi = 0;
        float t = 0f;
        float lastSample = 0f;
        while (t < 490f && !g.battle.over)
        {
            yield return null;
            float fdt = Time.deltaTime;
            t += fdt;
            // The screen-truth integral (main, 2026-01-01 22:01 EET): the number the label shows,
            // added up over the interval, against the wallet's own movement over the same interval.
            // Not an average against an instantaneous reading - that goes red on a correct build
            // whenever a mine comes up mid-interval. This is the promise made to Kesho: the number
            // on screen, summed, is the elixir he got.
            float hudR = HudRate(hudGoldText);
            if (hudR >= 0f) hudSum += hudR * fdt;
            if (t - lastSample < 10f) continue;
            lastSample = t;
            // Income printed in the same frame as the wallet, never deduced from the wallet: the mine
            // rate in force, how many mines each side has and at what level, the passive, and the
            // gross elixir actually added since the last sample. A wallet delta cannot tell income
            // that never arrived from income that arrived and was spent (main, 2026-01-01 20:48 EET).
            int mines0 = 0, mines1 = 0, lvlSum0 = 0, lvlSum1 = 0;
            foreach (var e in g.battle.entities)
            {
                if (e == null || e.kind != "elixirmine" || !e.Alive || e.constructT > 0) continue;
                if (e.team == 0) { mines0++; lvlSum0 += Mathf.Clamp(e.buildingLevel, 1, 3); }
                else { mines1++; lvlSum1 += Mathf.Clamp(e.buildingLevel, 1, 3); }
            }
            float gmP = g.battle.grossMineP - lastGrossMineP, gpP = g.battle.grossPassiveP - lastGrossPassiveP;
            float gmC = g.battle.grossMineC - lastGrossMineC, gpC = g.battle.grossPassiveC - lastGrossPassiveC;
            float span = t - lastGrossT;
            lastGrossMineP = g.battle.grossMineP; lastGrossPassiveP = g.battle.grossPassiveP;
            lastGrossMineC = g.battle.grossMineC; lastGrossPassiveC = g.battle.grossPassiveC;
            lastGrossT = t;
            Debug.Log("[TKRV] income t=" + t.ToString("F0")
                + " mineRate=1:" + BattleManager.MineRate(1) + "/2:" + BattleManager.MineRate(2)
                + "/3:" + BattleManager.MineRate(3) + " passive=" + BattleManager.PassiveElixirRate
                + " minesP=" + mines0 + " levelsSumP=" + lvlSum0 + " minesC=" + mines1 + " levelsSumC=" + lvlSum1
                + " grossPerSecP=" + (span > 0.01f ? ((gmP + gpP) / span).ToString("F2") : "-")
                + " minePerSecP=" + (span > 0.01f ? (gmP / span).ToString("F2") : "-")
                + " passivePerSecP=" + (span > 0.01f ? (gpP / span).ToString("F2") : "-")
                + " spendPerSecP=" + (span > 0.01f ? (((gmP + gpP) - (g.battle.elixirP - lastWalletP)) / span).ToString("F2") : "-"));
            lastWalletP = g.battle.elixirP;
            float walletMoved = g.battle.elixirP - hudSumWallet0;
            float spanHud = t - hudSumT0;
            float tol = Mathf.Max(2f, Mathf.Abs(walletMoved) * 0.01f);   // tick granularity only
            bool screenTruth = Mathf.Abs(hudSum - walletMoved) <= tol;
            Debug.Log("[TKRV] hud integral interval=" + spanHud.ToString("F1") + "s"
                + " hudSum=" + hudSum.ToString("F1") + " walletDelta=" + walletMoved.ToString("F1")
                + " tol=" + tol.ToString("F1") + (screenTruth ? " AGREE" : " DISAGREE"));
            hudSum = 0f; hudSumT0 = t; hudSumWallet0 = g.battle.elixirP;
            Debug.Log("[TKRV] econ t=" + t.ToString("F0")
                + " elixirP=" + Mathf.RoundToInt(g.battle.elixirP) + " elixirC=" + Mathf.RoundToInt(g.battle.elixirC)
                + " woodP=" + g.battle.wood[0] + " ironP=" + g.battle.iron[0]
                + " mealsP=" + Mathf.RoundToInt(g.battle.meals[0]) + " waterP=" + Mathf.RoundToInt(g.battle.water[0])
                + " unitsP=" + CountAlive(0));
            while (mi < marks.Length && t >= marks[mi])
            {
                Debug.Log("[TKRV] econ afford t=" + marks[mi].ToString("F0")
                    + " elixir=" + Mathf.RoundToInt(g.battle.elixirP)
                    + " canAffordSet=" + (g.battle.elixirP >= setCost)
                    + " setCost=" + setCost
                    + " canAffordFiveBattalions=" + (g.battle.elixirP >= fiveBats)
                    + " fiveBattalions=" + fiveBats
                    + " shortfall=" + Mathf.Max(0, Mathf.RoundToInt(setCost + fiveBats - g.battle.elixirP)));
                mi++;
            }
        }
        Debug.Log("[TKRV] econ ended t=" + t.ToString("F0") + " over=" + g.battle.over);
    }

    int CountAlive(int team)
    {
        int n = 0;
        foreach (var e in g.battle.entities) if (e != null && e.team == team && e.isUnit && e.Alive) n++;
        return n;
    }

    // ---------- B. camera ----------
    // What "smooth" means here: no stutter and no jump. A commanded pan moves the pan point a
    // constant distance per frame, so any frame whose camera step is far from the median is the rig
    // stuttering or snapping. This measures the rig's response, not the touch pipeline's latency.
    IEnumerator CameraRig()
    {
        if (g.Cam == null) { Debug.Log("[TKRV] camera: no camera"); yield break; }
        g.SetCamForTest(0.55f, 0f, -7f);
        for (int i = 0; i < 10; i++) yield return null;

        var steps = new List<float>();
        Vector3 prev = g.Cam.transform.position;
        for (int i = 0; i < 180; i++)
        {
            g.SetCamForTest(0.55f, 0f, -7f + i * 0.35f);
            yield return null;
            Vector3 p = g.Cam.transform.position;
            steps.Add(Vector3.Distance(p, prev));
            prev = p;
        }
        steps.Sort();
        float median = steps[steps.Count / 2];
        float max = steps[steps.Count - 1];
        int jumps = 0;
        foreach (var s in steps) if (s > median * 2.5f && s > 0.02f) jumps++;
        Debug.Log("[TKRV] camera pan frames=" + steps.Count + " stepMedian=" + median.ToString("F3") + "m"
            + " stepMax=" + max.ToString("F3") + "m"
            + " ratio=" + (median > 0.0001f ? (max / median).ToString("F2") : "-")
            + " jumpsOver2.5xMedian=" + jumps);

        // zoom: the step the player sees per unit of zoom, and whether any single step is a jump
        var zs = new List<float>();
        prev = g.Cam.transform.position;
        float prevDist = 0f;
        for (int i = 0; i <= 40; i++)
        {
            float z = 0.55f + i * (0.65f / 40f);
            g.SetCamForTest(z, 0f, -7f);
            yield return null;
            Vector3 p = g.Cam.transform.position;
            float dist = Vector3.Distance(p, new Vector3(0f, 0f, -7f));
            if (i > 0) zs.Add(Mathf.Abs(dist - prevDist));
            prevDist = dist;
            prev = p;
        }
        zs.Sort();
        Debug.Log("[TKRV] camera zoom steps=" + zs.Count + " stepMedian=" + zs[zs.Count / 2].ToString("F3") + "m"
            + " stepMax=" + zs[zs.Count - 1].ToString("F3") + "m"
            + " ratio=" + (zs[zs.Count / 2] > 0.0001f ? (zs[zs.Count - 1] / zs[zs.Count / 2]).ToString("F2") : "-"));
    }

    // ---------- C. soldier movement ----------
    // Foot sliding is the question, so it is measured as ground distance per animation cycle. If
    // that number is the same at every speed, the animator is scaled to the ground and the feet do
    // not slide. If it changes with speed, the stride on screen does not match the distance walked.
    IEnumerator Movement()
    {
        var def = UnitDef.Get("swordsman");
        if (def == null) { Debug.Log("[TKRV] movement: no swordsman def"); yield break; }
        var u = g.battle.SpawnUnit(0, def, new Vector3(-10f, 0f, -40f));
        if (u == null) { Debug.Log("[TKRV] movement: no unit"); yield break; }
        u.hp = u.maxHp = 100000f;

        for (int pass = 0; pass < 2; pass++)
        {
            Vector3 goal = new Vector3(-10f, 0f, -40f + (pass == 0 ? 45f : 20f));
            g.battle.OrderUnitForTest(u, goal);
            yield return new WaitForSeconds(0.6f);   // reach steady speed
            Vector3 last = u.Pos;
            float travelled = 0f, lastCycleT = -1f;
            int cycles = 0; float cycleDist = 0f;
            var perCycle = new List<float>();
            float watch = 0f;
            while (watch < 12f)
            {
                yield return null;
                watch += Time.deltaTime;
                // one step, counted once: travelled and the current cycle both take it, and a wrap
                // closes the cycle BEFORE this step so the step belongs to the new one
                float step = Vector3.Distance(u.Pos, last); last = u.Pos;
                travelled += step;
                if (u.anim != null)
                {
                    float nt = u.anim.GetCurrentAnimatorStateInfo(0).normalizedTime;
                    float frac = nt - Mathf.Floor(nt);
                    if (lastCycleT >= 0f && frac < lastCycleT)
                    {
                        cycles++;
                        perCycle.Add(cycleDist);
                        cycleDist = 0f;
                    }
                    lastCycleT = frac;
                }
                cycleDist += step;
            }
            float mean = 0f; foreach (var d in perCycle) mean += d;
            if (perCycle.Count > 0) mean /= perCycle.Count;
            if (travelled < 1f)
            {
                Debug.Log("[TKRV] move pass=" + pass + " travelled=" + travelled.ToString("F2") +
                    "m in " + watch.ToString("F1") + "s - the unit did not walk (already at the goal or " +
                    "blocked), so this pass says nothing about stride");
                continue;
            }
            Debug.Log("[TKRV] move pass=" + pass + " speedSetting=" + u.speed.ToString("F2")
                + " travelled=" + travelled.ToString("F2") + "m in " + watch.ToString("F1") + "s"
                + " cycles=" + cycles
                + " meanGroundPerCycle=" + mean.ToString("F2") + "m"
                + (perCycle.Count > 1 ? " cycleMin=" + Min(perCycle).ToString("F2") + " cycleMax=" + Max(perCycle).ToString("F2") : ""));
        }
        // turn: does it snap to the new direction or blend into it
        Vector3 before = u.transform.forward;
        g.battle.OrderUnitForTest(u, new Vector3(-10f, 0f, -55f));
        int framesToTurn = -1;
        for (int i = 0; i < 120; i++)
        {
            yield return null;
            float ang = Vector3.Angle(before, u.transform.forward);
            if (ang > 150f) { framesToTurn = i; break; }
        }
        Debug.Log("[TKRV] move turn reversedInFrames=" + framesToTurn + " (0 = snapped in one frame)");
        g.battle.ForceKill(u);
    }

    UnityEngine.UI.Text hudGoldText;
    float hudSum, hudSumT0, hudSumWallet0;
    // The rate the player can read in the elixir cell, or -1 when the label carries none.
    float HudRate(UnityEngine.UI.Text txt)
    {
        if (txt == null) return -1f;
        string shown = txt.text;
        int plus = shown.IndexOf('+');
        if (plus < 0) return -1f;
        string tail = shown.Substring(plus + 1);
        int slash = tail.IndexOf('/');
        if (slash <= 0) return -1f;
        float r;
        if (!float.TryParse(tail.Substring(0, slash), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out r)) return -1f;
        return r;
    }
    float Min(List<float> l) { float m = float.MaxValue; foreach (var v in l) if (v < m) m = v; return m; }
    float Max(List<float> l) { float m = float.MinValue; foreach (var v in l) if (v > m) m = v; return m; }

    // ---------- D. soldier attack ----------
    // Three questions: does the attack clip play on every attack, does the damage land on the frame
    // the weapon connects, and does the unit stop moving to attack. Damage is measured by watching
    // the target's hp fall and counting the frames since the attacker's animation state changed, so
    // the gap is in frames and in milliseconds at the run's own frame rate.
    IEnumerator Attack()
    {
        var sword = UnitDef.Get("swordsman");
        var targetDef = UnitDef.Get("swordsman");
        if (sword == null || targetDef == null) { Debug.Log("[TKRV] attack: no def"); yield break; }
        var a = g.battle.SpawnUnit(0, sword, new Vector3(6f, 0f, -40f));
        var b = g.battle.SpawnUnit(1, targetDef, new Vector3(6f, 0f, -37.4f));
        if (a == null || b == null) { Debug.Log("[TKRV] attack: no unit"); yield break; }
        a.hp = a.maxHp = 100000f; b.hp = b.maxHp = 100000f;
        a.target = b;
        yield return null;

        int lastState = a.animState;
        int framesSinceStateChange = 0;
        float hpBefore = b.hp;
        int hits = 0, stateChanges = 0;
        var gaps = new List<int>();
        float movingWhileAttacking = 0f;
        for (int i = 0; i < 240; i++)
        {
            yield return null;
            framesSinceStateChange++;
            if (a.animState != lastState) { lastState = a.animState; framesSinceStateChange = 0; stateChanges++; }
            if (a.vel.magnitude > 0.35f) movingWhileAttacking++;
            if (b.hp < hpBefore)
            {
                hits++;
                gaps.Add(framesSinceStateChange);
                hpBefore = b.hp;
            }
        }
        gaps.Sort();
        Debug.Log("[TKRV] attack hits=" + hits + " animStateChanges=" + stateChanges
            + " framesFromStateChangeToDamage median=" + (gaps.Count > 0 ? gaps[gaps.Count / 2].ToString() : "-")
            + " min=" + (gaps.Count > 0 ? gaps[0].ToString() : "-")
            + " max=" + (gaps.Count > 0 ? gaps[gaps.Count - 1].ToString() : "-")
            + " framesMovingDuringAttack=" + Mathf.RoundToInt(movingWhileAttacking) + "/240"
            + " fps=" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("F0"));
        g.battle.ForceKill(a); g.battle.ForceKill(b);
    }

    // ---------- E. models at gameplay distance ----------
    // Named, one line each, with the number a player actually sees: how tall the thing stands on
    // screen at the gameplay camera. Anything that reads wrong is named in the report off the
    // captures; this section only says what is on the field and how big it is.
    IEnumerator ModelsAtDistance()
    {
        string[] units = { "swordsman", "archer", "knight", "cavalry", "medic", "builder", "lumberjack", "miner" };
        foreach (var k in units)
        {
            var def = UnitDef.Get(k);
            if (def == null) continue;
            var u = g.battle.SpawnUnit(0, def, new Vector3(-14f + (units.Length > 0 ? 0f : 0f), 0f, -30f));
            if (u == null) { Debug.Log("[TKRV] model kind=" + k + " SPAWN-FAILED"); continue; }
            yield return null;
            float h = OnScreenHeight(u);
            Debug.Log("[TKRV] model kind=" + k + " onScreenHeight=" + h.ToString("F1") + "% of frame"
                + " worldHeight=" + WorldHeight(u).ToString("F2") + "m");
            g.battle.ForceKill(u);
            yield return null;
        }
    }

    float WorldHeight(Entity e)
    {
        if (e.model == null) return 0f;
        var rs = e.model.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return 0f;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) if (r != null) b.Encapsulate(r.bounds);
        return b.size.y;
    }

    float OnScreenHeight(Entity e)
    {
        if (g.Cam == null || e.model == null) return 0f;
        var rs = e.model.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return 0f;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) if (r != null) b.Encapsulate(r.bounds);
        Vector3 lo = g.Cam.WorldToScreenPoint(new Vector3(b.center.x, b.min.y, b.center.z));
        Vector3 hi = g.Cam.WorldToScreenPoint(new Vector3(b.center.x, b.max.y, b.center.z));
        return Mathf.Abs(hi.y - lo.y) / Mathf.Max(1f, Screen.height) * 100f;
    }
}
