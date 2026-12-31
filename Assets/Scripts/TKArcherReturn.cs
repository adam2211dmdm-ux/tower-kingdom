using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkArcherReturn (2026-12-25, Instinct 186479/186480): ONE run, three
// checks. (1) Patch-133 archer return: garrison a archer tower,
// destroy it, archers must exit as normal units; also exercise the
// «أنزل الرماة» button path (SelRelease onClick) on a second tower.
// (2) Tower selection panel frame, Arabic UI, release button visible.
// (3) Mid-map river water frames x2 (1s apart) + shader-loaded check.
// Raw numbers. Inert without the arg. No APK, sends nothing.
public class TKArcherReturn : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkArcherReturn")
            {
                var go = new GameObject("TKArcherReturn");
                DontDestroyOnLoad(go);
                go.AddComponent<TKArcherReturn>();
                return;
            }
    }
    static string F(float v) { return v.ToString("F3"); }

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
            Debug.Log("[RET] SHOT " + name + " cam=" + pos.ToString("F1") + " look=" + look.ToString("F1"));
        }
        catch (System.Exception ex) { Debug.Log("[RET] SHOT-FAIL " + name + " " + ex.Message); }
    }

    static int RendOn(Entity e, out int total)
    {
        int on = 0; total = 0;
        if (e != null && e.model != null)
            foreach (var r in e.model.GetComponentsInChildren<Renderer>(true))
            { total++; if (r.enabled && r.gameObject.activeInHierarchy) on++; }
        return on;
    }

    void DumpArchers(string tag, List<Entity> archers, Entity tower)
    {
        foreach (var e in archers)
        {
            int tot; int on = RendOn(e, out tot);
            float dxz = tower != null
                ? Vector2.Distance(new Vector2(e.Pos.x, e.Pos.z), new Vector2(tower.Pos.x, tower.Pos.z)) : -1f;
            Debug.Log("[RET]|" + tag + "|kind=" + e.kind + "|alive=" + e.Alive + "|hp=" + F(e.hp)
                + "|garrisonTower=" + (e.garrisonTower != null ? e.garrisonTower.kind : "null")
                + "|pos=" + F(e.Pos.x) + "," + F(e.Pos.y) + "," + F(e.Pos.z)
                + "|distXZtoTower=" + F(dxz)
                + "|hold=" + e.holdPosition + "|hasOrder=" + e.hasOrder + "|joining=" + e.joining
                + "|downed=" + e.downed + "|inHospital=" + e.inHospital
                + "|modelActive=" + (e.model != null && e.model.activeSelf)
                + "|renderersOn=" + on + "/" + tot
                + "|teamRingActive=" + (e.teamRing != null && e.teamRing.activeSelf)
                + "|battalionId=" + e.battalionId);
        }
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[RET] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        Loc.SetLangSession(Loc.Ar);
        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false;
        RenderSettings.fog = false;
        if (game.battle != null) game.battle.fogOff = true;
        float bs = BattleManager.BaseShift;
        Debug.Log("[RET] BEGIN lang=" + Loc.Lang + " supplyUsed0=" + game.battle.SupplyUsed(0)
            + " entities=" + game.battle.entities.Count);

        // ---- water shader identity (before anything else) ----
        var shRes = Resources.Load<Shader>("Shaders/TKWater");
        var riverGo = GameObject.Find("RiverWater");
        var riverMr = riverGo != null ? riverGo.GetComponent<MeshRenderer>() : null;
        var riverMat = riverMr != null ? riverMr.sharedMaterial : null;
        Debug.Log("[RET]|WATER|resourcesShader=" + (shRes != null ? shRes.name : "NULL")
            + "|riverGo=" + (riverGo != null)
            + "|riverPos=" + (riverGo != null ? riverGo.transform.position.ToString("F2") : "-")
            + "|riverScale=" + (riverGo != null ? riverGo.transform.localScale.ToString("F2") : "-")
            + "|matShader=" + (riverMat != null && riverMat.shader != null ? riverMat.shader.name : "NULL")
            + "|sameShaderObject=" + (riverMat != null && shRes != null && riverMat.shader == shRes)
            + "|renderQueue=" + (riverMat != null ? riverMat.renderQueue : -1)
            + "|waterMatShader=" + GameBootstrap.WaterMat().shader.name);

        // ---- tower A: destroy-with-garrison ----
        var towerPos = new Vector3(-25f, 0, -(31f + bs));
        bool legalA = game.CanBuildAt(0, "archertower", towerPos);
        var towerA = game.PlaceBuilding(0, "archertower", towerPos);
        if (towerA != null) { towerA.constructT = 0; towerA.hp = towerA.maxHp; }
        Debug.Log("[RET]|TOWERA|canBuildAt=" + legalA + "|placed=" + (towerA != null)
            + "|pos=" + (towerA != null ? towerA.Pos.ToString("F2") : "-")
            + "|hp=" + (towerA != null ? F(towerA.hp) + "/" + F(towerA.maxHp) : "-")
            + "|radius=" + (towerA != null ? F(towerA.radius) : "-")
            + "|platformY=" + (towerA != null ? F(towerA.platformY) : "-"));

        var archerDef = UnitDef.DefsFor(0)[1];
        var archersA = new List<Entity>();
        for (int i = 0; i < 4; i++)
            archersA.Add(game.battle.SpawnUnit(0, archerDef, new Vector3(-25f + i * 1.2f, 0, towerPos.z - 5f)));
        int supplyBefore = game.battle.SupplyUsed(0);
        int sentA = towerA != null ? game.battle.SendArchersToTower(towerA) : 0;
        game.battle.running = true;
        for (int i = 0; i < 30; i++) yield return null;
        game.battle.running = false;
        Debug.Log("[RET]|GARRISON-A|sent=" + sentA + "|towerGarrison=" + (towerA != null ? towerA.garrison : -1)
            + "|cap=" + (towerA != null ? game.battle.GarrisonCap(towerA) : -1)
            + "|towerDmg=" + (towerA != null ? F(towerA.dmg) : "-")
            + "|supplyBeforeSpawn=" + supplyBefore + "|supplyGarrisoned=" + game.battle.SupplyUsed(0));
        DumpArchers("ARCHER-A-GARRISONED", archersA, towerA);

        // ---- (2) selection panel frame, Arabic, release button ----
        game.SelectBuilding(towerA);
        game.RefreshBattleHud();
        yield return null; yield return null;
        game.RefreshBattleHud();
        var selPanel = GameObject.Find("SelPanel");
        var selRelease = GameObject.Find("SelRelease");
        var selAction = GameObject.Find("SelAction");
        System.Func<GameObject, string> txtOf = go =>
        {
            if (go == null) return "GO-NULL";
            var t = go.GetComponentInChildren<Text>(true);
            if (t == null) return "TEXT-NULL";
            var rt = t.GetComponent<RectTransform>();
            return "text=[" + t.text + "] fontSize=" + t.fontSize
                + " prefW=" + F(t.preferredWidth) + " prefH=" + F(t.preferredHeight)
                + " rect=" + F(rt.rect.width) + "x" + F(rt.rect.height)
                + " active=" + go.activeInHierarchy;
        };
        System.Func<GameObject, string> rectOf = go =>
        {
            if (go == null) return "GO-NULL";
            var rt = go.GetComponent<RectTransform>();
            return "rect=" + F(rt.rect.width) + "x" + F(rt.rect.height)
                + " anchoredPos=" + rt.anchoredPosition.ToString("F1")
                + " active=" + go.activeInHierarchy;
        };
        Debug.Log("[RET]|PANEL|panel=" + rectOf(selPanel));
        Debug.Log("[RET]|PANEL|releaseBtn=" + rectOf(selRelease) + " " + txtOf(selRelease));
        Debug.Log("[RET]|PANEL|actionBtn=" + rectOf(selAction) + " " + txtOf(selAction));
        Debug.Log("[RET]|PANEL|locRelease=[" + Loc.T("sel.act.release") + "]");
        // frame: tower in view, HUD canvas ON (camera-space canvas)
        Shot(game, "archer-return-panel-20261225.png",
             new Vector3(-39, 20, towerPos.z + 16f), new Vector3(-25, 6f, towerPos.z), Vector3.up);

        // ---- (1a) destroy tower A with archers inside ----
        int supplyPreKill = game.battle.SupplyUsed(0);
        if (towerA != null) game.battle.Damage(towerA, 999999f, 1, "test");
        Debug.Log("[RET]|KILL-A|towerAlive=" + (towerA != null && towerA.Alive)
            + "|towerDead=" + (towerA != null && towerA.dead)
            + "|towerHp=" + (towerA != null ? F(towerA.hp) : "-")
            + "|towerGarrisonAfter=" + (towerA != null ? towerA.garrison : -1)
            + "|towerDmgAfter=" + (towerA != null ? F(towerA.dmg) : "-")
            + "|supplyPreKill=" + supplyPreKill + "|supplyPostKill=" + game.battle.SupplyUsed(0));
        DumpArchers("ARCHER-A-AFTER-KILL-IMMEDIATE", archersA, towerA);
        // let them settle as normal units (walk/join/ground clamp)
        game.battle.running = true;
        for (int i = 0; i < 180; i++) yield return null;
        game.battle.running = false;
        int exited = 0, normal = 0;
        foreach (var e in archersA)
        {
            if (e.Alive && e.garrisonTower == null) exited++;
            int tot; int on = RendOn(e, out tot);
            if (e.Alive && e.garrisonTower == null && !e.holdPosition && on > 0
                && e.model != null && e.model.activeSelf && e.Pos.y < 2f) normal++;
        }
        Debug.Log("[RET]|RESULT-A|exited=" + exited + "/4|normalUnits=" + normal + "/4"
            + "|supplyAfterSettle=" + game.battle.SupplyUsed(0));
        DumpArchers("ARCHER-A-SETTLED", archersA, towerA);

        // ---- (1b) «أنزل الرماة» button path on tower B ----
        var towerPosB = new Vector3(25f, 0, -(31f + bs));
        bool legalB = game.CanBuildAt(0, "archertower", towerPosB);
        var towerB = game.PlaceBuilding(0, "archertower", towerPosB);
        if (towerB != null) { towerB.constructT = 0; towerB.hp = towerB.maxHp; }
        var archersB = new List<Entity>();
        for (int i = 0; i < 4; i++)
            archersB.Add(game.battle.SpawnUnit(0, archerDef, new Vector3(25f + i * 1.2f, 0, towerPosB.z - 5f)));
        int sentB = towerB != null ? game.battle.SendArchersToTower(towerB) : 0;
        game.battle.running = true;
        for (int i = 0; i < 30; i++) yield return null;
        game.battle.running = false;
        int supplyPreBtn = game.battle.SupplyUsed(0);
        Debug.Log("[RET]|GARRISON-B|canBuildAt=" + legalB + "|placed=" + (towerB != null)
            + "|sent=" + sentB + "|towerGarrison=" + (towerB != null ? towerB.garrison : -1)
            + "|supplyPreButton=" + supplyPreBtn);
        DumpArchers("ARCHER-B-GARRISONED", archersB, towerB);
        game.SelectBuilding(towerB);
        game.RefreshBattleHud();
        yield return null;
        game.RefreshBattleHud();
        var relBtnGo = GameObject.Find("SelRelease");
        var relBtn = relBtnGo != null ? relBtnGo.GetComponent<Button>() : null;
        Debug.Log("[RET]|BUTTON|found=" + (relBtn != null)
            + "|active=" + (relBtnGo != null && relBtnGo.activeInHierarchy)
            + " " + txtOf(relBtnGo));
        if (relBtn != null) relBtn.onClick.Invoke();
        Debug.Log("[RET]|BUTTON-AFTER|towerGarrison=" + (towerB != null ? towerB.garrison : -1)
            + "|towerDmg=" + (towerB != null ? F(towerB.dmg) : "-")
            + "|towerAlive=" + (towerB != null && towerB.Alive)
            + "|supplyPostButton=" + game.battle.SupplyUsed(0));
        DumpArchers("ARCHER-B-AFTER-BUTTON-IMMEDIATE", archersB, towerB);
        game.battle.running = true;
        for (int i = 0; i < 180; i++) yield return null;
        game.battle.running = false;
        int exitedB = 0, normalB = 0;
        foreach (var e in archersB)
        {
            if (e.Alive && e.garrisonTower == null) exitedB++;
            int tot; int on = RendOn(e, out tot);
            if (e.Alive && e.garrisonTower == null && !e.holdPosition && on > 0
                && e.model != null && e.model.activeSelf && e.Pos.y < 2f) normalB++;
        }
        Debug.Log("[RET]|RESULT-B|exited=" + exitedB + "/4|normalUnits=" + normalB + "/4"
            + "|supplyAfterSettle=" + game.battle.SupplyUsed(0));
        DumpArchers("ARCHER-B-SETTLED", archersB, towerB);

        // ---- (3) mid-map river frames, 1s apart, HUD off ----
        game.SelectBuilding(null);
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        // river runs along X at z=0, width 17.4 (RiverHalf 8.7), bridges
        // at x=+-27: frame centre x=0 is mid-map river, no bridge/canal/sea
        Shot(game, "river-midmap-20261225-a.png", new Vector3(-14, 13, -20), new Vector3(4, -0.34f, 2), Vector3.up);
        yield return new WaitForSecondsRealtime(1.0f);
        Shot(game, "river-midmap-20261225-b.png", new Vector3(-14, 13, -20), new Vector3(4, -0.34f, 2), Vector3.up);
        Debug.Log("[RET] DONE");
        yield return null;
        Application.Quit();
    }
}
