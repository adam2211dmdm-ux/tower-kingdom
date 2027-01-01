using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// -tkReinforce (2026-01-01, Kesho via main 12:53/12:54 EET): proof for two things that are one
// piece of bookkeeping.
//  1. Reinforcement fills before it forms. A soldier leaves training every four seconds and goes
//     straight into the shortest same-kind battalion, ties to the nearest to the training
//     building. A new battalion forms only from the leftovers, and its army-panel count grows as
//     they land. The auto-buy that tops a battalion up on death stands down while an order of
//     that kind is in flight, so the trained soldiers are the reinforcement.
//  2. The cap counts battalions that exist now. A battalion wiped out entirely leaves the count,
//     frees its slot, keeps no pending replacement, and cannot be resurrected into an eleventh
//     object. A battalion whose leader still lives exists, holds its slot and draws reinforcement.
// Every line prints the numbers it decided on, including supply used, reserved and cap in the
// same frame as the delivery. Inert without its argument.
public class TKReinforce : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        bool on = false;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkReinforce") on = true;
        if (!on) return;
        var go = new GameObject("TKReinforce");
        DontDestroyOnLoad(go);
        go.AddComponent<TKReinforce>();
    }

    GameBootstrap g;
    int fails;
    int supViol, supFrames;

    void Check(string name, bool ok, string nums)
    {
        if (!ok) fails++;
        Debug.Log("[TKREINF] " + (ok ? "PASS " : "FAIL ") + name + " | " + nums);
    }
    string Sup(int team)
    {
        return "supplyUsed=" + g.battle.SupplyUsed(team) + " supplyReserved=" + g.battle.SupplyQueued(team)
             + " cap=" + g.battle.SupplyCap(team) + " battalions=" + g.battle.BattalionCount(team)
             + "/" + BattleManager.MaxBattalions;
    }
    // advance game time at an accelerated clock, checking the supply invariant on every frame
    IEnumerator Advance(float gameSeconds)
    {
        float t0 = g.battle.matchElapsed;
        while (g.battle.matchElapsed - t0 < gameSeconds && !g.battle.over)
        {
            float real = Mathf.Max(Time.deltaTime, 0.0001f);
            g.battle.speedMul = Mathf.Clamp(0.08f / real, 1f, 12f);
            g.battle.elixirC = 0f;              // the CPU never trains during this proof
            yield return null;
            supFrames++;
            if (g.battle.SupplyUsed(0) + g.battle.SupplyQueued(0) > g.battle.SupplyCap(0)) supViol++;
        }
        g.battle.speedMul = 1f;
    }
    void KillAll(Battalion b, bool keepLeader)
    {
        if (b == null) return;
        foreach (var m in new List<Entity>(b.members))
            if (m != null && m.Alive && !(keepLeader && m.isLeader)) g.battle.ForceKill(m);
    }

    IEnumerator Start()
    {
        for (int i = 0; i < 600 && g == null; i++) { g = GameBootstrap.Instance; yield return null; }
        if (g == null) { Debug.Log("[TKREINF] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        g.playerCiv = 0;
        g.StartBattle();
        for (int i = 0; i < 5; i++) yield return null;
        g.battle.fogOff = true;
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        if (g.Cam != null) g.Cam.enabled = false;
        float bs = BattleManager.BaseShift;
        var barracks = g.PlaceBuilding(0, "barracks", new Vector3(-27f, 0, -(21f + bs)));
        var farm = g.PlaceBuilding(0, "farm", new Vector3(-38f, 0, -(12f + bs)));
        if (barracks != null) barracks.constructT = 0f;
        if (farm != null) { farm.constructT = 0f; farm.buildingLevel = 1; }
        g.battle.running = true;
        g.battle.over = false;
        g.battle.elixirP = 1000000f;
        yield return null;
        var sword = UnitDef.Get("swordsman");
        Debug.Log("[TKREINF] SETUP barracks=" + (barracks != null ? "ok" : "NULL")
            + " farm=" + (farm != null ? "ok" : "NULL") + " swordCost=" + BattleManager.PerSoldierCost(sword)
            + " battalionCost=" + BattleManager.WholeBattalionCost(sword)
            + " soldierSeconds=" + BattleManager.PerSoldierTime(sword) + " " + Sup(0));
        if (barracks == null) { Debug.Log("[TKREINF] FATAL no barracks"); yield break; }

        // ---------- A. the cap counts battalions that exist now ----------
        var shells = new List<Battalion>();
        for (int i = 0; i < BattleManager.MaxBattalions; i++)
        {
            var b = g.battle.SpawnBattalion(0, sword, 1, barracks.Pos, 2);   // 2 soldiers + leader = 3 heads
            if (b != null) shells.Add(b);
        }
        yield return null;
        int capBefore = g.battle.BattalionCount(0);
        Debug.Log("[TKCAP] filled count=" + capBefore + "/" + BattleManager.MaxBattalions
            + " objects=" + g.battle.battalions.Count + " " + Sup(0));
        Check("cap reached with ten live battalions", capBefore == BattleManager.MaxBattalions,
            "count=" + capBefore + "/" + BattleManager.MaxBattalions + " " + Sup(0));

        var wiped = shells.Count > 0 ? shells[0] : null;
        int wipedMembers = wiped != null ? wiped.members.Count : 0;
        KillAll(wiped, false);
        yield return StartCoroutine(Advance(0.6f));
        int capAfterWipe = g.battle.BattalionCount(0);
        bool wipedGone = wiped != null && !g.battle.battalions.Contains(wiped);
        Debug.Log("[TKCAP] wiped bat=" + (wiped != null ? wiped.id : -1) + " members=" + wipedMembers
            + " countBefore=" + capBefore + " countAfter=" + capAfterWipe
            + " objectStillListed=" + (wiped != null && g.battle.battalions.Contains(wiped))
            + " pendingDropped=" + (wiped != null ? wiped.replacePending : -1) + " " + Sup(0));
        Check("a wiped battalion leaves the count, the list and its pending replacements",
            wiped != null && capAfterWipe == capBefore - 1 && wipedGone && wiped.replacePending == 0,
            "countBefore=" + capBefore + " countAfter=" + capAfterWipe
            + " stillListed=" + (wiped != null && g.battle.battalions.Contains(wiped))
            + " replacePending=" + (wiped != null ? wiped.replacePending : -1));

        g.battle.elixirP = 1000000f;
        bool accepted = g.battle.TryTrainCount(0, sword, 1, 1, barracks);
        Debug.Log("[TKCAP] orderIntoFreedSlot accepted=" + accepted + " " + Sup(0));
        Check("a new order is accepted into the freed slot", accepted, "accepted=" + accepted + " " + Sup(0));
        yield return StartCoroutine(Advance(6f));
        int capAfterTrain = g.battle.BattalionCount(0);
        Check("the trained soldier refilled the panel to ten", capAfterTrain == BattleManager.MaxBattalions,
            "count=" + capAfterTrain + "/" + BattleManager.MaxBattalions + " " + Sup(0));

        // a living leader with no soldiers: exists, holds its slot, and is the shortest
        var leaderOnly = shells.Count > 1 ? shells[1] : null;
        if (leaderOnly != null)
        {
            KillAll(leaderOnly, true);
            yield return StartCoroutine(Advance(0.6f));
            bool stillListed = g.battle.battalions.Contains(leaderOnly);
            var pick = g.battle.ShortestBattalion(0, sword, barracks.Pos);
            Debug.Log("[TKCAP] leaderOnly bat=" + leaderOnly.id + " alive=" + leaderOnly.AliveCount
                + "/" + leaderOnly.targetCount + " leader=" + (leaderOnly.leader != null)
                + " stillListed=" + stillListed + " count=" + g.battle.BattalionCount(0)
                + " shortestPick=" + (pick != null ? pick.id : -1) + " " + Sup(0));
            Check("a battalion with a living leader exists, holds its slot and draws reinforcement",
                stillListed && leaderOnly.AliveCount == 1 && pick != null && pick.id == leaderOnly.id,
                "alive=" + leaderOnly.AliveCount + " stillListed=" + stillListed
                + " shortestPick=" + (pick != null ? pick.id : -1) + " bat=" + leaderOnly.id);
        }

        // ---------- B. reinforcement fills before it forms ----------
        foreach (var b in new List<Battalion>(g.battle.battalions)) KillAll(b, false);
        yield return StartCoroutine(Advance(1f));
        Debug.Log("[TKREINF] cleared battalions=" + g.battle.BattalionCount(0) + " " + Sup(0));
        var b1 = g.battle.SpawnBattalion(0, sword, 1, barracks.Pos, 4);    // 4 soldiers + leader = 5
        var b2 = g.battle.SpawnBattalion(0, sword, -1, barracks.Pos, 9);   // 9 soldiers + leader = 10
        yield return null;
        int batsBeforeOrder = g.battle.BattalionCount(0);
        g.battle.elixirP = 1000000f;
        bool queued = g.battle.TryTrainCount(0, sword, 5, 1, barracks);
        Debug.Log("[TKREINF] order kind=swordsman count=5 queued=" + queued
            + " b1=" + (b1 != null ? b1.id + " alive=" + b1.AliveCount + "/" + b1.targetCount : "null")
            + " b2=" + (b2 != null ? b2.id + " alive=" + b2.AliveCount + "/" + b2.targetCount : "null")
            + " battalions=" + batsBeforeOrder + " " + Sup(0));
        // the same frame the order is in flight, three of b1's soldiers die
        int killed = 0;
        foreach (var m in new List<Entity>(b1.members)) if (m.Alive && !m.isLeader && killed < 3) { g.battle.ForceKill(m); killed++; }
        yield return null;
        int b1AfterKill = b1.AliveCount, pendingAfterKill = b1.replacePending;
        Debug.Log("[TKREINF] killed=" + killed + " b1 alive=" + b1AfterKill + "/" + b1.targetCount
            + " replacePending=" + pendingAfterKill + " orderInFlight=" + g.battle.OrderInFlight(0, "swordsman")
            + " " + Sup(0));
        yield return StartCoroutine(Advance(4.5f));
        int b1FirstArrival = b1.AliveCount;
        Debug.Log("[TKREINF] after one soldier b1 alive=" + b1FirstArrival + "/" + b1.targetCount
            + " replacePending=" + b1.replacePending + " battalions=" + g.battle.BattalionCount(0) + " " + Sup(0));
        Check("the first trained soldier landed in the short battalion, not in a new one",
            b1FirstArrival == b1AfterKill + 1 && g.battle.BattalionCount(0) == batsBeforeOrder,
            "b1Before=" + b1AfterKill + " b1After=" + b1FirstArrival
            + " battalionsBefore=" + batsBeforeOrder + " battalionsAfter=" + g.battle.BattalionCount(0));
        Check("the auto-buy stood down while the order was in flight",
            b1.replacePending == pendingAfterKill,
            "replacePendingBefore=" + pendingAfterKill + " after=" + b1.replacePending
            + " orderInFlight=" + g.battle.OrderInFlight(0, "swordsman"));
        yield return StartCoroutine(Advance(9f));
        Debug.Log("[TKREINF] after three soldiers b1 alive=" + b1.AliveCount + "/" + b1.targetCount
            + " b2 alive=" + b2.AliveCount + "/" + b2.targetCount
            + " battalions=" + g.battle.BattalionCount(0) + " " + Sup(0));
        Check("the short battalion is full again and nothing new was formed",
            b1.AliveCount == b1.targetCount && g.battle.BattalionCount(0) == batsBeforeOrder,
            "b1=" + b1.AliveCount + "/" + b1.targetCount
            + " battalionsBefore=" + batsBeforeOrder + " battalionsAfter=" + g.battle.BattalionCount(0));
        yield return StartCoroutine(Advance(14f));
        int batsAfterOrder = g.battle.BattalionCount(0);
        Battalion formed = null;
        foreach (var b in g.battle.battalions) if (b.team == 0 && b.id != b1.id && b.id != b2.id) formed = b;
        Debug.Log("[TKREINF] order done battalions=" + batsAfterOrder
            + " formed=" + (formed != null ? formed.id + " alive=" + formed.AliveCount + "/" + formed.targetCount : "none")
            + " b1=" + b1.AliveCount + "/" + b1.targetCount + " " + Sup(0));
        // The rule is "the leftovers form a new battalion with a leader", not "exactly three bodies".
        // The old check hard-coded 3 alive from an order size that no longer matches what the short
        // battalion absorbs, so it failed on 3+2=5 with nothing missing (run 53131182562: order 5,
        // b1 back to 5/5 having taken 3, formed battalion alive=2 with a leader). What has to hold is
        // that every delivered head is somewhere: the ones the short battalion absorbed plus the ones
        // the new battalion got. A head that goes missing makes this fail, which is the point.
        int absorbed = b1.AliveCount - b1AfterKill;
        int intoFormed = formed != null ? formed.AliveCount : 0;
        Check("the leftovers formed a new battalion with a leader, and every delivered head is accounted for",
            formed != null && formed.leader != null && batsAfterOrder == batsBeforeOrder + 1
            && absorbed + intoFormed == 5,
            "battalionsBefore=" + batsBeforeOrder + " after=" + batsAfterOrder
            + " formed=" + (formed != null ? "alive=" + formed.AliveCount + "/" + formed.targetCount
                + " leader=" + (formed.leader != null) : "none")
            + " absorbedByShort=" + absorbed + " intoFormed=" + intoFormed + " delivered=5");
        // a reinforcement is a real member: killable the moment it exists
        Entity newest = null;
        foreach (var m in b1.members) if (m != null && m.Alive && !m.isLeader) newest = m;
        int b1BeforeNewestKill = b1.AliveCount;
        if (newest != null) g.battle.ForceKill(newest);
        Check("a delivered soldier is a real, killable member",
            newest != null && b1.AliveCount == b1BeforeNewestKill - 1,
            "b1Before=" + b1BeforeNewestKill + " b1After=" + b1.AliveCount);

        // ---------- C. the auto-buy resumes once no order is in flight ----------
        int pendingC = b1.replacePending;
        int b1BeforeC = b1.AliveCount;
        yield return StartCoroutine(Advance(4f));
        Debug.Log("[TKREINF] AUTOBAY orderInFlight=" + g.battle.OrderInFlight(0, "swordsman")
            + " replacePending=" + pendingC + "->" + b1.replacePending
            + " b1 alive=" + b1BeforeC + "->" + b1.AliveCount + " " + Sup(0));
        Check("the auto-buy resumes when no order of that kind is in flight",
            b1.AliveCount > b1BeforeC, "b1Before=" + b1BeforeC + " b1After=" + b1.AliveCount
            + " replacePending=" + b1.replacePending);

        // ---------- D. a building that dies mid-order refunds what never arrived ----------
        var barracks2 = g.PlaceBuilding(0, "barracks", new Vector3(27f, 0, -(21f + bs)));
        if (barracks2 != null) barracks2.constructT = 0f;
        yield return null;
        if (barracks2 == null) { Check("second barracks for the refund test", false, "PlaceBuilding returned null"); }
        else
        {
            // The wallet has to have room for the refund, or the check measures the cap instead of the
            // payment. Run 53131182562: elixir was set to 1,000,000, which clamps to the 3,600 cap, the
            // refund of 72 had nowhere to land, and the check read 3600->3600 while the game's own line
            // said refund=72. A real balance is used here, low enough that the refund must show.
            g.battle.elixirP = 1000f;
            bool q2 = g.battle.TryTrainCount(0, sword, 6, 1, barracks2);
            yield return StartCoroutine(Advance(10f));
            int delivered = 0;
            foreach (var kv in g.battle.queues) if (kv.Key == barracks2)
                foreach (var o in kv.Value) delivered = o.delivered;
            int remaining = 6 - delivered;
            int expectRefund = BattleManager.PerSoldierCost(sword) * remaining;
            int aliveBefore = 0;
            foreach (var e in g.battle.entities) if (e.team == 0 && e.isUnit && e.Alive) aliveBefore++;
            float elixirBefore = g.battle.elixirP;
            g.battle.ForceKill(barracks2);
            yield return StartCoroutine(Advance(0.6f));
            float elixirAfter = g.battle.elixirP;
            int aliveAfter = 0;
            foreach (var e in g.battle.entities) if (e.team == 0 && e.isUnit && e.Alive) aliveAfter++;
            int queuedLeft = 0;
            foreach (var kv in g.battle.queues) if (kv.Key == barracks2) queuedLeft += kv.Value.Count;
            Debug.Log("[TKREFUND] queued=" + q2 + " delivered=" + delivered + "/6 remaining=" + remaining
                + " expectRefund=" + expectRefund + " elixir " + Mathf.RoundToInt(elixirBefore)
                + "->" + Mathf.RoundToInt(elixirAfter)
                + " delta=" + Mathf.RoundToInt(elixirAfter - elixirBefore)
                + " unitsAlive " + aliveBefore + "->" + aliveAfter + " queueLeft=" + queuedLeft);
            // passive income adds a little over the 0.6 s window, so the refund is a floor
            Check("a building that dies mid-order refunds the soldiers that never arrived",
                delivered > 0 && remaining > 0 && queuedLeft == 0
                && elixirAfter - elixirBefore >= expectRefund && aliveAfter == aliveBefore,
                "delivered=" + delivered + " remaining=" + remaining + " expectRefund=" + expectRefund
                + " delta=" + Mathf.RoundToInt(elixirAfter - elixirBefore)
                + " unitsAlive " + aliveBefore + "->" + aliveAfter);
        }

        Debug.Log("[TKREINF] RESULT fails=" + fails + " supplyViolFrames=" + supViol + "/" + supFrames
            + " " + Sup(0) + " " + Sup(1));
        Debug.Log("[TKREINF] DONE");
        Finish();
    }
    void Finish()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#else
        Application.Quit();
#endif
    }
}
