using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkWallFix (2026-12-25, Instinct 186560-186563/186568/186573/186578):
// patch 151 + wall blocking (seam / L corner), price one-source, rebuilt
// segment dims, decor clearing, drag regression. Raw numbers only: unit
// positions sampled per frame, crossings counted from those positions.
// Inert without the arg. No APK, nothing sent, no phone test.
public class TKWallFix : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkWallFix")
            {
                var go = new GameObject("TKWallFix");
                DontDestroyOnLoad(go);
                go.AddComponent<TKWallFix>();
                return;
            }
    }
    static string F(float v) { return v.ToString("F3"); }
    static string V(Vector3 v) { return "(" + F(v.x) + "," + F(v.y) + "," + F(v.z) + ")"; }

    void Shot(GameBootstrap game, string name, Vector3 pos, Vector3 look)
    {
        try
        {
            var cam = game.Cam;
            cam.transform.position = pos;
            cam.transform.LookAt(look, Vector3.up);
            var rt = new RenderTexture(2048, 932, 24);
            float prevAspect = cam.aspect;
            cam.aspect = 2048f / 932f;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(2048, 932, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 2048, 932), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            cam.aspect = prevAspect;
            string dir = Path.Combine(Application.dataPath, "../../screenshots");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToPNG());
            Destroy(tex); Destroy(rt);
            Debug.Log("[WF] SHOT " + name + " cam=" + V(pos) + " look=" + V(look));
        }
        catch (System.Exception ex) { Debug.Log("[WF] SHOT-FAIL " + name + " " + ex.Message); }
    }

    Bounds ModelBounds(Entity e)
    {
        bool any = false; Bounds b = new Bounds();
        var root = e.model != null ? e.model : e.gameObject;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || !r.enabled) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }
    List<Entity> Walls(GameBootstrap g, int team = 0)
    {
        var l = new List<Entity>();
        foreach (var e in g.battle.entities) if (!e.isUnit && e.Alive && e.kind == "wall" && e.team == team) l.Add(e);
        return l;
    }
    void ClearWalls(GameBootstrap g)
    {
        foreach (var e in Walls(g)) g.battle.RemoveEntityForTest(e);
        g.battle.InvalidatePaths();
    }
    string GhostDump(GameBootstrap g)
    {
        string s = "ghosts=" + g.WallGhostCount + " placeable=" + g.WallPlaceable
            + " costShown=" + g.WallDragCostShown + " label=[" + g.WallCostLabelText + "] pattern=";
        for (int i = 0; i < g.WallGhostCount; i++) s += g.WallGhostGreenAt(i) ? "G" : "R";
        s += " pos=";
        for (int i = 0; i < g.WallGhostCount; i++) s += V(g.WallGhostPosAt(i)) + " ";
        return s;
    }
    GameObject wallCardGo;
    void EnterWallPlacing(GameBootstrap g, string tag)
    {
        g.battle.elixirP = 100000f; // GoldCap (3600) caps it while running; tests fund explicitly
        // a wall costs wood and iron as well as elixir now, so a test that funds the row funds all three
        g.battle.FundMaterialsForTest();
        if (wallCardGo == null) wallCardGo = GameObject.Find("Build_wall");
        if (wallCardGo != null) wallCardGo.GetComponent<Button>().onClick.Invoke();
        Debug.Log("[WF]|" + tag + "|wallCard=" + (wallCardGo != null) + " placingKind=" + g.PlacingKind);
    }
    bool InsideAnyWall(GameBootstrap g, Vector3 p)
    {
        foreach (var e in Walls(g))
            if (Mathf.Abs(p.x - e.Pos.x) < e.footprintHalfX && Mathf.Abs(p.z - e.Pos.z) < e.footprintHalfZ)
                return true;
        return false;
    }
    // Run the battle and watch one unit: sample positions, count segment
    // crossings of the wall line(s) and frames spent inside a footprint.
    IEnumerator WatchUnit(GameBootstrap g, Entity u, string tag, float limit,
        float lineZ, float lineX0, float lineX1, float lineX, float lineZ0, float lineZ1)
    {
        g.battle.running = true; g.battle.speedMul = 2f;
        float t = 0f, nextLog = 0f;
        Vector3 prev = u.Pos; float minZ = u.Pos.z; int crossings = 0, inside = 0, frames = 0;
        string samples = "";
        while (t < limit && u != null && u.Alive && (u.hasOrder || u.attackOrder))
        {
            yield return null;
            float dt = Time.deltaTime * g.battle.speedMul;
            t += dt; frames++;
            Vector3 p = u.Pos;
            if (p.z < minZ) minZ = p.z;
            if (InsideAnyWall(g, p)) inside++;
            if (lineZ > -900f && (prev.z - lineZ) * (p.z - lineZ) < 0f)
            {
                float f = (lineZ - prev.z) / (p.z - prev.z);
                float cx = prev.x + (p.x - prev.x) * f;
                if (cx >= lineX0 && cx <= lineX1) crossings++;
            }
            if (lineX > -900f && (prev.x - lineX) * (p.x - lineX) < 0f)
            {
                float f = (lineX - prev.x) / (p.x - prev.x);
                float cz = prev.z + (p.z - prev.z) * f;
                if (cz >= lineZ0 && cz <= lineZ1) crossings++;
            }
            if (t >= nextLog) { samples += " t=" + F(t) + ":" + V(p); nextLog += 2f; }
            prev = p;
        }
        g.battle.running = false;
        string near = "";
        if (u != null)
        {
            var sorted = new List<Entity>(g.battle.entities);
            sorted.Sort((a, b2) => Vector3.Distance(a.Pos, u.Pos).CompareTo(Vector3.Distance(b2.Pos, u.Pos)));
            int shown = 0;
            foreach (var e in sorted)
            {
                if (e == u || shown >= 4) continue;
                near += " " + e.kind + "/t" + e.team + "@" + V(e.Pos) + " d=" + F(Vector3.Distance(e.Pos, u.Pos));
                shown++;
            }
            near += " target=" + (u.target != null ? u.target.kind + "@" + V(u.target.Pos) : "null")
                  + " vel=" + V(u.vel) + " orderPos=" + V(u.orderPos);
        }
        Debug.Log("[WF]|" + tag + "|near:" + near);
        Debug.Log("[WF]|" + tag + "|gameT=" + F(t) + " frames=" + frames
            + " final=" + (u != null ? V(u.Pos) : "gone") + " minZ=" + F(minZ)
            + " segmentCrossings=" + crossings + " insideFootprintFrames=" + inside
            + " hasOrder=" + (u != null && u.hasOrder) + " samples:" + samples);
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[WF] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        Loc.SetLangSession(Loc.Ar);
        game.playerCiv = 0;
        game.StartBattle(); // prints [TKWALL] from patch 151
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false;
        game.battle.fogOff = true;
        game.battle.elixirP = 100000f;
        Debug.Log("[WF] BEGIN wallCost=" + BattleManager.BuildCost("wall")
            + " wallHp=" + BattleManager.WallHitPoints
            + " report=[" + BattleManager.WallBreakReport() + "]"
            + " decorTrees=" + game.DecorTreeTotal
            + " wallCount0=" + game.battle.WallCount(0));

        // ---- 1) build menu card price (one source) ----
        var menuBtn = GameObject.Find("BuildMenuButton");
        if (menuBtn != null) menuBtn.GetComponent<Button>().onClick.Invoke();
        var tabBtn = GameObject.Find("BuildTab_defense");
        if (tabBtn != null) tabBtn.GetComponent<Button>().onClick.Invoke();
        yield return null;
        var costGo = GameObject.Find("BuildCost_wall");
        var costTxt = costGo != null ? costGo.GetComponent<Text>() : null;
        var wallCard = GameObject.Find("Build_wall");
        string portrait = "none";
        if (wallCard != null)
            foreach (var ri in wallCard.GetComponentsInChildren<RawImage>(true))
                if (ri.texture != null) portrait = ri.texture.width + "x" + ri.texture.height;
        Debug.Log("[WF]|MENU|card=" + (wallCard != null) + " active=" + (wallCard != null && wallCard.activeInHierarchy)
            + " cardCostText=[" + (costTxt != null ? costTxt.text : "NULL") + "]"
            + " buildCost=" + BattleManager.BuildCost("wall") + " portraitTex=" + portrait);
        Shot(game, "wallfix-buildmenu-20261225.png", new Vector3(0, 52, -97), new Vector3(0, 0, -46));

        // ---- 2) drag 2 pieces: pill 500, deduction exactly -500, dims ----
        EnterWallPlacing(game, "DRAG2-ENTER");
        float e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(-20, 0, -20));
        game.WallDragUpdate(new Vector3(-9.975f, 0, -20));
        Debug.Log("[WF]|DRAG2|" + GhostDump(game));
        int placed = game.WallDragRelease();
        var two = Walls(game);
        if (two.Count > 0)
        {
            var b = ModelBounds(two[0]);
            Debug.Log("[WF]|DRAG2|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0)
                + " piecePos=" + V(two[0].Pos) + " footprint=" + F(two[0].footprintHalfX * 2f) + "x" + F(two[0].footprintHalfZ * 2f)
                + " radius=" + F(two[0].radius) + " hp=" + F(two[0].hp) + "/" + F(two[0].maxHp)
                + " modelTopY=" + F(two[0].modelTopY)
                + " boundsSize=" + V(b.size) + " boundsMin=" + V(b.min) + " boundsMax=" + V(b.max));
        }
        ClearWalls(game);

        // ---- 3) straight row of 5 + enemy ordered through the seam ----
        EnterWallPlacing(game, "ROW5-ENTER");
        e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(-30, 0, -20));
        game.WallDragUpdate(new Vector3(-30 + 4 * 10.025f, 0, -20));
        Debug.Log("[WF]|ROW5|" + GhostDump(game));
        placed = game.WallDragRelease();
        var row = Walls(game); row.Sort((a, b2) => a.Pos.x.CompareTo(b2.Pos.x));
        string seams = "";
        for (int i = 1; i < row.Count; i++)
        {
            var ba = ModelBounds(row[i - 1]); var bb = ModelBounds(row[i]);
            seams += " centreDist=" + F(row[i].Pos.x - row[i - 1].Pos.x) + " boundsGapX=" + F(bb.min.x - ba.max.x);
        }
        Debug.Log("[WF]|ROW5|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0) + seams);
        foreach (var e in row) { e.constructT = 0; e.hp = e.maxHp; }
        Shot(game, "wallfix-straight-20261225.png", new Vector3(-10, 24, -46), new Vector3(-10, 0, -20));
        float seamX = -15.0375f; // between centres -20.050 and -10.025
        var foe = game.battle.SpawnUnit(1, UnitDef.Get("swordsman"), new Vector3(seamX, 0, -13f));
        game.battle.OrderUnitForTest(foe, new Vector3(seamX, 0, -27f));
        Debug.Log("[WF]|SEAM-ROUTE|spawn=" + V(foe.Pos) + " dest=(" + F(seamX) + ",0,-27) rowExtentX=-35.088..15.038");
        yield return WatchUnit(game, foe, "SEAM-ROUTE", 30f, -20f, -35.088f, 15.038f, -999f, 0, 0);
        game.battle.RemoveEntityForTest(foe);
        ClearWalls(game);

        // ---- 4) sealed wall (direct placement edge to edge): seam + centre ----
        for (int i = 0; i < 12; i++)
        {
            var w = game.PlaceBuilding(0, "wall", new Vector3(-55.1375f + i * 10.025f, 0, -20f), 0f);
            if (w != null) { w.constructT = 0; w.hp = w.maxHp; }
        }
        Debug.Log("[WF]|SEALED|wallCount=" + game.battle.WallCount(0) + " extentX=-60.150..60.150");
        var foeSeam = game.battle.SpawnUnit(1, UnitDef.Get("swordsman"), new Vector3(0f, 0, -13f));
        game.battle.OrderUnitForTest(foeSeam, new Vector3(0f, 0, -27f));
        yield return WatchUnit(game, foeSeam, "SEALED-SEAM", 20f, -20f, -60.15f, 60.15f, -999f, 0, 0);
        var foeCentre = game.battle.SpawnUnit(1, UnitDef.Get("swordsman"), new Vector3(5.0125f, 0, -13f));
        game.battle.OrderUnitForTest(foeCentre, new Vector3(5.0125f, 0, -27f));
        yield return WatchUnit(game, foeCentre, "SEALED-CENTRE", 20f, -20f, -60.15f, 60.15f, -999f, 0, 0);
        game.battle.RemoveEntityForTest(foeSeam);
        game.battle.RemoveEntityForTest(foeCentre);
        ClearWalls(game);

        // ---- 5) L corner: drag leg1 + magnetic leg2, enemy through corner ----
        EnterWallPlacing(game, "L1-ENTER");
        game.WallDragBegin(new Vector3(20, 0, -38));
        game.WallDragUpdate(new Vector3(50.075f, 0, -38));
        Debug.Log("[WF]|L-LEG1|" + GhostDump(game));
        placed = game.WallDragRelease();
        EnterWallPlacing(game, "L2-ENTER");
        game.WallDragBegin(new Vector3(50.125f, 0, -40));
        game.WallDragUpdate(new Vector3(50.125f, 0, -70));
        Debug.Log("[WF]|L-LEG2|" + GhostDump(game));
        placed = game.WallDragRelease();
        var corner = Walls(game).Find(e => Mathf.Abs(e.Pos.x - 50.125f) < 0.01f && Mathf.Abs(e.Pos.z + 38f) < 0.01f);
        var leg2first = Walls(game).Find(e => Mathf.Abs(e.Pos.x - 50.125f) < 0.01f && e.Pos.z < -40f && e.Pos.z > -50f);
        if (corner != null && leg2first != null)
        {
            var bc = ModelBounds(corner); var bl = ModelBounds(leg2first);
            Debug.Log("[WF]|L-CORNER|cornerPos=" + V(corner.Pos) + " leg2Pos=" + V(leg2first.Pos)
                + " cornerHalf=" + F(corner.footprintHalfX) + "x" + F(corner.footprintHalfZ)
                + " leg2Half=" + F(leg2first.footprintHalfX) + "x" + F(leg2first.footprintHalfZ)
                + " footprintGapZ=" + F((corner.Pos.z - corner.footprintHalfZ) - (leg2first.Pos.z + leg2first.footprintHalfZ))
                + " boundsGapZ=" + F(bc.min.z - bl.max.z));
        }
        foreach (var e in Walls(game)) { e.constructT = 0; e.hp = e.maxHp; }
        Shot(game, "wallfix-L-20261225.png", new Vector3(32, 32, -78), new Vector3(44, 0, -50));
        var foeL = game.battle.SpawnUnit(1, UnitDef.Get("swordsman"), new Vector3(42f, 0, -30f));
        game.battle.OrderUnitForTest(foeL, new Vector3(58f, 0, -46f));
        Debug.Log("[WF]|L-CROSS|spawn=" + V(foeL.Pos) + " dest=(58,0,-46)");
        yield return WatchUnit(game, foeL, "L-CROSS", 25f, -38f, 15.038f, 55.138f, 50.125f, -68.925f, -38.8f);
        game.battle.RemoveEntityForTest(foeL);

        // ---- 6) placement validation around the standing L ----
        Debug.Log("[WF]|VALIDATE|adjacentWall(10.025,-38)=" + game.CanBuildAt(0, "wall", new Vector3(10.025f, 0, -38f), 0f)
            + " overlapWall(25,-38)=" + game.CanBuildAt(0, "wall", new Vector3(25f, 0, -38f), 0f)
            + " farmOnWall(30.075,-38)=" + game.CanBuildAt(0, "farm", new Vector3(30.075f, 0, -38f), 0f)
            + " farmTouching(30.075,-34.677)=" + game.CanBuildAt(0, "farm", new Vector3(30.075f, 0, -34.677f), 0f)
            + " farmGap1.8(30.075,-32.877)=" + game.CanBuildAt(0, "farm", new Vector3(30.075f, 0, -32.877f), 0f));

        // ---- 7) attack the wall: catapult x8 table + swordsman 0.23 ----
        var targetPiece = Walls(game).Find(e => Mathf.Abs(e.Pos.x - 30.075f) < 0.01f && Mathf.Abs(e.Pos.z + 38f) < 0.01f);
        var targetPiece2 = Walls(game).Find(e => Mathf.Abs(e.Pos.x - 20.05f) < 0.01f && Mathf.Abs(e.Pos.z + 38f) < 0.01f);
        if (targetPiece != null && targetPiece2 != null)
        {
            float hp0 = targetPiece.hp, hp20 = targetPiece2.hp;
            var cat = game.battle.SpawnUnit(1, UnitDef.Get("catapult"), new Vector3(30.075f, 0, -27f));
            var sw = game.battle.SpawnUnit(1, UnitDef.Get("swordsman"), new Vector3(20.05f, 0, -35.5f));
            game.battle.OrderAttackUnits(new List<Entity> { cat }, targetPiece);
            game.battle.OrderAttackUnits(new List<Entity> { sw }, targetPiece2);
            Debug.Log("[WF]|ATTACK|catDmg=" + F(cat.dmg) + " catRate=" + F(cat.rate) + " swDmg=" + F(sw.dmg)
                + " swRate=" + F(sw.rate) + " hpBefore=" + F(hp0) + "/" + F(hp20));
            game.battle.running = true; game.battle.speedMul = 2f;
            float t = 0f;
            while (t < 12f) { yield return null; t += Time.deltaTime * game.battle.speedMul; }
            game.battle.running = false;
            Debug.Log("[WF]|ATTACK|gameT=" + F(t) + " catPieceHp " + F(hp0) + "->" + F(targetPiece.hp)
                + " drop=" + F(hp0 - targetPiece.hp)
                + " swPieceHp " + F(hp20) + "->" + F(targetPiece2.hp)
                + " drop=" + F(hp20 - targetPiece2.hp)
                + " catPos=" + V(cat.Pos) + " swPos=" + V(sw.Pos));
            game.battle.RemoveEntityForTest(cat);
            game.battle.RemoveEntityForTest(sw);
        }
        ClearWalls(game);

        // ---- 8) drag regression: straight5 / farm block / water / funds ----
        EnterWallPlacing(game, "REG-ROW5-ENTER");
        e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(-30, 0, -20));
        game.WallDragUpdate(new Vector3(-30 + 4 * 10.025f, 0, -20));
        Debug.Log("[WF]|REG-ROW5|" + GhostDump(game));
        placed = game.WallDragRelease();
        Debug.Log("[WF]|REG-ROW5|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0));
        var farm = game.PlaceBuilding(0, "farm", new Vector3(25, 0, -28));
        if (farm != null) { farm.constructT = 0; farm.hp = farm.maxHp; }
        EnterWallPlacing(game, "REG-BLOCK-ENTER");
        e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(0, 0, -28));
        game.WallDragUpdate(new Vector3(40.1f, 0, -28));
        Debug.Log("[WF]|REG-BLOCK-FARM|" + GhostDump(game));
        placed = game.WallDragRelease();
        Debug.Log("[WF]|REG-BLOCK-FARM|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0)
            + " wallBeyondBlock=" + Walls(game).Exists(e => Mathf.Abs(e.Pos.z + 28f) < 0.01f && e.Pos.x > 15f));
        EnterWallPlacing(game, "REG-WATER-ENTER");
        e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(35, 0, -30));
        game.WallDragUpdate(new Vector3(35, 0, 5));
        Debug.Log("[WF]|REG-BLOCK-WATER|" + GhostDump(game));
        placed = game.WallDragRelease();
        Debug.Log("[WF]|REG-BLOCK-WATER|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0));
        EnterWallPlacing(game, "REG-FUNDS-ENTER");
        game.battle.elixirP = 600f; // after enter: enter re-funds
        game.WallDragBegin(new Vector3(-35, 0, -14));
        game.WallDragUpdate(new Vector3(5.1f, 0, -14));
        Debug.Log("[WF]|REG-FUNDS|elixir=600|" + GhostDump(game));
        placed = game.WallDragRelease();
        Debug.Log("[WF]|REG-FUNDS|placed=" + placed + " elixirAfter=" + F(game.battle.elixirP));
        game.battle.elixirP = 100000f;
        if (farm != null) game.battle.RemoveEntityForTest(farm);
        ClearWalls(game);

        // ---- 9) decor trees pierce wall: place over a real tree ----
        Vector3 treePos = Vector3.zero; bool foundTree = false;
        foreach (var p in game.DecorTreePositions())
            if (p.z < -14f && p.z > -80f && Mathf.Abs(p.x) < 50f) { treePos = p; foundTree = true; break; }
        if (foundTree)
        {
            var half = new Vector2(5.0125f, 0.8f);
            int before = game.DecorTreesActiveIn(treePos, half);
            var w = game.PlaceBuilding(0, "wall", new Vector3(treePos.x, 0, treePos.z), 0f);
            int after = game.DecorTreesActiveIn(treePos, half);
            Debug.Log("[WF]|DECOR|treePos=" + V(treePos) + " activeInFootprint before=" + before
                + " after=" + after + " cleared=" + (before - after) + " decorTotal=" + game.DecorTreeTotal);
            if (w != null) game.battle.RemoveEntityForTest(w);
            game.battle.InvalidatePaths();
        }
        else Debug.Log("[WF]|DECOR|no decor tree found in player half, total=" + game.DecorTreeTotal);

        // ---- 10) cap 40 independent of building cap ----
        foreach (float rz in new[] { -16f, -24f, -32f, -40f })
        {
            EnterWallPlacing(game, "CAP-FILL");
            game.WallDragBegin(new Vector3(-50, 0, rz));
            game.WallDragUpdate(new Vector3(50, 0, rz));
            Debug.Log("[WF]|CAP-FILL|z=" + F(rz) + "|" + GhostDump(game));
            int p = game.WallDragRelease();
            Debug.Log("[WF]|CAP-FILL|z=" + F(rz) + " placed=" + p + " wallCount=" + game.battle.WallCount(0));
        }
        EnterWallPlacing(game, "AT-CAP-ENTER");
        e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(-50, 0, -48));
        game.WallDragUpdate(new Vector3(-20, 0, -48));
        Debug.Log("[WF]|AT-CAP|" + GhostDump(game));
        placed = game.WallDragRelease();
        Debug.Log("[WF]|AT-CAP|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0)
            + " wallCount=" + game.battle.WallCount(0)
            + " farmCanBuild(35,-48)=" + game.CanBuildAt(0, "farm", new Vector3(35, 0, -48), 0f));
        var farm2 = game.PlaceBuilding(0, "farm", new Vector3(35, 0, -48));
        Debug.Log("[WF]|CAPS-FINAL|farmPlaced=" + (farm2 != null) + " wallCount=" + game.battle.WallCount(0)
            + " buildingCount=" + game.battle.BuildingCount(0) + " buildCap=" + BattleManager.BuildCapPerSide
            + " wallCap=" + BattleManager.TypeCap("wall") + " canPlaceMore=" + game.battle.CanPlaceMore(0));
        foreach (var e in Walls(game)) { e.constructT = 0; e.hp = e.maxHp; }
        yield return new WaitForSecondsRealtime(3.0f); // banner/alert/particles expire
        Shot(game, "wallfix-gameplay-20261225.png", new Vector3(0, 58, -102), new Vector3(0, 0, -28));

        // ---- 11) close-up: soldier beside + on the walkway for scale ----
        var piece = Walls(game).Find(e => Mathf.Abs(e.Pos.x) < 0.01f && Mathf.Abs(e.Pos.z + 16f) < 0.01f);
        if (piece != null)
        {
            var beside = game.battle.SpawnUnit(0, UnitDef.Get("swordsman"), new Vector3(3f, 0, -13.2f));
            var onTop = game.battle.SpawnUnit(0, UnitDef.Get("swordsman"), new Vector3(-2f, 0, -16f));
            onTop.transform.position = new Vector3(-2f, piece.Pos.y + 2.30f, -16f);
            onTop.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            beside.transform.rotation = Quaternion.LookRotation(Vector3.forward);
            var sb = ModelBounds(beside); var pb = ModelBounds(piece);
            Debug.Log("[WF]|CLOSEUP|piecePos=" + V(piece.Pos) + " boundsSize=" + V(pb.size)
                + " boundsMinY=" + F(pb.min.y) + " boundsMaxY=" + F(pb.max.y)
                + " soldierBoundsSize=" + V(sb.size) + " soldierFeetY=" + F(sb.min.y)
                + " onTopFeetY=" + F(piece.Pos.y + 2.30f));
            yield return null;
            Shot(game, "wallfix-closeup-20261225.png", new Vector3(8.5f, 6.5f, -5.5f), new Vector3(-0.5f, 1.6f, -16f));
            Shot(game, "wallfix-closeup-side-20261225.png", new Vector3(13f, 3.2f, -16f), new Vector3(0f, 1.7f, -16f));
        }
        Debug.Log("[WF] DONE");
    }
}
