using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// -tkMatchL3 (2026-12-25, Instinct 187041-187043+187049): ONE real full
// match at CPU level 3 after patches 165+166+167+169, to capture the 169
// log lines ([TKPLAN]/[TKLINES]/[TKMATCH]) and answer: does it finish, in
// how many minutes. Harness only; no game code touched; inert without arg.
//
// Setup is the real entry path: trophies forced to 1250 by reflection
// (harness only) so StartBattle itself derives cpuLevel=1+1250/600=3,
// campaignStage=-1, playerCiv=0, matchMinutes from prefs (30 unless
// shortMode). Nothing is pre-placed: both sides start castle+workers and
// the CPU builds its own plan through UpdateAi untouched.
// Player side is a harness opponent so the match is a match, not a
// corpse. POLICY armyFirstTrain (2026-12-25, replaces boundedTrain after
// Instinct 187057: the old gate elixirP>=nextPlanCost+200 plus a 4,500-
// gold mirror plan left the player with 2 catapults and no attack in
// 1,800 s). Costs read from Battle.cs: player start gold 1,500, trickle
// 1.2/s; BuildCost barracks/archery/hunterhut/sawmill/forge/knighthall
// 300, elixirstore/elixirmine 350, farm 200, archertower 450 (13-step plan
// 4,500); PerSoldierCost swordsman 40 / archer 50 / catapult 280, whole
// 30-soldier battalions 1,200 / 1,500. So: (1) core unlocks only -
// barracks+archery (600); (2) army first, no other build spending until
// both batches are queued - 15 swordsmen via TryTrainCount (600, 16
// heads with leader) then 15 archers (750, 16 heads) = 32 combat heads;
// on trickle alone the archer batch is affordable at ~t=375 and the
// first attack order lands ~t=400, well before t=900; (3) then strict
// alternation, one plan build step (hunterhut, elixirmine, elixirstore,
// farm, sawmill, forge, knighthall, archertower x4 - same south-bank
// positions, archertoweres last) then one 200-gold reinforcement batch
// (5 swordsmen / 4 archers, catapult 280 once forge exists) while
// combat+queued < 48. Attack order for every player battalion on the
// CPU king every 20 s once 24+ player combat units are alive (first
// push is the full 32). Real BuildCost/CanBuildAt/TryTrainCount
// deduction throughout, no gold top-up. Player policy is harness
// invention, stated in the report; every CPU number is the game's own.
// Acceleration: adaptive speedMul so the sim step stays ~0.10 game-s
// (same bounded-step method as TKStalemate MATCH, cap 12). Cap 1800
// game-s (30 min) + 2400 real-s guard. No APK, sends nothing.
public class TKMatchL3 : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
        {
            if (a != "-tkMatchL3") continue;
            var go = new GameObject("TKMatchL3");
            DontDestroyOnLoad(go);
            go.AddComponent<TKMatchL3>();
            return;
        }
    }
    static string F(float v) { return v.ToString("F1"); }
    static bool IsCombat(Entity e)
    {
        if (!e.isUnit) return false;
        switch (e.kind)
        {
            case "hunter": case "fisherman": case "cook": case "medic":
            case "lumberjack": case "miner": case "deer": case "goldendeer":
            case "spy": case "ship": case "worker":
                return false;
            default: return true;
        }
    }
    Entity King(GameBootstrap g, int team)
    {
        foreach (var e in g.battle.entities)
            if (e.kind == "king" && e.team == team) return e;
        return null;
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[L3] FATAL no GameBootstrap"); Finish(); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;

        var tField = typeof(GameBootstrap).GetField("trophies",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var cField = typeof(GameBootstrap).GetField("campaignStage",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (tField != null) tField.SetValue(game, 1250);
        if (cField != null) cField.SetValue(game, -1);
        game.playerCiv = 0;
        game.StartBattle();
        var b = game.battle;
        b.fogOff = true;
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        if (game.Cam != null) game.Cam.enabled = false;
        var k0 = King(game, 0); var k1 = King(game, 1);
        Debug.Log("[L3] BEGIN cpuLevel=" + b.cpuLevel + " matchMinutes=" + b.matchMinutes
            + " elixirP=" + F(b.elixirP) + " elixirC=" + F(b.elixirC)
            + " entities=" + b.entities.Count
            + " king0hp=" + F(k0.hp) + "/" + F(k0.maxHp)
            + " king1hp=" + F(k1.hp) + "/" + F(k1.maxHp)
            + " playerPolicy=armyFirstTrain(core600+15swords600+15archers750=32heads,attack20s@24+,thenAlternateBuildTrain) capGameS=1800");

        float bs = BattleManager.BaseShift;
        // armyFirstTrain order: core unlocks, economy, forge/knighthall,
        // archertoweres last (4x450 was what starved the old policy).
        var plan = new List<System.Tuple<string, Vector3>> {
            System.Tuple.Create("barracks",   new Vector3(-27f, 0, -(21f + bs))),
            System.Tuple.Create("archery",    new Vector3(-10f, 0, -(21f + bs))),
            System.Tuple.Create("hunterhut",  new Vector3( 39f, 0, -(51f + bs))),
            System.Tuple.Create("elixirmine",   new Vector3(-41f, 0, -(65f + bs))),
            System.Tuple.Create("elixirstore",  new Vector3(-41f, 0, -(51f + bs))),
            System.Tuple.Create("farm",       new Vector3(-38f, 0, -(12f + bs))),
            System.Tuple.Create("sawmill",    new Vector3(-41f, 0, -(36f + bs))),
            System.Tuple.Create("forge",      new Vector3( 41f, 0, -(36f + bs))),
            System.Tuple.Create("knighthall", new Vector3( 11f, 0, -(21f + bs))),
            System.Tuple.Create("archertower",   new Vector3(-25f, 0, -(31f + bs))),
            System.Tuple.Create("archertower",   new Vector3( 25f, 0, -(31f + bs))),
            System.Tuple.Create("archertower",   new Vector3(-46f, 0, -(14f + bs))),
            System.Tuple.Create("archertower",   new Vector3( 46f, 0, -(14f + bs))),
        };
        var dropped = new HashSet<int>();
        int blockedIdx = -1, blockedCount = 0;

        float cap = 1800f, realCap = 2400f, real0 = Time.realtimeSinceStartup;
        float nextBuild = 6f, nextTrain = 0f, nextAttack = 20f, nextLog = 0f;
        int trainIx = 0;
        bool batchSwords = false, batchArchers = false, spendOnArmy = false;
        UnitDef defSwords = null, defArchers = null, defCatapult = null;
        foreach (var d in UnitDef.DefsFor(game.playerCiv))
        {
            if (d.kind == "swordsman") defSwords = d;
            if (d.kind == "archer") defArchers = d;
            if (d.kind == "catapult") defCatapult = d;
        }
        float kingDmg0 = -1f, kingDmg1 = -1f;
        // Instinct 187067 logging (harness only, patch-171 run): firstDmgT
        // per king already existed (EVENT + END firstDmgT0/T1); bridge-band
        // counts per side already existed in game [TKLINES] every 10 s
        // (|z| <= RiverHalf+2, all units excl. deer). Added here: per-frame
        // sampling of that same band for t<=600 (all-unit and combat-only,
        // peak + sample-average + first-nonzero t per side, emitted as
        // [L3] BRIDGE600 at t=600 or at END if earlier), plus CPU first
        // living battalion / first combat unit and player first attack t,
        // emitted as [L3] FIRSTS at END. No game code touched.
        int brSamples = 0, brPeak0 = 0, brPeak1 = 0, brPeakC0 = 0, brPeakC1 = 0;
        long brSum0 = 0, brSum1 = 0, brSumC0 = 0, brSumC1 = 0;
        float brFirst0 = -1f, brFirst1 = -1f;
        bool br600Logged = false;
        float cpuFirstBatT = -1f, cpuFirstCombatT = -1f, playerFirstAttackT = -1f;
        string cpuFirstBatKind = "-"; int cpuFirstBatAlive = 0, cpuFirstCombatCount = 0;
        float dtSum = 0f, dtMax = 0f; int dtFrames = 0;
        float prevT = b.matchElapsed;
        string endWhy = "cap";
        b.running = true;
        while (b.matchElapsed < cap)
        {
            float real = Mathf.Max(Time.deltaTime, 0.0001f);
            b.speedMul = Mathf.Clamp(0.10f / real, 1f, 12f);
            yield return null;
            float t = b.matchElapsed;
            float gdt = t - prevT; prevT = t;
            if (gdt > 0f) { dtSum += gdt; dtFrames++; if (gdt > dtMax) dtMax = gdt; }
            if (Time.realtimeSinceStartup - real0 > realCap) { endWhy = "real-time-guard"; break; }
            if (b.over) { endWhy = "match-over"; break; }
            if (kingDmg0 < 0f && k0.hp < k0.maxHp - 0.001f)
            { kingDmg0 = t; Debug.Log("[L3] EVENT king0-player FIRST DAMAGE t=" + F(t) + " hp=" + F(k0.hp)); }
            if (kingDmg1 < 0f && k1.hp < k1.maxHp - 0.001f)
            { kingDmg1 = t; Debug.Log("[L3] EVENT king1-cpu FIRST DAMAGE t=" + F(t) + " hp=" + F(k1.hp)); }
            // 187067: bridge-band sampling, first 600 s (same band as [TKLINES])
            if (t <= 600f)
            {
                int bp = 0, bc = 0, bpc = 0, bcc = 0;
                foreach (var e in b.entities)
                {
                    if (e == null || !e.isUnit || !e.Alive || e.kind == "deer") continue;
                    if (Mathf.Abs(e.Pos.z) > BattleManager.RiverHalf + 2f) continue;
                    if (e.team == 0) { bp++; if (IsCombat(e)) bpc++; }
                    else { bc++; if (IsCombat(e)) bcc++; }
                }
                brSamples++; brSum0 += bp; brSum1 += bc; brSumC0 += bpc; brSumC1 += bcc;
                if (bp > brPeak0) brPeak0 = bp;
                if (bc > brPeak1) brPeak1 = bc;
                if (bpc > brPeakC0) brPeakC0 = bpc;
                if (bcc > brPeakC1) brPeakC1 = bcc;
                if (brFirst0 < 0f && bp > 0) brFirst0 = t;
                if (brFirst1 < 0f && bc > 0) brFirst1 = t;
            }
            else if (!br600Logged)
            {
                br600Logged = true;
                Debug.Log("[L3] BRIDGE600 t=" + F(t) + " samples=" + brSamples
                    + " bridgeAll peak0=" + brPeak0 + " peak1=" + brPeak1
                    + " avg0=" + (brSamples > 0 ? (double)brSum0 / brSamples : 0).ToString("F2")
                    + " avg1=" + (brSamples > 0 ? (double)brSum1 / brSamples : 0).ToString("F2")
                    + " bridgeCombat peak0=" + brPeakC0 + " peak1=" + brPeakC1
                    + " avg0=" + (brSamples > 0 ? (double)brSumC0 / brSamples : 0).ToString("F2")
                    + " avg1=" + (brSamples > 0 ? (double)brSumC1 / brSamples : 0).ToString("F2")
                    + " firstBridgeT0=" + F(brFirst0) + " firstBridgeT1=" + F(brFirst1));
            }
            if (cpuFirstBatT < 0f)
                foreach (var bat in b.battalions)
                    if (bat.team == 1 && bat.AliveCount > 0)
                    {
                        cpuFirstBatT = t; cpuFirstBatKind = bat.kind; cpuFirstBatAlive = bat.AliveCount;
                        Debug.Log("[L3] EVENT cpu FIRST BATTALION t=" + F(t) + " kind=" + bat.kind
                            + " alive=" + bat.AliveCount + " battalions1=" + b.BattalionCount(1));
                        break;
                    }
            if (cpuFirstCombatT < 0f)
            {
                int cc = 0;
                foreach (var e in b.entities)
                    if (e != null && e.team == 1 && e.Alive && IsCombat(e)) cc++;
                if (cc > 0)
                {
                    cpuFirstCombatT = t; cpuFirstCombatCount = cc;
                    Debug.Log("[L3] EVENT cpu FIRST COMBAT t=" + F(t) + " combat1=" + cc);
                }
            }

            // armyFirstTrain build tick (14 s): core unlocks always; after
            // that, no build spending until both army batches are queued,
            // then builds only on their turn of the alternation (or when
            // the army is at its 48-head cap and training is paused).
            if (t >= nextBuild)
            {
                nextBuild += 14f;
                int combatNow = 0;
                foreach (var e in b.entities) if (e != null && e.team == 0 && e.Alive && IsCombat(e)) combatNow++;
                bool armyCapped = combatNow + b.SupplyQueued(0) >= 48;
                bool anyStep = false;
                for (int i = 0; i < plan.Count; i++)
                {
                    if (dropped.Contains(i)) continue;
                    string kind = plan[i].Item1; Vector3 bp = plan[i].Item2;
                    bool occ = false;
                    foreach (var e in b.entities)
                        if (e.team == 0 && e.Alive && !e.isUnit && Vector3.Distance(e.Pos, bp) < 3.6f) occ = true;
                    if (occ) continue;
                    anyStep = true;
                    bool core = kind == "barracks" || kind == "archery";
                    if (!core && !(batchSwords && batchArchers)) break; // gold reserved for the army
                    if (!core && spendOnArmy && !armyCapped) break;     // train's turn
                    int cost = BattleManager.BuildCost(kind);
                    if (b.elixirP < cost) break;
                    if (!game.CanBuildAt(0, kind, bp))
                    {
                        if (blockedIdx == i) { if (++blockedCount >= 2) { dropped.Add(i); Debug.Log("[L3] PBUILD-DROP t=" + F(t) + " step=" + kind); } }
                        else { blockedIdx = i; blockedCount = 1; }
                        continue;
                    }
                    blockedIdx = -1; blockedCount = 0;
                    b.elixirP -= cost;
                    game.PlaceBuilding(0, kind, bp);
                    if (!core) spendOnArmy = true;
                    Debug.Log("[L3] PBUILD t=" + F(t) + " step=" + kind + " cost=" + cost + " goldAfter=" + F(b.elixirP));
                    break;
                }
                if (!anyStep && batchSwords && batchArchers) spendOnArmy = true; // plan done: keep training
            }
            // armyFirstTrain train tick (6 s): 15 swordsmen (600) then 15
            // archers (750) as soon as each is affordable; afterwards one
            // 200-gold reinforcement batch per alternation turn.
            if (t >= nextTrain)
            {
                nextTrain += 6f;
                if (!batchSwords)
                {
                    if (defSwords != null && b.elixirP >= 600f && b.TryTrainCount(0, defSwords, 15))
                    {
                        batchSwords = true;
                        Debug.Log("[L3] PTRAIN t=" + F(t) + " def=swordsman count=15 cost=600"
                            + " battalions0=" + b.BattalionCount(0) + " goldAfter=" + F(b.elixirP));
                    }
                }
                else if (!batchArchers)
                {
                    if (defArchers != null && b.elixirP >= 750f && b.TryTrainCount(0, defArchers, 15))
                    {
                        batchArchers = true;
                        Debug.Log("[L3] PTRAIN t=" + F(t) + " def=archer count=15 cost=750"
                            + " battalions0=" + b.BattalionCount(0) + " goldAfter=" + F(b.elixirP));
                    }
                }
                else if (spendOnArmy)
                {
                    int combatNow = 0;
                    foreach (var e in b.entities) if (e != null && e.team == 0 && e.Alive && IsCombat(e)) combatNow++;
                    if (combatNow + b.SupplyQueued(0) >= 48) spendOnArmy = false;
                    else
                    {
                        // rotate 5 swordsmen (200) / 4 archers (200) / catapult (280, forge)
                        for (int tries = 0; tries < 3 && spendOnArmy; tries++)
                        {
                            int slot = trainIx % 3;
                            UnitDef d = slot == 0 ? defSwords : slot == 1 ? defArchers : defCatapult;
                            int count = slot == 0 ? 5 : slot == 1 ? 4 : 1;
                            if (d == null || b.FindBuilding(0, d.buildingKind) == null) { trainIx++; continue; }
                            int cost = BattleManager.PerSoldierCost(d) * count;
                            if (b.elixirP < cost) break; // saving for this batch; build waits its turn
                            if (b.TryTrainCount(0, d, count))
                            {
                                trainIx++; spendOnArmy = false;
                                Debug.Log("[L3] PTRAIN t=" + F(t) + " def=" + d.kind + " count=" + count
                                    + " cost=" + cost + " battalions0=" + b.BattalionCount(0)
                                    + " goldAfter=" + F(b.elixirP));
                            }
                            else trainIx++; // queue/supply refusal: try next def next tick cycle
                        }
                    }
                }
            }
            // player attack orders (20 s, 24+ alive; first push is 32)
            if (t >= nextAttack)
            {
                nextAttack += 20f;
                int alive0 = 0;
                foreach (var e in b.entities) if (e != null && e.team == 0 && e.Alive && IsCombat(e)) alive0++;
                if (alive0 >= 24 && k1.Alive)
                {
                    int ordered = 0;
                    foreach (var bat in b.battalions)
                        if (bat.team == 0) { b.OrderAttack(bat, k1); ordered++; }
                    if (playerFirstAttackT < 0f) playerFirstAttackT = t;
                    Debug.Log("[L3] PATTACK t=" + F(t) + " aliveCombat0=" + alive0 + " battalionsOrdered=" + ordered);
                }
            }
            if (t >= nextLog)
            {
                nextLog += 60f;
                int c0 = 0, c1 = 0, bd0 = 0, bd1 = 0;
                foreach (var e in b.entities)
                {
                    if (e == null || !e.Alive) continue;
                    if (IsCombat(e)) { if (e.team == 0) c0++; else c1++; }
                    else if (!e.isUnit) { if (e.team == 0) bd0++; else bd1++; }
                }
                Debug.Log("[L3] t=" + F(t) + " combat0=" + c0 + " combat1=" + c1
                    + " buildings0=" + bd0 + " buildings1=" + bd1
                    + " kingHp0=" + F(k0.hp) + " kingHp1=" + F(k1.hp)
                    + " goldP=" + F(b.elixirP) + " goldC=" + F(b.elixirC)
                    + " supply0=" + b.SupplyUsed(0) + "/" + b.SupplyCap(0)
                    + " supply1=" + b.SupplyUsed(1) + "/" + b.SupplyCap(1)
                    + " entities=" + b.entities.Count + " speedMul=" + F(b.speedMul));
            }
        }
        float endT = b.matchElapsed;
        int fc0 = 0, fc1 = 0;
        foreach (var e in b.entities)
            if (e != null && e.Alive && IsCombat(e)) { if (e.team == 0) fc0++; else fc1++; }
        Debug.Log("[L3] END end=" + endWhy + " matchElapsed=" + F(endT)
            + " minutes=" + (endT / 60f).ToString("F2")
            + " over=" + b.over + " realSecs=" + F(Time.realtimeSinceStartup - real0)
            + " frames=" + dtFrames + " avgGameDt=" + (dtFrames > 0 ? dtSum / dtFrames : 0f).ToString("F3")
            + " maxGameDt=" + dtMax.ToString("F3")
            + " combat0=" + fc0 + " combat1=" + fc1
            + " kingHp0=" + F(k0.hp) + "/" + F(k0.maxHp) + " firstDmgT0=" + F(kingDmg0)
            + " kingHp1=" + F(k1.hp) + "/" + F(k1.maxHp) + " firstDmgT1=" + F(kingDmg1)
            + " goldP=" + F(b.elixirP) + " goldC=" + F(b.elixirC)
            + " entities=" + b.entities.Count);
        if (!br600Logged) // match ended before t=600: still emit the summary
            Debug.Log("[L3] BRIDGE600 t=" + F(endT) + " samples=" + brSamples
                + " bridgeAll peak0=" + brPeak0 + " peak1=" + brPeak1
                + " avg0=" + (brSamples > 0 ? (double)brSum0 / brSamples : 0).ToString("F2")
                + " avg1=" + (brSamples > 0 ? (double)brSum1 / brSamples : 0).ToString("F2")
                + " bridgeCombat peak0=" + brPeakC0 + " peak1=" + brPeakC1
                + " avg0=" + (brSamples > 0 ? (double)brSumC0 / brSamples : 0).ToString("F2")
                + " avg1=" + (brSamples > 0 ? (double)brSumC1 / brSamples : 0).ToString("F2")
                + " firstBridgeT0=" + F(brFirst0) + " firstBridgeT1=" + F(brFirst1));
        Debug.Log("[L3] FIRSTS cpuFirstBattalionT=" + F(cpuFirstBatT) + " kind=" + cpuFirstBatKind
            + " aliveAtFirst=" + cpuFirstBatAlive
            + " cpuFirstCombatT=" + F(cpuFirstCombatT) + " combatAtFirst=" + cpuFirstCombatCount
            + " playerFirstAttackT=" + F(playerFirstAttackT)
            + " firstDmgT0=" + F(kingDmg0) + " firstDmgT1=" + F(kingDmg1));
        // final building census per side (plan completion evidence)
        for (int team = 0; team < 2; team++)
        {
            var census = new Dictionary<string, int>();
            foreach (var e in b.entities)
            {
                if (e == null || e.isUnit || e.team != team || !e.Alive) continue;
                int c; census.TryGetValue(e.kind, out c); census[e.kind] = c + 1;
            }
            string s = "";
            foreach (var kv in census) s += " " + kv.Key + "=" + kv.Value;
            Debug.Log("[L3] BUILDINGS team=" + team + s);
        }
        Debug.Log("[L3] DONE");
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
