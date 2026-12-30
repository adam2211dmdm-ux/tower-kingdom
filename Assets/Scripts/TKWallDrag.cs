using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkWallDrag (2026-12-25, Adam 186538, Instinct 186539/186540 + 186552):
// wall drag tool verification + water darken frames. Raw numbers only.
// Drives the same public API the touch layer calls. Inert without arg.
public class TKWallDrag : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkWallDrag")
            {
                var go = new GameObject("TKWallDrag");
                DontDestroyOnLoad(go);
                go.AddComponent<TKWallDrag>();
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
            Debug.Log("[WD] SHOT " + name + " cam=" + V(pos) + " look=" + V(look));
        }
        catch (System.Exception ex) { Debug.Log("[WD] SHOT-FAIL " + name + " " + ex.Message); }
    }

    Bounds BoundsOf(Entity e)
    {
        bool any = false; Bounds b = new Bounds();
        foreach (var r in e.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || !r.enabled) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }
    List<Entity> Walls(GameBootstrap g)
    {
        var l = new List<Entity>();
        foreach (var e in g.battle.entities) if (!e.isUnit && e.Alive && e.kind == "wall" && e.team == 0) l.Add(e);
        return l;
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
    GameObject wallCardGo; // cached: GameObject.Find cannot see it once the menu hides
    void EnterWallPlacing(GameBootstrap g, string tag)
    {
        // a wall costs wood and iron as well as elixir now, so a test that funds the row funds all three
        g.battle.FundMaterialsForTest();
        if (wallCardGo == null) wallCardGo = GameObject.Find("Build_wall");
        var btn = wallCardGo;
        if (btn != null) btn.GetComponent<Button>().onClick.Invoke();
        Debug.Log("[WD]|" + tag + "|wallCard=" + (btn != null) + " placingKind=" + g.PlacingKind
            + " elixir=" + F(g.battle.elixirP));
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[WD] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        Loc.SetLangSession(Loc.Ar);
        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false;
        game.battle.fogOff = true;
        game.battle.elixirP = 100000f;
        Debug.Log("[WD] BEGIN wallTypeCap=" + BattleManager.TypeCap("wall")
            + " buildCap=" + BattleManager.BuildCapPerSide
            + " wallUnitCost=" + BattleManager.BuildCost("wall")
            + " wallCount0=" + game.battle.WallCount(0)
            + " buildingCount0=" + game.battle.BuildingCount(0));

        // ---- build menu: wall card exists in defense tab ----
        var menuBtn = GameObject.Find("BuildMenuButton");
        if (menuBtn != null) menuBtn.GetComponent<Button>().onClick.Invoke();
        var tabBtn = GameObject.Find("BuildTab_defense");
        if (tabBtn != null) tabBtn.GetComponent<Button>().onClick.Invoke();
        yield return null;
        var wallCard = GameObject.Find("Build_wall");
        Debug.Log("[WD]|MENU|wallCard=" + (wallCard != null)
            + " active=" + (wallCard != null && wallCard.activeInHierarchy)
            + " category=" + game.BuildCategory);
        Shot(game, "walldrag-buildmenu-20261225.png", new Vector3(0, 52, -97), new Vector3(0, 0, -46));

        // ---- 1) single piece ----
        EnterWallPlacing(game, "SINGLE-ENTER");
        float e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(-45, 0, -35));
        game.WallDragUpdate(new Vector3(-45, 0, -35));
        Debug.Log("[WD]|SINGLE|" + GhostDump(game));
        int placed = game.WallDragRelease();
        Debug.Log("[WD]|SINGLE|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0)
            + " wallCount=" + game.battle.WallCount(0) + " pos=" + V(Walls(game)[0].Pos));

        // ---- 2) drag row of 5 east ----
        EnterWallPlacing(game, "ROW5-ENTER");
        e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(-30, 0, -20));
        game.WallDragUpdate(new Vector3(-30 + 4 * 10.025f, 0, -20));
        Debug.Log("[WD]|ROW5|" + GhostDump(game) + " elixirDuring=" + F(game.battle.elixirP));
        placed = game.WallDragRelease();
        var row = Walls(game).FindAll(e => Mathf.Abs(e.Pos.z + 20f) < 0.01f);
        row.Sort((a, b) => a.Pos.x.CompareTo(b.Pos.x));
        string seams = "";
        for (int i = 1; i < row.Count; i++)
        {
            var ba = BoundsOf(row[i - 1]); var bb = BoundsOf(row[i]);
            seams += " centreDist=" + F(row[i].Pos.x - row[i - 1].Pos.x)
                   + " boundsGapX=" + F(bb.min.x - ba.max.x);
        }
        Debug.Log("[WD]|ROW5|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0)
            + " wallCount=" + game.battle.WallCount(0) + seams);
        Shot(game, "walldrag-straight-20261225.png", new Vector3(-10, 24, -46), new Vector3(-10, 0, -20));

        // ---- 3) blocked by building: stops, does not skip ----
        var farm = game.PlaceBuilding(0, "farm", new Vector3(25, 0, -28));
        if (farm != null) { farm.constructT = 0; farm.hp = farm.maxHp; }
        EnterWallPlacing(game, "BLOCK-BLD-ENTER");
        e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(0, 0, -28));
        game.WallDragUpdate(new Vector3(40.1f, 0, -28));
        Debug.Log("[WD]|BLOCK-BLD|" + GhostDump(game));
        Shot(game, "walldrag-ghost-mix-20261225.png", new Vector3(15, 27, -54), new Vector3(15, 0, -28));
        placed = game.WallDragRelease();
        bool beyond = Walls(game).Exists(e => Mathf.Abs(e.Pos.z + 28f) < 0.01f && e.Pos.x > 15f);
        Debug.Log("[WD]|BLOCK-BLD|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0)
            + " wallBeyondBlock=" + beyond + " wallCount=" + game.battle.WallCount(0));

        // ---- 4) blocked by water/river ----
        EnterWallPlacing(game, "BLOCK-WATER-ENTER");
        e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(35, 0, -30));
        game.WallDragUpdate(new Vector3(35, 0, 5));
        Debug.Log("[WD]|BLOCK-WATER|" + GhostDump(game));
        placed = game.WallDragRelease();
        Debug.Log("[WD]|BLOCK-WATER|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0)
            + " wallCount=" + game.battle.WallCount(0));

        // ---- 5) insufficient funds: only affordable green/placed ----
        game.battle.elixirP = 200f;
        EnterWallPlacing(game, "FUNDS-ENTER");
        game.WallDragBegin(new Vector3(-35, 0, -14));
        game.WallDragUpdate(new Vector3(5.1f, 0, -14));
        Debug.Log("[WD]|FUNDS|elixir=200|" + GhostDump(game));
        placed = game.WallDragRelease();
        Debug.Log("[WD]|FUNDS|placed=" + placed + " elixirAfter=" + F(game.battle.elixirP)
            + " wallCount=" + game.battle.WallCount(0));
        game.battle.elixirP = 100000f;

        // ---- 6) max 12 + cancel by dragging back to start ----
        EnterWallPlacing(game, "MAX-CANCEL-ENTER");
        e0 = game.battle.elixirP;
        int wc0 = game.battle.WallCount(0);
        game.WallDragBegin(new Vector3(-55, 0, -38));
        game.WallDragUpdate(new Vector3(200, 0, -38));
        Debug.Log("[WD]|MAX12|" + GhostDump(game));
        game.WallDragUpdate(new Vector3(-55, 0, -38));
        Debug.Log("[WD]|CANCEL-RETURN|cancelled=" + game.WallDragCancelled + "|" + GhostDump(game));
        placed = game.WallDragRelease();
        Debug.Log("[WD]|CANCEL-RETURN|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0)
            + " wallCount " + wc0 + "->" + game.battle.WallCount(0));

        // ---- 7) diagonal drag = dominant axis only; second-finger cancel ----
        EnterWallPlacing(game, "DIAG-ENTER");
        e0 = game.battle.elixirP; wc0 = game.battle.WallCount(0);
        game.WallDragBegin(new Vector3(-52, 0, -24));
        game.WallDragUpdate(new Vector3(-17, 0, -14)); // dx=35, dz=10 diagonal
        Debug.Log("[WD]|DIAG|" + GhostDump(game));
        game.WallDragCancel(); // second finger path
        Debug.Log("[WD]|CANCEL-2FINGER|active=" + game.WallDragActive + " placingKind=" + game.PlacingKind
            + " elixirDelta=" + F(game.battle.elixirP - e0)
            + " wallCount " + wc0 + "->" + game.battle.WallCount(0));

        // ---- 8) L shape: two drags, zero-gap corner ----
        EnterWallPlacing(game, "L1-ENTER");
        game.WallDragBegin(new Vector3(20, 0, -38));
        game.WallDragUpdate(new Vector3(50.075f, 0, -38));
        Debug.Log("[WD]|L-LEG1|" + GhostDump(game));
        placed = game.WallDragRelease();
        Debug.Log("[WD]|L-LEG1|placed=" + placed + " wallCount=" + game.battle.WallCount(0));
        EnterWallPlacing(game, "L2-ENTER");
        game.WallDragBegin(new Vector3(50.125f, 0, -40)); // near corner piece, drag south
        game.WallDragUpdate(new Vector3(50.125f, 0, -70));
        Debug.Log("[WD]|L-LEG2|" + GhostDump(game));
        placed = game.WallDragRelease();
        var corner = Walls(game).Find(e => Mathf.Abs(e.Pos.x - 50.125f) < 0.01f && Mathf.Abs(e.Pos.z + 38f) < 0.01f);
        var leg2first = Walls(game).Find(e => Mathf.Abs(e.Pos.x - 50.125f) < 0.01f && e.Pos.z < -40f && e.Pos.z > -50f);
        if (corner != null && leg2first != null)
        {
            var bc = BoundsOf(corner); var bl = BoundsOf(leg2first);
            Debug.Log("[WD]|L-CORNER|placed=" + placed
                + " cornerPos=" + V(corner.Pos) + " leg2Pos=" + V(leg2first.Pos)
                + " cornerHalf=" + F(corner.footprintHalfX) + "x" + F(corner.footprintHalfZ)
                + " leg2Half=" + F(leg2first.footprintHalfX) + "x" + F(leg2first.footprintHalfZ)
                + " footprintGapZ=" + F((corner.Pos.z - corner.footprintHalfZ) - (leg2first.Pos.z + leg2first.footprintHalfZ))
                + " boundsGapZ=" + F(bc.min.z - bl.max.z)
                + " boundsCornerZ=" + F(bc.min.z) + ".." + F(bc.max.z)
                + " boundsLeg2Z=" + F(bl.min.z) + ".." + F(bl.max.z));
        }
        else Debug.Log("[WD]|L-CORNER|corner=" + (corner != null) + " leg2first=" + (leg2first != null));
        Shot(game, "walldrag-L-20261225.png", new Vector3(32, 32, -78), new Vector3(44, 0, -50));

        // ---- 9) fill to wall cap 40; building cap independent ----
        Debug.Log("[WD]|CAPS-BEFORE-FILL|wallCount=" + game.battle.WallCount(0)
            + " buildingCount=" + game.battle.BuildingCount(0)
            + " canPlaceMore=" + game.battle.CanPlaceMore(0));
        foreach (float rz in new[] { -46f, -52f, -58f, -64f, -70f, -76f })
        {
            EnterWallPlacing(game, "FILL");
            game.WallDragBegin(new Vector3(-55, 0, rz));
            game.WallDragUpdate(new Vector3(-30, 0, rz));
            int p = game.WallDragRelease();
            Debug.Log("[WD]|FILL|z=" + F(rz) + " placed=" + p + " wallCount=" + game.battle.WallCount(0));
        }
        EnterWallPlacing(game, "CAP-OVERFLOW-ENTER");
        e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(-55, 0, -82));
        game.WallDragUpdate(new Vector3(5, 0, -82));
        Debug.Log("[WD]|CAP-OVERFLOW|wallCountBefore=" + game.battle.WallCount(0) + "|" + GhostDump(game));
        placed = game.WallDragRelease();
        Debug.Log("[WD]|CAP-OVERFLOW|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0)
            + " wallCount=" + game.battle.WallCount(0)
            + " buildingCount=" + game.battle.BuildingCount(0)
            + " canPlaceMore=" + game.battle.CanPlaceMore(0));
        // at cap: another drag all red, places nothing
        EnterWallPlacing(game, "AT-CAP-ENTER");
        e0 = game.battle.elixirP;
        game.WallDragBegin(new Vector3(20, 0, -82));
        game.WallDragUpdate(new Vector3(50, 0, -82));
        Debug.Log("[WD]|AT-CAP|" + GhostDump(game));
        placed = game.WallDragRelease();
        Debug.Log("[WD]|AT-CAP|placed=" + placed + " elixirDelta=" + F(game.battle.elixirP - e0)
            + " wallCount=" + game.battle.WallCount(0));
        // buildings still placeable with 40 walls standing
        var farm2 = game.PlaceBuilding(0, "farm", new Vector3(45, 0, -14));
        Debug.Log("[WD]|CAPS-FINAL|farm2Placed=" + (farm2 != null)
            + " wallCount=" + game.battle.WallCount(0)
            + " buildingCount=" + game.battle.BuildingCount(0)
            + " buildCap=" + BattleManager.BuildCapPerSide
            + " wallCap=" + BattleManager.TypeCap("wall")
            + " canPlaceMore=" + game.battle.CanPlaceMore(0));
        Shot(game, "walldrag-gameplay-20261225.png", new Vector3(0, 58, -102), new Vector3(0, 0, -32));

        // ---- 10) water darken (186552): material + frames ----
        var riverGo = GameObject.Find("RiverWater");
        var seaGo = GameObject.Find("Sea");
        var rm = riverGo != null ? riverGo.GetComponent<MeshRenderer>().sharedMaterial : null;
        var sm = seaGo != null ? seaGo.GetComponent<MeshRenderer>().sharedMaterial : null;
        Debug.Log("[WD]|WATER|shader=" + (rm != null ? rm.shader.name : "NULL")
            + " seaSameMaterial=" + (rm != null && rm == sm)
            + " deep=" + (rm != null ? rm.GetColor("_DeepColor").ToString() : "-")
            + " shallow=" + (rm != null ? rm.GetColor("_ShallowColor").ToString() : "-"));
        yield return new WaitForSecondsRealtime(2.6f); // let the drag banner clear for clean water frames
        Shot(game, "walldrag-river-20261225.png", new Vector3(-14, 13, -20), new Vector3(4, -0.34f, 2));
        Shot(game, "walldrag-mouth-20261225.png", new Vector3(34, 15, -27), new Vector3(63, -0.4f, 1));
        Debug.Log("[WD] DONE");
    }
}
