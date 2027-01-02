using UnityEngine;
using UnityEngine.UI;

// Boot trace (main, 2027-01-02 12:23 EET). The phone showed a black screen with no sound and no
// error bar, so the build has to say where it stopped without adb and without a log file he cannot
// open on Android 16. This draws a diagnostics panel on the first frame and adds one line per
// stage as the boot reaches it: awake, overlay, prefs, scene, camera, post, ui, login. If the
// screen is black again, the last line on it is the stage that did not finish.
//
// It is deliberately independent of UiFactory and of the TK fonts: those throw by design when a
// font is missing, and a diagnostics panel that dies with the thing it is diagnosing is useless.
// The panel is drawn on its own overlay canvas with Unity's built-in font, and every call is
// wrapped so a failure inside the trace can never be the reason the game does not start.
public class TKBootTrace : MonoBehaviour
{
    // Post processing is no longer bypassed: it now fails open instead of failing black, so a
    // build with it on cannot be the reason the frame is missing (main, 2027-01-02 12:23 EET,
    // fixed in 0f75866). This stays false for every build that goes to a player.
    public static readonly bool DiagnosticBoot = false;

    // Touch readout (main, 2027-01-02 14:43 EET): the faction screen's Pick buttons only take a
    // tap occasionally. This draws where the finger landed and what the UI raycast took, so one
    // photograph answers whether the mapping is offset or the button is not receiving the event.
    // It is a diagnostic for one build, not a feature: flip it off once the answer is in.
    public static readonly bool TapProbe = true;

    static TKBootTrace s_inst;
    static Text s_text;
    static readonly System.Collections.Generic.List<string> s_stepsList = new System.Collections.Generic.List<string>();
    static int s_steps;

    public static void Step(string what)
    {
        try
        {
            if (s_inst == null) Create();
            s_steps++;
            s_stepsList.Add(s_steps + ". " + what);
            s_lastStepAt = Time.unscaledTime;
            Render();
            Debug.Log("[TKBOOT] " + s_steps + " " + what);
        }
        catch (System.Exception e)
        {
            Debug.Log("[TKBOOT] trace failed at " + what + ": " + e.GetType().Name + " " + e.Message);
        }
    }

    // The last thing that went wrong, shown under the steps so an exception is visible on the
    // device instead of only in crash.txt.
    public static void Problem(string msg)
    {
        try
        {
            if (s_inst == null) Create();
            s_stepsList.Add("! " + msg);
            Render();
        }
        catch { }
    }

    static void Create()
    {
        var go = new GameObject("TKBootTrace");
        DontDestroyOnLoad(go);
        s_inst = go.AddComponent<TKBootTrace>();
        var canvasGo = new GameObject("TKBootTraceCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(go.transform, false);
        DontDestroyOnLoad(canvasGo);
        var c = canvasGo.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 30000;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600f, 720f);

        // A panel across the top, so the text is readable over whatever the frame turns out to be.
        var panel = new GameObject("TracePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasGo.transform, false);
        s_panel = panel;
        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, 430f);
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.88f);
        // A diagnostic must be transparent to touch, whatever else is true about it (main,
        // 2027-01-02 14:44 EET). This canvas has no GraphicRaycaster, so the EventSystem never
        // considers its graphics at all - but the panel also says so itself, so that nobody has
        // to reason about raycasters to know this overlay cannot eat a tap.
        panel.GetComponent<Image>().raycastTarget = false;
        var cg = panel.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable = false;

        var textGo = new GameObject("TraceText", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(panel.transform, false);
        var trt = textGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(16f, 8f);
        trt.offsetMax = new Vector2(-16f, -8f);
        s_text = textGo.GetComponent<Text>();
        s_text.font = BuiltinFont();
        s_text.fontSize = 30;
        s_text.color = Color.white;
        s_text.alignment = TextAnchor.UpperLeft;
        s_text.supportRichText = true;
        s_text.horizontalOverflow = HorizontalWrapMode.Wrap;
        s_text.verticalOverflow = VerticalWrapMode.Overflow;
        Render();
    }

