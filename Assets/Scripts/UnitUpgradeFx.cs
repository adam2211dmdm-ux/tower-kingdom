using UnityEngine;
using UnityEngine.UI;

// The unit upgrade popup (Kesho, 2026-12-29). When a soldier is upgraded the change has to be
// SEEN, not just applied: the popup names the unit, shows the old level and the new one, and for
// every stat that actually rose it shows the old number, a green up arrow, and the new number
// counting up from the old one. A stat that did not change keeps a plain number and no arrow -
// speed and range do not scale with level in this game, so they are exactly the case that must not
// be dressed up with an arrow that lies.
//
// The arrow is drawn here rather than taken from the kit: one green triangle texture, made once.
public static class UnitUpgradeFx
{
    static Sprite greenArrow;

    public static Sprite GreenArrow()
    {
        if (greenArrow != null) return greenArrow;
        const int S = 48;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        var clear = new Color(0f, 0f, 0f, 0f);
        var green = new Color(0.34f, 0.92f, 0.40f, 1f);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x - S * 0.5f) / (S * 0.5f);
                float v = y / (float)(S - 1);
                bool on = v >= 0.14f && Mathf.Abs(u) <= (1f - v) * 0.98f;
                tex.SetPixel(x, y, on ? green : clear);
            }
        tex.Apply();
        greenArrow = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        return greenArrow;
    }

    // Counts a number up from the old value to the new one, with the arrow popping once as it
    // lands. One component per changed row, on the row's own GameObject.
    public class Count : MonoBehaviour
    {
        public Text label;
        public float from, to;
        public float duration = 0.85f;
        public Transform arrow;
        float t;
        Vector3 arrowScale = Vector3.one;

        void Start()
        {
            t = 0f;
            if (arrow != null) arrowScale = arrow.localScale;
            if (label != null) label.text = Mathf.RoundToInt(from).ToString();
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = duration > 0.01f ? Mathf.Clamp01(t / duration) : 1f;
            float e = 1f - (1f - k) * (1f - k);            // fast at the start, settles on the number
            if (label != null) label.text = Mathf.RoundToInt(Mathf.Lerp(from, to, e)).ToString();
            if (arrow != null)
                arrow.localScale = arrowScale * (k < 1f ? 1f + 0.30f * Mathf.Sin(k * Mathf.PI) : 1f);
            if (k >= 1f)
            {
                if (label != null) label.text = Mathf.RoundToInt(to).ToString();
                enabled = false;
            }
        }

        public bool Done { get { return !enabled; } }
    }
}
