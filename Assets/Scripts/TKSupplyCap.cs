using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// -tkSupplyCap (2026-12-25, Instinct 186788 priority 1): supply-cap
// verification harness. Computes queued heads itself from battle.queues
// (order.count + leader) so the SAME binary measures before and after the
// fix: flood TryTrain at frozen time, drain the queues, then kill
// battalion members (replacePending) and flood again. Logs raw numbers
// only; inert without its arg. No APK, no phone test.
public class TKSupplyCap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        bool on = false;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkSupplyCap") on = true;
        if (!on) return;
        var go = new GameObject("TKSupplyCap");
        DontDestroyOnLoad(go);
        go.AddComponent<TKSupplyCap>();
    }
    static string F(float v) { return v.ToString("F3"); }

    int QueuedHeads(GameBootstrap g, int team)
    {
        int n = 0;
        foreach (var kv in g.battle.queues)
        {
            if (kv.Key == null || kv.Key.team != team || !kv.Key.Alive) continue;
            foreach (var o in kv.Value)
                n += o.ReservedHeads;   // 2026-01-01 12:54 EET: an order reserves only the heads that have not landed yet
        }
        return n;
    }
    int QueuedOrders(GameBootstrap g, int team)
    {
        int n = 0;
        foreach (var kv in g.battle.queues)
            if (kv.Key != null && kv.Key.team == team && kv.Key.Alive) n += kv.Value.Count;
        return n;
    }
    int PendingReplacements(GameBootstrap g, int team)
    {
        int n = 0;
        foreach (var b in g.battle.battalions) if (b.team == team) n += b.replacePending;
        return n;
    }
    string Census(GameBootstrap g, int team)
    {
        int alive = g.battle.SupplyUsed(team), q = QueuedHeads(g, team);
        return "team" + team + " alive=" + alive + " queuedHeads=" + q
            + " queuedOrders=" + QueuedOrders(g, team)
            + " committed=" + (alive + q) + " cap=" + g.battle.SupplyCap(team)
            + " pendingRepl=" + PendingReplacements(g, team)
            + " battalions=" + g.battle.BattalionCount(team);
    }

    int floodOk, floodRefused, floodMaxCommitted;
    // frozen-time flood: speedMul=0 so nothing spawns while queueing
    void Flood(GameBootstrap g, string tag, int rounds)
    {
        g.battle.running = true;
        g.battle.speedMul = 0f;
        g.battle.elixirP = 1000000f;
        g.battle.elixirC = 0f;
        int ok = 0, refused = 0, maxCommitted = 0;
        for (int r = 1; r <= rounds; r++)
        {
            foreach (var d in UnitDef.DefsFor(g.playerCiv))
            {
                if (g.battle.TryTrain(0, d)) ok++; else refused++;
                int committed = g.battle.SupplyUsed(0) + QueuedHeads(g, 0);
                if (committed > maxCommitted) maxCommitted = committed;
            }
            Debug.Log("[SUP]|" + tag + "-FLOOD|round=" + r + " ok=" + ok
                + " refused=" + refused + " " + Census(g, 0));
        }
        // partial-headroom probe: one soldier (+leader = 2 heads)
        int headroom = g.battle.SupplyCap(0) - (g.battle.SupplyUsed(0) + QueuedHeads(g, 0));
        bool single = g.battle.TryTrainCount(0, UnitDef.DefsFor(g.playerCiv)[0], 1, 1);
        Debug.Log("[SUP]|" + tag + "-SINGLE|headroomBefore=" + headroom
            + " tryTrainCount1=" + single + " " + Census(g, 0));
        floodOk = ok; floodRefused = refused; floodMaxCommitted = maxCommitted;
    }

    int drainMaxAlive, drainMaxCommitted, drainViolFrames, drainFrames;
    IEnumerator Drain(GameBootstrap g, string tag, float capSeconds, bool untilQueuesEmpty)
    {
        drainMaxAlive = 0; drainMaxCommitted = 0; drainViolFrames = 0; drainFrames = 0;
        float t0 = g.battle.matchElapsed, nextLog = 0f;
        g.battle.running = true;
        while (g.battle.matchElapsed - t0 < capSeconds && !g.battle.over)
        {
            float real = Mathf.Max(Time.deltaTime, 0.0001f);
            g.battle.speedMul = Mathf.Clamp(0.10f / real, 1f, 12f);
            g.battle.elixirC = 0f;
            g.battle.meals[0] = 1000000f; g.battle.meals[1] = 1000000f;
            yield return null;
            drainFrames++;
            int alive = g.battle.SupplyUsed(0), committed = alive + QueuedHeads(g, 0);
            if (alive > drainMaxAlive) drainMaxAlive = alive;
            if (committed > drainMaxCommitted) drainMaxCommitted = committed;
            if (committed > g.battle.SupplyCap(0)) drainViolFrames++;
            float t = g.battle.matchElapsed - t0;
            if (t >= nextLog)
            {
                nextLog += 10f;
                Debug.Log("[SUP]|" + tag + "-DRAIN|t=" + F(t) + " " + Census(g, 0)
                    + " maxAlive=" + drainMaxAlive + " maxCommitted=" + drainMaxCommitted
                    + " violFrames=" + drainViolFrames + "/" + drainFrames);
            }
            if (untilQueuesEmpty && QueuedOrders(g, 0) == 0 && t > 1f) break;
        }
        Debug.Log("[SUP]|" + tag + "-DRAIN-RESULT|gameSeconds=" + F(g.battle.matchElapsed - t0)
            + " " + Census(g, 0) + " maxAlive=" + drainMaxAlive
            + " maxCommitted=" + drainMaxCommitted
            + " violFrames=" + drainViolFrames + "/" + drainFrames
            + " over=" + g.battle.over);
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[SUP] FATAL no GameBootstrap"); Finish(); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        Debug.Log("[SUP] BEGIN");
        game.playerCiv = 0;
        game.StartBattle();
        game.battle.running = false;
        for (int i = 0; i < 5; i++) yield return null;
        game.battle.running = false;
        game.battle.fogOff = true;
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        if (game.Cam != null) game.Cam.enabled = false;
        // training buildings + farm at the TKStalemate match-plan spots
        // (team0, s=-1): cap 100 + 40 farm = 140, as in the stalemate run
        float bs = BattleManager.BaseShift;
        var plan = new List<System.Tuple<string, float, float>> {
            System.Tuple.Create("barracks", -27f, 21f + bs),
            System.Tuple.Create("archery", -10f, 21f + bs),
            System.Tuple.Create("forge", 41f, 36f + bs),
            System.Tuple.Create("knighthall", 11f, 21f + bs),
            System.Tuple.Create("farm", -38f, 12f + bs),
        };
        int placed = 0;
        foreach (var step in plan)
        {
            var e = game.PlaceBuilding(0, step.Item1, new Vector3(step.Item2, 0, -step.Item3));
            if (e != null) { e.constructT = 0; placed++; }
        }
        yield return null;
        Debug.Log("[SUP]|SETUP|placed=" + placed + "/" + plan.Count + " "
            + Census(game, 0) + " | " + Census(game, 1)
            + " castleTier0=" + game.battle.castleTier[0]);

        Flood(game, "A", 30);
        int aOk = floodOk, aRefused = floodRefused, aMaxCommitted = floodMaxCommitted;
        yield return StartCoroutine(Drain(game, "A", 300f, true));
        int aDrainMaxAlive = drainMaxAlive, aDrainMaxCommitted = drainMaxCommitted;
        int aViol = drainViolFrames;

        // replacement gate: kill 8 members of the biggest player battalion,
        // flood the cap full again, then watch replacements vs the cap
        Battalion big = null;
        foreach (var b in game.battle.battalions)
            if (b.team == 0 && (big == null || b.AliveCount > big.AliveCount)) big = b;
        int bViol = -1, bDrainMaxCommitted = -1;
        if (big != null && big.AliveCount >= 10)
        {
            var victims = new List<Entity>();
            foreach (var m in big.members)
                if (m != null && m.Alive && !m.isLeader && victims.Count < 8) victims.Add(m);
            foreach (var v in victims) game.battle.ForceKill(v);
            Debug.Log("[SUP]|B-KILL|killed=" + victims.Count + " battalionAlive=" + big.AliveCount
                + "/" + big.targetCount + " " + Census(game, 0));
            Flood(game, "B", 10);
            yield return StartCoroutine(Drain(game, "B", 60f, false));
            bViol = drainViolFrames; bDrainMaxCommitted = drainMaxCommitted;
            Debug.Log("[SUP]|B-RESULT|battalionAlive=" + big.AliveCount + "/" + big.targetCount
                + " " + Census(game, 0));
        }
        else Debug.Log("[SUP]|B-SKIP|no player battalion >=10 (big="
            + (big == null ? "null" : "" + big.AliveCount) + ")");

        Debug.Log("[SUP]|RESULT|floodA ok=" + aOk + " refused=" + aRefused
            + " maxCommitted=" + aMaxCommitted
            + " drainA maxAlive=" + aDrainMaxAlive + " maxCommitted=" + aDrainMaxCommitted
            + " violFrames=" + aViol
            + " drainB maxCommitted=" + bDrainMaxCommitted + " violFrames=" + bViol
            + " cap0=" + game.battle.SupplyCap(0) + " " + Census(game, 0));
        Debug.Log("[SUP] DONE");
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
