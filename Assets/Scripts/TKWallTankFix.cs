using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkWallTank (2026-12-25, Instinct 186439/186441/186444/186445):
// verification for wall chaining, decor exclusion on measured footprints,
// water tank, base paths, hospital sparks, selection ring, channel.
// Raw numbers only. Inert without the arg. No APK.
public class TKWallTankFix : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkWallTank")
            {
                var go = new GameObject("TKWallTankFix");
                DontDestroyOnLoad(go);
                go.AddComponent<TKWallTankFix>();
                return;
            }
    }

    static string F(float v) { return v.ToString("F3"); }

    static bool Measure(GameObject go, out Bounds b)
    {
        b = new Bounds(); bool any = false;
        if (go == null) return false;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            string n = r.gameObject.name;
            if (n == "SelectionRing" || n.Contains("Sparkle") || n == "TeamPole" || n == "TeamCloth") continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return any;
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[WALLTANK] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;

        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false;
        RenderSettings.fog = false;
        if (game.battle != null) game.battle.fogOff = true;
        Debug.Log("[WALLTANK] BEGIN decorBlocked=" + GameBootstrap.DecorBlockedCount
            + " pathSegments=" + GameBootstrap.BasePathSegments
            + " wallTypeCap=" + BattleManager.TypeCap("wall"));

        // ---- A) wall chaining: 3 pieces, zero gap, no path through seam ----
        var walls = new List<Entity>();
        foreach (float wx in new[] { -20f, -9.975f, 0.05f })
        {
            var pos = new Vector3(wx, 0, 18f);
            bool legal = game.CanBuildAt(1, "wall", pos);
            var w = game.PlaceBuilding(1, "wall", pos);
            if (w != null) { w.constructT = 0; walls.Add(w); }
            Debug.Log("[WALLTANK]|WALLPLACE|x=" + F(wx) + "|canBuildAt=" + legal + "|placed=" + (w != null));
        }
        for (int i = 0; i + 1 < walls.Count; i++)
        {
            Bounds ba, bb;
            Measure(walls[i].model != null ? walls[i].model : walls[i].gameObject, out ba);
            Measure(walls[i + 1].model != null ? walls[i + 1].model : walls[i + 1].gameObject, out bb);
            float rectGap = GameBootstrap.RectGap(walls[i].Pos,
                new Vector2(walls[i].footprintHalfX, walls[i].footprintHalfZ),
                walls[i + 1].Pos,
                new Vector2(walls[i + 1].footprintHalfX, walls[i + 1].footprintHalfZ));
            Debug.Log("[WALLTANK]|WALLGAP|pair=" + i
                + "|centreDist=" + F(walls[i + 1].Pos.x - walls[i].Pos.x)
                + "|boundsGapX=" + F(bb.min.x - ba.max.x)
                + "|sizex=" + F(ba.size.x) + "|rectGap=" + F(rectGap));
        }
        // path query straight at the seam between piece 1 and 2 (x=-14.9875)
        game.battle.InvalidatePaths();
        var path = game.battle.FindPath(new Vector3(-14.9875f, 0, 12f), new Vector3(-14.9875f, 0, 24f));
        int seamCrossings = 0; string pathStr = "";
        if (path != null)
            for (int i = 0; i < path.Count; i++)
            {
                pathStr += "(" + F(path[i].x) + "," + F(path[i].z) + ") ";
                if (i > 0)
                {
                    float z0 = path[i - 1].z, z1 = path[i].z;
                    if ((z0 - 18f) * (z1 - 18f) < 0)
                    {
                        float t = (18f - z0) / (z1 - z0);
                        float cx = Mathf.Lerp(path[i - 1].x, path[i].x, t);
                        if (cx > -25.2f && cx < 5.2f) seamCrossings++;
                        pathStr += "[crossX=" + F(cx) + "] ";
                    }
                }
            }
        Debug.Log("[WALLTANK]|WALLPATH|waypoints=" + (path != null ? path.Count : -1)
            + "|seamCrossingsInsideWallSpan=" + seamCrossings + "|path=" + pathStr);
        // live unit ordered through the seam
        var probe = game.battle.SpawnUnit(0, UnitDef.DefsFor(0)[0], new Vector3(-14.9875f, 0, 12f));
        probe.hp = probe.maxHp = 100000f; probe.rallying = true; probe.holdPosition = false;
        probe.hasOrder = true; probe.orderPos = new Vector3(-14.9875f, 0, 24f);
        game.battle.aiBuildT = 99999f; game.battle.elixirC = 0f; // CPU must not build during the live wall test
        game.battle.speedMul = 2.5f; game.battle.running = true;
        float prevZ = probe.Pos.z, crossX = 999f, minWallSurf = 99f;
        for (int wi = 0; wi < 64; wi++)
        {
            yield return new WaitForSeconds(0.25f);
            foreach (var w in walls)
                minWallSurf = Mathf.Min(minWallSurf, BattleManager.SurfaceDistance(probe.Pos, w));
            if ((prevZ - 18f) * (probe.Pos.z - 18f) < 0 && crossX > 900f) crossX = probe.Pos.x;
            prevZ = probe.Pos.z;
            if (probe.Pos.z > 23f) break;
        }
        game.battle.running = false; game.battle.speedMul = 1f;
        Debug.Log("[WALLTANK]|WALLUNIT|finalPos=" + F(probe.Pos.x) + "," + F(probe.Pos.z)
            + "|crossXatWallLine=" + (crossX > 900f ? "never" : F(crossX))
            + "|minSurfaceDistToWall=" + F(minWallSurf));
        game.battle.RemoveEntityForTest(probe);
        foreach (var w in walls) game.battle.RemoveEntityForTest(w);
        game.battle.InvalidatePaths();
        yield return null;

        // ---- full plan both factions + station + wall (as scale-fix) ----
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

        // ---- B) decor inside measured footprints ----
        var buildings = new List<Entity>();
        foreach (var e in game.battle.entities) if (!e.isUnit) buildings.Add(e);
        int decorTotal = 0, decorInside = 0; string offenders = "";
        foreach (var go in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (go == null || go.transform.parent == null || go.transform.parent.name != "World") continue;
            string n = go.name.ToLowerInvariant();
            if (!(n.Contains("tree") || n.Contains("rock") || n.Contains("bush"))) continue;
            if (n.Contains("stone_wall")) continue;
            decorTotal++;
            Vector3 p = go.transform.position;
            foreach (var b in buildings)
            {
                if (Mathf.Abs(p.x - b.Pos.x) <= b.footprintHalfX &&
                    Mathf.Abs(p.z - b.Pos.z) <= b.footprintHalfZ)
                {
                    decorInside++;
                    offenders += go.name + "@" + F(p.x) + "," + F(p.z) + " in " + b.kind + b.team + "; ";
                    break;
                }
            }
        }
        Debug.Log("[WALLTANK]|DECOR|beforeBlockedAttempts=" + GameBootstrap.DecorBlockedCount
            + "|decorRootsScanned=" + decorTotal
            + "|insideMeasuredFootprintsAfter=" + decorInside
            + "|offenders=" + offenders);

        // ---- C) tank vs station ----
        foreach (var e in game.battle.entities)
        {
            if (e.kind != "waterworks" || e.isUnit) continue;
            Bounds sb; Measure(e.model != null ? e.model : e.gameObject, out sb);
            GameObject root = GameObject.Find("WaterTankRoot");
            // find this team's root by proximity
            float bestD = 1e9f;
            foreach (var go in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go.name == "WaterTankRoot")
                {
                    float d = Vector3.Distance(go.transform.position, e.Pos);
                    if (d < bestD) { bestD = d; root = go; }
                }
            Bounds tb; Measure(root, out tb);
            var body = root != null ? root.transform.Find("WaterTankBody") : null;
            Color bodyCol = body != null ? body.GetComponent<MeshRenderer>().material.color : Color.black;
            Debug.Log("[WALLTANK]|TANK|team=" + e.team
                + "|stationSize=" + F(sb.size.x) + "x" + F(sb.size.y) + "x" + F(sb.size.z)
                + "|tankSize=" + F(tb.size.x) + "x" + F(tb.size.y) + "x" + F(tb.size.z)
                + "|tankDiamOverStationLen=" + F(2.64f / sb.size.x)
                + "|tankHeightOverStation=" + F(tb.size.y / sb.size.y)
                + "|centreOffsetX=" + F(root.transform.position.x - e.Pos.x)
                + "|attachGap=" + F((root.transform.position.x - tb.extents.x) - (e.Pos.x + e.footprintHalfX))
                + "|bodyColor=" + bodyCol.r.ToString("F2") + "," + bodyCol.g.ToString("F2") + "," + bodyCol.b.ToString("F2")
                + "|channelSegs=" + (e.channelWaterSegs != null ? e.channelWaterSegs.Count : -1));
            // full channel for the frame: water arrived (18 s in game)
            e.channelT = 1f;
            if (e.channelWaterSegs != null)
                foreach (var seg in e.channelWaterSegs) if (seg != null) seg.SetActive(true);
        }

        // ---- E5/E6 sparks + selection ring ----
        Entity hosp = null, tower = null;
        foreach (var e in game.battle.entities)
        {
            if (e.team == 0 && e.kind == "hospital") hosp = e;
            if (e.team == 0 && e.kind == "archertower" && Mathf.Abs(e.Pos.x + 25f) < 1f) tower = e;
        }
        float sparkY = -999f;
        foreach (var go in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (go.name == "Sparkles" && hosp != null &&
                Mathf.Abs(go.transform.position.x - hosp.Pos.x) < 1f &&
                Mathf.Abs(go.transform.position.z - hosp.Pos.z) < 1f)
                sparkY = go.transform.position.y;
        Debug.Log("[WALLTANK]|SPARKS|hospitalPosY=" + F(hosp != null ? hosp.Pos.y : -99)
            + "|modelTopY=" + F(hosp != null ? hosp.modelTopY : -99)
            + "|sparkY=" + F(sparkY)
            + "|sparkAboveTop=" + F(hosp != null ? sparkY - (hosp.Pos.y + hosp.modelTopY) : -99));
        if (hosp != null)
        {
            game.SelectBuilding(hosp);
            yield return null;
            Debug.Log("[WALLTANK]|SELRING|kind=hospital|footprint=" + F(hosp.footprintHalfX * 2f) + "x" + F(hosp.footprintHalfZ * 2f)
                + "|ringScale=" + (hosp.selRing != null ? hosp.selRing.transform.localScale.ToString("F3") : "null")
                + "|ringActive=" + (hosp.selRing != null && hosp.selRing.activeSelf));
        }

        // ---- E1/E2/E4 probes ----
        var rockP = new Vector3(14f, 0, -20f);
        game.battle.AddObstacle(rockP, 1.1f);
        Vector3 sd = game.battle.SanitizeDest(rockP, null);
        Debug.Log("[WALLTANK]|SANITIZE|rockR=1.100|destDistFromRockCentre=" + F(Vector3.Distance(sd, rockP)));
        game.battle.obstacles.RemoveAll(o => Mathf.Abs(o.x - rockP.x) < 0.01f && Mathf.Abs(o.z - rockP.z) < 0.01f);
        int decks = 0, decksL = 0, decksR = 0; string deckTex = "null";
        foreach (var go in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (go.name == "MarbleBridgeDeck" && go.activeInHierarchy)
            {
                decks++;
                if (go.transform.parent != null && go.transform.parent.name == "MarbleBridge_L") decksL++;
                if (go.transform.parent != null && go.transform.parent.name == "MarbleBridge_R") decksR++;
                var mt = go.GetComponent<MeshRenderer>().material.mainTexture;
                if (mt != null) deckTex = mt.name;
            }
        Debug.Log("[WALLTANK]|BRIDGE|decksTotal=" + decks + "|decksL=" + decksL + "|decksR=" + decksR + "|tex=" + deckTex);

        // ---- garrison archers for archertower frame ----
        var archerDef = UnitDef.DefsFor(0)[1];
        for (int i = 0; i < 4; i++)
            game.battle.SpawnUnit(0, archerDef, new Vector3(-25f + i * 1.2f, 0, -36f));
        int sent = tower != null ? game.battle.SendArchersToTower(tower) : 0;
        game.battle.running = true;
        for (int i = 0; i < 40; i++) yield return null;
        game.battle.running = false;
        Debug.Log("[WALLTANK]|GARRISON|sent=" + sent
            + "|towerTopY=" + F(tower != null ? tower.modelTopY : -1)
            + "|towerPosY=" + F(tower != null ? tower.Pos.y : -1));
        foreach (var e in game.battle.entities)
            if (e.garrisonTower == tower)
                Debug.Log("[WALLTANK]|ARCHER|pos=" + F(e.Pos.x) + "," + F(e.Pos.y) + "," + F(e.Pos.z)
                    + "|feetAboveTowerOrigin=" + F(e.Pos.y - tower.Pos.y));

        // ---- frames ----
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        Shot(game, "walltank-gameplay-20261225.png", new Vector3(58, 30, -28), new Vector3(8, 0, -66), Vector3.up);
        Shot(game, "walltank-base-topdown-20261225.png", new Vector3(0, 78, -48), new Vector3(0, 0, -48), new Vector3(0, 0, 1));
        Shot(game, "walltank-archertower-archers-20261225.png", new Vector3(-38, 17, -24), new Vector3(-25, 11.5f, -43), Vector3.up);
        Shot(game, "walltank-station-tank-20261225.png", new Vector3(42, 14, -58), new Vector3(25, 3, -74), Vector3.up);
        Debug.Log("[WALLTANK] DONE");
    }

    Entity Place(GameBootstrap game, int team, string kind, Vector3 pos)
    {
        bool legal = game.CanBuildAt(team, kind, pos);
        if (!legal)
        {
            float minGap = 1e9f; string minKind = "";
            Vector2 half = GameBootstrap.BuildingHalfExtents(kind, team == 0 ? game.playerCiv : 1 - game.playerCiv);
            foreach (var be in game.battle.entities)
            {
                if (be.isUnit || !be.Alive) continue;
                float g = GameBootstrap.RectGap(pos, half, be.Pos, new Vector2(be.footprintHalfX, be.footprintHalfZ));
                if (g < minGap) { minGap = g; minKind = be.kind + be.team + "@" + F(be.Pos.x) + "," + F(be.Pos.z); }
            }
            Debug.Log("[WALLTANK]|PLACE-DEBUG|team=" + team + "|kind=" + kind
                + "|canPlaceType=" + game.battle.CanPlaceType(team, kind)
                + "|typeCount=" + game.battle.TypeCount(team, kind)
                + "|maskCentre=" + game.battle.MaskBuildable(team, pos.x, pos.z)
                + "|minRectGap=" + F(minGap) + " vs " + minKind);
        }
        var e = game.PlaceBuilding(team, kind, pos);
        Debug.Log("[WALLTANK]|PLACE|team=" + team + "|kind=" + kind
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
            Debug.Log("[WALLTANK] SHOT " + name + " cam=" + pos.ToString("F1") + " look=" + look.ToString("F1"));
        }
        catch (System.Exception ex) { Debug.Log("[WALLTANK] SHOT-FAIL " + name + " " + ex.Message); }
    }
}
