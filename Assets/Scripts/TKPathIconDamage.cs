using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkPathIconDamage -tkPhase before|after (2026-12-25, Instinct 186626):
// 1) battalion PathGrid bridge-lane closure (grid queries + live battalion
//    sideways order across the raised lane + live cross-river order),
// 2) wall build-card icon framing (portrait texture pixel bbox + menu shot),
// 3) damage-branch audit live checks (meteor / ship cannon / firemage
//    splash neighbour / hold-branch counter / hero ability).
// Same driver runs before and after the fix; raw numbers only.
// Inert without the arg. No APK, nothing sent, no phone test.
public class TKPathIconDamage : MonoBehaviour
{
    static string phase = "after";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var args = System.Environment.GetCommandLineArgs();
        bool on = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-tkPathIconDamage") on = true;
            if (args[i] == "-tkPhase" && i + 1 < args.Length) phase = args[i + 1];
        }
        if (!on) return;
        var go = new GameObject("TKPathIconDamage");
        DontDestroyOnLoad(go);
        go.AddComponent<TKPathIconDamage>();
    }
    static string F(float v) { return v.ToString("F3"); }
    static string V(Vector3 v) { return "(" + F(v.x) + "," + F(v.y) + "," + F(v.z) + ")"; }
    string ShotDir()
    {
        string dir = Path.Combine(Application.dataPath, "../../screenshots");
        Directory.CreateDirectory(dir);
        return dir;
    }
    void Shot(GameBootstrap game, string name, Vector3 pos, Vector3 look, int w = 2048, int h = 932)
    {
        try
        {
            var cam = game.Cam;
            cam.transform.position = pos;
            cam.transform.LookAt(look, Vector3.up);
            var rt = new RenderTexture(w, h, 24);
            float prevAspect = cam.aspect;
            cam.aspect = w / (float)h;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            cam.aspect = prevAspect;
            File.WriteAllBytes(Path.Combine(ShotDir(), name), tex.EncodeToPNG());
            Destroy(tex); Destroy(rt);
            Debug.Log("[PID] SHOT " + name);
        }
        catch (System.Exception ex) { Debug.Log("[PID] SHOT-FAIL " + name + " " + ex.Message); }
    }
    // raised bridge lane: on the deck lane (|x-bx|<=2.7) outside the river
    // band with deck height > 0.4 - the cells NavGrid closed in the wall
    // round and the rail guard physically defends.
    static bool InRaisedLane(Vector3 p)
    {
        float bx = Mathf.Abs(p.x + BattleManager.BridgeX) < Mathf.Abs(p.x - BattleManager.BridgeX)
            ? -BattleManager.BridgeX : BattleManager.BridgeX;
        return Mathf.Abs(p.x - bx) <= 2.7f
            && Mathf.Abs(p.z) > BattleManager.RiverHalf
            && BattleManager.BridgeDeckY(p.x, p.z) > 0.4f;
    }
    void GridQuery(GameBootstrap g, string tag, Vector3 from, Vector3 to)
    {
        var path = g.battle.FindPath(from, to);
        float len = 0f; int wpLane = 0, segLaneSamples = 0, segSamples = 0;
        string wps = "";
        if (path != null)
        {
            for (int i = 0; i < path.Count; i++)
            {
                wps += " " + V(path[i]);
                if (InRaisedLane(path[i])) wpLane++;
                if (i > 0)
                {
                    float d = Vector3.Distance(path[i - 1], path[i]);
                    len += d;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(d / 0.2f));
                    for (int s = 0; s <= steps; s++)
                    {
                        segSamples++;
                        if (InRaisedLane(Vector3.Lerp(path[i - 1], path[i], s / (float)steps)))
                            segLaneSamples++;
                    }
                }
            }
        }
        Debug.Log("[PID]|GRID-" + tag + "|from=" + V(from) + " to=" + V(to)
            + " waypoints=" + (path == null ? -1 : path.Count)
            + " pathLen=" + F(len) + " wpInRaisedLane=" + wpLane
            + " segSamplesInRaisedLane=" + segLaneSamples + "/" + segSamples
            + " wps:" + wps);
    }
    void LaneCellCensus(GameBootstrap g)
    {
        var grid = g.battle.Grid;
        foreach (float bx in new[] { -BattleManager.BridgeX, BattleManager.BridgeX })
        foreach (float sz in new[] { -1f, 1f })
        {
            int total = 0, blocked = 0;
            for (int cz = 0; cz < grid.H; cz++)
            for (int cx = 0; cx < grid.W; cx++)
            {
                Vector3 c = grid.CellToWorld(cx, cz);
                if (Mathf.Abs(c.x - bx) > 2.7f) continue;
                if (sz * c.z <= BattleManager.RiverHalf) continue;
                if (BattleManager.BridgeDeckY(c.x, c.z) <= 0.4f) continue;
                total++;
                if (grid.Blocked(cx, cz)) blocked++;
            }
            Debug.Log("[PID]|LANE-CELLS|bx=" + F(bx) + " side=" + (sz < 0 ? "south" : "north")
                + " raisedLaneCells=" + total + " blocked=" + blocked);
        }
        // river beside the deck: water cells at |x-bx| in [3,6.6], z=0 row
        int wTotal = 0, wBlocked = 0;
        for (int cx = 0; cx < grid.W; cx++)
        {
            Vector3 c = grid.CellToWorld(cx, 0);
            int cz; grid.WorldToCell(new Vector3(c.x, 0, 0f), out int dummy, out cz);
            c = grid.CellToWorld(cx, cz);
            float off = Mathf.Abs(Mathf.Abs(c.x) - BattleManager.BridgeX);
            if (off < 3f || off > 6.6f) continue;
            wTotal++;
            if (grid.Blocked(cx, cz)) wBlocked++;
        }
        Debug.Log("[PID]|RIVER-BESIDE-DECK|z0CellsOff3to6.6=" + wTotal + " blocked=" + wBlocked);
    }
    Battalion MakeBattalion(GameBootstrap g, Vector3 centroid, Vector3 facing, int soldiers)
    {
        var bat = g.battle.SpawnBattalion(0, UnitDef.Get("swordsman"), 1, centroid, soldiers);
        bat.facing = facing;
        foreach (var m in bat.members)
        {
            Vector3 p = BattleManager.SlotWorld(bat, centroid, m.slot);
            p.y = BattleManager.GroundHeightAt(p.x, p.z);
            m.transform.position = p;
            m.prevPos = p; m.groundY = p.y; m.groundFrame = Time.frameCount;
            m.hp = m.maxHp = 100000f;
            m.holdPosition = true; m.anchorPos = p; m.hasAnchor = true; m.hasOrder = false;
        }
        bat.dest = centroid; bat.hasDest = false;
        return bat;
    }
    IEnumerator WatchBattalion(GameBootstrap g, Battalion bat, Vector3 dest, string tag, float limit)
    {
        g.battle.OrderBattalion(bat, dest);
        string wps = "";
        if (bat.path != null) foreach (var w in bat.path) wps += " " + V(w);
        Debug.Log("[PID]|BAT-" + tag + "|dest=" + V(dest) + " pathWp=" + (bat.path == null ? -1 : bat.path.Count)
            + " members=" + bat.members.Count + " wps:" + wps);
        g.battle.running = true; g.battle.speedMul = 3f;
        float t = 0f, nextLog = 0f;
        int laneFrames = 0, memberFrames = 0, frames = 0;
        float maxRiverOff = 0f;
        Vector3 anchor = g.battle.BattalionCentroid(bat);
        float anchorT = 0f, longestStall = 0f;
        string samples = "";
        while (t < limit)
        {
            yield return null;
            float dt = Time.deltaTime * g.battle.speedMul;
            t += dt; frames++;
            int ordered = 0;
            foreach (var m in bat.members)
            {
                if (!m.Alive) continue;
                memberFrames++;
                if (InRaisedLane(m.Pos)) laneFrames++;
                if (Mathf.Abs(m.Pos.z) < BattleManager.RiverHalf)
                {
                    float bx = Mathf.Abs(m.Pos.x + BattleManager.BridgeX) < Mathf.Abs(m.Pos.x - BattleManager.BridgeX)
                        ? -BattleManager.BridgeX : BattleManager.BridgeX;
                    maxRiverOff = Mathf.Max(maxRiverOff, Mathf.Abs(m.Pos.x - bx));
                }
                if (m.hasOrder) ordered++;
            }
            Vector3 c = g.battle.BattalionCentroid(bat);
            if (Vector3.Distance(c, anchor) > 0.5f) { anchor = c; anchorT = t; }
            else longestStall = Mathf.Max(longestStall, t - anchorT);
            if (t >= nextLog) { samples += " t=" + F(t) + ":" + V(c) + "/ord" + ordered; nextLog += 3f; }
            if (ordered == 0) break;
        }
        g.battle.running = false;
        int arrived = 0; float maxSlotDist = 0f;
        foreach (var m in bat.members)
        {
            if (!m.Alive) continue;
            float d = Vector3.Distance(m.Pos, BattleManager.SlotWorld(bat, dest, m.slot));
            maxSlotDist = Mathf.Max(maxSlotDist, d);
            if (d < 1.5f) arrived++;
        }
        Debug.Log("[PID]|BAT-" + tag + "|gameT=" + F(t) + " frames=" + frames
            + " centroidFinal=" + V(g.battle.BattalionCentroid(bat))
            + " arrivedSlots=" + arrived + "/" + bat.members.Count
            + " maxSlotDist=" + F(maxSlotDist)
            + " memberFramesInRaisedLane=" + laneFrames + "/" + memberFrames
            + " maxRiverLaneOffset=" + F(maxRiverOff)
            + " longestCentroidStallS=" + F(longestStall)
            + " pathIx=" + bat.pathIx + " samples:" + samples);
    }
    void RemoveBattalion(GameBootstrap g, Battalion bat)
    {
        foreach (var m in new List<Entity>(bat.members)) g.battle.RemoveEntityForTest(m);
        g.battle.battalions.Remove(bat);
    }
    // run the battle until watch.hp drops (first hit) or timeout; returns drop
    IEnumerator WaitFirstDrop(GameBootstrap g, Entity watch, float hp0, float limit, System.Action<float> done)
    {
        g.battle.running = true; g.battle.speedMul = 2f;
        float t = 0f;
        while (t < limit && watch.hp >= hp0 - 0.001f)
        {
            yield return null;
            t += Time.deltaTime * g.battle.speedMul;
        }
        g.battle.running = false;
        done(hp0 - watch.hp);
        Debug.Log("[PID]|WAITDROP|kind=" + watch.kind + " gameT=" + F(t) + " drop=" + F(hp0 - watch.hp));
    }
    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[PID] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        Loc.SetLangSession(Loc.Ar);
        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false;
        game.battle.fogOff = true;
        game.battle.elixirP = 100000f;
        Debug.Log("[PID] BEGIN phase=" + phase + " supplyDmg=" + F(game.battle.supplyDmg[0]) + "/" + F(game.battle.supplyDmg[1])
            + " deckY(27,-13)=" + F(BattleManager.BridgeDeckY(27f, -13f))
            + " deckY(27,-16)=" + F(BattleManager.BridgeDeckY(27f, -16f))
            + " deckY(27,-20)=" + F(BattleManager.BridgeDeckY(27f, -20f)));

        // ---- 2) wall card icon: menu shot + portrait pixel census ----
        var menuBtn = GameObject.Find("BuildMenuButton");
        if (menuBtn != null) menuBtn.GetComponent<Button>().onClick.Invoke();
        yield return null;
        // Instinct 186704: census EVERY defense card the same way, so the
        // wall subject can be matched to its neighbours' occupancy.
        // 2026-12-25 icon-air round: census ALL build-menu cards across
        // all four tabs (same measurement), hospital/port reframed to
        // match tower/wall air; others measured/reported only. Cards of
        // inactive tabs are inactive GameObjects (Find misses them), so
        // each tab is opened, its cards censused, then shot.
        foreach (var iconTab in new[] {
            new[] { "soldiers", "barracks", "archery", "knighthall", "forge" },
            new[] { "defense", "archertower", "wall", "hospital", "port" },
            new[] { "economy", "farm", "elixirstore", "elixirmine", "meatstore",
                    "waterworks", "sawmill", "hunterhut", "fishery", "cookhouse" },
            new[] { "magic", "dragonroost" } })
        {
        var tabBtn = GameObject.Find("BuildTab_" + iconTab[0]);
        if (tabBtn != null) tabBtn.GetComponent<Button>().onClick.Invoke();
        yield return null;
        for (int ik = 1; ik < iconTab.Length; ik++)
        {
        var iconKind = iconTab[ik];
        var wallCard = GameObject.Find("Build_" + iconKind);
        RawImage portrait = null;
        if (wallCard != null)
            foreach (var ri in wallCard.GetComponentsInChildren<RawImage>(true))
                if (ri.texture != null) portrait = ri;
        if (portrait != null && portrait.texture is RenderTexture)
        {
            var rt = (RenderTexture)portrait.texture;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            var px = tex.GetPixels();
            var bg = px[0];
            int minX = rt.width, maxX = -1, minY = rt.height, maxY = -1, opaque = 0;
            double lum = 0;
            for (int y = 0; y < rt.height; y++)
            for (int x = 0; x < rt.width; x++)
            {
                var c = px[y * rt.width + x];
                if (c.a < 0.05f) continue;
                float dcol = Mathf.Abs(c.r - bg.r) + Mathf.Abs(c.g - bg.g) + Mathf.Abs(c.b - bg.b);
                if (bg.a > 0.05f && dcol < 0.08f) continue;
                opaque++;
                lum += 0.299 * c.r + 0.587 * c.g + 0.114 * c.b;
                if (x < minX) minX = x; if (x > maxX) maxX = x;
                if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
            var prt = portrait.GetComponent<RectTransform>();
            var cardRt = wallCard.GetComponent<RectTransform>();
            float bw = (maxX - minX + 1) / (float)rt.width;
            float bh = (maxY - minY + 1) / (float)rt.height;
            Debug.Log("[PID]|ICON|tab=" + iconTab[0] + " kind=" + iconKind + " tex=" + rt.width + "x" + rt.height
                + " portraitRect=" + F(prt.sizeDelta.x) + "x" + F(prt.sizeDelta.y)
                + " cardRect=" + F(cardRt.sizeDelta.x) + "x" + F(cardRt.sizeDelta.y)
                + " opaqueFrac=" + F(opaque / (float)px.Length)
                + " alphaBBoxX=" + minX + ".." + maxX + " (" + F(bw) + " of portrait width, "
                + F(bw * prt.sizeDelta.x / cardRt.sizeDelta.x) + " of card width)"
                + " alphaBBoxY=" + minY + ".." + maxY + " (" + F(bh) + " of portrait height, "
                + F(bh * prt.sizeDelta.y / cardRt.sizeDelta.y) + " of card height, y0=bottom)"
                + " meanLumOpaque=" + F(opaque > 0 ? (float)(lum / opaque) : 0f));
            File.WriteAllBytes(Path.Combine(ShotDir(), "pathicon-" + iconKind + "-portrait-" + phase + "-20261225.png"),
                tex.EncodeToPNG());
            Destroy(tex);
        }
        else Debug.Log("[PID]|ICON|kind=" + iconKind + " no portrait texture found card=" + (wallCard != null));
        }
        Shot(game, "pathicon-buildmenu-" + iconTab[0] + "-" + phase + "-20261225.png",
            new Vector3(0, 52, -97), new Vector3(0, 0, -46));
        // Instinct 186728: judge card size at true phone resolution
        // (2340x1080), not the 2048-wide frame.
        Shot(game, "pathicon-phone2340-" + iconTab[0] + "-" + phase + "-20261225.png",
            new Vector3(0, 52, -97), new Vector3(0, 0, -46), 2340, 1080);
        if (iconTab[0] == "defense")
            Shot(game, "pathicon-buildmenu-" + phase + "-20261225.png",
                new Vector3(0, 52, -97), new Vector3(0, 0, -46));
        }
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkIconOnly") { Debug.Log("[PID] DONE phase=" + phase + " iconOnly");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.Exit(0); // ExitPlaymode left batchmode hanging after DONE (186704 run)
#endif
                yield break; }

        // ---- 1a) PathGrid queries ----
        LaneCellCensus(game);
        GridQuery(game, "SIDEWAYS-EAST", new Vector3(18, 0, -13), new Vector3(36, 0, -13));
        GridQuery(game, "SIDEWAYS-WEST", new Vector3(-36, 0, 13), new Vector3(-18, 0, 13));
        GridQuery(game, "CROSS-RIVER", new Vector3(27, 0, -24), new Vector3(27, 0, 24));
        GridQuery(game, "CROSS-DIAG", new Vector3(10, 0, -24), new Vector3(44, 0, 24));
        GridQuery(game, "TO-LANE-CENTRE", new Vector3(18, 0, -13), new Vector3(27, 0, -13));

        // ---- 1b) live battalion sideways across the raised lane ----
        var batSide = MakeBattalion(game, new Vector3(18, 0, -13), Vector3.right, 6);
        yield return WatchBattalion(game, batSide, new Vector3(36, 0, -13), "SIDEWAYS", 45f);
        Shot(game, "pathicon-bat-sideways-" + phase + "-20261225.png",
            new Vector3(27, 34, -44), new Vector3(27, 0, -14));
        RemoveBattalion(game, batSide);

        // ---- 1c) live battalion cross-river via ramp feet ----
        var batCross = MakeBattalion(game, new Vector3(27, 0, -24), Vector3.forward, 6);
        yield return WatchBattalion(game, batCross, new Vector3(27, 0, 24), "CROSS", 75f);
        Shot(game, "pathicon-bat-cross-" + phase + "-20261225.png",
            new Vector3(27, 40, -30), new Vector3(27, 0, 6));
        RemoveBattalion(game, batCross);

        // ---- 1d) battalion already ON the raised lane, ordered sideways ----
        var batDeck = MakeBattalion(game, new Vector3(27, 0, -13), Vector3.right, 6);
        yield return WatchBattalion(game, batDeck, new Vector3(36, 0, -13), "ON-DECK-SIDEWAYS", 45f);
        RemoveBattalion(game, batDeck);

        // ---- 3) damage branches, live ----
        var wallA = game.PlaceBuilding(0, "wall", new Vector3(36, 0, -18), 0f);
        var wallB = game.PlaceBuilding(0, "wall", new Vector3(46.025f, 0, -18), 0f);
        foreach (var w in new[] { wallA, wallB })
            if (w != null) { w.constructT = 0; w.hp = w.maxHp; }
        Debug.Log("[PID]|DMG-SETUP|wallA=" + (wallA != null ? V(wallA.Pos) + " hp=" + F(wallA.hp) : "NULL")
            + " wallB=" + (wallB != null ? V(wallB.Pos) : "NULL")
            + " supplyDmg=" + F(game.battle.supplyDmg[0]) + "/" + F(game.battle.supplyDmg[1]));
        if (wallA != null)
        {
            // meteor on the wall (260 raw in code)
            float hp0 = wallA.hp;
            game.battle.CastMeteor(wallA.Pos, 1, true);
            Debug.Log("[PID]|DMG-METEOR|wallHp " + F(hp0) + "->" + F(wallA.hp)
                + " drop=" + F(hp0 - wallA.hp) + " tableExpect=260*1.0=260.000"
                + " tableRate=" + F(BattleManager.WallDamageMultiplier("meteor")));
            wallA.hp = wallA.maxHp;

            // ship cannon vs wall (e.dmg raw, direct hp-= in code)
            var ship = game.battle.SpawnShip(1);
            ship.transform.position = new Vector3(36, 0.15f, -11);
            ship.prevPos = ship.Pos;
            ship.speed = 0f; ship.atSea = true; ship.attackCd = 0f; // pinned: sailing away masked the shot in the before run
            string near = "";
            foreach (var e in game.battle.entities)
                if (e.team == 0 && e.Alive && Vector3.Distance(e.Pos, ship.Pos) < 10f)
                    near += " " + e.kind + "@" + V(e.Pos) + "d=" + F(Vector3.Distance(e.Pos, ship.Pos));
            Debug.Log("[PID]|DMG-SHIP-NEAR|" + near);
            hp0 = wallA.hp;
            float shipDmg = ship.dmg;
            float drop = 0f;
            yield return WaitFirstDrop(game, wallA, hp0, 6f, d => drop = d);
            Debug.Log("[PID]|DMG-SHIP|shipDmg=" + F(shipDmg) + " wallDrop=" + F(drop)
                + " tableExpect=" + F(shipDmg * 2.0f) + " tableRate=" + F(BattleManager.WallDamageMultiplier("ship"))
                + " shipRateSecs=" + F(ship.rate) + " shipPos=" + V(ship.Pos));
            // Instinct 186664: catapult rate must stay the best siege.
            var catDef = UnitDef.Get("catapult");
            Debug.Log("[PID]|DMG-TABLE|catapultRate=" + F(BattleManager.WallDamageMultiplier("catapult"))
                + " catapultDmg=" + F(catDef.dmg) + " catapultRateSecs=" + F(catDef.rate)
                + " catapultSecsToBreak=" + BattleManager.SecondsToBreak("catapult", 1)
                + " shipSecsToBreak=" + F(BattleManager.WallHitPoints / (shipDmg / ship.rate * BattleManager.WallDamageMultiplier("ship")))
                + " meteorRate=" + F(BattleManager.WallDamageMultiplier("meteor"))
                + " swordsmanRate=" + F(BattleManager.WallDamageMultiplier("swordsman")));
            game.battle.RemoveEntityForTest(ship);
            wallA.hp = wallA.maxHp;

            // firemage splash: primary target is a pinned swordsman at the
            // wall face; the wall is a splash neighbour (0.6 x dmg in code)
            var pin = game.battle.SpawnUnit(0, UnitDef.Get("swordsman"), new Vector3(36, 0, -16.6f));
            pin.hp = pin.maxHp = 100000f; pin.speed = 0f;
            pin.holdPosition = true; pin.anchorPos = pin.Pos; pin.hasAnchor = true;
            var mage = game.battle.SpawnUnit(1, UnitDef.Get("firemage"), new Vector3(36, 0, -12f));
            mage.hp = mage.maxHp = 100000f; mage.speed = 0f;
            game.battle.OrderAttackUnits(new List<Entity> { mage }, pin);
            hp0 = wallA.hp;
            float mageDmg = mage.dmg;
            drop = 0f;
            yield return WaitFirstDrop(game, wallA, hp0, 12f, d => drop = d);
            Debug.Log("[PID]|DMG-SPLASH|mageDmg=" + F(mageDmg) + " wallDrop=" + F(drop)
                + " rawSplashExpect=" + F(mageDmg * 0.6f)
                + " tableExpect=" + F(mageDmg * 0.6f * 0.10f)
                + " pinHp=" + F(pin.hp) + " magePos=" + V(mage.Pos) + " pinPos=" + V(pin.Pos));
            game.battle.RemoveEntityForTest(mage);
            game.battle.RemoveEntityForTest(pin);
            wallA.hp = wallA.maxHp;
        }

        // hold-branch counter: holding swordsman vs archer (table x2.00)
        var holder = game.battle.SpawnUnit(1, UnitDef.Get("swordsman"), new Vector3(48, 0, -30));
        holder.hp = holder.maxHp = 100000f; holder.speed = 0f;
        holder.holdPosition = true; holder.anchorPos = holder.Pos; holder.hasAnchor = true;
        var archer = game.battle.SpawnUnit(0, UnitDef.Get("archer"), new Vector3(48, 0, -31f));
        archer.hp = archer.maxHp = 100000f; archer.speed = 0f;
        archer.holdPosition = true; archer.anchorPos = archer.Pos; archer.hasAnchor = true;
        {
            float hp0 = archer.hp, drop = 0f;
            yield return WaitFirstDrop(game, archer, hp0, 12f, d => drop = d);
            Debug.Log("[PID]|DMG-HOLD-COUNTER|holderDmg=" + F(holder.dmg) + " archerDrop=" + F(drop)
                + " tableExpect=" + F(holder.dmg * 2f)
                + " holderTarget=" + (holder.target != null ? holder.target.kind : "null"));
        }
        game.battle.RemoveEntityForTest(holder);
        game.battle.RemoveEntityForTest(archer);

        // hero ability vs a 100 hp enemy unit (160 raw hp-= in code)
        var hero = game.battle.SpawnHero(0);
        if (hero != null)
        {
            hero.transform.position = new Vector3(-48, 0, -30);
            hero.prevPos = hero.Pos;
            var victim = game.battle.SpawnUnit(1, UnitDef.Get("swordsman"), new Vector3(-48, 0, -33));
            victim.hp = 100f; victim.maxHp = 100000f; victim.speed = 0f;
            var m = typeof(GameBootstrap).GetMethod("OnHeroAbility",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (m != null) m.Invoke(game, null);
            Debug.Log("[PID]|DMG-HERO|victimHpAfter=" + F(victim.hp) + " dead=" + victim.dead
                + " downed=" + victim.downed + " alive=" + victim.Alive
                + " heroPos=" + V(hero.Pos) + " victimPos=" + V(victim.Pos));
            game.battle.RemoveEntityForTest(victim);
            game.battle.RemoveEntityForTest(hero);
        }
        else Debug.Log("[PID]|DMG-HERO|no hero spawned");

        Debug.Log("[PID] DONE phase=" + phase);
        yield return null;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0); // ExitPlaymode left batchmode hanging after DONE (186704 run)
#endif
        Application.Quit();
    }
}
