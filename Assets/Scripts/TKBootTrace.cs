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
    // This build is a diagnostic: post-processing is bypassed so a black frame cannot come from
    // the PostFx blit (main, 2027-01-02 12:23 EET). Flip to false once the black screen is solved.
    public static readonly bool DiagnosticBoot = true;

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
        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, 430f);
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.88f);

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
