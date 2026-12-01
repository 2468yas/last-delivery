using System.Collections.Generic;
using UnityEngine;

// Loads enemy and pick-up sprites from Assets/Resources/Art at runtime (same idea as
// Yasin's BellrumArt), so no prefab or scene wiring is needed.
// A missing file falls back to a plain colored box instead of crashing.
public static class EnemyArt
{
    const float PixelsPerUnit = 16f;
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Get(string name, Color fallback, int fallbackWidth = 16, int fallbackHeight = 16)
    {
        if (cache.TryGetValue(name, out Sprite cached) && cached != null) return cached;

        Texture2D tex = Resources.Load<Texture2D>("Art/" + name);
        if (tex == null)
        {
            Debug.LogWarning("EnemyArt: no texture at Resources/Art/" + name + ", using a plain box");
            tex = new Texture2D(fallbackWidth, fallbackHeight, TextureFormat.RGBA32, false);
            Color[] px = new Color[fallbackWidth * fallbackHeight];
            for (int i = 0; i < px.Length; i++) px[i] = fallback;
            tex.SetPixels(px);
            tex.Apply();
        }
        tex.filterMode = FilterMode.Point;   // crisp pixels

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        cache[name] = sprite;
        return sprite;
    }
}
