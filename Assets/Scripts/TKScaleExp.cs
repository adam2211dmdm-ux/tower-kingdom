using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkScaleExp (2026-12-25, Instinct 186399/186400): building-scale
// EXPERIMENT verification. Real match, full CPU plan + every other
// placeable kind for both factions (south light, north dark), measures
// ACTUAL renderer bounds per building vs target height, logs health-bar
// Y vs measured top, scans buildable-mask area, captures top-down base
// frame + station closeup candidates. Raw numbers only; analysis is
// done from the log. Inert without the arg. Delete with the experiment.
public class TKScaleExp : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkScaleExp")
            {
                var go = new GameObject("TKScaleExp");
                DontDestroyOnLoad(go);
                go.AddComponent<TKScaleExp>();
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
            // econ dressing / sparkles are not the building model
            bool skip = false;
            for (Transform t = r.transform; t != null && t != go.transform; t = t.parent)
                if (t.name == "EconArt" || t.name.Contains("Sparkle")) { skip = true; break; }
            if (skip) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return any;
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[SCALEEXP] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 5; i++) yield return null;

        game.playerCiv = 0; // south light, north dark
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false; // freeze AI/units; structures stay put
        RenderSettings.fog = false;
        Debug.Log("[SCALEEXP] BEGIN entities=" + game.battle.entities.Count);

        float bs = BattleManager.BaseShift;
        var plan = new List<System.Tuple<string, float, float>> {
            System.Tuple.Create("FIRST", -14f, 27f + bs),
            System.Tuple.Create("archery", 0f, 27f + bs),
            System.Tuple.Create("hunterhut", 23f, 43f + bs),
            System.Tuple.Create("sawmill", -24f, 32f + bs),
            System.Tuple.Create("forge", 24f, 32f + bs),
            System.Tuple.Create("elixirstore", -23f, 43f + bs),
            System.Tuple.Create("elixirmine", -23f, 48.5f + bs),
            System.Tuple.Create("knighthall", 14f, 27f + bs),
            System.Tuple.Create("archertower", -23f, 37.5f + bs),
            System.Tuple.Create("archertower", 23f, 37.5f + bs),
            System.Tuple.Create("farm", -8f, 20f + bs),
            System.Tuple.Create("hospital", 8f, 20f + bs),
            System.Tuple.Create("archertower", -30f, 40f + bs),
            System.Tuple.Create("archertower", 30f, 40f + bs),
            System.Tuple.Create("port", 9f, BattleManager.RiverHalf + 2.8f),
            System.Tuple.Create("dragonroost", 0f, 16f + bs),
        };
        var extra = new List<System.Tuple<string, float, float>> {
            System.Tuple.Create("meatstore", 38f, 39f),
            System.Tuple.Create("cookhouse", -38f, 39f),
            System.Tuple.Create("waterworks", 24f, 74f), // merge149 station spot
            System.Tuple.Create("fishery", 13f, 15.5f),
            System.Tuple.Create("wall", 36f, 22f),
            System.Tuple.Create("wall", -36f, 22f),
        };
        for (int team = 0; team < 2; team++)
        {
            float s = team == 0 ? -1f : 1f;
            string first = team == 0 ? "barracks" : "church";
            foreach (var step in plan)
                Place(game, team, step.Item1 == "FIRST" ? first : step.Item1,
                      new Vector3(step.Item2, 0, s * step.Item3));
            foreach (var step in extra)
                Place(game, team, step.Item1, new Vector3(step.Item2, 0, s * step.Item3));
            Place(game, team, team == 0 ? "church" : "barracks",
                  new Vector3(team == 0 ? -38f : 38f, 0, s * 52f)); // off-faction probe
            yield return null;
        }
        for (int i = 0; i < 5; i++) yield return null;

        // ---- measure every building ----
        foreach (var e in game.battle.entities)
        {
            if (e == null || e.isUnit) continue;
            int civ = e.team == 0 ? game.playerCiv : 1 - game.playerCiv;
            Bounds b;
            if (!Measure(e.model != null ? e.model : e.gameObject, out b))
            { Debug.Log("[SCALEEXP]|REC|" + e.kind + "|" + e.team + "|NORENDERERS"); continue; }
            float topRel = b.max.y - e.transform.position.y;
            Debug.Log("[SCALEEXP]|REC|kind=" + e.kind + "|team=" + e.team
                + "|civ=" + (civ == 1 ? "dark" : "light")
                + "|target=" + F(GameBootstrap.BuildingTargetHeight(e.kind))
                + "|raw=" + F(GameBootstrap.BuildingRawHeight(e.kind, civ))
                + "|scale=" + F(GameBootstrap.BuildingScale(e.kind, civ))
                + "|height=" + F(b.size.y)
                + "|sizex=" + F(b.size.x) + "|sizez=" + F(b.size.z)
                + "|minx=" + F(b.min.x) + "|maxx=" + F(b.max.x)
                + "|minz=" + F(b.min.z) + "|maxz=" + F(b.max.z)
                + "|miny=" + F(b.min.y) + "|maxy=" + F(b.max.y)
                + "|groundY=" + F(e.transform.position.y)
                + "|barY=" + F(e.barHeight) + "|barAboveTop=" + F(e.barHeight - topRel)
                + "|radius=" + F(e.radius)
                + "|pos=" + F(e.transform.position.x) + "," + F(e.transform.position.z));
        }
        // one soldier for scale reference
        foreach (var e in game.battle.entities)
        {
            if (e == null || !e.isUnit || e.team != 0 || e.model == null) continue;
            Bounds b;
            if (Measure(e.model, out b))
                Debug.Log("[SCALEEXP]|UNIT|kind=" + e.kind + "|height=" + F(b.size.y)
                    + "|pos=" + F(e.transform.position.x) + "," + F(e.transform.position.z));
            break;
        }
        // buildable mask area per team (1 m grid over own half)
        for (int team = 0; team < 2; team++)
        {
            float s = team == 0 ? -1f : 1f; int cells = 0;
            for (float x = -59.5f; x <= 59.5f; x += 1f)
                for (float z = 0.5f; z <= 89.5f; z += 1f)
                    if (game.battle.MaskBuildable(team, x, s * z)) cells++;
            Debug.Log("[SCALEEXP]|MASK|team=" + team + "|buildableM2=" + cells);
        }

        // ---- frames (2048x932 like merge149, fog off) ----
        var cam = game.Cam;
        Debug.Log("[SCALEEXP] CAM fov=" + F(cam.fieldOfView));
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        // top-down over the south (light) base, river toward top of frame
        Shot(game, "scaleexp-cand-topdown-a.png", new Vector3(0, 80, -48), new Vector3(0, 0, -48), new Vector3(0, 0, 1));
        Shot(game, "scaleexp-cand-topdown-b.png", new Vector3(0, 95, -46), new Vector3(0, 0, -46), new Vector3(0, 0, 1));
        // station closeup candidates, merge149 angle: camera NE of the
        // station (24,-74) looking SW to sea, castle on the right edge
        Shot(game, "scaleexp-cand-station-a.png", new Vector3(52, 26, -52), new Vector3(22, 0, -80), Vector3.up);
        Shot(game, "scaleexp-cand-station-b.png", new Vector3(46, 20, -56), new Vector3(20, 1, -79), Vector3.up);
        Shot(game, "scaleexp-cand-station-c.png", new Vector3(58, 32, -48), new Vector3(18, 0, -82), Vector3.up);
        Debug.Log("[SCALEEXP] DONE");
    }

    void Place(GameBootstrap game, int team, string kind, Vector3 pos)
    {
        bool legal = game.CanBuildAt(team, kind, pos);
        var e = game.PlaceBuilding(team, kind, pos);
        Debug.Log("[SCALEEXP]|PLACE|team=" + team + "|kind=" + kind
            + "|pos=" + F(pos.x) + "," + F(pos.z) + "|canBuildAt=" + legal
            + "|placed=" + (e != null));
        if (e != null) e.constructT = 0;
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
            Debug.Log("[SCALEEXP] SHOT " + name + " cam=" + pos.ToString("F1") + " look=" + look.ToString("F1"));
        }
        catch (System.Exception ex) { Debug.Log("[SCALEEXP] SHOT-FAIL " + name + " " + ex.Message); }
    }
}
