using UnityEngine;
using System.Collections;

// -tkImpactFrame (main, 2026-01-01 14:07 EET): two things from one pass.
//  A. One frame, from the gameplay camera, of the combat impacts at their real on-screen size, with
//     a 1.8 m soldier in shot as the ruler and the measured heights printed in the same frame, so
//     the picture and the number cannot disagree.
//  B. One line per unit kind: the effect it plays on a hit, the effect it plays when it dies, the
//     effect's height in metres and on screen, and whether any part of it is missing a texture.
//     The catapult gets its own line for the reason main gave: its hit effect and its demolition
//     effect are different events, and a siege that plays the small hit effect against a wall reads
//     wrong at exactly the moment it should feel heavy.
// A frame whose camera missed its subject prints its offset and says so, so it can be thrown away.
// Inert without its argument.
public class TKImpactFrame : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        bool on = false;
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkImpactFrame") on = true;
        if (!on) return;
        var go = new GameObject("TKImpactFrame");
        DontDestroyOnLoad(go);
        go.AddComponent<TKImpactFrame>();
    }

    GameBootstrap g;
    Vector3 spot = new Vector3(-6f, 0f, -46f);

    bool Measure(GameObject go, out float worldH, out float screenPct)
    {
        worldH = 0f; screenPct = 0f;
        if (go == null) return false;
        var rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends == null || rends.Length == 0) return false;
        bool has = false; Bounds b = default(Bounds);
        foreach (var r in rends)
        {
            if (r == null) continue;
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        if (!has) return false;
        worldH = b.size.y;
        var cam = Camera.main;
        if (cam == null) return false;
        Vector3 a = cam.WorldToScreenPoint(new Vector3(b.center.x, b.min.y, b.center.z));
        Vector3 c = cam.WorldToScreenPoint(new Vector3(b.center.x, b.max.y, b.center.z));
        if (a.z <= 0f || c.z <= 0f) return false;
        screenPct = Mathf.Abs(c.y - a.y) / Mathf.Max(1f, Screen.height) * 100f;
        return true;
    }
    void Report(string effect, GameObject go, float soldierPct)
    {
        float h, pct;
        bool ok = Measure(go, out h, out pct);
        Debug.Log("[TKIMPACT] frame effect=" + effect + " onScreenHeight=" + pct.ToString("F1") + "%"
            + " worldHeight=" + h.ToString("F2") + "m"
            + " soldierOnScreen=" + soldierPct.ToString("F1") + "%"
            + " ratioToSoldier=" + (soldierPct > 0.01f ? (pct / soldierPct).ToString("F2") : "n/a")
            + " measured=" + ok);
    }

    static readonly string[] Kinds = {
        "swordsman","archer","magicarcher","firemage","knight","shadowknight","cavalry","darkcavalry",
        "catapult","darkcatapult","medic","spy","builder","cook","lumberjack","miner","ship",
        "deer","goldendeer"
    };

    IEnumerator Start()
    {
        for (int i = 0; i < 600 && g == null; i++) { g = GameBootstrap.Instance; yield return null; }
        if (g == null) { Debug.Log("[TKIMPACT] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        g.playerCiv = 0;
        g.StartBattle();
        for (int i = 0; i < 5; i++) yield return null;
        g.battle.running = true;
        g.battle.over = false;
        g.battle.fogOff = true;
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;

        var soldier = g.battle.SpawnUnit(0, UnitDef.Get("swordsman"), spot);
        if (soldier == null) { Debug.Log("[TKIMPACT] FATAL no soldier"); yield break; }
        Vector3 wantPos = new Vector3(spot.x + 7.5f, 3.2f, spot.z - 6.0f);
        Vector3 wantLook = new Vector3(spot.x + 0.65f, 1.0f, spot.z);
        g.camOverride = true; g.camOverridePos = wantPos; g.camOverrideLook = wantLook;
        yield return null;

        // ---------- A. one frame, four effects, a soldier as the ruler ----------
        var arrow = ArrowHitFx.Spawn(spot + new Vector3(-2.2f, 1.25f, 0.4f), 9.6f);
        var demo = BuildingDemolitionFx.Spawn(spot + new Vector3(3.2f, 0f, 0.6f), 9.6f, 2.4f);
        var sword = UnitImpactFx.Spawn("swordsman", spot + new Vector3(0.9f, 1.0f, 0.3f), Quaternion.identity, null);
        var cav = UnitImpactFx.Spawn("cavalry", spot + new Vector3(-0.6f, 1.0f, 1.9f), Quaternion.identity, null);
        Debug.Log("[TKIMPACT] spawned arrow=" + (arrow != null) + " demolition=" + (demo != null)
            + " swordsman=" + (sword != null) + " cavalry=" + (cav != null));
        for (int f = 0; f < 4; f++) yield return null;
        float sh, spct;
        Measure(soldier.model != null ? soldier.model : soldier.gameObject, out sh, out spct);
        Debug.Log("[TKIMPACT] ruler kind=swordsman worldHeight=" + sh.ToString("F2") + "m onScreen=" + spct.ToString("F1") + "%");
        Report("arrow-hit", arrow != null ? arrow.gameObject : null, spct);
        Report("demolition", demo != null ? demo.gameObject : null, spct);
        Report("unit-swordsman", sword != null ? sword.gameObject : null, spct);
        Report("unit-cavalry", cav != null ? cav.gameObject : null, spct);
        var cam = Camera.main;
        if (cam != null)
        {
            float off = Vector3.Distance(cam.transform.position, wantPos);
            Debug.Log("[TKCAP] fx-impacts-one-frame camAt=" + cam.transform.position.x.ToString("F1") + ","
                + cam.transform.position.y.ToString("F1") + "," + cam.transform.position.z.ToString("F1")
                + " wanted=" + wantPos.x.ToString("F1") + "," + wantPos.y.ToString("F1") + "," + wantPos.z.ToString("F1")
                + " off=" + off.ToString("F2") + " verdict=" + (off < 0.5f ? "OK" : "CAMERA MISMATCH"));
        }
        Capture("fx-impacts-one-frame");
        yield return new WaitForSeconds(0.25f);
        Capture("fx-impacts-one-frame-late");

        // ---------- B. one line per unit kind ----------
        foreach (var kind in Kinds)
        {
            var def = UnitDef.Get(kind);
            if (def == null) { Debug.Log("[TKIMPACT] kind=" + kind + " NO DEF"); continue; }
            var u = g.battle.SpawnUnit(0, def, spot);
            yield return null;
            if (u == null) { Debug.Log("[TKIMPACT] kind=" + kind + " NO UNIT"); continue; }

            var hit = UnitImpactFx.Spawn(kind, spot + new Vector3(0f, 1.0f, 0.6f), Quaternion.identity, null);
            yield return null;
            yield return null;
            float h = 0f, pct = 0f;
            bool measured = hit != null && Measure(hit.gameObject, out h, out pct);
            // MissingTexture is a counter on the spawned INSTANCE, not on the static factory - the
            // build caught that as CS0117 and the compile gate had that family excluded, so a real
            // one got through (run 53138831245). Read from the instance that was actually spawned.
            int missDelta = hit != null ? hit.MissingTexture : -1;
            string hitName = hit == null ? "NONE" : kind + "_impact_LOD0";

            int deathBefore = UnitDeathFx.Spawned;
            int cannonBefore = CannonExplosionFx.Spawned;
            g.battle.ForceKill(u);
            yield return null;
            yield return null;
            int deathDelta = UnitDeathFx.Spawned - deathBefore;
            int cannonDelta = CannonExplosionFx.Spawned - cannonBefore;
            string deathName = deathDelta > 0 ? "UnitDeathFx" : (cannonDelta > 0 ? "CannonExplosionFx" : "NONE");

            Debug.Log("[TKIMPACT] table kind=" + kind
                + " hit=" + hitName
                + " hitHeight=" + h.ToString("F2") + "m"
                + " hitOnScreen=" + pct.ToString("F1") + "%"
                + " measured=" + measured
                + " missingTexture=" + (missDelta > 0 ? "YES(" + missDelta + ")" : "no")
                + " death=" + deathName
                + " inMatchHitWired=" + (UnitImpactFx.Has(kind) ? "yes" : "no"));
            yield return new WaitForSeconds(0.15f);
        }
        // the two events that are not unit impacts, named for the siege line main asked about
        Debug.Log("[TKIMPACT] siege catapultHit=CannonExplosionFx (Battle.cs cannonball impact)"
            + " demolition=BuildingDemolitionFx (Battle.cs building destroyed)"
            + " demolitionCardsMissingTexture=" + BuildingDemolitionFx.CardsMissingTexture
            + " arrowHitParts=" + ArrowHitFx.PartsLod0);
        Debug.Log("[TKIMPACT] RESULT done");
        Debug.Log("[TKIMPACT] DONE");
        g.camOverride = false;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#else
        Application.Quit();
#endif
    }
    // Same render path the walk's own captures use: the gameplay camera into a RenderTexture, so
    // the frame is the camera the player sees and not a second camera that happens to look similar.
    void Capture(string name)
    {
        var cam = g.Cam != null ? g.Cam : Camera.main;
        if (cam == null) { Debug.Log("[TKIMPACT] capture " + name + " FAILED no camera"); return; }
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
        string dir = System.IO.Path.Combine(Application.dataPath, "../../screenshots");
        try { System.IO.Directory.CreateDirectory(dir); } catch { }
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Object.Destroy(tex); Object.Destroy(rt);
        Debug.Log("[TKIMPACT] capture " + name);
    }
}
