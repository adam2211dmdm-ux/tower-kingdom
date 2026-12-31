using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkScaleFix (2026-12-25, Instinct 186425/186429/186430): verification
// for the building-scale fix. Measures decorative menu walls, places the
// replanned CPU plan for both factions sequentially (CanBuildAt before
// each), garrisons archers, measures every building's Renderer.bounds vs
// target, pairwise footprint gaps, wall pole / water tank / archer Y,
// captures top-down + station frames at the scale-exp angles, then places
// the remaining kinds and probes wall chaining + capacity. Raw numbers
// only. Inert without the arg.
public class TKScaleFix : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkScaleFix")
            {
                var go = new GameObject("TKScaleFix");
                DontDestroyOnLoad(go);
                go.AddComponent<TKScaleFix>();
                return;
            }
    }

    static string F(float v) { return v.ToString("F3"); }

    static bool Measure(GameObject go, bool exclEcon, out Bounds b)
    {
        b = new Bounds(); bool any = false;
        if (go == null) return false;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            if (exclEcon)
            {
                bool skip = false;
                for (Transform t = r.transform; t != null && t != go.transform; t = t.parent)
                    if (t.name == "EconArt" || t.name.Contains("Sparkle")) { skip = true; break; }
                if (skip) continue;
            }
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return any;
    }

    void Rec(Entity e, GameBootstrap game)
    {
        Bounds b, bf;
        if (!Measure(e.model != null ? e.model : e.gameObject, true, out b))
        { Debug.Log("[SCALEFIX]|REC|" + e.kind + "|" + e.team + "|NORENDERERS"); return; }
        Measure(e.model != null ? e.model : e.gameObject, false, out bf);
        float topRel = b.max.y - e.transform.position.y;
        float topFull = bf.max.y - e.transform.position.y;
        Debug.Log("[SCALEFIX]|REC|kind=" + e.kind + "|team=" + e.team
            + "|civ=" + (e.civ == 1 ? "dark" : "light")
            + "|target=" + F(GameBootstrap.BuildingTargetHeight(e.kind))
            + "|raw=" + F(GameBootstrap.BuildingRawHeight(e.kind, e.civ))
            + "|scale=" + F(GameBootstrap.BuildingScale(e.kind, e.civ))
            + "|height=" + F(b.size.y)
            + "|sizex=" + F(b.size.x) + "|sizez=" + F(b.size.z)
            + "|hx=" + F(e.footprintHalfX) + "|hz=" + F(e.footprintHalfZ)
            + "|radius=" + F(e.radius)
            + "|topRel=" + F(topRel) + "|modelTopY=" + F(e.modelTopY)
            + "|barY=" + F(e.barHeight) + "|barAboveTop=" + F(e.barHeight - topRel)
            + "|barAboveFullTop=" + F(e.barHeight - topFull)
            + "|pos=" + F(e.transform.position.x) + "," + F(e.transform.position.z));
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[SCALEFIX] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;

        // ---- decorative perimeter walls in the menu backdrop ----
        int decor = 0; float decorMinH = 1e9f, decorMaxH = 0f;
        foreach (var go in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (go == null || !go.name.StartsWith("stone_wall")) continue;
            if (go.transform.parent == null || go.transform.parent.name != "World") continue; // segment roots only
            Bounds b;
            if (!Measure(go, true, out b)) continue;
            decor++;
            decorMinH = Mathf.Min(decorMinH, b.size.y);
            decorMaxH = Mathf.Max(decorMaxH, b.size.y);
            Debug.Log("[SCALEFIX]|DECOR|pos=" + F(go.transform.position.x) + "," + F(go.transform.position.z)
                + "|height=" + F(b.size.y) + "|sizex=" + F(b.size.x) + "|sizez=" + F(b.size.z)
                + "|scale=" + F(go.transform.localScale.x));
        }
        Debug.Log("[SCALEFIX]|DECOR-SUMMARY|count=" + decor + "|minH=" + F(decorMinH) + "|maxH=" + F(decorMaxH));

        game.playerCiv = 0; // south light, north dark
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false;
        RenderSettings.fog = false;
        if (game.battle != null) game.battle.fogOff = true;
        Debug.Log("[SCALEFIX] BEGIN entities=" + game.battle.entities.Count);

        float bs = BattleManager.BaseShift;
        // replanned CPU slots, same order as Battle.cs plan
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
        for (int team = 0; team < 2; team++)
        {
            float s = team == 0 ? -1f : 1f;
            string first = team == 0 ? "barracks" : "church";
            foreach (var step in plan)
                Place(game, team, step.Item1 == "FIRST" ? first : step.Item1,
                      new Vector3(step.Item2, 0, s * step.Item3));
            Place(game, team, "waterworks", new Vector3(24f, 0, s * 74f));
            Place(game, team, "wall", new Vector3(36f, 0, s * 18f));
            yield return null;
        }
        for (int i = 0; i < 5; i++) yield return null;

        // ---- garrison: 4 archers up the south inner archertower ----
        Entity tower = null;
        foreach (var e in game.battle.entities)
            if (e.team == 0 && e.kind == "archertower" && Mathf.Abs(e.Pos.x + 25f) < 1f) tower = e;
        var archerDef = UnitDef.DefsFor(0)[1];
        for (int i = 0; i < 4; i++)
            game.battle.SpawnUnit(0, archerDef, new Vector3(-25f + i * 1.2f, 0, -36f));
        int sent = tower != null ? game.battle.SendArchersToTower(tower) : 0;
        Debug.Log("[SCALEFIX]|GARRISON|sent=" + sent + "|towerTopY=" + F(tower != null ? tower.modelTopY : -1)
            + "|towerPosY=" + F(tower != null ? tower.Pos.y : -1));
        game.battle.running = true;
        for (int i = 0; i < 40; i++) yield return null; // ClampToLand hold runs
        game.battle.running = false;
        foreach (var e in game.battle.entities)
            if (e.garrisonTower == tower)
                Debug.Log("[SCALEFIX]|ARCHER|pos=" + F(e.Pos.x) + "," + F(e.Pos.y) + "," + F(e.Pos.z)
                    + "|feetAboveTowerOrigin=" + F(e.Pos.y - tower.Pos.y));

        // ---- wall pole + water tank measured Y ----
        foreach (var e in game.battle.entities)
        {
            if (e.isUnit) continue;
            if (e.kind == "wall")
            {
                foreach (var t in e.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != "TeamPole" && t.name != "TeamCloth") continue;
                    Bounds b; Measure(t.gameObject, true, out b);
                    Debug.Log("[SCALEFIX]|WALLMARK|team=" + e.team + "|part=" + t.name
                        + "|centreY=" + F(t.position.y) + "|minY=" + F(b.min.y) + "|maxY=" + F(b.max.y)
                        + "|wallTopY=" + F(e.Pos.y + e.modelTopY) + "|wallPosY=" + F(e.Pos.y));
                }
            }
            if (e.kind == "waterworks" && e.tankGo != null)
            {
                Bounds b; Measure(e.tankGo, true, out b);
                Debug.Log("[SCALEFIX]|TANK|team=" + e.team
                    + "|pos=" + F(e.tankGo.transform.position.x) + "," + F(e.tankGo.transform.position.y) + "," + F(e.tankGo.transform.position.z)
                    + "|stationPos=" + F(e.Pos.x) + "," + F(e.Pos.z)
                    + "|scale=" + e.tankGo.transform.localScale.ToString("F3")
                    + "|height=" + F(b.size.y) + "|diam=" + F(b.size.x)
                    + "|stationHeight=" + F(GameBootstrap.BuildingTargetHeight("waterworks")));
            }
        }

        // ---- measure plan buildings + pairwise gaps ----
        foreach (var e in game.battle.entities)
            if (!e.isUnit) Rec(e, game);
        for (int team = 0; team < 2; team++)
        {
            var bs2 = new List<Entity>();
            foreach (var e in game.battle.entities)
                if (!e.isUnit && e.team == team) bs2.Add(e);
            float minGap = 1e9f, minCentre = 1e9f; string minPair = "", minCPair = "";
            int overlaps = 0;
            for (int i = 0; i < bs2.Count; i++)
                for (int j = i + 1; j < bs2.Count; j++)
                {
                    var a = bs2[i]; var c = bs2[j];
                    float g = GameBootstrap.RectGap(a.Pos, new Vector2(a.footprintHalfX, a.footprintHalfZ),
                                                     c.Pos, new Vector2(c.footprintHalfX, c.footprintHalfZ));
                    float d = Vector3.Distance(a.Pos, c.Pos);
                    if (g < 0f) { overlaps++; Debug.Log("[SCALEFIX]|OVERLAP|team=" + team + "|" + a.kind + " x " + c.kind + "|gap=" + F(g)); }
                    if (g < minGap) { minGap = g; minPair = a.kind + " x " + c.kind; }
                    if (d < minCentre) { minCentre = d; minCPair = a.kind + " x " + c.kind; }
                }
            float area = 0f;
            foreach (var e in bs2) area += 4f * e.footprintHalfX * e.footprintHalfZ;
            Debug.Log("[SCALEFIX]|PLAN|team=" + team + "|buildings=" + bs2.Count
                + "|overlaps=" + overlaps + "|minGap=" + F(minGap) + " (" + minPair + ")"
                + "|minCentre=" + F(minCentre) + " (" + minCPair + ")"
                + "|rectArea=" + F(area));
        }
        for (int team = 0; team < 2; team++)
        {
            float s = team == 0 ? -1f : 1f; int cells = 0;
            for (float x = -59.5f; x <= 59.5f; x += 1f)
                for (float z = 0.5f; z <= 89.5f; z += 1f)
                    if (game.battle.MaskBuildable(team, x, s * z)) cells++;
            Debug.Log("[SCALEFIX]|MASK|team=" + team + "|buildableM2=" + cells);
        }

        // ---- frames, same angles as scale-exp chosen frames ----
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        Shot(game, "scalefix-cand-topdown.png", new Vector3(0, 95, -46), new Vector3(0, 0, -46), new Vector3(0, 0, 1));
        Shot(game, "scalefix-cand-station.png", new Vector3(46, 20, -56), new Vector3(20, 1, -79), Vector3.up);

        // ---- remaining kinds for measurement (both teams) ----
        var extra = new List<System.Tuple<string, float, float>> {
            System.Tuple.Create("meatstore", 52f, 52f),
            System.Tuple.Create("cookhouse", -52f, 64f),
            System.Tuple.Create("fishery", -14f, 14f),
        };
        for (int team = 0; team < 2; team++)
        {
            float s = team == 0 ? -1f : 1f;
            foreach (var step in extra)
            {
                var e = Place(game, team, step.Item1, new Vector3(step.Item2, 0, s * step.Item3));
                if (e != null) Rec(e, game);
            }
            var off = Place(game, team, team == 0 ? "church" : "barracks",
                            new Vector3(team == 0 ? -52f : 52f, 0, s * (team == 0 ? 40f : 64f)));
            if (off != null) Rec(off, game);
            yield return null;
        }

        // ---- capacity probe (south): fill to the 24 cap legally ----
        int southCount = game.battle.BuildingCount(0);
        bool oneMore = game.CanBuildAt(0, "meatstore", new Vector3(52f, 0, -64f));
        Debug.Log("[SCALEFIX]|CAPACITY|southBuildings=" + southCount + "|cap=" + BattleManager.BuildCapPerSide
            + "|oneMoreMeatstoreLegal=" + oneMore);
        if (oneMore) Place(game, 0, "meatstore", new Vector3(52f, 0, -64f));
        Debug.Log("[SCALEFIX]|CAPACITY-AFTER|southBuildings=" + game.battle.BuildingCount(0));

        // ---- wall chaining: type cap is the blocker, not geometry ----
        // A second wall is refused even at a far empty spot (TypeCap=1);
        // placing the adjacent segment directly shows the geometry:
        // centres 10.03 apart, segment length 10.025, visual gap ~0.
        bool wallFar = game.CanBuildAt(0, "wall", new Vector3(-52f, 0, -18f));
        Entity wall1 = null;
        foreach (var e in game.battle.entities)
            if (e.team == 1 && e.kind == "wall") wall1 = e;
        var wall2 = game.PlaceBuilding(1, "wall", new Vector3(36f + 10.03f, 0, 18f));
        if (wall2 != null) wall2.constructT = 0;
        float wallGap = (wall1 != null && wall2 != null)
            ? GameBootstrap.RectGap(wall1.Pos, new Vector2(wall1.footprintHalfX, wall1.footprintHalfZ),
                                    wall2.Pos, new Vector2(wall2.footprintHalfX, wall2.footprintHalfZ)) : -99f;
        Debug.Log("[SCALEFIX]|WALLCHAIN|secondWallFarSpotLegal=" + wallFar
            + "|typeCap=" + BattleManager.TypeCap("wall")
            + "|adjacentPlaced=" + (wall2 != null)
            + "|centreDist=10.030|segmentLength=10.025|rectGap=" + F(wallGap)
            + "|circleRuleMinCentre=" + F(1.7f + 1.7f + GameBootstrap.BuildPassage));

        // ---- unit spawned inside a building gets pushed out ----
        Entity hosp = null;
        foreach (var e in game.battle.entities)
            if (e.team == 0 && e.kind == "hospital") hosp = e;
        if (hosp != null)
        {
            var probe = game.battle.SpawnUnit(0, UnitDef.DefsFor(0)[0], hosp.Pos);
            game.battle.running = true;
            for (int i = 0; i < 40; i++) yield return null;
            game.battle.running = false;
            Debug.Log("[SCALEFIX]|PUSHOUT|unitPos=" + F(probe.Pos.x) + "," + F(probe.Pos.z)
                + "|hospitalPos=" + F(hosp.Pos.x) + "," + F(hosp.Pos.z)
                + "|surfaceDist=" + F(BattleManager.SurfaceDistance(probe.Pos, hosp)));
        }
        Debug.Log("[SCALEFIX] DONE");
    }

    Entity Place(GameBootstrap game, int team, string kind, Vector3 pos)
    {
        bool legal = game.CanBuildAt(team, kind, pos);
        var e = game.PlaceBuilding(team, kind, pos);
        Debug.Log("[SCALEFIX]|PLACE|team=" + team + "|kind=" + kind
            + "|pos=" + F(pos.x) + "," + F(pos.z) + "|canBuildAt=" + legal
            + "|placed=" + (e != null));
        if (e != null) e.constructT = 0;
        return e;
    }

    void Shot(GameBootstrap game, string name, Vector3 pos, Vector3 look, Vector3 up)
    {
        try
        {
            var cam = game.Cam;
            cam.transform.position = pos;
            cam.transform.LookAt(look, up);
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
            Debug.Log("[SCALEFIX] SHOT " + name + " cam=" + pos.ToString("F1") + " look=" + look.ToString("F1"));
        }
        catch (System.Exception ex) { Debug.Log("[SCALEFIX] SHOT-FAIL " + name + " " + ex.Message); }
    }
}
