using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;
using System.IO;

// -tkSidebarAr / -tkSidebarEn (2026-12-26, Instinct 187107+187110): in-game proof
// of the rebuilt side bar + build menu and the centred top-bar cells at 2048x932.
// Starts a real battle, spawns three real battalions so the army cards populate,
// opens the build menu (soldiers, then the 9-card economy tab), then the training
// panel, dumping live geometry + text fit for every label that used to clip.
// Inert without the arg. Harness only; no game state is saved.
public class TKSidebarProof : MonoBehaviour
{
    static string mode = "ar";
    static string prefix = "sidebarpolish20261226-";
    static bool fitMode = false;
    static bool sliderMode = false;
    static bool sliderMaxOnly = false;
    // 2026-12-26 A4 (Instinct 187205): army sheet flat-deep + training
    // sheet fits its cards. Short tour: battle (army sheet), training
    // 1-card (barracks), training 2-card (knight hall).
    static bool a4Mode = false;
    // 2026-12-26 grid-lite (GRID-LITE-PROOF-2026-12-26.md): DEFAULT OFF.
    // Only -tkGridLiteAr/-tkGridLiteEn set this, in Boot() before scene
    // load. GameBootstrap.BuildArena reads it and builds a cheap UI-proof
    // arena (flat ground + river strip + the two kings) instead of the
    // full terrain/decor/AuditAll arena that OOM-killed the editor twice
    // (exit 137) before any grid screenshot existed. Normal runs and every
    // other proof arg leave it false and take the untouched full path.
    // Lite shots use their own buildgridlite20261226- prefix so they can
    // never be mistaken for full-arena proof.
    public static bool LiteProof = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
        {
            if (a == "-tkSidebarAr") mode = "ar";
            else if (a == "-tkSidebarEn") mode = "en";
            // 2026-12-26 (Instinct 187145/187149): flat dark-card primitive
            // proof, same tour, unique filenames so polish shots stay intact.
            else if (a == "-tkFlatAr") { mode = "ar"; prefix = "flatcard20261226-"; }
            else if (a == "-tkFlatEn") { mode = "en"; prefix = "flatcard20261226-"; }
            // 2026-12-26 trainfit: same tour, unique prefix, plus an early
            // 1-battalion frame so the "+" slots are visible (flat proof's
            // 3 battalions filled the ladder and hid them).
            else if (a == "-tkFitAr") { mode = "ar"; prefix = "trainfit20261226-"; fitMode = true; }
            else if (a == "-tkFitEn") { mode = "en"; prefix = "trainfit20261226-"; fitMode = true; }
            else if (a == "-tkFitBAr") { mode = "ar"; prefix = "trainfitb20261226-"; fitMode = true; }
            else if (a == "-tkFitBEn") { mode = "en"; prefix = "trainfitb20261226-"; fitMode = true; }
            // 2026-12-26 grid harness (plan BUILDGRID-FLAT-PLAN §6): same tour
            // + defense/magic tabs so all 18 build cards are proven. Grid =
            // post-approval flat proof names; GridBase = pre-approval baseline
            // twins so a baseline run never creates/overwrites flat filenames.
            else if (a == "-tkGridAr") { mode = "ar"; prefix = "buildgridflat20261226-"; fitMode = true; }
            else if (a == "-tkGridEn") { mode = "en"; prefix = "buildgridflat20261226-"; fitMode = true; }
            else if (a == "-tkGridBaseAr") { mode = "ar"; prefix = "buildgridbase20261226-"; fitMode = true; }
            else if (a == "-tkGridBaseEn") { mode = "en"; prefix = "buildgridbase20261226-"; fitMode = true; }
            // 2026-12-26 grid-lite: same grid tour, low-memory arena (see
            // LiteProof above). UI panels/cards are the real ones; only the
            // 3D backdrop behind them is cheapened.
            else if (a == "-tkGridLiteAr") { mode = "ar"; prefix = "buildgridlite20261226-"; fitMode = true; LiteProof = true; }
            else if (a == "-tkGridLiteEn") { mode = "en"; prefix = "buildgridlite20261226-"; fitMode = true; LiteProof = true; }
            // 2026-12-26 slider drag proof (A2 deferred item): training panel
            // only, qty sliders driven through real pointer/drag events.
            else if (a == "-tkSliderAr") { mode = "ar"; prefix = "sliderdragd20261226-"; sliderMode = true; }
            else if (a == "-tkSliderEn") { mode = "en"; prefix = "sliderdragd20261226-"; sliderMode = true; }
            // 2026-12-26 EN max gap closure: the final EN run stalled at the
            // max drag and reruns OOM-killed, so EN max came from the b run.
            // Narrow rerun: drag min -> max only, one max shot, unique prefix.
            else if (a == "-tkSliderEnMax") { mode = "en"; prefix = "sliderenmax20261226-"; sliderMode = true; sliderMaxOnly = true; }
            else if (a == "-tkA4Ar") { mode = "ar"; prefix = "a4train20261226-"; a4Mode = true; }
            else if (a == "-tkA4En") { mode = "en"; prefix = "a4train20261226-"; a4Mode = true; }
            else continue;
            Loc.SetLangSession(mode == "en" ? Loc.En : Loc.Ar);
            var go = new GameObject("TKSidebarProof");
            DontDestroyOnLoad(go);
            go.AddComponent<TKSidebarProof>();
            return;
        }
    }

    void Shot(GameBootstrap game, string fileName)
    {
        Canvas.ForceUpdateCanvases();
        var cam = game.Cam;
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
        string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../" + fileName));
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        Debug.Log("[TKSB] SHOT " + outPath + " bytes=" + new FileInfo(outPath).Length);
        Destroy(tex); Destroy(rt);
    }

    void DumpTexts(string rootName, string tag)
    {
        var root = GameObject.Find(rootName);
        if (root == null) { Debug.Log("[TKSB] " + tag + " " + rootName + " MISSING"); return; }
        var rt = root.GetComponent<RectTransform>();
        Debug.Log("[TKSB] " + tag + " ROOT " + rootName + " pos=" + rt.anchoredPosition.ToString("F0")
            + " size=" + rt.sizeDelta.ToString("F0") + " active=" + root.activeInHierarchy);
        foreach (var t in root.GetComponentsInChildren<Text>(true))
        {
            if (!t.gameObject.activeInHierarchy) continue;
            var trt = t.GetComponent<RectTransform>();
            Debug.Log("[TKSB] " + tag + " TEXT '" + t.text + "' font=" + t.fontSize
                + " prefW=" + t.preferredWidth.ToString("F0") + " boxW=" + trt.sizeDelta.x.ToString("F0")
                + " fit=" + (t.preferredWidth <= trt.sizeDelta.x + 1f));
        }
    }

    // log-only (plan §6.3): BuildMenu root size + each visible card fill size,
    // proving the fill tracks the tab card width instead of creation width.
    void DumpFills(string tag)
    {
        var root = GameObject.Find("BuildMenu");
        if (root == null) { Debug.Log("[TKSB] " + tag + " FILLS BuildMenu MISSING"); return; }
        var rt = root.GetComponent<RectTransform>();
        Debug.Log("[TKSB] " + tag + " FILLS ROOT BuildMenu size=" + rt.sizeDelta.ToString("F0"));
        int n = 0;
        foreach (var t in root.GetComponentsInChildren<RectTransform>(true))
        {
            if (!t.gameObject.activeInHierarchy) continue;
            if (!t.name.StartsWith("Build_") || !t.name.EndsWith("_Fill")) continue;
            n++;
            Debug.Log("[TKSB] " + tag + " FILL " + t.name + " size=" + t.sizeDelta.ToString("F0"));
        }
        Debug.Log("[TKSB] " + tag + " FILLS count=" + n);
    }

    void DumpTop()
    {
        foreach (var k in new[] { "gold", "wood", "iron", "mana", "heart", "water", "meat", "fish", "meals" })
        {
            var icon = GameObject.Find("ResIcon_" + k);
            var val = GameObject.Find("ResValue_" + k);
            if (icon == null || val == null) { Debug.Log("[TKSB] TOP " + k + " MISSING"); continue; }
            var irt = icon.GetComponent<RectTransform>();
            var vrt = val.GetComponent<RectTransform>();
            Debug.Log("[TKSB] TOP " + k + " iconPos=" + irt.anchoredPosition.ToString("F0")
                + " iconSize=" + irt.sizeDelta.ToString("F0")
                + " valPos=" + vrt.anchoredPosition.ToString("F0")
                + " val='" + val.GetComponent<Text>().text + "'");
        }
    }

    // Log-only construction state for the scaffold/progress-bar shots
    // (Instinct 187365): the log must prove the forced state, not just
    // the pixels — mid = buildSite present + model hidden + bar active
    // gold at frac 0.50; done = buildSite gone + model back + bar
    // inactive at full hp.
    void DumpConstruct(string tag, Entity e)
    {
        if (e == null) { Debug.Log("[TKSB] " + tag + " NULL"); return; }
        float f = e.constructTotal > 0f
            ? 1f - Mathf.Clamp01(e.constructT / e.constructTotal) : 1f;
        Debug.Log("[TKSB] " + tag + " kind=" + e.kind
            + " constructT=" + e.constructT.ToString("F2")
            + "/" + e.constructTotal.ToString("F2")
            + " frac=" + f.ToString("F2")
            + " buildSite=" + (e.buildSite != null)
            + " modelActive=" + (e.model != null && e.model.activeSelf)
            + " barActive=" + (e.barRoot != null && e.barRoot.gameObject.activeSelf)
            + " barColor=" + (e.barFg != null && e.barFg.sharedMaterial != null
                ? e.barFg.sharedMaterial.color.ToString() : "null")
            + " hp=" + e.hp.ToString("F0") + "/" + e.maxHp.ToString("F0")
            + " progBar=" + (e.buildSite != null ? e.buildSite.progFrac.ToString("F2") : "none"));
    }

    // Screen point for a normalized slider position, via the handle slide
    // area (the rect Unity's Slider.UpdateDrag maps the pointer through).
    Vector2 SliderScreenPoint(GameBootstrap game, Slider sl, float normalized)
    {
        var area = sl.handleRect.parent.GetComponent<RectTransform>();
        var r = area.rect;
        var local = new Vector3(r.xMin + r.width * normalized, r.center.y, 0f);
        return RectTransformUtility.WorldToScreenPoint(game.Cam, area.TransformPoint(local));
    }

    // Real input path: raycast the press point through the EventSystem,
    // then pointerDown -> initializePotentialDrag -> stepped drag ->
    // pointerUp, bubbling from the raycast hit exactly as a finger/mouse
    // drag would. No direct slider.value assignment anywhere.
    IEnumerator DragSlider(GameBootstrap game, Slider sl, float targetValue, string stage)
    {
        float from = sl.value;
        float norm = (targetValue - sl.minValue) / (sl.maxValue - sl.minValue);
        // Iterations 1-2 landed one whole step low at mid (15 for 16, then
        // 14 for 15 even aiming a quarter-step right): the press grabs the
        // handle off-centre, so Slider's m_Offset makes the value lag the
        // finger by ~3/4 step, exactly as a real off-centre grab does.
        // Aim the finger one step right of the tick; the handle then lands
        // on the tick. Still a real drag, no value assignment.
        if (targetValue > sl.minValue && targetValue < sl.maxValue)
            norm += 1f / (sl.maxValue - sl.minValue);
        Vector2 start = SliderScreenPoint(game, sl,
            (from - sl.minValue) / (sl.maxValue - sl.minValue));
        Vector2 end = SliderScreenPoint(game, sl, norm);
        var ped = new PointerEventData(EventSystem.current)
        {
            pointerId = -1,
            button = PointerEventData.InputButton.Left,
            position = start,
            pressPosition = start,
            // pressEventCamera/enterEventCamera are read-only: they derive
            // from the raycast result's module (GraphicRaycaster -> canvas
            // worldCamera), set below from the real RaycastAll hit.
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(ped, hits);
        string hitName = hits.Count > 0 ? hits[0].gameObject.name : "NONE";
        GameObject target = hits.Count > 0 ? hits[0].gameObject : sl.gameObject;
        ped.pointerCurrentRaycast = hits.Count > 0 ? hits[0] : new RaycastResult();
        ped.pointerPressRaycast = ped.pointerCurrentRaycast;
        Debug.Log("[TKSB] SLIDER-DRAG " + stage + " " + sl.gameObject.name
            + " from=" + from.ToString("F0") + " target=" + targetValue.ToString("F0")
            + " pressHit=" + hitName + " hits=" + hits.Count
            + " screen=" + Screen.width + "x" + Screen.height);
        ExecuteEvents.ExecuteHierarchy(target, ped, ExecuteEvents.pointerDownHandler);
        Debug.Log("[TKSB] SLIDER-PRESS " + stage + " valueAfterDown=" + sl.value.ToString("F0")
            + " pressCam=" + (ped.pressEventCamera != null ? ped.pressEventCamera.name : "null"));
        ped.dragging = true;
        ExecuteEvents.ExecuteHierarchy(target, ped, ExecuteEvents.initializePotentialDrag);
        const int steps = 12;
        for (int i = 1; i <= steps; i++)
        {
            ped.position = Vector2.Lerp(start, end, i / (float)steps);
            ped.delta = (end - start) / steps;
            ExecuteEvents.ExecuteHierarchy(target, ped, ExecuteEvents.dragHandler);
            yield return null;
        }
        ped.position = end;
        ExecuteEvents.ExecuteHierarchy(target, ped, ExecuteEvents.pointerUpHandler);
        yield return null; yield return null;
        string kind = sl.gameObject.name.Replace("QtySlider_", "");
        var info = GameObject.Find("TrainInfo_" + kind);
        Debug.Log("[TKSB] SLIDER-RESULT " + stage + " " + sl.gameObject.name
            + " value=" + sl.value.ToString("F0")
            + " normalized=" + sl.normalizedValue.ToString("F3")
            + " fillAnchorMaxX=" + sl.fillRect.anchorMax.x.ToString("F3")
            + " info='" + (info != null ? info.GetComponent<Text>().text.Replace("\n", " | ") : "MISSING") + "'"
            + " pass=" + (Mathf.RoundToInt(sl.value) == Mathf.RoundToInt(targetValue)));
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[TKSB] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        Debug.Log("[TKSB] BEGIN mode=" + mode + " lang=" + Loc.Lang + " rtl=" + Loc.Rtl + " lite=" + LiteProof);
        game.playerCiv = 0;
        game.StartBattle();
        for (int i = 0; i < 5; i++) yield return null;
        var b = game.battle;
        if (b == null) { Debug.Log("[TKSB] FATAL no battle"); yield break; }
        b.running = false;
        b.fogOff = true;
        b.elixirP = 1500f; b.wood[0] = 240; b.iron[0] = 180; b.mana[0] = 50f;
        b.crystalHearts[0] = 3; b.water[0] = 320f; b.meat[0] = 140;
        b.fish[0] = 95; b.meals[0] = 120f;
        b.matchElapsed = 754f;

        // three real battalions so the side-bar cards carry real names/counts/HP
        // (trainfit: spawn one first, shoot the "+" slots, then the other two)
        var kinds = new[] { "swordsman", "archer", "knight" };
        int firstBatch = fitMode ? 1 : kinds.Length;
        for (int i = 0; i < firstBatch; i++)
        {
            var bat = b.SpawnBattalion(0, UnitDef.Get(kinds[i]), 1, new Vector3(-14f + i * 14f, 0, -30f));
            Debug.Log("[TKSB] SPAWN " + kinds[i] + " -> " + (bat != null ? "id=" + bat.id : "NULL"));
        }
        var barracks = game.PlaceBuilding(0, "barracks", new Vector3(-27f, 0, -33f));
        if (barracks != null) { barracks.constructT = 0f; barracks.buildingLevel = 1; }

        if (a4Mode)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            game.RefreshBattleHud();
            yield return new WaitForSecondsRealtime(0.8f);
            game.RefreshBattleHud();
            yield return null; yield return null;
            DumpTop();
            DumpTexts("ArmyPanel", "A4-ARMY");
            Shot(game, prefix + mode + "-battle-army-2048x932.png");
            if (barracks != null) game.ShowTrainingPanel(barracks);
            yield return null; yield return null;
            DumpTexts("TrainingPanel", "A4-TRAIN1");
            Shot(game, prefix + mode + "-training-1card-2048x932.png");
            var hall = game.PlaceBuilding(0, "knighthall", new Vector3(-13f, 0, -33f));
            if (hall != null) { hall.constructT = 0f; hall.buildingLevel = 1; }
            Debug.Log("[TKSB] A4 knighthall=" + (hall != null ? hall.kind : "NULL"));
            if (hall != null) game.ShowTrainingPanel(hall);
            yield return null; yield return null;
            DumpTexts("TrainingPanel", "A4-TRAIN2");
            Shot(game, prefix + mode + "-training-2card-2048x932.png");

            // 2026-12-26 icon proof extension (Instinct 187328: fixes then
            // buildmenu applied; showcase/events untouched): same A4 run
            // continues over every surface that changed, so one compile +
            // one run per language proves them all. Build menu: all 4 tabs
            // in sequence, then back to soldiers — the revisit shot proves
            // RefreshBuildCards aspect-fit survives tab switches (icon
            // kinds stay fitted, the 8 kinds with no icon file keep their
            // 3D fallback). Forge: 4 item pictures, no white square.
            // Catalogue: both pages, icons aspect-fitted in the 160 box.
            // Missing-file hide branches (forge/unit) cannot be shot
            // without deleting real files; these shots prove the present
            // files render and no white square appears anywhere.
            var trainClose = GameObject.Find("TrainingClose");
            if (trainClose != null) trainClose.GetComponent<Button>().onClick.Invoke();
            yield return null; yield return null;
            var buildBtnA4 = GameObject.Find("BuildMenuButton");
            if (buildBtnA4 != null) buildBtnA4.GetComponent<Button>().onClick.Invoke();
            yield return null; yield return null;
            Debug.Log("[TKSB] A4 BUILDMENU open=" + game.BuildMenuOpen + " cat=" + game.BuildCategory);
            DumpTexts("BuildMenu", "A4-BUILD-SOLDIERS");
            DumpFills("A4-BUILD-SOLDIERS");
            Shot(game, prefix + mode + "-buildmenu-soldiers-2048x932.png");
            foreach (var tab in new[] { "economy", "defense", "magic", "soldiers" })
            {
                var tabBtn = GameObject.Find("BuildTab_" + tab);
                if (tabBtn != null) tabBtn.GetComponent<Button>().onClick.Invoke();
                yield return null; yield return null;
                Debug.Log("[TKSB] A4 BUILDMENU cat=" + game.BuildCategory);
                DumpTexts("BuildMenu", "A4-BUILD-" + tab.ToUpperInvariant());
                DumpFills("A4-BUILD-" + tab.ToUpperInvariant());
                Shot(game, prefix + mode + "-buildmenu-" + tab
                    + (tab == "soldiers" ? "-revisit" : "") + "-2048x932.png");
            }
            if (buildBtnA4 != null) buildBtnA4.GetComponent<Button>().onClick.Invoke();
            yield return null; yield return null;

            game.ShowForgePanel();
            yield return null; yield return null;
            DumpTexts("ForgePanel", "A4-FORGE");
            Shot(game, prefix + mode + "-forge-2048x932.png");
            var forgeClose = GameObject.Find("ForgeClose");
            if (forgeClose != null) forgeClose.GetComponent<Button>().onClick.Invoke();
            yield return null; yield return null;

            game.ShowScreen("buildings");
            yield return null; yield return null;
            DumpTexts("Buildings", "A4-CATALOGUE-1");
            Shot(game, prefix + mode + "-catalogue-1-2048x932.png");
            var bldNext = GameObject.Find("BldNext");
            if (bldNext != null) bldNext.GetComponent<Button>().onClick.Invoke();
            yield return null; yield return null;
            DumpTexts("Buildings", "A4-CATALOGUE-2");
            Shot(game, prefix + mode + "-catalogue-2-2048x932.png");

            // 2026-12-26 scaffold + gold progress-bar proof extension
            // (Instinct 187365; cavalry rally 187368 + row sanitize
            // 187373 + replace sanitize 187378 + hourglass removal
            // 187381 ride in the same Battle.cs and are md5-gated by
            // the scripts — no rally/rows shot here). b.running is false for the whole tour,
            // so construction never ticks by itself: every state below
            // is forced deterministically through the real APIs, never
            // by waiting. PlaceBuilding sets constructTotal/constructT
            // (= BuildSeconds) and hp=35%; constructT is then set to
            // the exact mid fraction and ONE UpdateConstruction(0)
            // runs the real tick body with no time passing
            // (BuildSite.Begin + SetProgress(f); no timer label — 187381).
            // f=0.50 => stage 0 scaffold full height OUTSIDE the walls
            // + stage 1 walls up, stage 2 roof not yet, gold bar
            // part-full (half) in the health bar's slot.
            game.ShowScreen("battle");
            yield return null; yield return null;
            var site = game.PlaceBuilding(0, "archery", new Vector3(27f, 0, -44f));
            Debug.Log("[TKSB] A4-CONSTRUCT archery=" + (site != null ? site.kind : "NULL"));
            if (site != null)
            {
                site.constructT = site.constructTotal * 0.5f;
                b.UpdateConstruction(0f);
                game.SnapCamForTest(0.55f, 27f, -44f);
                site.RefreshBar();
                yield return null; yield return null;
                DumpConstruct("A4-CONSTRUCT-MID", site);
                Shot(game, prefix + mode + "-construct-mid-2048x932.png");

                // Just-after-finish through the real finish branch:
                // a 0.02 s tick crosses zero, so BuildSite.Close,
                // hp=maxHp and the 187365 RefreshBar all run exactly
                // as in a match. Close fades the scaffold out over
                // 0.25 s, so wait past the fade before shooting —
                // the shot must show scaffold AND gold bar gone,
                // finished model back, health bar hidden at full hp.
                site.constructT = 0.01f;
                b.UpdateConstruction(0.02f);
                yield return new WaitForSecondsRealtime(1.0f);
                site.RefreshBar();
                yield return null; yield return null;
                DumpConstruct("A4-CONSTRUCT-DONE", site);
                Shot(game, prefix + mode + "-construct-done-2048x932.png");
            }

            // Wall segment under construction: same forced mid state
            // (BuildSeconds default 10 s, hp 35% of WallHitPoints) —
            // gold bar per segment, scaffold outside the segment.
            var wallSeg = game.PlaceBuilding(0, "wall", new Vector3(27f, 0, -33f), 0f);
            Debug.Log("[TKSB] A4-CONSTRUCT wall=" + (wallSeg != null ? wallSeg.kind : "NULL"));
            if (wallSeg != null)
            {
                wallSeg.constructT = wallSeg.constructTotal * 0.5f;
                b.UpdateConstruction(0f);
                game.SnapCamForTest(0.55f, 27f, -33f);
                wallSeg.RefreshBar();
                yield return null; yield return null;
                DumpConstruct("A4-CONSTRUCT-WALL", wallSeg);
                Shot(game, prefix + mode + "-construct-wall-2048x932.png");
            }

            // King/castle tier upgrade under construction: the exact
            // state GameBootstrap's castle upgrade sets (pendingCastle,
            // 90 s timer, buildSite=null), forced to its mid fraction.
            // BarWidth 11 in the same slot, frac capped 13% of screen
            // width by UpdateBarTransform. Shot from the known
            // match-start framing (pan 0,-46 zoom 2.1: whole castle).
            // Left mid-build on purpose — finishing it would apply
            // the tier + banner, which is not what this shot proves.
            var king = b.FindBuildingAny(0, "king");
            Debug.Log("[TKSB] A4-CONSTRUCT king=" + (king != null ? king.kind : "NULL"));
            if (king != null)
            {
                king.pendingCastle = true;
                king.constructTotal = king.constructT = 90f;
                king.buildSite = null;
                king.constructT = king.constructTotal * 0.5f;
                b.UpdateConstruction(0f);
                game.SnapCamForTest(2.1f, 0f, -46f);
                king.RefreshBar();
                yield return null; yield return null;
                DumpConstruct("A4-CONSTRUCT-KING", king);
                Shot(game, prefix + mode + "-construct-king-2048x932.png");
            }

            Debug.Log("[TKSB] DONE");
            yield return null;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
            yield break;
        }

        if (sliderMode)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            game.RefreshBattleHud();
            yield return new WaitForSecondsRealtime(0.8f);
            if (barracks != null) game.ShowTrainingPanel(barracks);
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            var sliders = new List<Slider>();
            foreach (var sl in GameObject.Find("TrainingPanel").GetComponentsInChildren<Slider>(true))
                if (sl.maxValue > sl.minValue) sliders.Add(sl);
            Debug.Log("[TKSB] SLIDER-COUNT draggable=" + sliders.Count);
            DumpTexts("TrainingPanel", "TRAINING-INIT");
            // initial value is max (30); drag min -> mid -> max so every
            // shot is reached by a real drag, never a value assignment.
            // Max-only rerun drags min -> max (max still reached by a real
            // drag from min, never a value assignment) and shoots max only.
            foreach (var stage in sliderMaxOnly ? new[] { "min", "max" } : new[] { "min", "mid", "max" })
            {
                foreach (var sl in sliders)
                {
                    float target = stage == "min" ? sl.minValue
                        : stage == "max" ? sl.maxValue
                        : Mathf.Floor((sl.minValue + sl.maxValue) / 2f);
                    yield return DragSlider(game, sl, target, stage);
                }
                Canvas.ForceUpdateCanvases();
                DumpTexts("TrainingPanel", "TRAINING-" + stage.ToUpperInvariant());
                if (!sliderMaxOnly || stage == "max")
                    Shot(game, prefix + mode + "-training-slider-" + stage + "-2048x932.png");
            }
            Debug.Log("[TKSB] DONE");
            yield return null;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
            yield break;
        }

        if (fitMode)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            game.RefreshBattleHud();
            yield return new WaitForSecondsRealtime(0.8f);
            game.RefreshBattleHud();
            yield return null; yield return null;
            DumpTexts("ArmyPanel", "ARMY-PLUS");
            Debug.Log("[TKSB] PLUSSLOTS count=" + game.PlusSlotCount
                + " battalions=" + b.BattalionCount(0) + " cards=" + game.BattalionCardCount);
            Shot(game, prefix + mode + "-plusslots-2048x932.png");
            for (int i = firstBatch; i < kinds.Length; i++)
            {
                var bat = b.SpawnBattalion(0, UnitDef.Get(kinds[i]), 1, new Vector3(-14f + i * 14f, 0, -30f));
                Debug.Log("[TKSB] SPAWN " + kinds[i] + " -> " + (bat != null ? "id=" + bat.id : "NULL"));
            }
        }

        yield return new WaitForSecondsRealtime(1.2f);
        game.RefreshBattleHud();
        yield return new WaitForSecondsRealtime(0.8f);
        game.RefreshBattleHud();
        yield return null; yield return null;

        DumpTop();
        DumpTexts("ArmyPanel", "ARMY");
        DumpTexts("MeteorAbility", "METEOR");
        Debug.Log("[TKSB] BATTALIONS count=" + b.BattalionCount(0) + "/" + BattleManager.MaxBattalions
            + " cards=" + game.BattalionCardCount);
        Shot(game, prefix + mode + "-battle-2048x932.png");

        // build menu: soldiers tab, then economy (9 cards, the overflow case)
        var buildBtn = GameObject.Find("BuildMenuButton");
        if (buildBtn != null) buildBtn.GetComponent<Button>().onClick.Invoke();
        yield return null; yield return null;
        Debug.Log("[TKSB] BUILDMENU open=" + game.BuildMenuOpen + " cat=" + game.BuildCategory);
        DumpTexts("BuildMenu", "BUILD-SOLDIERS");
        DumpFills("BUILD-SOLDIERS");
        Shot(game, prefix + mode + "-buildmenu-2048x932.png");

        var ecoTab = GameObject.Find("BuildTab_economy");
        if (ecoTab != null) ecoTab.GetComponent<Button>().onClick.Invoke();
        yield return null; yield return null;
        Debug.Log("[TKSB] BUILDMENU cat=" + game.BuildCategory);
        DumpTexts("BuildMenu", "BUILD-ECONOMY");
        DumpFills("BUILD-ECONOMY");
        Shot(game, prefix + mode + "-buildmenu-economy-2048x932.png");

        // defense (4 cards) + magic (1 card, centred) — without these, 5 of
        // the 18 build cards are unproven (plan §6.2)
        var defTab = GameObject.Find("BuildTab_defense");
        if (defTab != null) defTab.GetComponent<Button>().onClick.Invoke();
        yield return null; yield return null;
        Debug.Log("[TKSB] BUILDMENU cat=" + game.BuildCategory);
        DumpTexts("BuildMenu", "BUILD-DEFENSE");
        DumpFills("BUILD-DEFENSE");
        Shot(game, prefix + mode + "-buildmenu-defense-2048x932.png");

        var magTab = GameObject.Find("BuildTab_magic");
        if (magTab != null) magTab.GetComponent<Button>().onClick.Invoke();
        yield return null; yield return null;
        Debug.Log("[TKSB] BUILDMENU cat=" + game.BuildCategory);
        DumpTexts("BuildMenu", "BUILD-MAGIC");
        DumpFills("BUILD-MAGIC");
        Shot(game, prefix + mode + "-buildmenu-magic-2048x932.png");

        // training panel (the subsumed button-clipping fix)
        if (buildBtn != null) buildBtn.GetComponent<Button>().onClick.Invoke();
        if (barracks != null) game.ShowTrainingPanel(barracks);
        yield return null; yield return null;
        DumpTexts("TrainingPanel", "TRAINING");
        // polish geometry: cost-info bottom vs slider handle vs button tops,
        // in card-local units from the card top (card is 262 tall)
        foreach (var sl in GameObject.Find("TrainingPanel").GetComponentsInChildren<Slider>(true))
        {
            var cardRt = sl.transform.parent.GetComponent<RectTransform>();
            var handle = sl.handleRect;
            var corners = new Vector3[4]; handle.GetWorldCorners(corners);
            var local = cardRt.InverseTransformPoint(corners[1]); // top-left
            var localB = cardRt.InverseTransformPoint(corners[0]); // bottom-left
            Debug.Log("[TKSB] TRAIN-GEOM " + sl.gameObject.name
                + " cardH=" + cardRt.sizeDelta.y.ToString("F0")
                + " handleTopFromCardTop=" + (cardRt.sizeDelta.y / 2f - local.y).ToString("F0")
                + " handleBottomFromCardBottom=" + (localB.y + cardRt.sizeDelta.y / 2f).ToString("F0"));
        }
        Shot(game, prefix + mode + "-training-2048x932.png");

        // cap proof: fill to MaxBattalions, one more direct spawn must refuse.
        // Lite skips it: it runs after every screenshot, proves no UI, and
        // spawning ~7 more 31-soldier battalions is exactly the memory the
        // lite mode exists to save. Cap stays proven by full runs only.
        if (LiteProof)
        {
            Debug.Log("[TKSB] CAP SKIPPED-LITE count=" + b.BattalionCount(0) + "/" + BattleManager.MaxBattalions);
        }
        else
        {
            int guard = 0;
            while (b.BattalionCount(0) < BattleManager.MaxBattalions && guard++ < 20)
                b.SpawnBattalion(0, UnitDef.Get("swordsman"), 1, new Vector3(0, 0, -30f));
            var extra = b.SpawnBattalion(0, UnitDef.Get("catapult"), 1, new Vector3(0, 0, -30f));
            Debug.Log("[TKSB] CAP count=" + b.BattalionCount(0) + "/" + BattleManager.MaxBattalions
                + " extraCatapult=" + (extra == null ? "REFUSED" : "SPAWNED-BUG"));
        }

        Debug.Log("[TKSB] DONE");
        yield return null;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}
