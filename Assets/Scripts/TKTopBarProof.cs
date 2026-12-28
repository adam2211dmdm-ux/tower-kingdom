using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.IO;

// -tkTopBar162 (2026-12-25, Instinct 186917): proof frame of the patch-162
// nine-cell in-battle top bar at full 2048x932, rendered by the game's own
// camera + ScreenSpaceCamera HUD canvas (no compositing). Starts a real
// battle, stages distinct realistic resource values so every cell can be
// identified, dumps the live cell/icon/clock/pause objects, saves one PNG.
// Inert without the arg.
// 2026-12-25 EN/blink round (harness only, no game code):
//   -tkTopBarEn    English/LTR bar, below-cap values, full frame + dump of
//                  every Text under Top (Arabic-remnant check) + cell order.
//   -tkMeteor163   patch-163 meteor ability key: Arabic battle, dumps
//                  MeteorAbility/MeteorGlyph/scroll-count/HeroAbility/
//                  ArmyPanel live state, shots enabled (scrolls>0) then
//                  dimmed (scrolls forced 0 via reflection, harness only).
//   -tkTopBarBlink Arabic bar with gold/mana/water/meat AT cap (a real
//                  waterworks is placed so WaterCap=500; without one the
//                  water cap is 0 = uncapped), the five uncapped cells at
//                  normal values; samples every value-label colour over
//                  ~3.2 s while calling RefreshBattleHud like Battle.Update
//                  does (the 0.14 s throttle inside the game code still
//                  gates), then captures blink-on and blink-off frames.
public class TKTopBarProof : MonoBehaviour
{
    static string mode = "ar"; // ar | en | blink | meteor
    static readonly string[] kinds =
        { "gold", "wood", "iron", "mana", "heart", "water", "meat", "fish", "meals" };

