using UnityEngine;
// Built-in pipeline post: bloom-ish glow + saturation + vignette (shader in Resources).
public class PostFx : MonoBehaviour
{
    Material mat;
    void Awake()
    {
        var sh = Resources.Load<Shader>("Shaders/TKPost");
        if (sh != null) mat = new Material(sh);
    }
    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (mat == null) { Graphics.Blit(src, dst); return; }
        Graphics.Blit(src, dst, mat);
    }
}
