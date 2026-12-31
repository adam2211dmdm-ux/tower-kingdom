using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkMapCheck (2026-12-25, Instinct 186153): map-wide building-overlap check
// after the AddStructure 0.62-shrink removal. Measures ACTUAL renderer bounds
// in-engine for every structure (menu backdrop, then a real match with the
// full CPU build plan placed for the dark north side and mirrored for the
// light south side, plus every other placeable kind). Raw numbers only;
// pairwise analysis is done from the logged bounds. Inert without the arg.
public class TKMapCheck : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkMapCheck")
            {
                var go = new GameObject("TKMapCheck");
                DontDestroyOnLoad(go);
                go.AddComponent<TKMapCheck>();
                return;
            }
    }

    static string F(float v) { return v.ToString("F3"); }

    // Encapsulate every renderer bound under go (model only for entities:
    // health bars / rings / bubble live outside e.model).
    static bool Measure(GameObject go, out Bounds b, out int nRend)
    {
        b = new Bounds(); nRend = 0; bool any = false;
        if (go == null) return false;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            string n = r.gameObject.name;
            if (n.Contains("Sparkle") || n.Contains("Bubble")) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            nRend++;
        }
        return any;
    }

    static void Rec(string phase, string group, string name, int team, string civ, GameObject go)
    {
        Bounds b; int n;
        if (!Measure(go, out b, out n))
        {
            Debug.Log("[MAPCHK]|REC|" + phase + "|" + group + "|" + name + "|" + team + "|" + civ + "|NORENDERERS");
            return;
        }
        Vector3 p = go.transform.position;
        Debug.Log("[MAPCHK]|REC|" + phase + "|" + group + "|" + name + "|" + team + "|" + civ
            + "|pos=" + F(p.x) + "," + F(p.z)
            + "|minx=" + F(b.min.x) + "|maxx=" + F(b.max.x)
            + "|minz=" + F(b.min.z) + "|maxz=" + F(b.max.z)
            + "|sizex=" + F(b.size.x) + "|sizez=" + F(b.size.z)
            + "|miny=" + F(b.min.y) + "|maxy=" + F(b.max.y)
            + "|bcx=" + F(b.center.x) + "|bcz=" + F(b.center.z)
            + "|nrend=" + n);
    }

    // Grouped parts (bridge-end tower = cylinder+collar+cone+finial, etc.)
    static void RecGroup(string phase, string group, string name, List<GameObject> parts)
    {
        Bounds b = new Bounds(); bool any = false; int n = 0;
        foreach (var go in parts)
        {
            Bounds pb; int pn;
            if (!Measure(go, out pb, out pn)) continue;
            if (!any) { b = pb; any = true; } else b.Encapsulate(pb);
            n += pn;
        }
        if (!any) { Debug.Log("[MAPCHK]|REC|" + phase + "|" + group + "|" + name + "|-1|-|NORENDERERS"); return; }
        Debug.Log("[MAPCHK]|REC|" + phase + "|" + group + "|" + name + "|-1|-"
            + "|pos=" + F(b.center.x) + "," + F(b.center.z)
            + "|minx=" + F(b.min.x) + "|maxx=" + F(b.max.x)
            + "|minz=" + F(b.min.z) + "|maxz=" + F(b.max.z)
            + "|sizex=" + F(b.size.x) + "|sizez=" + F(b.size.z)
            + "|miny=" + F(b.min.y) + "|maxy=" + F(b.max.y)
            + "|bcx=" + F(b.center.x) + "|bcz=" + F(b.center.z)
            + "|nrend=" + n);
    }

    void EnumerateWorld(string phase, GameObject world)
    {
        // bridges: end towers / posts grouped by position, deck+rails per bridge
        foreach (Transform child in world.transform)
        {
            string n = child.gameObject.name;
            if (n.StartsWith("MarbleBridge"))
            {
                var towers = new Dictionary<string, List<GameObject>>();
                var posts = new Dictionary<string, List<GameObject>>();
                var deck = new List<GameObject>();
                var piers = new List<GameObject>();
                foreach (Transform part in child)
                {
                    string pn = part.gameObject.name;
                    Vector3 pp = part.position;
                    string key = Mathf.RoundToInt(pp.x) + "_" + Mathf.RoundToInt(pp.z);
                    if (pn.StartsWith("BridgeEndTower"))
                    {
                        if (!towers.ContainsKey(key)) towers[key] = new List<GameObject>();
                        towers[key].Add(part.gameObject);
                    }
                    else if (pn.StartsWith("BridgePost") || pn == "BridgeOrb")
                    {
                        if (!posts.ContainsKey(key)) posts[key] = new List<GameObject>();
                        posts[key].Add(part.gameObject);
                    }
                    else if (pn.StartsWith("BridgePier")) piers.Add(part.gameObject);
                    else deck.Add(part.gameObject); // deck segs, rails, aprons, balusters, inlay
                }
                foreach (var kv in towers) RecGroup(phase, "bridge-end-tower", n + "@" + kv.Key, kv.Value);
                foreach (var kv in posts) RecGroup(phase, "bridge-post", n + "@" + kv.Key, kv.Value);
                RecGroup(phase, "bridge-deck", n, deck);
                RecGroup(phase, "bridge-piers", n, piers);
            }
        }
        foreach (Transform child in world.transform)
        {
            string n = child.gameObject.name;
            if (n.StartsWith("BaseZoneRim_")) Rec(phase, "basezone-pad", n, -1, "-", child.gameObject);
            else if (n.StartsWith("stone_wall")) Rec(phase, "menu-wall", n, -1, "-", child.gameObject);
            else if (n.StartsWith("building_home") || n.StartsWith("building_windmill"))
                Rec(phase, "menu-decor", n, -1, "-", child.gameObject);
            else if (n.StartsWith("CrystalHeart_")) Rec(phase, "crystal-heart", n, -1, "-", child.gameObject);
            else if (n == "WaterChannel" || n == "WaterTank") Rec(phase, "waterworks-part", n, -1, "-", child.gameObject);
        }
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[MAPCHK] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 5; i++) yield return null;
        var world = GameObject.Find("World");
        Debug.Log("[MAPCHK] BEGIN playerCiv(prefs)=" + game.playerCiv + " world=" + (world != null));

        // ---------- phase 1: menu backdrop, light south / dark north ----------
        game.playerCiv = 0;
        if (game.battle != null) game.battle.playerCiv = 0;
        game.BuildArena(null);
        for (int i = 0; i < 3; i++) yield return null;
        world = GameObject.Find("World");
        string[] menuKinds = { "king", "archertower", "barracks", "archery", "knighthall", "sawmill", "forge", "hunterhut" };
        foreach (Transform child in world.transform)
        {
            string n = child.gameObject.name;
            foreach (var k in menuKinds)
                if (n == k + "_0" || n == k + "_1")
                {
                    int team = n.EndsWith("_0") ? 0 : 1;
                    Rec("menu", "menu-building", n, team, team == 0 ? "light" : "dark", child.gameObject);
                }
        }
        EnumerateWorld("menu", world);

        // menu framing: camera state + viewport projection of backdrop buildings
        var cam = game.Cam;
        Debug.Log("[MAPCHK]|MENU-CAM|pos=" + cam.transform.position.ToString("F2")
            + "|rot=" + cam.transform.rotation.eulerAngles.ToString("F1")
            + "|fov=" + F(cam.fieldOfView) + "|aspect=" + F(cam.aspect));
        foreach (Transform child in world.transform)
        {
            string n = child.gameObject.name;
            bool isB = false;
            foreach (var k in menuKinds) if (n == k + "_0" || n == k + "_1") isB = true;
            if (!isB) continue;
            Bounds b; int nr;
            if (!Measure(child.gameObject, out b, out nr)) continue;
            float mnx = 9, mxx = -9, mny = 9, mxy = -9; int behind = 0;
            foreach (float cx in new[] { b.min.x, b.max.x })
            foreach (float cy in new[] { b.min.y, b.max.y })
            foreach (float cz in new[] { b.min.z, b.max.z })
            {
                Vector3 vp = cam.WorldToViewportPoint(new Vector3(cx, cy, cz));
                if (vp.z < 0) behind++;
                mnx = Mathf.Min(mnx, vp.x); mxx = Mathf.Max(mxx, vp.x);
                mny = Mathf.Min(mny, vp.y); mxy = Mathf.Max(mxy, vp.y);
            }
            Debug.Log("[MAPCHK]|MENU-VIEW|" + n + "|vpx=" + F(mnx) + ".." + F(mxx)
                + "|vpy=" + F(mny) + ".." + F(mxy) + "|behind=" + behind);
        }
        Capture(game, "mapcheck-menu-backdrop-20261225.png");

        // ---------- phase 2: real match, full build-out both factions ----------
        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false; // freeze AI/units; structures stay put
        world = GameObject.Find("World");
        Debug.Log("[MAPCHK] MATCH started entities=" + game.battle.entities.Count);

        float bs = BattleManager.BaseShift;
        // CPU plan verbatim (Battle.cs aiBuild), north/dark team 1;
        // mirrored in z for the light south team 0 (representative legal spots).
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
        // every other placeable kind + wall + the off-faction first building
        var extra = new List<System.Tuple<string, float, float>> {
            System.Tuple.Create("meatstore", 38f, 39f),
            System.Tuple.Create("cookhouse", -38f, 39f),
            System.Tuple.Create("waterworks", -10f, 13f),
            System.Tuple.Create("fishery", 13f, 15.5f),
            System.Tuple.Create("wall", 36f, 22f),
            System.Tuple.Create("wall", -36f, 22f),
        };
        for (int team = 0; team < 2; team++)
        {
            float s = team == 0 ? -1f : 1f;
            string first = "barracks"; // 188656: both civs, dark model dark_barracks
            foreach (var step in plan)
            {
                string kind = step.Item1 == "FIRST" ? first : step.Item1;
                Place(game, team, kind, new Vector3(step.Item2, 0, s * step.Item3), "plan");
            }
            foreach (var step in extra)
                Place(game, team, step.Item1, new Vector3(step.Item2, 0, s * step.Item3), "extra");
            // first-building model probe (barracks light / dark_barracks)
            Place(game, team, "barracks",
                new Vector3(team == 0 ? -38f : 38f, 0, s * 52f), "probe");
            yield return null;
        }
        for (int i = 0; i < 3; i++) yield return null;

        foreach (var e in game.battle.entities)
        {
            if (e == null || e.isUnit) continue;
            Rec("match", "match-building", e.kind + "_" + e.team, e.team,
                e.team == 0 ? "light" : "dark", e.model != null ? e.model : e.gameObject);
        }
        EnumerateWorld("match", world);
        // resource nodes spawned by StartBattle (iron/wood piles)
        foreach (Transform child in world.transform)
        {
            string n = child.gameObject.name;
            if (n.StartsWith("iron_pile")) Rec("match", "resource-node", n, -1, "-", child.gameObject);
        }
        Debug.Log("[MAPCHK] DONE");
    }

    void Place(GameBootstrap game, int team, string kind, Vector3 pos, string tag)
    {
        bool legal = game.CanBuildAt(team, kind, pos);
        var e = game.PlaceBuilding(team, kind, pos);
        Debug.Log("[MAPCHK]|PLACE|" + tag + "|team=" + team + "|kind=" + kind
            + "|pos=" + F(pos.x) + "," + F(pos.z) + "|canBuildAt=" + legal
            + "|placed=" + (e != null));
        if (e != null) { e.constructT = 0; } // final state; scale is spawn scale either way now
    }

    void Capture(GameBootstrap game, string name)
    {
        try
        {
            var cam = game.Cam;
            var rt = new RenderTexture(1280, 720, 24);
            var prevAspect = cam.aspect;
            cam.aspect = 1280f / 720f;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            cam.aspect = prevAspect;
            string dir = Path.Combine(Application.dataPath, "../../screenshots");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToPNG());
            Destroy(tex); Destroy(rt);
            Debug.Log("[MAPCHK] SHOT " + name);
        }
        catch (System.Exception ex) { Debug.Log("[MAPCHK] SHOT-FAIL " + ex.Message); }
    }
}
