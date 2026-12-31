using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkArcherFix (2026-12-25, Instinct 186450/186452/186454/186457/186459):
// verification for archer platform + dome, dragon-roost recolour, blue
// roof desaturation, farm worked plots, street termini; then ONLY the
// final match-acceleration phase standalone (the phase that OOM-killed
// the full suite). Raw numbers. Inert without the arg. No APK.
public class TKArcherFix : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkArcherFix" || a == "-tkArcherFinalOnly")
            {
                var go = new GameObject("TKArcherFix");
                DontDestroyOnLoad(go);
                go.AddComponent<TKArcherFix>();
                return;
            }
    }
    static string F(float v) { return v.ToString("F3"); }
    static string C(Color c) { return c.r.ToString("F3") + "," + c.g.ToString("F3") + "," + c.b.ToString("F3"); }

    Entity Place(GameBootstrap game, int team, string kind, Vector3 pos)
    {
        bool legal = game.CanBuildAt(team, kind, pos);
        var e = game.PlaceBuilding(team, kind, pos);
        Debug.Log("[ARCHER]|PLACE|team=" + team + "|kind=" + kind + "|pos=" + F(pos.x) + "," + F(pos.z)
            + "|canBuildAt=" + legal + "|placed=" + (e != null));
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
            Debug.Log("[ARCHER] SHOT " + name + " cam=" + pos.ToString("F1") + " look=" + look.ToString("F1"));
        }
        catch (System.Exception ex) { Debug.Log("[ARCHER] SHOT-FAIL " + name + " " + ex.Message); }
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[ARCHER] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false;
        RenderSettings.fog = false;
        if (game.battle != null) game.battle.fogOff = true;
        Debug.Log("[ARCHER] BEGIN pathSegments=" + GameBootstrap.BasePathSegments
            + " dirtPatches=" + GameBootstrap.DirtPatches
            + " farmFurrows=" + GameBootstrap.FarmFurrows
            + " farmCrops=" + GameBootstrap.FarmCrops
            + " farmFencePosts=" + GameBootstrap.FarmFencePosts);

        bool finalOnly = false;
        foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-tkArcherFinalOnly") finalOnly = true;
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
        if (finalOnly)
        {
            // lean standalone staging for the final phase only: full-plan
            // staging OOM/thrashed twice (entities 517 / frozen at 397);
            // castles + training buildings + archer towers is the
            // smallest state that still has to fight a real match out.
            plan = new List<System.Tuple<string, float, float>> {
                System.Tuple.Create("FIRST", -27f, 21f + bs),
                System.Tuple.Create("archery", -10f, 21f + bs),
                System.Tuple.Create("knighthall", 11f, 21f + bs),
                System.Tuple.Create("archertower", -25f, 31f + bs),
                System.Tuple.Create("archertower", 25f, 31f + bs),
                System.Tuple.Create("farm", -38f, 12f + bs),
            };
        }
        Entity towerL = null, towerD = null, roost = null, barracks = null;
        for (int team = 0; team < 2; team++)
        {
            float s = team == 0 ? -1f : 1f;
            string first = team == 0 ? "barracks" : "church";
            foreach (var step in plan)
            {
                var e = Place(game, team, step.Item1 == "FIRST" ? first : step.Item1,
                              new Vector3(step.Item2, 0, s * step.Item3));
                if (team == 0 && step.Item1 == "archertower" && step.Item2 < -20f && step.Item2 > -30f) towerL = e;
                if (team == 1 && step.Item1 == "archertower" && step.Item2 < -20f && step.Item2 > -30f) towerD = e;
                if (team == 0 && step.Item1 == "dragonroost") roost = e;
                if (team == 0 && step.Item1 == "FIRST") barracks = e;
            }
            if (!finalOnly) { Place(game, team, "waterworks", new Vector3(24f, 0, s * 74f)); Place(game, team, "wall", new Vector3(36f, 0, s * 18f)); }
            yield return null;
        }
        for (int i = 0; i < 5; i++) yield return null;
        Debug.Log("[ARCHER] AFTER-PLAN farmFurrows=" + GameBootstrap.FarmFurrows
            + " farmCrops=" + GameBootstrap.FarmCrops
            + " farmFencePosts=" + GameBootstrap.FarmFencePosts);

        // ---- platform + dome raw numbers, both civs ----
        foreach (var tw in new[] { towerL, towerD })
        {
            if (tw == null) { Debug.Log("[ARCHER]|TOWER|NULL"); continue; }
            Transform plat = tw.transform.Find("ArcherPlatform");
            Bounds pb = new Bounds(); bool hasP = false;
            if (plat != null)
            {
                var pr = plat.GetComponent<MeshRenderer>();
                if (pr != null) { pb = pr.bounds; hasP = true; }
            }
            int merlons = 0, corbels = 0;
            foreach (Transform ch in tw.transform)
            {
                if (ch.name == "ArcherPlatformMerlon") merlons++;
                if (ch.name == "ArcherPlatformCorbel") corbels++;
            }
            // dome/roof bounds after shrink
            string dome = "none";
            foreach (var r in tw.model.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("_roof") && !n.Contains("_d") && !n.Contains("_l") || n == "roof.001")
                    dome = r.gameObject.name + " size=" + F(r.bounds.size.x) + "x" + F(r.bounds.size.y) + "x" + F(r.bounds.size.z)
                         + " yRel=" + F(r.bounds.min.y - tw.Pos.y) + ".." + F(r.bounds.max.y - tw.Pos.y);
            }
            Debug.Log("[ARCHER]|TOWER|team=" + tw.team + "|civ=" + tw.civ
                + "|footprintRadius=" + F(tw.radius)
                + "|platformY=" + F(tw.platformY)
                + "|platformBounds=" + (hasP ? F(pb.size.x) + "x" + F(pb.size.y) + "x" + F(pb.size.z) : "MISSING")
                + "|platformTopRel=" + (hasP ? F(pb.max.y - tw.Pos.y) : "-")
                + "|merlons=" + merlons + "|corbels=" + corbels
                + "|modelTopY=" + F(tw.modelTopY) + "|dome=" + dome);
        }

        // ---- recolour raw numbers ----
        if (roost != null)
            foreach (var r in roost.model.GetComponentsInChildren<MeshRenderer>(true))
            {
                string n = r.gameObject.name;
                if (n == "Spire" || n == "RockBase" || n == "Crystal0" || n == "Banner1")
                    Debug.Log("[ARCHER]|ROOST|" + n + "|mat=" + r.sharedMaterial.name + "|color=" + C(r.sharedMaterial.color));
            }
        if (barracks != null)
            foreach (var r in barracks.model.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.name.ToLowerInvariant().Contains("_roof"))
                        Debug.Log("[ARCHER]|ROOF|mat=" + m.name + "|color=" + C(m.color));

        // ---- garrison both towers, all 4 drawn on platform ----
        var archerDefL = UnitDef.DefsFor(0)[1];
        var archerDefD = UnitDef.DefsFor(1)[1];
        for (int i = 0; i < 4; i++)
            game.battle.SpawnUnit(0, archerDefL, new Vector3(-25f + i * 1.2f, 0, -36f));
        for (int i = 0; i < 4; i++)
            game.battle.SpawnUnit(1, archerDefD, new Vector3(-25f + i * 1.2f, 0, 36f));
        int sentL = towerL != null ? game.battle.SendArchersToTower(towerL) : 0;
        int sentD = towerD != null ? game.battle.SendArchersToTower(towerD) : 0;
        game.battle.running = true;
        for (int i = 0; i < 40; i++) yield return null;
        game.battle.running = false;
        Debug.Log("[ARCHER]|GARRISON|sentLight=" + sentL + "|sentDark=" + sentD);
        foreach (var tw in new[] { towerL, towerD })
        {
            if (tw == null) continue;
            foreach (var e in game.battle.entities)
            {
                if (e.garrisonTower != tw) continue;
                int rendOn = 0, rendTotal = 0;
                if (e.model != null)
                    foreach (var r in e.model.GetComponentsInChildren<Renderer>(true))
                    { rendTotal++; if (r.enabled) rendOn++; }
                float ringR = Vector2.Distance(new Vector2(e.Pos.x, e.Pos.z), new Vector2(tw.Pos.x, tw.Pos.z));
                Debug.Log("[ARCHER]|ARCHER|team=" + tw.team
                    + "|pos=" + F(e.Pos.x) + "," + F(e.Pos.y) + "," + F(e.Pos.z)
                    + "|feetAboveTowerOrigin=" + F(e.Pos.y - tw.Pos.y)
                    + "|platformY=" + F(tw.platformY)
                    + "|ringR=" + F(ringR)
                    + "|renderersOn=" + rendOn + "/" + rendTotal
                    + "|teamRingActive=" + (e.teamRing != null && e.teamRing.activeSelf));
            }
        }

        // ---- frames ----
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        if (!finalOnly) Shot(game, "archer-tower-platform-20261225.png", new Vector3(-39, 23, -27), new Vector3(-25, 9.5f, -43), Vector3.up);
        if (!finalOnly) Shot(game, "archer-base-topdown-20261225.png", new Vector3(0, 78, -48), new Vector3(0, 0, -48), new Vector3(0, 0, 1));
        if (!finalOnly) Shot(game, "archer-gameplay-20261225.png", new Vector3(58, 30, -28), new Vector3(8, 0, -66), Vector3.up);
        Debug.Log("[ARCHER] FRAMES DONE");

        // ---- final match-acceleration phase ONLY, standalone ----
        // Same shape as TestDriver's tail: speedMul 60, auto-train the
        // player, wait for match end. Fresh state (full plan both
        // sides) instead of the suite's accumulated state that OOMed.
        System.GC.Collect();
        Resources.UnloadUnusedAssets();
        yield return null;
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = true;
        float t0 = Time.realtimeSinceStartup;
        game.battle.speedMul = 60f;
        game.battle.running = true;
        float waited = 0f; float lastLog = -99f;
        while (!game.battle.over && waited < 300f)
        {
            // run 1 OOM-killed at entities=517 (unbounded auto-train,
            // ~117 renderers per unit model). Same phase shape, but
            // training pauses while the player already fields 70 alive
            // -- the match still has to be won by fighting.
            int aliveP = 0;
            foreach (var e in game.battle.entities) if (e.Alive && e.isUnit && e.team == 0) aliveP++;
            game.battle.elixirP = 5000f;
            if (aliveP < (finalOnly ? 40 : 70))
                foreach (var d in UnitDef.DefsFor(game.playerCiv)) game.battle.TryTrain(0, d);
            yield return new WaitForSecondsRealtime(0.8f);
            waited += 0.8f;
            if (waited - lastLog >= 20f)
            {
                lastLog = waited;
                System.GC.Collect();
                int alive0 = 0, alive1 = 0; float king0 = -1, king1 = -1;
                foreach (var e in game.battle.entities)
                {
                    if (!e.Alive) continue;
                    if (e.team == 0) alive0++; else alive1++;
                    if (e.kind == "king" && e.team == 0) king0 = e.hp;
                    if (e.kind == "king" && e.team == 1) king1 = e.hp;
                }
                Debug.Log("[ARCHER]|FINALPHASE|waited=" + F(waited) + "s|over=" + game.battle.over
                    + "|alive0=" + alive0 + "|alive1=" + alive1
                    + "|kingHp0=" + F(king0) + "|kingHp1=" + F(king1)
                    + "|entities=" + game.battle.entities.Count);
            }
        }
        float realSecs = Time.realtimeSinceStartup - t0;
        Debug.Log("[ARCHER]|FINALPHASE-RESULT|" + (game.battle.over ? "PASS" : "FAIL")
            + "|matchCompleted=" + game.battle.over
            + "|waited=" + F(waited) + "s|realSecs=" + F(realSecs)
            + "|screen=" + game.CurrentScreen);
        yield return new WaitForSecondsRealtime(2.2f);
        Debug.Log("[ARCHER]|RESULT-SCREEN|" + (game.CurrentScreen == "result" ? "PASS" : "FAIL")
            + "|screen=" + game.CurrentScreen);
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        Shot(game, "archer-finalphase-end-20261225.png", new Vector3(58, 30, -28), new Vector3(8, 0, -66), Vector3.up);
        Debug.Log("[ARCHER] DONE");
    }
}
