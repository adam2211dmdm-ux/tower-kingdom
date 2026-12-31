using UnityEngine;
using System.Collections;

// -tkArcherProbe (2026-12-25, Instinct 186450+): raw measurement only.
// archer tower submesh bounds (dome vs body), dragonroost + blue-roof
// material colours, castle tower proportions. Inert without the arg.
public class TKArcherProbe : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkArcherProbe")
            {
                var go = new GameObject("TKArcherProbe");
                DontDestroyOnLoad(go);
                go.AddComponent<TKArcherProbe>();
                return;
            }
    }
    static string F(float v) { return v.ToString("F3"); }
    static string C(Color c) { return c.r.ToString("F3") + "," + c.g.ToString("F3") + "," + c.b.ToString("F3"); }

    void Dump(Entity e, string tag)
    {
        if (e == null) { Debug.Log("[PROBE]|" + tag + "|NULL"); return; }
        Debug.Log("[PROBE]|" + tag + "|kind=" + e.kind + "|team=" + e.team + "|civ=" + e.civ
            + "|pos=" + F(e.Pos.x) + "," + F(e.Pos.y) + "," + F(e.Pos.z)
            + "|modelTopY=" + F(e.modelTopY) + "|footprint=" + F(e.footprintHalfX) + "x" + F(e.footprintHalfZ)
            + "|radius=" + F(e.radius));
        if (e.model == null) return;
        foreach (var r in e.model.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            var b = r.bounds;
            string mats = "";
            foreach (var m in r.sharedMaterials)
                if (m != null) mats += m.name + "(" + C(m.color) + ",gloss=" + (m.HasProperty("_Glossiness") ? F(m.GetFloat("_Glossiness")) : "-")
                    + ",metal=" + (m.HasProperty("_Metallic") ? F(m.GetFloat("_Metallic")) : "-") + ") ";
            Debug.Log("[PROBE]|PART|" + tag + "|" + r.gameObject.name
                + "|centreRel=" + F(b.center.x - e.Pos.x) + "," + F(b.center.y - e.Pos.y) + "," + F(b.center.z - e.Pos.z)
                + "|size=" + F(b.size.x) + "x" + F(b.size.y) + "x" + F(b.size.z)
                + "|minYrel=" + F(b.min.y - e.Pos.y) + "|maxYrel=" + F(b.max.y - e.Pos.y)
                + "|mats=" + mats);
        }
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[PROBE] FATAL"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false;
        RenderSettings.fog = false;
        if (game.battle != null) game.battle.fogOff = true;

        var pl = game.PlaceBuilding(0, "archertower", new Vector3(-25f, 0, -43f));
        var pd = game.PlaceBuilding(1, "archertower", new Vector3(-25f, 0, 43f));
        var dr = game.PlaceBuilding(0, "dragonroost", new Vector3(0f, 0, -21f));
        var ba = game.PlaceBuilding(0, "barracks", new Vector3(-27f, 0, -33f));
        var fa = game.PlaceBuilding(0, "farm", new Vector3(-38f, 0, -24f));
        foreach (var e in new[] { pl, pd, dr, ba, fa }) if (e != null) e.constructT = 0;
        yield return null; yield return null;
        Dump(pl, "archertowerLight");
        Dump(pd, "archertowerDark");
        Dump(dr, "dragonroost");
        Dump(ba, "barracks");
        Dump(fa, "farm");
        foreach (var e in game.battle.entities)
            if (e.kind == "king" && e.team == 0) Dump(e, "castleLight");
        Debug.Log("[PROBE] DONE");
    }
}
