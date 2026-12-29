// TKSettingsScreen.cs — Tower Kingdom
// The settings screen itself. Every control calls straight into TKSettings, which applies the
// effect and prints the before/after line. No control here is decoration (Kesho, 2026-12-29).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class TKSettingsScreen
{
    static GameObject panel;
    static Text musicV, sfxV, voiceV, shadowsV, particlesV, hapticsV, notifyV, fpsV, langV, qualityV;
    static Slider musicS, sfxS, voiceS;

    public static bool IsOpen { get { return panel != null && panel.activeSelf; } }

    public static void Toggle()
    {
        if (panel != null && panel.activeSelf) { Hide(); return; }
        Show();
    }
    public static void Hide() { if (panel != null) panel.SetActive(false); }

    public static void Show()
    {
        if (panel == null) Build();
        panel.SetActive(true);
        RefreshLabels();
        AudioManager.PlayId("ui_click");
    }

    static Text Lbl(Transform p, string text, float y, int size = 30, TextAnchor a = TextAnchor.MiddleRight)
    {
        return UiFactory.Label(p, text, size, UiFactory.Cream, new Vector2(.5f, 1),
            new Vector2(0, y), new Vector2(880, 40), a);
    }

    static Button Btn(Transform p, string name, string text, float x, float y, Vector2 size, UnityAction onClick)
    {
        var b = UiFactory.MakeButton(p, text, 26, UiFactory.BtnSecondary, UiFactory.Cream,
            new Vector2(.5f, 1), new Vector2(x, y), size, onClick);
        b.gameObject.name = name;
        return b;
    }

    static Slider SliderRow(Transform p, string name, float y, float value, UnityAction<float> onChange)
    {
        var root = UiFactory.Rect(p, name, new Vector2(.5f, 1), new Vector2(0, y), new Vector2(820, 44));
        var track = UiFactory.PanelImg(root, "Track", new Vector2(.5f, .5f), Vector2.zero, new Vector2(820, 14),
            new Color(.16f, .20f, .30f, 1f));
        track.raycastTarget = true;
        var fillArea = UiFactory.Rect(root, "Fill Area", new Vector2(.5f, .5f), Vector2.zero, new Vector2(820, 14));
        var fill = UiFactory.PanelImg(fillArea, "Fill", new Vector2(0, .5f), Vector2.zero, new Vector2(0, 14), UiFactory.Gold);
        var handleArea = UiFactory.Rect(root, "Handle Slide Area", new Vector2(.5f, .5f), Vector2.zero, new Vector2(820, 44));
        var handle = UiFactory.PanelImg(handleArea, "Handle", new Vector2(.5f, .5f), Vector2.zero, new Vector2(44, 44),
            UiFactory.FlatPaleGold);
        handle.sprite = UiFactory.CircleSprite();
        handle.raycastTarget = true;
        var s = root.gameObject.AddComponent<Slider>();
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.targetGraphic = handle;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f; s.maxValue = 1f; s.value = Mathf.Clamp01(value);
        if (onChange != null) s.onValueChanged.AddListener(onChange);
        return s;
    }

    static void Build()
    {
        var ui = GameBootstrap.Instance != null ? GameBootstrap.Instance.UiRoot : null;
        if (ui == null) { Debug.LogError("[TKSET] settings screen: no canvas"); return; }
        panel = new GameObject("SettingsScreen", typeof(RectTransform));
        panel.transform.SetParent(ui, false);
        var prt = (RectTransform)panel.transform;
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
        prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
        var dim = panel.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.72f);
        dim.raycastTarget = true;

        var card = UiFactory.RoundedPanel(panel.transform, "SettingsCard", new Vector2(.5f, .5f), Vector2.zero,
            new Vector2(980, 1560), 22, UiFactory.FlatCardFillDeep, UiFactory.FlatGoldRim, 3f);
        Lbl(card, Loc.T("ui.settings"), -56, 40, TextAnchor.MiddleCenter);

        // 1. sound: three sliders on the real buses
        Lbl(card, Loc.T("set.audio"), -140, 32);
        musicS = SliderRow(card, "SetMusic", -196, AudioManager.GetVolume(AudioBus.Music),
            v => { TKSettings.SetVolume(AudioBus.Music, v); RefreshLabels(); });
        musicV = Lbl(card, "", -196, 24, TextAnchor.MiddleLeft);
        sfxS = SliderRow(card, "SetSfx", -256, AudioManager.GetVolume(AudioBus.Sfx),
            v => { TKSettings.SetVolume(AudioBus.Sfx, v); RefreshLabels(); });
        sfxV = Lbl(card, "", -256, 24, TextAnchor.MiddleLeft);
        voiceS = SliderRow(card, "SetVoice", -316, AudioManager.GetVolume(AudioBus.Voice),
            v => { TKSettings.SetVolume(AudioBus.Voice, v); RefreshLabels(); });
        voiceV = Lbl(card, "", -316, 24, TextAnchor.MiddleLeft);

        // 2. graphics
        Lbl(card, Loc.T("set.graphics"), -396, 32);
        Btn(card, "SetQuality_0", Loc.T("set.low"), -300, -448, new Vector2(260, 72), () => { TKSettings.SetQuality(0); RefreshLabels(); });
        Btn(card, "SetQuality_1", Loc.T("set.medium"), 0, -448, new Vector2(260, 72), () => { TKSettings.SetQuality(1); RefreshLabels(); });
        Btn(card, "SetQuality_2", Loc.T("set.high"), 300, -448, new Vector2(260, 72), () => { TKSettings.SetQuality(2); RefreshLabels(); });
        qualityV = Lbl(card, "", -520, 24, TextAnchor.MiddleCenter);
        Btn(card, "SetShadows", Loc.T("set.shadows"), -190, -570, new Vector2(400, 72),
            () => { TKSettings.SetShadows(!TKSettings.ShadowsOn); RefreshLabels(); });
        shadowsV = Lbl(card, "", -570, 24, TextAnchor.MiddleLeft);
        Btn(card, "SetParticles", Loc.T("set.particles"), 190, -570, new Vector2(400, 72),
            () => { TKSettings.SetParticles(!TKSettings.ParticlesOn); RefreshLabels(); });
        particlesV = Lbl(card, "", -570, 24, TextAnchor.MiddleRight);

        // 3. frames
        Lbl(card, Loc.T("set.fps"), -650, 32);
        Btn(card, "SetFps_30", "30", -150, -700, new Vector2(240, 72), () => { TKSettings.SetTargetFps(30); RefreshLabels(); });
        Btn(card, "SetFps_60", "60", 150, -700, new Vector2(240, 72), () => { TKSettings.SetTargetFps(60); RefreshLabels(); });

        // 4. language: the whole game, not this screen
        Lbl(card, Loc.T("ui.language"), -780, 32);
        Btn(card, "SetLang_ar", "عربي", -150, -830, new Vector2(240, 72), () => { TKSettings.SetLanguage(Loc.Ar); RefreshLabels(); });
        Btn(card, "SetLang_en", "English", 150, -830, new Vector2(240, 72), () => { TKSettings.SetLanguage(Loc.En); RefreshLabels(); });
        langV = Lbl(card, "", -900, 24, TextAnchor.MiddleCenter);

        // 5. haptics, 6. notifications
        Btn(card, "SetHaptics", Loc.T("set.haptics"), -190, -950, new Vector2(400, 72),
            () => { TKSettings.SetHaptics(!TKSettings.HapticsOn); RefreshLabels(); });
        hapticsV = Lbl(card, "", -950, 24, TextAnchor.MiddleLeft);
        Btn(card, "SetNotify", Loc.T("set.notify"), 190, -950, new Vector2(400, 72),
            () => { TKSettings.SetNotify(!TKSettings.NotifyOn); RefreshLabels(); });
        notifyV = Lbl(card, "", -950, 24, TextAnchor.MiddleRight);

        // the owner reads the frame rate on his own phone
        Btn(card, "SetShowFps", Loc.T("set.showfps"), 0, -1030, new Vector2(520, 72),
            () => { GameBootstrap.ShowFps = !GameBootstrap.ShowFps; RefreshLabels(); });
        fpsV = Lbl(card, "", -1030, 24, TextAnchor.MiddleLeft);

        // 7. clear progress, behind a confirmation
        Btn(card, "ClearProgress", Loc.T("set.clear"), 0, -1130, new Vector2(520, 76),
            () => { ConfirmClear(); });

        Btn(card, "SettingsClose", Loc.T("ui.close"), 0, -1440, new Vector2(320, 80), () => { Hide(); });
        panel.SetActive(false);
    }

    static GameObject confirm;
    static void ConfirmClear()
    {
        if (panel == null) return;
        if (confirm == null)
        {
            var card = UiFactory.RoundedPanel(panel.transform, "ClearConfirmCard", new Vector2(.5f, .5f), Vector2.zero,
                new Vector2(760, 340), 20, UiFactory.FlatCardFill, UiFactory.Red, 3f);
            confirm = card.gameObject;
            UiFactory.Label(card, Loc.T("set.clear_confirm"), 30, UiFactory.Cream, new Vector2(.5f, .5f),
                new Vector2(0, 70), new Vector2(680, 80), TextAnchor.MiddleCenter);
            var yes = UiFactory.MakeButton(card, Loc.T("set.clear_yes"), 26, UiFactory.Red, UiFactory.Cream,
                new Vector2(.5f, .5f), new Vector2(-170, -60), new Vector2(300, 80), () => {
                    int before = TKSettings.ProgressKeys();
                    TKSettings.ClearProgress();
                    confirm.SetActive(false);
                    Hide();
                    if (GameBootstrap.Instance != null) {
                        GameBootstrap.Instance.playerCiv = 0;
                        GameBootstrap.Instance.ShowScreen("home");
                    }
                    Debug.Log("[TKSET] clear progress done keysBefore=" + before + " keysAfter=" + TKSettings.ProgressKeys() +
                              " screen=home civ=" + (GameBootstrap.Instance != null ? GameBootstrap.Instance.playerCiv : -1));
                });
            yes.gameObject.name = "ClearConfirmYes";
            var no = UiFactory.MakeButton(card, Loc.T("ui.cancel"), 26, UiFactory.BtnQuiet, UiFactory.Cream,
                new Vector2(.5f, .5f), new Vector2(170, -60), new Vector2(300, 80), () => { confirm.SetActive(false); });
            no.gameObject.name = "ClearConfirmNo";
        }
        confirm.SetActive(true);
    }

    static string OnOff(bool v) { return v ? Loc.T("set.on") : Loc.T("set.off"); }

    public static void RefreshLabels()
    {
        if (panel == null) return;
        if (musicV != null) musicV.text = Loc.T("set.music") + " " + Mathf.RoundToInt(AudioManager.GetVolume(AudioBus.Music) * 100) + "%";
        if (sfxV != null) sfxV.text = Loc.T("set.sfx") + " " + Mathf.RoundToInt(AudioManager.GetVolume(AudioBus.Sfx) * 100) + "%";
        if (voiceV != null) voiceV.text = Loc.T("set.voice") + " " + Mathf.RoundToInt(AudioManager.GetVolume(AudioBus.Voice) * 100) + "%";
        if (qualityV != null) qualityV.text = Loc.T("set.quality_now") + " " +
            (TKSettings.Quality == 0 ? Loc.T("set.low") : TKSettings.Quality == 1 ? Loc.T("set.medium") : Loc.T("set.high")) +
            "  shadowDist=" + QualitySettings.shadowDistance.ToString("F0") + "m";
        if (shadowsV != null) shadowsV.text = OnOff(TKSettings.ShadowsOn);
        if (particlesV != null) particlesV.text = OnOff(TKSettings.ParticlesOn);
        if (hapticsV != null) hapticsV.text = OnOff(TKSettings.HapticsOn);
        if (notifyV != null) notifyV.text = OnOff(TKSettings.NotifyOn);
        if (fpsV != null) fpsV.text = OnOff(GameBootstrap.ShowFps);
        if (langV != null) langV.text = Loc.Lang == Loc.Ar ? "عربي" : "English";
        if (musicS != null) musicS.SetValueWithoutNotify(AudioManager.GetVolume(AudioBus.Music));
        if (sfxS != null) sfxS.SetValueWithoutNotify(AudioManager.GetVolume(AudioBus.Sfx));
        if (voiceS != null) voiceS.SetValueWithoutNotify(AudioManager.GetVolume(AudioBus.Voice));
    }
}
