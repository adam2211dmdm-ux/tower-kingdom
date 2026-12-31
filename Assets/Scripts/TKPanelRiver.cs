using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkPanelRiver (2026-12-25, Instinct 186524+186529): ONE verification run.
// (1) Release button «إنزال» label/rect/preferred size, AR + EN panel frames.
// (2) Send-archers button: 4/4 disabled+«الحامية مليانة», 2/4 enabled and its
//     onClick really sends, release button still empties the garrison (patch 133).
// (3) River bank ribbons (vertex/edge stats), water shader identity/colours,
//     bank close frame + river-sea mouth frame. Raw numbers. Inert without arg.
public class TKPanelRiver : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-tkPanelRiver")
            {
                var go = new GameObject("TKPanelRiver");
                DontDestroyOnLoad(go);
                go.AddComponent<TKPanelRiver>();
                return;
            }
    }
    static string F(float v) { return v.ToString("F3"); }
    static string C(Color c) { return "(" + F(c.r) + "," + F(c.g) + "," + F(c.b) + "," + F(c.a) + ")"; }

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
            Debug.Log("[PR] SHOT " + name + " cam=" + pos.ToString("F1") + " look=" + look.ToString("F1"));
        }
        catch (System.Exception ex) { Debug.Log("[PR] SHOT-FAIL " + name + " " + ex.Message); }
    }

    string BtnDump(string goName)
    {
        var go = GameObject.Find(goName);
        if (go == null) return goName + "=GO-NULL";
        var btn = go.GetComponent<Button>();
        var t = go.GetComponentInChildren<Text>(true);
        var rt = go.GetComponent<RectTransform>();
        string s = goName + "|active=" + go.activeInHierarchy
            + "|rect=" + F(rt.rect.width) + "x" + F(rt.rect.height)
            + "|anchoredPos=" + rt.anchoredPosition.ToString("F1");
        if (btn != null)
            s += "|interactable=" + btn.interactable + "|isInteractable=" + btn.IsInteractable()
               + "|disabledColor=" + C(btn.colors.disabledColor)
               + "|graphicColor=" + (btn.targetGraphic != null ? C(btn.targetGraphic.color) : "null")
               + "|canvasColor=" + (btn.targetGraphic != null ? C(btn.targetGraphic.canvasRenderer.GetColor()) : "null");
        if (t != null)
        {
            var trt = t.GetComponent<RectTransform>();
            s += "|text=[" + t.text + "]|fontSize=" + t.fontSize
               + "|pref=" + F(t.preferredWidth) + "x" + F(t.preferredHeight)
               + "|textRect=" + F(trt.rect.width) + "x" + F(trt.rect.height)
               + "|textColor=" + C(t.color);
        }
        return s;
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[PR] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        Loc.SetLangSession(Loc.Ar);
        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 3; i++) yield return null;
        game.battle.running = false;
        if (game.battle != null) game.battle.fogOff = true;
        float bs = BattleManager.BaseShift;
        Debug.Log("[PR] BEGIN lang=" + Loc.Lang + " fog=" + RenderSettings.fog
            + " fogStart=" + F(RenderSettings.fogStartDistance) + " fogEnd=" + F(RenderSettings.fogEndDistance));

        // ---- water / bank identity + geometry stats ----
        var riverGo = GameObject.Find("RiverWater");
        var seaGo = GameObject.Find("Sea");
        var riverMat = riverGo != null ? riverGo.GetComponent<MeshRenderer>().sharedMaterial : null;
        var seaMat = seaGo != null ? seaGo.GetComponent<MeshRenderer>().sharedMaterial : null;
        Debug.Log("[PR]|WATER|riverShader=" + (riverMat != null ? riverMat.shader.name : "NULL")
            + "|queue=" + (riverMat != null ? riverMat.renderQueue : -1)
            + "|seaSameMaterialObject=" + (riverMat != null && riverMat == seaMat)
            + "|deep=" + (riverMat != null && riverMat.HasProperty("_DeepColor") ? C(riverMat.GetColor("_DeepColor")) : "-")
            + "|shallow=" + (riverMat != null && riverMat.HasProperty("_ShallowColor") ? C(riverMat.GetColor("_ShallowColor")) : "-"));
        foreach (string bn in new[] { "RiverBankLight", "RiverBankDark" })
        {
            var bgo = GameObject.Find(bn);
            if (bgo == null) { Debug.Log("[PR]|BANK|" + bn + "=MISSING"); continue; }
            var mf = bgo.GetComponent<MeshFilter>();
            var mr = bgo.GetComponent<MeshRenderer>();
            var vs = mf.sharedMesh.vertices;
            // outer edge = max |z| per 5m x-bucket; range proves the edge wanders
            var bucket = new Dictionary<int, float>();
            float zMin = 999f, zMax = 0f;
            foreach (var v in vs)
            {
                float az = Mathf.Abs(v.z);
                if (az < zMin) zMin = az; if (az > zMax) zMax = az;
                int k = Mathf.FloorToInt(v.x / 5f);
                float cur; if (!bucket.TryGetValue(k, out cur) || az > cur) bucket[k] = az;
            }
            float eMin = 999f, eMax = 0f;
            foreach (var kv in bucket) { if (kv.Value < eMin) eMin = kv.Value; if (kv.Value > eMax) eMax = kv.Value; }
            Debug.Log("[PR]|BANK|" + bn + "|verts=" + vs.Length + "|tris=" + (mf.sharedMesh.triangles.Length / 3)
                + "|shader=" + mr.sharedMaterial.shader.name + "|queue=" + mr.sharedMaterial.renderQueue
                + "|absZrange=" + F(zMin) + ".." + F(zMax)
                + "|outerEdgeAbsZper5mBucket=" + F(eMin) + ".." + F(eMax) + " range=" + F(eMax - eMin));
        }
        int blobs = 0;
        foreach (var go in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            if (go.name == "RiverBankBlob") blobs++;
        Debug.Log("[PR]|BANK|blobs=" + blobs);

        var archerDef = UnitDef.DefsFor(0)[1];

        // ---- tower A: 4/4 full -> send disabled, release label ----
        var towerPosA = new Vector3(-25f, 0, -(31f + bs));
        var towerA = game.PlaceBuilding(0, "archertower", towerPosA);
        if (towerA != null) { towerA.constructT = 0; towerA.hp = towerA.maxHp; }
        var archersA = new List<Entity>();
        for (int i = 0; i < 4; i++)
            archersA.Add(game.battle.SpawnUnit(0, archerDef, new Vector3(-25f + i * 1.2f, 0, towerPosA.z - 5f)));
        int sentA = towerA != null ? game.battle.SendArchersToTower(towerA) : 0;
        game.battle.running = true;
        for (int i = 0; i < 30; i++) yield return null;
        game.battle.running = false;
        game.SelectBuilding(towerA);
        game.RefreshBattleHud();
        yield return new WaitForSecondsRealtime(0.4f);
        game.RefreshBattleHud();
        yield return new WaitForSecondsRealtime(2.6f); // let the garrison banner clear
        game.RefreshBattleHud();
        yield return null;
        Debug.Log("[PR]|FULL-A|sent=" + sentA + "|garrison=" + towerA.garrison + "/" + game.battle.GarrisonCap(towerA));
        Debug.Log("[PR]|FULL-A|" + BtnDump("SelAction"));
        Debug.Log("[PR]|FULL-A|" + BtnDump("SelRelease"));
        Debug.Log("[PR]|FULL-A|locRelease=[" + Loc.T("sel.act.release") + "] locFull=["
            + Loc.T("sel.act.archertower_full", towerA.garrison, game.battle.GarrisonCap(towerA)) + "]");
        Shot(game, "panel-full-20261225.png",
             new Vector3(-39, 20, towerPosA.z + 16f), new Vector3(-25, 6f, towerPosA.z));

        // EN labels at the same full state
        Loc.SetLangSession(Loc.En);
        game.RefreshBattleHud();
        yield return new WaitForSecondsRealtime(0.4f);
        game.RefreshBattleHud();
        yield return null;
        Debug.Log("[PR]|FULL-EN|" + BtnDump("SelAction"));
        Debug.Log("[PR]|FULL-EN|" + BtnDump("SelRelease"));
        Shot(game, "panel-full-en-20261225.png",
             new Vector3(-39, 20, towerPosA.z + 16f), new Vector3(-25, 6f, towerPosA.z));
        Loc.SetLangSession(Loc.Ar);
        game.RefreshBattleHud();
        yield return null;

        // ---- release button still empties it (patch 133), send re-enables ----
        var relGo = GameObject.Find("SelRelease");
        var relBtn = relGo != null ? relGo.GetComponent<Button>() : null;
        int gBefore = towerA.garrison;
        if (relBtn != null) relBtn.onClick.Invoke();
        int exited = 0;
        foreach (var e in archersA) if (e.Alive && e.garrisonTower == null) exited++;
        game.RefreshBattleHud();
        yield return new WaitForSecondsRealtime(0.4f);
        game.RefreshBattleHud();
        yield return null;
        Debug.Log("[PR]|RELEASE-A|garrison " + gBefore + "->" + towerA.garrison
            + "|exited=" + exited + "/4|towerDmg=" + F(towerA.dmg) + "|towerAlive=" + towerA.Alive);
        Debug.Log("[PR]|AFTER-RELEASE|" + BtnDump("SelAction"));
        Debug.Log("[PR]|AFTER-RELEASE|" + BtnDump("SelRelease"));

        // SendArchersToTower pulls the nearest archers map-wide, so tower A's
        // released four would fill B too (first run: sent=4, not 2). Remove them.
        foreach (var e in archersA) if (e.Alive) game.battle.Damage(e, 999999f, 1, "test");
        Debug.Log("[PR]|PARTIAL-PREP|archersA alive=" + archersA.FindAll(e => e.Alive).Count);
        // ---- tower B: 2/4 partial -> enabled, onClick really sends ----
        var towerPosB = new Vector3(25f, 0, -(31f + bs));
        var towerB = game.PlaceBuilding(0, "archertower", towerPosB);
        if (towerB != null) { towerB.constructT = 0; towerB.hp = towerB.maxHp; }
        for (int i = 0; i < 2; i++)
            game.battle.SpawnUnit(0, archerDef, new Vector3(25f + i * 1.2f, 0, towerPosB.z - 5f));
        int sentB = towerB != null ? game.battle.SendArchersToTower(towerB) : 0;
        game.battle.running = true;
        for (int i = 0; i < 30; i++) yield return null;
        game.battle.running = false;
        game.SelectBuilding(towerB);
        game.RefreshBattleHud();
        yield return new WaitForSecondsRealtime(2.6f);
        game.RefreshBattleHud();
        yield return null;
        Debug.Log("[PR]|PARTIAL-B|sent=" + sentB + "|garrison=" + towerB.garrison + "/" + game.battle.GarrisonCap(towerB));
        Debug.Log("[PR]|PARTIAL-B|" + BtnDump("SelAction"));
        Debug.Log("[PR]|PARTIAL-B|" + BtnDump("SelRelease"));
        Shot(game, "panel-partial-20261225.png",
             new Vector3(11, 20, towerPosB.z + 16f), new Vector3(25, 6f, towerPosB.z));
        // two more archers nearby, then the real button click must send them
        for (int i = 0; i < 2; i++)
            game.battle.SpawnUnit(0, archerDef, new Vector3(27.5f + i * 1.2f, 0, towerPosB.z - 5f));
        var actGo = GameObject.Find("SelAction");
        var actBtn = actGo != null ? actGo.GetComponent<Button>() : null;
        int gBBefore = towerB.garrison;
        if (actBtn != null && actBtn.interactable) actBtn.onClick.Invoke();
        game.RefreshBattleHud();
        yield return new WaitForSecondsRealtime(0.4f);
        game.RefreshBattleHud();
        yield return null;
        Debug.Log("[PR]|CLICK-B|garrison " + gBBefore + "->" + towerB.garrison + "/" + game.battle.GarrisonCap(towerB));
        Debug.Log("[PR]|CLICK-B|" + BtnDump("SelAction"));

        // ---- river frames, HUD off, fog as the game ships it ----
        game.SelectBuilding(null);
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
        Shot(game, "river-bank-20261225.png", new Vector3(-14, 13, -20), new Vector3(4, -0.34f, 2));
        Shot(game, "river-bank-close-20261225.png", new Vector3(-9, 5.5f, -18), new Vector3(3, -0.2f, -8.5f));
        Shot(game, "river-sea-mouth-20261225.png", new Vector3(34, 15, -27), new Vector3(63, -0.4f, 1));
        yield return new WaitForSecondsRealtime(1.0f);
        Shot(game, "river-bank-20261225-b.png", new Vector3(-14, 13, -20), new Vector3(4, -0.34f, 2));
        Debug.Log("[PR] DONE");
        yield return null;
        Application.Quit();
    }
}
