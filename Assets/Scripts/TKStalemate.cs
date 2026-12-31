using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

// -tkStalemate [-tkPhase disc|match|all] (2026-12-25, Instinct 186735+186752):
// stalemate MEASUREMENT ONLY. No gameplay/pathing/AI change; this driver only
// spawns/orders through the game's own APIs and logs raw numbers.
// Order of phases (Instinct: discriminator BEFORE full match):
//   DISC1  one swordsman per bank, attack order on the enemy king
//   DISC10 10 vs 10 swordsmen (battalions), same order
//   MATCH  full automatic match, same shape as the -tkPerfMatch observation
//          (full plan both factions, player auto-train only, CPU AI orders
//          its own pushes), instrumented for king hp / first king damage /
//          crossings / bank+target census.
// Inert without its arg. No APK, sends nothing, no phone test.
public class TKStalemate : MonoBehaviour
{
    static string phase = "all";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        bool on = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-tkStalemate") on = true;
            if (args[i] == "-tkPhase" && i + 1 < args.Length) phase = args[i + 1];
        }
        if (!on) return;
        var go = new GameObject("TKStalemate");
        DontDestroyOnLoad(go);
        go.AddComponent<TKStalemate>();
    }
    static string F(float v) { return v.ToString("F3"); }
    static string V(Vector3 v) { return "(" + F(v.x) + "," + F(v.y) + "," + F(v.z) + ")"; }

    // adaptive acceleration: cap the simulation step at ~0.08 game-s/frame so
    // speedMul never turns movement/combat into 3-second teleports (dt in
    // Battle.Update is Time.deltaTime*speedMul, unclamped).
    float dtSum = 0f, dtMax = 0f; int dtFrames = 0;
    void AdaptSpeed(GameBootstrap g, float cap)
    {
        float real = Mathf.Max(Time.deltaTime, 0.0001f);
        g.battle.speedMul = Mathf.Clamp(0.10f / real, 1f, cap);
    }
    void NoteDt(float gameDt)
    {
        if (gameDt <= 0f) return;
        dtSum += gameDt; dtFrames++;
        if (gameDt > dtMax) dtMax = gameDt;
    }
    string DtStats()
    {
        return "frames=" + dtFrames + " avgGameDt=" + F(dtFrames > 0 ? dtSum / dtFrames : 0f)
            + " maxGameDt=" + F(dtMax);
    }

    Entity King(GameBootstrap g, int team)
    {
        foreach (var e in g.battle.entities)
            if (e.kind == "king" && e.team == team) return e;
        return null;
    }
    static string TargetDesc(Entity e)
    {
        if (e == null) return "self-null";
        var t = e.target;
        if (t == null) return "none";
        return t.kind + "/team" + t.team + "@" + V(t.Pos) + (t.Alive ? "" : "/dead");
    }
    static string OrderDesc(Entity e)
    {
        return "attackOrder=" + e.attackOrder + " hasOrder=" + e.hasOrder
            + " hold=" + e.holdPosition + " orderPos=" + V(e.orderPos)
            + " lane=" + e.lane + " anim=" + e.animState;
    }

    // ReleaseDead destroys a corpse 3 game-s after death; touching the
    // destroyed Entity (Pos -> transform) throws and kills this coroutine,
    // leaving the battle running unattended (measured run4). Snapshot every
    // watched unit while it exists; never touch it after e == null.
    class Snap
    {
        public Vector3 pos; public float hp, maxHp; public bool alive;
        public string target = "none", order = "";
        public int team, slot; public bool leader;
    }
    void UpdateSnap(Entity e, Snap sn)
    {
        if (e == null) { sn.alive = false; return; }
        sn.pos = e.Pos; sn.hp = e.hp; sn.maxHp = e.maxHp; sn.alive = e.Alive;
        sn.target = TargetDesc(e); sn.order = OrderDesc(e);
    }

    IEnumerator FreshBattle(GameBootstrap game, string tag)
    {
        game.playerCiv = 0;
        game.StartBattle();
        game.battle.running = false;
        for (int i = 0; i < 5; i++) yield return null;
        game.battle.running = false;
        game.battle.fogOff = true;
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        if (game.Cam != null) game.Cam.enabled = false;
        var k0 = King(game, 0); var k1 = King(game, 1);
        int units0 = 0, units1 = 0, bld0 = 0, bld1 = 0;
        var kindCensus = new Dictionary<string, int>();
        foreach (var e in game.battle.entities)
        {
            string kk = e.kind + "/team" + e.team;
            int c; kindCensus.TryGetValue(kk, out c); kindCensus[kk] = c + 1;
        }
        string kc = "";
        foreach (var kv in kindCensus) kc += " " + kv.Key + "=" + kv.Value;
        foreach (var e in game.battle.entities)
        {
            if (e.isUnit) { if (e.team == 0) units0++; else units1++; }
            else { if (e.team == 0) bld0++; else bld1++; }
        }
        Debug.Log("[STALE]|SETUP-" + tag + "|cpuLevel=" + game.battle.cpuLevel
            + " matchMinutes=" + game.battle.matchMinutes
            + " entities=" + game.battle.entities.Count
            + " units0=" + units0 + " units1=" + units1
            + " buildings0=" + bld0 + " buildings1=" + bld1
            + " king0=" + (k0 != null ? V(k0.Pos) + " hp=" + F(k0.hp) + "/" + F(k0.maxHp) : "NULL")
            + " king1=" + (k1 != null ? V(k1.Pos) + " hp=" + F(k1.hp) + "/" + F(k1.maxHp) : "NULL")
            + " kingShielded0=" + (k0 != null && game.battle.KingShielded(k0))
            + " kingShielded1=" + (k1 != null && game.battle.KingShielded(k1))
            + " RiverHalf=" + F(BattleManager.RiverHalf) + " BridgeX=" + F(BattleManager.BridgeX)
            + " kinds:" + kc);
    }


    // discriminator isolation (harness only): remove economy wanderers so the
    // only moving combat entities are the ordered units; kings stay.
    void StripWanderers(GameBootstrap game, string tag)
    {
        int removed = 0;
        foreach (var e in new List<Entity>(game.battle.entities))
        {
            if (e.kind == "hunter" || e.kind == "lumberjack" || e.kind == "miner"
                || e.kind == "deer" || e.kind == "goldendeer" || e.kind == "fisherman"
                || e.kind == "cook" || e.kind == "medic" || e.kind == "spy")
            {
                game.battle.deer.Remove(e); // UpdateDeer walks battle.deer, not entities:
                // a destroyed deer left in that list throws every frame before UpdateUnits.
                // Run 16: this local patch is NOT the protection - the real fix is at the source,
                // deer.Clear() in BattleManager.StartMatch and in GameBootstrap.BuildArena, where
                // the world is torn down. This line stays only because this tool removes entities
                // without going through either of those.
                game.battle.RemoveEntityForTest(e); removed++;
            }
        }
        game.battle.deer.Clear();
        Debug.Log("[STALE]|STRIP-" + tag + "|removed=" + removed
            + " entitiesLeft=" + game.battle.entities.Count);
    }

    // ---------- DISC1: one unit per bank, order = attack enemy king ----------
    IEnumerator Disc1(GameBootstrap game)
    {
        yield return StartCoroutine(FreshBattle(game, "DISC1"));
        StripWanderers(game, "DISC1");
        var def = UnitDef.Get("swordsman");
        var u0 = game.battle.SpawnUnit(0, def, new Vector3(27f, 0, -24f));
        var u1 = game.battle.SpawnUnit(1, def, new Vector3(27f, 0, 24f));
        var k0 = King(game, 0); var k1 = King(game, 1);
        Debug.Log("[STALE]|DISC1-SPAWN|u0=" + V(u0.Pos) + " hp=" + F(u0.hp) + "/" + F(u0.maxHp)
            + " dmg=" + F(u0.dmg) + " speed=" + F(u0.speed)
            + " u1=" + V(u1.Pos) + " hp=" + F(u1.hp) + "/" + F(u1.maxHp)
            + " dmg=" + F(u1.dmg) + " speed=" + F(u1.speed)
            + " order=OrderAttackUnits->enemyKing");
        game.battle.OrderAttackUnits(new List<Entity> { u0 }, k1);
        game.battle.OrderAttackUnits(new List<Entity> { u1 }, k0);
        dtSum = 0f; dtMax = 0f; dtFrames = 0;
        game.battle.running = true;
        float cap = 180f, nextLog = 0f; float holdNoneSince = -1f; float hbReal = Time.realtimeSinceStartup;
        float cross0 = -1f, cross1 = -1f, mid0 = -1f, mid1 = -1f;
        float death0 = -1f, death1 = -1f, kingDmg0 = -1f, kingDmg1 = -1f;
        float prevT = game.battle.matchElapsed;
        string endWhy = "cap";
        var snap0 = new Snap(); var snap1 = new Snap();
        UpdateSnap(u0, snap0); UpdateSnap(u1, snap1);
        while (game.battle.matchElapsed < cap)
        {
            AdaptSpeed(game, 6f);
            game.battle.elixirC = 0f; // harness isolation: CPU cannot build/train during discriminator
            yield return null;
            float t = game.battle.matchElapsed;
            NoteDt(t - prevT); prevT = t;
            UpdateSnap(u0, snap0); UpdateSnap(u1, snap1);
            if (cross0 < 0f && snap0.alive && snap0.pos.z > BattleManager.RiverHalf) { cross0 = t; Debug.Log("[STALE]|DISC1-EVENT|u0 CROSSED north bank t=" + F(t) + " pos=" + V(snap0.pos) + " hp=" + F(snap0.hp)); }
            if (cross1 < 0f && snap1.alive && snap1.pos.z < -BattleManager.RiverHalf) { cross1 = t; Debug.Log("[STALE]|DISC1-EVENT|u1 CROSSED south bank t=" + F(t) + " pos=" + V(snap1.pos) + " hp=" + F(snap1.hp)); }
            if (mid0 < 0f && snap0.alive && snap0.pos.z > 0f) mid0 = t;
            if (mid1 < 0f && snap1.alive && snap1.pos.z < 0f) mid1 = t;
            if (death0 < 0f && !snap0.alive) { death0 = t; Debug.Log("[STALE]|DISC1-EVENT|u0 DEAD t=" + F(t) + " pos=" + V(snap0.pos) + " target=" + snap0.target); }
            if (death1 < 0f && !snap1.alive) { death1 = t; Debug.Log("[STALE]|DISC1-EVENT|u1 DEAD t=" + F(t) + " pos=" + V(snap1.pos) + " target=" + snap1.target); }
            if (kingDmg1 < 0f && k1 != null && k1.hp < k1.maxHp - 0.001f) { kingDmg1 = t; Debug.Log("[STALE]|DISC1-EVENT|king1 first damage t=" + F(t) + " hp=" + F(k1.hp) + "/" + F(k1.maxHp)); }
            if (kingDmg0 < 0f && k0 != null && k0.hp < k0.maxHp - 0.001f) { kingDmg0 = t; Debug.Log("[STALE]|DISC1-EVENT|king0 first damage t=" + F(t) + " hp=" + F(k0.hp) + "/" + F(k0.maxHp)); }
            if (Time.realtimeSinceStartup - hbReal >= 10f)
            { hbReal = Time.realtimeSinceStartup; Debug.Log("[STALE]|DISC1-HB|t=" + F(t) + " speedMul=" + F(game.battle.speedMul) + " realDt=" + F(Time.deltaTime)); }
            if (t >= nextLog)
            {
                nextLog += 2f;
                Debug.Log("[STALE]|DISC1|t=" + F(t)
                    + " u0=" + V(snap0.pos) + " hp=" + F(snap0.hp) + " alive=" + snap0.alive + " target=" + snap0.target + " " + snap0.order
                    + " | u1=" + V(snap1.pos) + " hp=" + F(snap1.hp) + " alive=" + snap1.alive + " target=" + snap1.target + " " + snap1.order
                    + " | kingHp0=" + F(k0.hp) + " kingHp1=" + F(k1.hp));
            }
            if (!snap0.alive && !snap1.alive) { endWhy = "both-dead"; break; }
            if (kingDmg0 >= 0f && kingDmg1 >= 0f) { endWhy = "both-kings-damaged"; break; }
            // survivor with no target, holding: order is gone, waiting longer measures nothing
            Entity survivor = snap0.alive && !snap1.alive ? u0 : (snap1.alive && !snap0.alive ? u1 : null);
            if (survivor != null && survivor.target == null && survivor.holdPosition && !survivor.attackOrder)
            {
                if (holdNoneSince < 0f) holdNoneSince = t;
                else if (t - holdNoneSince >= 10f) { endWhy = "survivor-holds-no-target-10s"; break; }
            }
            else holdNoneSince = -1f;
            if (game.battle.over) { endWhy = "match-over"; break; }
        }
        game.battle.running = false;
        Debug.Log("[STALE]|DISC1-RESULT|end=" + endWhy + " t=" + F(game.battle.matchElapsed) + " " + DtStats()
            + " u0CrossedT=" + F(cross0) + " u0MidRiverT=" + F(mid0) + " u0DeathT=" + F(death0)
            + " u0Final=" + V(snap0.pos) + " u0Hp=" + F(snap0.hp) + " u0Target=" + snap0.target
            + " u1CrossedT=" + F(cross1) + " u1MidRiverT=" + F(mid1) + " u1DeathT=" + F(death1)
            + " u1Final=" + V(snap1.pos) + " u1Hp=" + F(snap1.hp) + " u1Target=" + snap1.target
            + " kingHp0=" + F(k0.hp) + "/" + F(k0.maxHp) + " firstDmgT0=" + F(kingDmg0)
            + " kingHp1=" + F(k1.hp) + "/" + F(k1.maxHp) + " firstDmgT1=" + F(kingDmg1));
    }

    // ---------- DISC10: 10 vs 10 battalions, same order ----------
    Battalion MakeTen(GameBootstrap g, int team, Vector3 centroid)
    {
        var bat = g.battle.SpawnBattalion(team, UnitDef.Get("swordsman"), 1, centroid, 9);
        bat.facing = new Vector3(0, 0, team == 0 ? 1f : -1f);
        foreach (var m in bat.members)
        {
            Vector3 p = BattleManager.SlotWorld(bat, centroid, m.slot);
            p.y = BattleManager.GroundHeightAt(p.x, p.z);
            m.transform.position = p;
            m.prevPos = p; m.groundY = p.y; m.groundFrame = Time.frameCount;
            m.holdPosition = true; m.anchorPos = p; m.hasAnchor = true; m.hasOrder = false;
        }
        bat.dest = centroid; bat.hasDest = false;
        return bat;
    }
    string BatCensus(Battalion bat)
    {
        int alive = 0, crossed = 0, inRiver = 0, tgtKing = 0, tgtUnit = 0, tgtBldg = 0, tgtNone = 0;
        float hpSum = 0f, minZ = 1e9f, maxZ = -1e9f;
        foreach (var m in bat.members)
        {
            if (m == null || !m.Alive) continue;
            alive++; hpSum += m.hp;
            minZ = Mathf.Min(minZ, m.Pos.z); maxZ = Mathf.Max(maxZ, m.Pos.z);
            if (bat.team == 0 && m.Pos.z > BattleManager.RiverHalf) crossed++;
            if (bat.team == 1 && m.Pos.z < -BattleManager.RiverHalf) crossed++;
            if (Mathf.Abs(m.Pos.z) <= BattleManager.RiverHalf) inRiver++;
            var t = m.target;
            if (t == null) tgtNone++;
            else if (t.kind == "king") tgtKing++;
            else if (t.isUnit) tgtUnit++;
            else tgtBldg++;
        }
        return "team" + bat.team + " alive=" + alive + "/" + bat.members.Count
            + " crossedNow=" + crossed + " inRiver=" + inRiver
            + " zRange=" + (alive > 0 ? F(minZ) + ".." + F(maxZ) : "-")
            + " hpSum=" + F(hpSum)
            + " targets king/unit/bldg/none=" + tgtKing + "/" + tgtUnit + "/" + tgtBldg + "/" + tgtNone;
    }
    IEnumerator Disc10(GameBootstrap game)
    {
        yield return StartCoroutine(FreshBattle(game, "DISC10"));
        StripWanderers(game, "DISC10");
        var bat0 = MakeTen(game, 0, new Vector3(27f, 0, -24f));
        var bat1 = MakeTen(game, 1, new Vector3(27f, 0, 24f));
        var k0 = King(game, 0); var k1 = King(game, 1);
        Debug.Log("[STALE]|DISC10-SPAWN|bat0 members=" + bat0.members.Count + " centroid=" + V(game.battle.BattalionCentroid(bat0))
            + " bat1 members=" + bat1.members.Count + " centroid=" + V(game.battle.BattalionCentroid(bat1))
            + " order=OrderAttack->enemyKing");
        game.battle.OrderAttack(bat0, k1);
        game.battle.OrderAttack(bat1, k0);
        // per-member crossing/death times + snapshots (corpse release destroys members)
        var crossT = new Dictionary<Entity, float>();
        var deathT = new Dictionary<Entity, float>();
        var snaps = new Dictionary<Entity, Snap>();
        foreach (var bat in new[] { bat0, bat1 })
            foreach (var m in bat.members)
            {
                var sn = new Snap { team = bat.team, slot = m.slot, leader = m.isLeader };
                UpdateSnap(m, sn);
                snaps[m] = sn;
            }
        dtSum = 0f; dtMax = 0f; dtFrames = 0;
        game.battle.running = true;
        float cap = 300f, nextLog = 0f;
        float kingDmg0 = -1f, kingDmg1 = -1f;
        float prevT = game.battle.matchElapsed;
        string endWhy = "cap";
        float holdNoneSince10 = -1f;
        while (game.battle.matchElapsed < cap)
        {
            AdaptSpeed(game, 6f);
            game.battle.elixirC = 0f; // harness isolation, as DISC1
            yield return null;
            float t = game.battle.matchElapsed;
            NoteDt(t - prevT); prevT = t;
            foreach (var bat in new[] { bat0, bat1 })
                foreach (var m in new List<Entity>(bat.members))
                {
                    Snap sn;
                    if (!snaps.TryGetValue(m, out sn)) continue;
                    UpdateSnap(m, sn);
                    if (sn.alive && !crossT.ContainsKey(m)
                        && ((bat.team == 0 && sn.pos.z > BattleManager.RiverHalf)
                         || (bat.team == 1 && sn.pos.z < -BattleManager.RiverHalf)))
                        crossT[m] = t;
                    if (!sn.alive && !deathT.ContainsKey(m)) deathT[m] = t;
                }
            // members released from battalion lists still need death stamps
            foreach (var kv in snaps)
                if (!kv.Value.alive && !deathT.ContainsKey(kv.Key)) deathT[kv.Key] = t;
            if (kingDmg1 < 0f && k1.hp < k1.maxHp - 0.001f) { kingDmg1 = t; Debug.Log("[STALE]|DISC10-EVENT|king1 first damage t=" + F(t) + " hp=" + F(k1.hp) + "/" + F(k1.maxHp)); }
            if (kingDmg0 < 0f && k0.hp < k0.maxHp - 0.001f) { kingDmg0 = t; Debug.Log("[STALE]|DISC10-EVENT|king0 first damage t=" + F(t) + " hp=" + F(k0.hp) + "/" + F(k0.maxHp)); }
            if (t >= nextLog)
            {
                nextLog += 5f;
                Debug.Log("[STALE]|DISC10|t=" + F(t) + " " + BatCensus(bat0)
                    + " centroid0=" + V(game.battle.BattalionCentroid(bat0))
                    + " | " + BatCensus(bat1)
                    + " centroid1=" + V(game.battle.BattalionCentroid(bat1))
                    + " | kingHp0=" + F(k0.hp) + " kingHp1=" + F(k1.hp));
            }
            int alive0n = 0, alive1n = 0;
            foreach (var kv in snaps) if (kv.Value.alive) { if (kv.Value.team == 0) alive0n++; else alive1n++; }
            if (alive0n == 0 && alive1n == 0) { endWhy = "both-wiped"; break; }
            if (kingDmg0 >= 0f && kingDmg1 >= 0f) { endWhy = "both-kings-damaged"; break; }
            Battalion survBat = alive0n > 0 && alive1n == 0 ? bat0
                : (alive1n > 0 && alive0n == 0 ? bat1 : null);
            if (survBat != null)
            {
                bool allHoldNone = true;
                foreach (var m in survBat.members)
                    if (m != null && m.Alive && (m.target != null || m.attackOrder)) allHoldNone = false;
                if (allHoldNone)
                {
                    if (holdNoneSince10 < 0f) holdNoneSince10 = t;
                    else if (t - holdNoneSince10 >= 15f) { endWhy = "survivors-hold-no-target-15s"; break; }
                }
                else holdNoneSince10 = -1f;
            }
            if (game.battle.over) { endWhy = "match-over"; break; }
        }
        game.battle.running = false;
        foreach (var bat in new[] { bat0, bat1 })
        {
            int crossedEver = 0, total = 0;
            foreach (var kv in snaps)
            {
                var sn = kv.Value;
                if (sn.team != bat.team) continue;
                total++;
                float ct, dt2;
                bool hasC = crossT.TryGetValue(kv.Key, out ct);
                bool hasD = deathT.TryGetValue(kv.Key, out dt2);
                if (hasC) crossedEver++;
                Debug.Log("[STALE]|DISC10-MEMBER|team=" + sn.team + " slot=" + sn.slot
                    + " leader=" + sn.leader + " alive=" + sn.alive + " hp=" + F(sn.hp) + "/" + F(sn.maxHp)
                    + " final=" + V(sn.pos) + " crossedT=" + (hasC ? F(ct) : "-1")
                    + " deathT=" + (hasD ? F(dt2) : "-1") + " target=" + sn.target
                    + " " + sn.order);
            }
            Debug.Log("[STALE]|DISC10-TEAM|team=" + bat.team + " crossedEver=" + crossedEver + "/" + total
                + " " + BatCensus(bat));
        }
        Debug.Log("[STALE]|DISC10-RESULT|end=" + endWhy + " t=" + F(game.battle.matchElapsed) + " " + DtStats()
            + " kingHp0=" + F(k0.hp) + "/" + F(k0.maxHp) + " firstDmgT0=" + F(kingDmg0)
            + " kingHp1=" + F(k1.hp) + "/" + F(k1.maxHp) + " firstDmgT1=" + F(kingDmg1));
    }

    // ---------- MATCH: full automatic match, perf-match shape ----------
    static bool IsCombatUnit(Entity e)
    {
        if (!e.isUnit) return false;
        switch (e.kind)
        {
            case "hunter": case "fisherman": case "cook": case "medic":
            case "lumberjack": case "miner": case "deer": case "goldendeer":
            case "spy": case "ship":
                return false;
            default: return true;
        }
    }
    class Track { public int team; public int origin; public bool crossed; public float crossT; public string kind; }
    IEnumerator Match(GameBootstrap game)
    {
        yield return StartCoroutine(FreshBattle(game, "MATCH"));
        // full plan both factions: same 36 placements as TKPerfAudit
        float bs = BattleManager.BaseShift;
        var plan = new List<System.Tuple<string, float, float>> {
            System.Tuple.Create("FIRST", -27f, 21f + bs),
            System.Tuple.Create("archery", -10f, 21f + bs),
            System.Tuple.Create("hunterhut", 39f, 51f + bs),
            System.Tuple.Create("sawmill", -41f, 36f + bs),
            System.Tuple.Create("forge", 41f, 36f + bs),
            System.Tuple.Create("elixirstore", -41f, 51f + bs),
            System.Tuple.Create("elixirmine", -41f, 65f + bs),
            System.Tuple.Create("knighthall", 11f, 21f + bs),
            System.Tuple.Create("archertower", -25f, 31f + bs),
            System.Tuple.Create("archertower", 25f, 31f + bs),
            System.Tuple.Create("farm", -38f, 12f + bs),
            System.Tuple.Create("hospital", 32f, 18f + bs),
            System.Tuple.Create("archertower", -46f, 14f + bs),
            System.Tuple.Create("archertower", 46f, 14f + bs),
            System.Tuple.Create("port", 14f, BattleManager.RiverHalf + 2.8f),
            System.Tuple.Create("dragonroost", 0f, 9f + bs),
        };
        int legal = 0, placed = 0;
        for (int team = 0; team < 2; team++)
        {
            float s = team == 0 ? -1f : 1f;
            string first = team == 0 ? "barracks" : "church";
            foreach (var step in plan)
            {
                var pos = new Vector3(step.Item2, 0, s * step.Item3);
                string kind = step.Item1 == "FIRST" ? first : step.Item1;
                if (game.CanBuildAt(team, kind, pos)) legal++;
                var e = game.PlaceBuilding(team, kind, pos);
                if (e != null) { e.constructT = 0; placed++; }
            }
            var w = game.PlaceBuilding(team, "waterworks", new Vector3(24f, 0, s * 74f));
            if (w != null) { w.constructT = 0; placed++; }
            var wl = game.PlaceBuilding(team, "wall", new Vector3(36f, 0, s * 18f));
            if (wl != null) { wl.constructT = 0; placed++; }
            yield return null;
        }
        var k0 = King(game, 0); var k1 = King(game, 1);
        Debug.Log("[STALE]|MATCH-PLAN|legal=" + legal + "/32 placed=" + placed + "/36"
            + " entities=" + game.battle.entities.Count
            + " king0 hp=" + F(k0.hp) + "/" + F(k0.maxHp) + " shielded=" + game.battle.KingShielded(k0)
            + " king1 hp=" + F(k1.hp) + "/" + F(k1.maxHp) + " shielded=" + game.battle.KingShielded(k1)
            + " playerBehaviour=boundedAutoTrainOnly-noAttackOrders cpuBehaviour=UpdateAi");
        // canvases/camera stay off (harness render load only; no screenshots this round)
        System.GC.Collect();
        var tracks = new Dictionary<Entity, Track>();
        float cap = 1200f;               // 20 game-minutes
        float realCap = 1500f;           // hard real-time guard
        float real0 = Time.realtimeSinceStartup;
        float nextLog = 0f, nextTrain = 0f; int trainIx = 0;
        float kingDmg0 = -1f, kingDmg1 = -1f;
        var archertowerFirstDmg = new Dictionary<Entity, float>();
        var archertowerDeath = new Dictionary<Entity, float>();
        dtSum = 0f; dtMax = 0f; dtFrames = 0;
        float prevT = game.battle.matchElapsed;
        game.battle.running = true;
        string endWhy = "cap";
        while (game.battle.matchElapsed < cap)
        {
            AdaptSpeed(game, 12f);
            yield return null;
            float t = game.battle.matchElapsed;
            NoteDt(t - prevT); prevT = t;
            if (Time.realtimeSinceStartup - real0 > realCap) { endWhy = "real-time-guard"; break; }
            if (t >= nextTrain)
            {
                // Bounded auto-train (harness): the perf-match shape queued a
                // battalion per def every 2 s; at speedMul 60 spawns caught up
                // with the supply check, at bounded dt they do not (measured
                // run1: 506 player combat alive at t=120, supply cap ~140 -
                // TryTrain checks SupplyUsed at queue time, not queued heads).
                // One rotating def per 6 game-s, only below battalion/supply
                // headroom, so the player fields a standing army like a player
                // who trains but never orders an attack.
                nextTrain += 6f;
                game.battle.elixirP = 5000f;
                int aliveCombat0 = 0;
                foreach (var e in game.battle.entities)
                    if (e != null && e.team == 0 && e.Alive && IsCombatUnit(e)) aliveCombat0++;
                if (game.battle.BattalionCount(0) < 8 && aliveCombat0 < 160)
                {
                    var defs = UnitDef.DefsFor(game.playerCiv);
                    var d = defs[trainIx++ % defs.Length];
                    bool ok = game.battle.TryTrain(0, d);
                    Debug.Log("[STALE]|MATCH-TRAIN|t=" + F(t) + " def=" + d.kind + " queued=" + ok
                        + " battalions0=" + game.battle.BattalionCount(0)
                        + " aliveCombat0=" + aliveCombat0
                        + " supplyUsed0=" + game.battle.SupplyUsed(0)
                        + " supplyCap0=" + game.battle.SupplyCap(0));
                }
            }
            // crossing tracker + archertower/king first damage, every frame
            foreach (var e in game.battle.entities)
            {
                if (e == null) continue;
                if (e.kind == "archertower")
                {
                    if (!archertowerFirstDmg.ContainsKey(e) && e.hp < e.maxHp - 0.001f)
                    {
                        archertowerFirstDmg[e] = t;
                        Debug.Log("[STALE]|MATCH-EVENT|archertower team=" + e.team + " pos=" + V(e.Pos)
                            + " firstDamage t=" + F(t) + " hp=" + F(e.hp) + "/" + F(e.maxHp));
                    }
                    if (!archertowerDeath.ContainsKey(e) && !e.Alive)
                    {
                        archertowerDeath[e] = t;
                        Debug.Log("[STALE]|MATCH-EVENT|archertower team=" + e.team + " pos=" + V(e.Pos)
                            + " DESTROYED t=" + F(t));
                    }
                    continue;
                }
                if (!IsCombatUnit(e) || !e.Alive) continue;
                Track tr;
                if (!tracks.TryGetValue(e, out tr))
                {
                    tr = new Track { team = e.team, kind = e.kind, origin = 0, crossed = false, crossT = -1f };
                    tracks[e] = tr;
                }
                if (tr.origin == 0)
                {
                    if (e.Pos.z > BattleManager.RiverHalf) tr.origin = 1;
                    else if (e.Pos.z < -BattleManager.RiverHalf) tr.origin = -1;
                }
                if (!tr.crossed && tr.origin != 0
                    && ((tr.origin < 0 && e.Pos.z > BattleManager.RiverHalf)
                     || (tr.origin > 0 && e.Pos.z < -BattleManager.RiverHalf)))
                {
                    tr.crossed = true; tr.crossT = t;
                }
            }
            if (kingDmg0 < 0f && k0.hp < k0.maxHp - 0.001f)
            { kingDmg0 = t; Debug.Log("[STALE]|MATCH-EVENT|king0 (player) FIRST DAMAGE t=" + F(t) + " hp=" + F(k0.hp) + "/" + F(k0.maxHp)); }
            if (kingDmg1 < 0f && k1.hp < k1.maxHp - 0.001f)
            { kingDmg1 = t; Debug.Log("[STALE]|MATCH-EVENT|king1 (cpu) FIRST DAMAGE t=" + F(t) + " hp=" + F(k1.hp) + "/" + F(k1.maxHp)); }
            if (t >= nextLog)
            {
                nextLog += 15f;
                Debug.Log("[STALE]|MATCH|t=" + F(t) + " " + Census(game, tracks)
                    + " kingHp0=" + F(k0.hp) + " kingHp1=" + F(k1.hp)
                    + " entities=" + game.battle.entities.Count
                    + " deadReleased=" + game.battle.deadReleased
                    + " elixirP=" + F(game.battle.elixirP) + " elixirC=" + F(game.battle.elixirC)
                    + " goldCapC=" + game.battle.GoldCap(1)
                    + " supply0=" + game.battle.SupplyUsed(0) + "/" + game.battle.SupplyCap(0)
                    + " supply1=" + game.battle.SupplyUsed(1) + "/" + game.battle.SupplyCap(1)
                    + " battalions0=" + game.battle.BattalionCount(0)
                    + " battalions1=" + game.battle.BattalionCount(1)
                    + " rssMB=" + RssMb());
            }
            if (game.battle.over) { endWhy = "match-over"; break; }
        }
        game.battle.running = false;
        float endT = game.battle.matchElapsed;
        Debug.Log("[STALE]|MATCH-END|end=" + endWhy + " matchElapsed=" + F(endT)
            + " realSecs=" + F(Time.realtimeSinceStartup - real0) + " " + DtStats()
            + " over=" + game.battle.over + " screen=" + game.CurrentScreen
            + " entities=" + game.battle.entities.Count + " deadReleased=" + game.battle.deadReleased
            + " rssMB=" + RssMb());
        Debug.Log("[STALE]|MATCH-KINGS|king0-player hp=" + F(k0.hp) + "/" + F(k0.maxHp)
            + " firstDamageT=" + F(kingDmg0) + " shielded=" + game.battle.KingShielded(k0)
            + " king1-cpu hp=" + F(k1.hp) + "/" + F(k1.maxHp)
            + " firstDamageT=" + F(kingDmg1) + " shielded=" + game.battle.KingShielded(k1));
        // crossed accounting
        for (int team = 0; team < 2; team++)
        {
            int spawned = 0, crossed = 0;
            float firstCross = -1f;
            var byKind = new Dictionary<string, int>();
            foreach (var kv in tracks)
            {
                if (kv.Value.team != team) continue;
                spawned++;
                if (kv.Value.crossed)
                {
                    crossed++;
                    if (firstCross < 0f || kv.Value.crossT < firstCross) firstCross = kv.Value.crossT;
                    int c; byKind.TryGetValue(kv.Value.kind, out c); byKind[kv.Value.kind] = c + 1;
                }
            }
            string kinds = "";
            foreach (var kv in byKind) kinds += " " + kv.Key + "=" + kv.Value;
            Debug.Log("[STALE]|MATCH-CROSSED|team=" + team + " crossedEver=" + crossed
                + " spawnedCombat=" + spawned + " firstCrossT=" + F(firstCross) + " byKind:" + kinds);
        }
        Debug.Log("[STALE]|MATCH-FINAL-CENSUS|t=" + F(endT) + " " + Census(game, tracks));
        // bridge-zone detail: who is sitting at each bridge, looking at what
        foreach (float bx in new[] { -BattleManager.BridgeX, BattleManager.BridgeX })
        {
            int[] inZone = new int[2]; int[] inRiverBand = new int[2];
            var tgt = new Dictionary<string, int>();
            foreach (var e in game.battle.entities)
            {
                if (e == null || !IsCombatUnit(e) || !e.Alive) continue;
                if (Mathf.Abs(e.Pos.x - bx) > 6f || Mathf.Abs(e.Pos.z) > 20f) continue;
                inZone[e.team]++;
                if (Mathf.Abs(e.Pos.z) <= BattleManager.RiverHalf) inRiverBand[e.team]++;
                string key = "team" + e.team + "->" + (e.target == null ? "none"
                    : e.target.isUnit ? "enemyUnit" : "bldg:" + e.target.kind);
                int c; tgt.TryGetValue(key, out c); tgt[key] = c + 1;
            }
            string ts = "";
            foreach (var kv in tgt) ts += " " + kv.Key + "=" + kv.Value;
            Debug.Log("[STALE]|MATCH-BRIDGE|bx=" + F(bx) + " zoneUnits0=" + inZone[0]
                + " zoneUnits1=" + inZone[1] + " riverBand0=" + inRiverBand[0]
                + " riverBand1=" + inRiverBand[1] + " targets:" + ts);
        }
        foreach (var bat in game.battle.battalions)
        {
            int batAlive = 0;
            foreach (var m in bat.members) if (m != null && m.Alive) batAlive++;
            if (batAlive == 0) continue;
            Debug.Log("[STALE]|MATCH-BATTALION|team=" + bat.team + " kind=" + bat.kind
                + " alive=" + batAlive + "/" + bat.members.Count
                + " centroid=" + V(game.battle.BattalionCentroid(bat))
                + " attackTarget=" + (bat.attackTarget == null ? "none"
                    : bat.attackTarget.kind + "/team" + bat.attackTarget.team + "@" + V(bat.attackTarget.Pos)
                      + " hp=" + F(bat.attackTarget.hp))
                + " hasDest=" + bat.hasDest + " dest=" + V(bat.dest));
        }
        // archertower final state
        foreach (var e in game.battle.entities)
            if (e != null && e.kind == "archertower")
                Debug.Log("[STALE]|MATCH-ARCHERTOWER|team=" + e.team + " pos=" + V(e.Pos)
                    + " hp=" + F(e.hp) + "/" + F(e.maxHp) + " alive=" + e.Alive + " garrison=" + e.garrison);
    }
    static long RssMb()
    {
        try { return System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024); }
        catch { return -1; }
    }
    string Census(GameBootstrap game, Dictionary<Entity, Track> tracks)
    {
        // per team: alive combat, bank south/river/north, target census, order census
        string outp = "";
        for (int team = 0; team < 2; team++)
        {
            int alive = 0, south = 0, river = 0, north = 0;
            int tgtUnit = 0, tgtKing = 0, tgtArcherTower = 0, tgtBldg = 0, tgtNone = 0;
            int atkOrd = 0, moveOrd = 0, hold = 0;
            foreach (var e in game.battle.entities)
            {
                if (e == null || !IsCombatUnit(e) || !e.Alive || e.team != team) continue;
                alive++;
                if (e.Pos.z < -BattleManager.RiverHalf) south++;
                else if (e.Pos.z > BattleManager.RiverHalf) north++;
                else river++;
                var t = e.target;
                if (t == null) tgtNone++;
                else if (t.kind == "king") tgtKing++;
                else if (t.kind == "archertower") tgtArcherTower++;
                else if (t.isUnit) tgtUnit++;
                else tgtBldg++;
                if (e.attackOrder) atkOrd++;
                else if (e.hasOrder) moveOrd++;
                else if (e.holdPosition) hold++;
            }
            int crossedEver = 0, spawned = 0;
            foreach (var kv in tracks)
                if (kv.Value.team == team) { spawned++; if (kv.Value.crossed) crossedEver++; }
            outp += "team" + team + "[alive=" + alive + " south/river/north=" + south + "/" + river + "/" + north
                + " tgt unit/king/archertower/bldg/none=" + tgtUnit + "/" + tgtKing + "/" + tgtArcherTower + "/" + tgtBldg + "/" + tgtNone
                + " ord atk/move/hold=" + atkOrd + "/" + moveOrd + "/" + hold
                + " crossedEver=" + crossedEver + "/" + spawned + "] ";
        }
        return outp;
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[STALE] FATAL no GameBootstrap"); Finish(); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        Debug.Log("[STALE] BEGIN phase=" + phase);
        if (phase == "all" || phase == "disc")
        {
            yield return StartCoroutine(Disc1(game));
            yield return StartCoroutine(Disc10(game));
        }
        if (phase == "all" || phase == "match")
            yield return StartCoroutine(Match(game));
        Debug.Log("[STALE] DONE phase=" + phase);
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