    // BeforeSceneLoad: language must be set before GameBootstrap.Awake builds
    // the HUD, because the top-bar cell order is decided at build time.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
        {
            if (a == "-tkTopBar162") mode = "ar";
            else if (a == "-tkTopBarEn") mode = "en";
            else if (a == "-tkTopBarBlink") mode = "blink";
            else if (a == "-tkMeteor163") mode = "meteor";
            else continue;
            Loc.SetLangSession(mode == "en" ? Loc.En : Loc.Ar);
            var go = new GameObject("TKTopBarProof");
            DontDestroyOnLoad(go);
            go.AddComponent<TKTopBarProof>();
            return;
        }
    }

    static string Col(Color c)
    {
        return c.r.ToString("F2") + "," + c.g.ToString("F2") + "," + c.b.ToString("F2");
    }

    static Text ValueText(string kind)
    {
        var v = GameObject.Find("ResValue_" + kind);
        return v != null ? v.GetComponent<Text>() : null;
    }

    void DumpCells(string tag)
    {
        foreach (var k in kinds)
        {
            var icon = GameObject.Find("ResIcon_" + k);
            var val = GameObject.Find("ResValue_" + k);
            string iconInfo = "MISSING", valInfo = "MISSING";
            if (icon != null)
            {
                var img = icon.GetComponent<Image>();
                var rt = icon.GetComponent<RectTransform>();
                iconInfo = "anchoredPos=" + rt.anchoredPosition.ToString("F1")
                    + " size=" + rt.sizeDelta.ToString("F1")
                    + " spriteTex=" + (img != null && img.sprite != null && img.sprite.texture != null
                        ? img.sprite.texture.name + " " + img.sprite.texture.width + "x" + img.sprite.texture.height
                        : "NULL");
            }
            if (val != null)
            {
                var t = val.GetComponent<Text>();
                var rt = val.GetComponent<RectTransform>();
                valInfo = "anchoredPos=" + rt.anchoredPosition.ToString("F1")
                    + " size=" + rt.sizeDelta.ToString("F1")
                    + " text='" + (t != null ? t.text : "?") + "'"
                    + " fontSize=" + (t != null ? t.fontSize : -1)
                    + " color=" + (t != null ? Col(t.color) : "?");
            }
            Debug.Log("[" + tag + "] CELL " + k + " icon[" + iconInfo + "] value[" + valInfo + "]");
        }
        var order = new System.Collections.Generic.List<string>(kinds);
        order.Sort(delegate (string a, string b)
        {
            var ga = GameObject.Find("ResIcon_" + a);
            var gb = GameObject.Find("ResIcon_" + b);
            float xa = ga != null ? ga.GetComponent<RectTransform>().anchoredPosition.x : 0f;
            float xb = gb != null ? gb.GetComponent<RectTransform>().anchoredPosition.x : 0f;
            return xa.CompareTo(xb);
        });
        Debug.Log("[" + tag + "] ORDER-L2R " + string.Join(" ", order.ToArray()));
        var top = GameObject.Find("Top");
        if (top != null)
        {
            var rt = top.GetComponent<RectTransform>();
            Debug.Log("[" + tag + "] TOP anchoredPos=" + rt.anchoredPosition.ToString("F1")
                + " size=" + rt.sizeDelta.ToString("F1") + " active=" + top.activeInHierarchy);
            foreach (var t in top.GetComponentsInChildren<Text>(true))
            {
                int arabic = 0;
                foreach (char ch in t.text) if (ch >= 0x0600 && ch <= 0x06FF) arabic++;
                var trt = t.GetComponent<RectTransform>();
                Debug.Log("[" + tag + "] BARTEXT name=" + t.gameObject.name
                    + " text='" + t.text + "' fontSize=" + t.fontSize
                    + " color=" + Col(t.color) + " arabicChars=" + arabic
                    + " anchoredPos=" + trt.anchoredPosition.ToString("F1")
                    + " size=" + trt.sizeDelta.ToString("F1"));
            }
        }
        else Debug.Log("[" + tag + "] TOP MISSING");
        var timer = GameObject.Find("TimerText");
        Debug.Log("[" + tag + "] TIMER " + (timer != null
            ? "text='" + timer.GetComponent<Text>().text + "' anchoredPos="
              + timer.GetComponent<RectTransform>().anchoredPosition.ToString("F1")
              + " size=" + timer.GetComponent<RectTransform>().sizeDelta.ToString("F1")
              + " fontSize=" + timer.GetComponent<Text>().fontSize
            : "MISSING"));
        var pause = GameObject.Find("PauseButton");
        int bars = 0;
        if (pause != null) foreach (var ch in pause.GetComponentsInChildren<Transform>(true))
            if (ch.name.StartsWith("PauseBar")) bars++;
        string pauseFace = "MISSING";
        if (pause != null)
        {
            var pimg = pause.GetComponent<Image>();
            var pbtn = pause.GetComponent<Button>();
            pauseFace = "imgColor=" + (pimg != null ? pimg.color.ToString("F2") : "NULL")
                + " sprite=" + (pimg != null && pimg.sprite != null ? pimg.sprite.texture.name : "NULL")
                + " raycast=" + (pimg != null && pimg.raycastTarget)
                + " button=" + (pbtn != null)
                + " children=" + pause.transform.childCount;
        }
        Debug.Log("[" + tag + "] PAUSE " + (pause != null
            ? "anchoredPos=" + pause.GetComponent<RectTransform>().anchoredPosition.ToString("F1")
              + " size=" + pause.GetComponent<RectTransform>().sizeDelta.ToString("F1")
              + " bars=" + bars
              + " parent=" + (pause.transform.parent != null ? pause.transform.parent.name : "NULL")
              + " " + pauseFace
            : "MISSING"));
    }

    void DumpMeteor(string state)
    {
        foreach (var name in new[] { "MeteorAbility", "MeteorGlyph", "HeroAbility", "ArmyPanel" })
        {
            var go = GameObject.Find(name);
            if (go == null) { Debug.Log("[MET163] " + state + " " + name + " MISSING"); continue; }
            var rt = go.GetComponent<RectTransform>();
            var img = go.GetComponent<Image>();
            var btn = go.GetComponent<Button>();
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Debug.Log("[MET163] " + state + " " + name
                + " active=" + go.activeInHierarchy
                + " parent=" + (go.transform.parent != null ? go.transform.parent.name : "NULL")
                + " anchorMin=" + rt.anchorMin.ToString("F2")
                + " anchorMax=" + rt.anchorMax.ToString("F2")
                + " anchoredPos=" + rt.anchoredPosition.ToString("F1")
                + " size=" + rt.sizeDelta.ToString("F1")
                + " worldBL=" + corners[0].ToString("F1")
                + " worldTR=" + corners[2].ToString("F1")
                + " imgColor=" + (img != null ? img.color.ToString("F2") : "NULL")
                + " sprite=" + (img != null && img.sprite != null
                    ? img.sprite.texture.width + "x" + img.sprite.texture.height : "NULL")
                + " raycast=" + (img != null && img.raycastTarget)
                + " interactable=" + (btn != null ? btn.interactable.ToString() : "no-button")
                + " children=" + go.transform.childCount);
            foreach (var t in go.GetComponentsInChildren<Text>(true))
                Debug.Log("[MET163] " + state + " " + name + " TEXT name=" + t.gameObject.name
                    + " text='" + t.text + "' fontSize=" + t.fontSize
                    + " color=" + t.color.ToString("F2")
                    + " anchoredPos=" + t.GetComponent<RectTransform>().anchoredPosition.ToString("F1")
                    + " size=" + t.GetComponent<RectTransform>().sizeDelta.ToString("F1"));
        }
        var old = GameObject.Find("ScrollButton");
        Debug.Log("[MET163] " + state + " ScrollButton(old)="
            + (old != null ? "PRESENT" : "absent"));
    }

    void Shot(GameBootstrap game, string tag, string fileName)
    {
        Canvas.ForceUpdateCanvases();
        var cam = game.Cam;
        var rt2 = new RenderTexture(2048, 932, 24);
        float prevAspect = cam.aspect;
        cam.aspect = 2048f / 932f;
        cam.targetTexture = rt2;
        cam.Render();
        RenderTexture.active = rt2;
        var tex = new Texture2D(2048, 932, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 2048, 932), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        cam.aspect = prevAspect;
        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../" + fileName));
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        Debug.Log("[" + tag + "] SHOT " + outPath + " bytes=" + new FileInfo(outPath).Length
            + " t=" + Time.time.ToString("F3"));
        Destroy(tex); Destroy(rt2);
    }

    IEnumerator CapturePhase(GameBootstrap game, bool wantOn, string fileName)
    {
        Color want = wantOn ? UiFactory.Red : new Color(0.42f, 0.10f, 0.10f);
        for (int attempt = 0; attempt < 400; attempt++)
        {
            bool on = Mathf.Repeat(Time.time * 1.6f, 1f) < 0.5f;
            if (on == wantOn)
            {
                game.RefreshBattleHud();
                var g = ValueText("gold");
                if (g != null && Mathf.Abs(g.color.r - want.r) < 0.01f
                    && Mathf.Abs(g.color.g - want.g) < 0.01f
                    && Mathf.Abs(g.color.b - want.b) < 0.01f)
                {
                    Debug.Log("[TBBLINK] PHASE-SHOT wantOn=" + wantOn
                        + " t=" + Time.time.ToString("F3")
                        + " phase=" + Mathf.Repeat(Time.time * 1.6f, 1f).ToString("F3")
                        + " gold=" + Col(g.color)
                        + " mana=" + Col(ValueText("mana").color)
                        + " water=" + Col(ValueText("water").color)
                        + " meat=" + Col(ValueText("meat").color)
                        + " wood=" + Col(ValueText("wood").color));
                    Shot(game, "TBBLINK", fileName);
                    yield break;
                }
            }
            yield return new WaitForSecondsRealtime(0.02f);
        }
        Debug.Log("[TBBLINK] FATAL phase capture timed out wantOn=" + wantOn);
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[TB162] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        string tag = mode == "en" ? "TBEN" : mode == "blink" ? "TBBLINK"
            : mode == "meteor" ? "MET163" : "TB162";
        Debug.Log("[" + tag + "] BEGIN mode=" + mode + " lang=" + Loc.Lang + " rtl=" + Loc.Rtl);
        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 5; i++) yield return null;
        var b = game.battle;
        if (b == null) { Debug.Log("[" + tag + "] FATAL no battle"); yield break; }
        b.running = false;
        b.fogOff = true;

        if (mode == "blink")
        {
            var ww = game.PlaceBuilding(0, "waterworks", new Vector3(30f, 0f, -35f));
            if (ww != null) { ww.constructT = 0f; ww.buildingLevel = 1; }
            int goldCap = b.GoldCap(0);
            int manaCap = Mathf.RoundToInt(BattleManager.ManaCap);
            int waterCap = Mathf.FloorToInt(b.WaterCap(0));
            int meatCap = b.MeatCap(0);
            Debug.Log("[TBBLINK] CAPS gold=" + goldCap + " mana=" + manaCap
                + " water=" + waterCap + " meat=" + meatCap
                + " waterworks=" + (ww != null)
                + " wwConstructT=" + (ww != null ? ww.constructT : -1f)
                + " wwLevel=" + (ww != null ? ww.buildingLevel : -1));
            b.elixirP = goldCap; b.mana[0] = manaCap;
            b.water[0] = waterCap; b.meat[0] = meatCap;
            b.wood[0] = 240; b.iron[0] = 180; b.crystalHearts[0] = 3;
            b.fish[0] = 95; b.meals[0] = 120f;
        }
        else
        {
            b.elixirP = 1500f; b.wood[0] = 240; b.iron[0] = 180; b.mana[0] = 50f;
            b.crystalHearts[0] = 3; b.water[0] = 320f; b.meat[0] = 140;
            b.fish[0] = 95; b.meals[0] = 120f;
        }
        b.matchElapsed = 754f;
        yield return new WaitForSecondsRealtime(2.4f);
        game.RefreshBattleHud();
        yield return null; yield return null;
        DumpCells(tag);
        Debug.Log("[" + tag + "] HUD visible=" + game.BattleHudVisible
            + " heartTex=" + (Resources.Load<Texture2D>("Textures/icon_heart") != null)
            + " meatTex=" + (Resources.Load<Texture2D>("Textures/icon_meat") != null));
        var cam = game.Cam;
        Debug.Log("[" + tag + "] CAM pos=" + cam.transform.position.ToString("F2")
            + " enabled=" + cam.enabled);

        if (mode == "en")
        {
            Shot(game, tag, "topbar166-en-full-2048x932.png");
        }
        else if (mode == "blink")
        {
            float t0 = Time.time;
            int n = 0;
            while (Time.time - t0 < 3.2f)
            {
                game.RefreshBattleHud();
                string line = "[TBBLINK] S t=" + Time.time.ToString("F3")
                    + " phase=" + Mathf.Repeat(Time.time * 1.6f, 1f).ToString("F3");
                foreach (var k in kinds)
                {
                    var t = ValueText(k);
                    line += " " + k + "=" + (t != null ? Col(t.color) : "?");
                }
                Debug.Log(line);
                n++;
                yield return new WaitForSecondsRealtime(0.05f);
            }
            Debug.Log("[TBBLINK] SAMPLES n=" + n + " span=" + (Time.time - t0).ToString("F3"));
            yield return CapturePhase(game, true, "topbar167-blink-on-full-2048x932.png");
            yield return CapturePhase(game, false, "topbar167-blink-off-full-2048x932.png");
            DumpCells(tag);
        }
        else if (mode == "meteor")
        {
            DumpMeteor("enabled");
            Shot(game, tag, "meteor163-enabled-full-2048x932.png");
            // Dimmed state: force both scroll counters to 0 (private fields,
            // harness-only reflection; no game code touched, nothing saved).
            var bf = System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Instance;
            typeof(GameBootstrap).GetField("scrollsFree", bf).SetValue(game, 0);
            typeof(GameBootstrap).GetField("scrollsStock", bf).SetValue(game, 0);
            // RefreshBattleHud throttles to ~7 Hz (0.14 s); wait past it or
            // the dimmed state never lands (first run proved exactly that).
            yield return new WaitForSecondsRealtime(0.35f);
            game.RefreshBattleHud();
            yield return null; yield return null;
            DumpMeteor("dimmed");
            Shot(game, tag, "meteor163-dimmed-full-2048x932.png");
        }
        else
        {
            Shot(game, tag, "topbar165-heartmeat-full-2048x932.png");
        }
        Debug.Log("[" + tag + "] DONE");
        yield return null;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}
