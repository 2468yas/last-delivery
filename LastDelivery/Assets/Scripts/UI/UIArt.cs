using System.Collections.Generic;
using UnityEngine;

// Pixel-art UI pieces from Assets/Resources/Art/UI (made by tools/generate_ui_art.py).
// Loaded at runtime with crisp point filtering, so no import settings are needed.
// A missing file falls back to a plain colored box instead of crashing.
public static class UIArt
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static Sprite circle, vignette, soft;

    public static Sprite Get(string name, Color fallback, int w = 16, int h = 16)
    {
        if (cache.TryGetValue(name, out Sprite s) && s != null) return s;
        Texture2D tex = Resources.Load<Texture2D>("Art/UI/" + name);
        if (tex == null)
        {
            Debug.LogWarning("UIArt: no texture at Resources/Art/UI/" + name + ", using a plain box");
            tex = Solid(w, h, fallback);
        }
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f);
        s.name = name;
        cache[name] = s;
        return s;
    }

    // filled circle (bell cooldown dial)
    public static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            const int n = 32;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    t.SetPixel(x, y, d <= n / 2f ? Color.white : Color.clear);
                }
            t.Apply();
            return circle = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 16f);
        }
    }

    // soft round glow, bright in the middle (bell light, neon glow)
    public static Sprite SoftGlow
    {
        get
        {
            if (soft != null) return soft;
            const int n = 64;
            Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            t.Apply();
            return soft = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 16f);
        }
    }

    // clear middle, solid edges (the red "the stack is about to fall" warning)
    public static Sprite Vignette
    {
        get
        {
            if (vignette != null) return vignette;
            const int w = 64, h = 36;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / w - 0.5f) * 2f;
                    float dy = Mathf.Abs((y + 0.5f) / h - 0.5f) * 2f;
                    float d = Mathf.Max(dx, dy);
                    float a = Mathf.Clamp01((d - 0.65f) / 0.35f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            t.Apply();
            return vignette = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }
    }

    static Texture2D Solid(int w, int h, Color c)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = c;
        t.SetPixels(px);
        t.Apply();
        return t;
    }
}
