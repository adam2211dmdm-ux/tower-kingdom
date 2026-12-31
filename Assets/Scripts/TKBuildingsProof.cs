using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.IO;

// -tkBldAr / -tkBldEn (2026-12-26, Instinct 187958 kit v2): proof of the
// rebuilt buildings catalogue at 2048x932, page 1 and page 2, real screen
// via ShowScreen + real BldNext click. Economy values staged to the
// render's sample numbers (3380/86/1236, level 7) through reflection so
// the shot compares 1:1 with Instinct's render; nothing is saved.
// Inert without the arg. Harness only.
public class TKBuildingsProof : MonoBehaviour
{
    static string mode = "ar";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
        {
            if (a == "-tkBldAr") mode = "ar";
            else if (a == "-tkBldEn") mode = "en";
            else continue;
            Loc.SetLangSession(mode == "en" ? Loc.En : Loc.Ar);
            TKSidebarProof.LiteProof = true;
            var go = new GameObject("TKBuildingsProof");
            DontDestroyOnLoad(go);
            go.AddComponent<TKBuildingsProof>();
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
        Debug.Log("[TKBLD] SHOT " + outPath + " bytes=" + new FileInfo(outPath).Length);
        Destroy(tex); Destroy(rt);
    }

    void SetField(GameBootstrap game, string name, int value)
    {
        var f = typeof(GameBootstrap).GetField(name,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (f != null) f.SetValue(game, value);
        else Debug.Log("[TKBLD] FIELD MISSING " + name);
    }

    void Dump(string tag)
    {
        var root = GameObject.Find("Buildings");
        if (root == null) { Debug.Log("[TKBLD] " + tag + " Buildings MISSING"); return; }
        foreach (var t in root.GetComponentsInChildren<Text>(true))
        {
            if (!t.gameObject.activeInHierarchy) continue;
            var trt = t.GetComponent<RectTransform>();
            Debug.Log("[TKBLD] " + tag + " TEXT '" + t.text + "' font=" + t.fontSize
                + " prefW=" + t.preferredWidth.ToString("F0")
                + " boxW=" + trt.sizeDelta.x.ToString("F0")
                + " fit=" + (t.preferredWidth <= trt.sizeDelta.x + 1f)
                + " color=" + t.color.r.ToString("F2") + "," + t.color.g.ToString("F2")
                + "," + t.color.b.ToString("F2"));
        }
        for (int i = 0; i < 18; i++)
        {
            var c = GameObject.Find("BCard_" + i);
            if (c == null || !c.activeInHierarchy) continue;
            var rt = c.GetComponent<RectTransform>();
            Debug.Log("[TKBLD] " + tag + " CARD " + i + " pos=" + rt.anchoredPosition.ToString("F0")
                + " size=" + rt.sizeDelta.ToString("F0"));
        }
        var prev = GameObject.Find("BldPrev");
        var next = GameObject.Find("BldNext");
        Debug.Log("[TKBLD] " + tag + " PAGER prevInteractable="
            + (prev != null && prev.GetComponent<Button>().interactable)
            + " nextInteractable=" + (next != null && next.GetComponent<Button>().interactable));
    }

    IEnumerator Start()
    {
        GameBootstrap game = null;
        for (int i = 0; i < 600 && game == null; i++) { game = GameBootstrap.Instance; yield return null; }
        if (game == null) { Debug.Log("[TKBLD] FATAL no GameBootstrap"); yield break; }
        for (int i = 0; i < 10; i++) yield return null;
        Debug.Log("[TKBLD] BEGIN mode=" + mode + " lang=" + Loc.Lang + " rtl=" + Loc.Rtl);
        SetField(game, "coins", 3380);
        SetField(game, "gems", 10);   // the starting balance, Kesho via main 2026-12-31 07:24 EET
        SetField(game, "trophies", 1236);
        SetField(game, "accountLevel", 7);
        game.playerCiv = 0;
        game.RefreshCivUi();
        game.ShowScreen("buildings");
        yield return null; yield return null; yield return null;
        Dump("P1");
        Shot(game, "kitbld20261226-" + mode + "-p1-2048x932.png");
        var next = GameObject.Find("BldNext");
        if (next != null) next.GetComponent<Button>().onClick.Invoke();
        yield return null; yield return null;
        Dump("P2");
        Shot(game, "kitbld20261226-" + mode + "-p2-2048x932.png");
        Debug.Log("[TKBLD] DONE mode=" + mode);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }
}
