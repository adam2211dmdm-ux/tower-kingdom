using UnityEngine;
// Built-in pipeline post: bloom-ish glow + saturation + vignette (shader in Resources).
public class PostFx : MonoBehaviour
{
    Material mat;
    void Awake()
    {
        var sh = Resources.Load<Shader>("Shaders/TKPost");
        if (sh == null) { TKBootTrace.Step("post: no TKPost shader, blit through"); return; }
        // Fail open, never black: a shader this device cannot compile must leave the frame alone
        // rather than replace it with nothing (main, 2027-01-02 12:23 EET).
        if (!sh.isSupported) { TKBootTrace.Step("post: TKPost not supported on this device, blit through"); return; }
        mat = new Material(sh);
        if (mat == null || mat.passCount <= 0) { mat = null; TKBootTrace.Step("post: no usable pass, blit through"); return; }
        TKBootTrace.Step("post: material ready");
    }
    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (mat == null) { Graphics.Blit(src, dst); return; }
        Graphics.Blit(src, dst, mat);
    }
}