    // Readable in a photograph of a phone screen (main, 2027-01-02 12:24 EET): the completed
    // stages are plain white at 30, and the stage the boot is ON RIGHT NOW is set at 52 in amber,
    // because the last line is the whole answer and it must be the first thing the eye lands on.
    static void Render()
    {
        if (s_text == null || s_stepsList.Count == 0) return;
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < s_stepsList.Count - 1; i++) sb.Append(s_stepsList[i]).Append("\n");
        sb.Append("<size=52><color=#FFD24A><b>").Append(s_stepsList[s_stepsList.Count - 1]).Append("</b></color></size>");
        s_text.text = sb.ToString();
    }

    // ---------------- tap probe ----------------
    static GameObject s_probeCanvas;
    static Image s_dotRaw, s_dotHit;
    static Text s_probeText;
    static float s_probeHideAt;
    static GameObject s_panel;
    static RectTransform s_gameCanvas;

    // The canvas the game draws its screens on. Its rect is the space the UI is laid out in; the
    // finger arrives in screen pixels. When the two disagree, every element is drawn at one size
    // and hit-tested at another, and the error grows with distance from the canvas origin.
    static Vector2 CanvasSize()
    {
        if (s_gameCanvas == null)
        {
            var go = GameObject.Find("Canvas");
            if (go != null) s_gameCanvas = go.GetComponent<RectTransform>();
        }
        return s_gameCanvas != null ? s_gameCanvas.rect.size : Vector2.zero;
    }
    static float s_lastStepAt;

    static void EnsureProbeCanvasOnly()
    {
        if (s_probeCanvas != null) return;
        s_probeCanvas = new GameObject("TKTapProbeCanvas", typeof(Canvas));
        DontDestroyOnLoad(s_probeCanvas);
        var c = s_probeCanvas.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 32000;
    }

    static void EnsureProbe()
    {
        if (s_probeCanvas != null) return;
        s_probeCanvas = new GameObject("TKTapProbeCanvas", typeof(Canvas));
        DontDestroyOnLoad(s_probeCanvas);
        var c = s_probeCanvas.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 32000;   // above the game UI and above the boot panel
        // no GraphicRaycaster on this canvas on purpose: a diagnostic must never take the tap it
        // is measuring
        s_dotRaw = Dot("DotRaw", new Color(0.15f, 1f, 0.9f, 1f));
        s_dotHit = Dot("DotHit", new Color(1f, 0.35f, 0.2f, 1f));
        var textGo = new GameObject("ProbeText", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(s_probeCanvas.transform, false);
        var rt = textGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 10f);
        rt.sizeDelta = new Vector2(0f, 60f);
        s_probeText = textGo.GetComponent<Text>();
        s_probeText.font = BuiltinFont();
        s_probeText.fontSize = 34;
        s_probeText.alignment = TextAnchor.LowerCenter;
        s_probeText.color = Color.white;
        s_probeText.horizontalOverflow = HorizontalWrapMode.Overflow;
        HideProbe();
    }

    static Text s_beatText;
    static Image s_beatDot;

    // Always-on heartbeat (main, 2027-01-02 14:47 EET): a frame number, a seconds counter and a
    // dot that steps along the top edge. A black screen with these still on it means the game is
    // running and something is not being drawn; a black screen without them means the renderer or
    // the process stopped, and those are two different faults.
    static void EnsureBeat()
    {
        if (s_beatText != null || s_probeCanvas == null) return;
        s_beatDot = Dot("BeatDot", new Color(1f, 0.85f, 0.2f, 1f));
        var textGo = new GameObject("BeatText", typeof(RectTransform), typeof(Text));
        textGo.transform.SetParent(s_probeCanvas.transform, false);
        var rt = textGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-16f, -56f);
        rt.sizeDelta = new Vector2(360f, 48f);
        s_beatText = textGo.GetComponent<Text>();
        s_beatText.font = BuiltinFont();
        s_beatText.fontSize = 28;
        s_beatText.alignment = TextAnchor.UpperRight;
        s_beatText.color = new Color(1f, 0.95f, 0.6f, 1f);
        s_beatText.horizontalOverflow = HorizontalWrapMode.Overflow;
        s_beatDot.gameObject.SetActive(true);
    }

    static Image Dot(string name, Color col)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(s_probeCanvas.transform, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(46f, 46f);
        var img = go.GetComponent<Image>();
        img.color = col;
        img.raycastTarget = false;
        go.SetActive(false);
        return img;
    }

    static void HideProbe()
    {
        if (s_dotRaw != null) s_dotRaw.gameObject.SetActive(false);
        if (s_dotHit != null) s_dotHit.gameObject.SetActive(false);
        if (s_probeText != null) s_probeText.text = "";
    }

    // Where the finger arrived, and what the UI raycast took at that same point. If the two dots
    // are on top of each other the mapping is honest and the fault is downstream of it.
    public static void Probe(Vector2 screen)
    {
        try
        {
            EnsureProbe();
            string hitName = "nothing";
            Vector2 hitPoint = screen;
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                var ped = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = screen };
                var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                UnityEngine.EventSystems.EventSystem.current.RaycastAll(ped, hits);
                if (hits.Count > 0)
                {
                    var go = hits[0].gameObject;
                    hitName = go.name;
                    var btn = go.GetComponentInParent<Button>();
                    if (btn != null) hitName = "BUTTON " + btn.gameObject.name;
                    var rtr = go.GetComponent<RectTransform>();
                    if (rtr != null) hitPoint = UnityEngine.RectTransformUtility.WorldToScreenPoint(null, rtr.TransformPoint(rtr.rect.center));
                }
            }
            s_dotRaw.rectTransform.position = new Vector3(screen.x, screen.y, 0f);
            s_dotHit.rectTransform.position = new Vector3(hitPoint.x, hitPoint.y, 0f);
            s_dotRaw.gameObject.SetActive(true);
            s_dotHit.gameObject.SetActive(true);
            float dx = hitPoint.x - screen.x, dy = hitPoint.y - screen.y;
            var cs = CanvasSize();
            s_probeText.text = "tap " + Mathf.RoundToInt(screen.x) + "," + Mathf.RoundToInt(screen.y) +
                               " of " + Screen.width + "x" + Screen.height +
                               "   canvas " + Mathf.RoundToInt(cs.x) + "x" + Mathf.RoundToInt(cs.y) +
                               "   hit: " + hitName +
                               "   off " + Mathf.RoundToInt(Mathf.Sqrt(dx * dx + dy * dy)) + "px";
            s_probeHideAt = Time.unscaledTime + 1.5f;   // main asked for about a second and a half
        }
        catch (System.Exception e) { Debug.Log("[TKTAP] probe failed: " + e.Message); }
    }

    void Update()
    {
        try
        {
            EnsureProbeCanvasOnly();
            // the boot panel covers the top of the screen; once boot has been quiet for six
            // seconds it collapses so the design can be seen, and the log keeps the steps
            if (s_panel != null && s_lastStepAt > 0f && Time.unscaledTime - s_lastStepAt > 6f)
            { s_panel.SetActive(false); s_lastStepAt = 0f; }

            EnsureBeat();
            if (s_beatText != null)
            {
                s_beatText.text = "f" + Time.frameCount + "  t" + Mathf.FloorToInt(Time.unscaledTime) + "s";
                // the dot steps 8 px per frame across 40 steps and restarts: any two photographs
                // show it in a different place, so a still frame cannot fake a live one
                float x = 24f + (Time.frameCount % 40) * 8f;
                s_beatDot.rectTransform.position = new Vector3(x, Screen.height - 24f, 0f);
            }

            if (TapProbe)
            {
                bool began = false; Vector2 p = Vector2.zero;
                if (Input.touchCount > 0)
                {
                    var t = Input.GetTouch(0);
                    if (t.phase == TouchPhase.Began) { began = true; p = t.position; }
                }
                if (!began && Input.GetMouseButtonDown(0)) { began = true; p = Input.mousePosition; }
                if (began) Probe(p);
                if (s_probeHideAt > 0f && Time.unscaledTime > s_probeHideAt) { HideProbe(); s_probeHideAt = 0f; }
            }
        }
        catch { }
    }

    static Font BuiltinFont()
    {
        // Unity 6 ships the built-in font as LegacyRuntime.ttf; older names are tried in order so
        // this keeps working whatever the editor calls it.
        string[] names = { "LegacyRuntime.ttf", "Arial.ttf" };
        foreach (var n in names)
        {
            try
            {
                var f = Resources.GetBuiltinResource<Font>(n);
                if (f != null) return f;
            }
            catch { }
        }
        return null;
    }
}
