using System.Collections.Generic;
using UnityEngine;

// Yasin: the 7-stage house art (faded3 ... vivid3) from tools/generate_art_v2.py.
// Lives in Assets/Resources/Art/Houses, loaded at runtime so no scene wiring is needed.
// score -3 = faded3 (dissolving), 0 = normal, +3 = vivid3 (string lights + sparkles)
public static class HouseStageArt
{
    static readonly string[] Names = { "faded3", "faded2", "faded1", "normal", "vivid1", "vivid2", "vivid3" };
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Get(string houseId, int score, bool back)
    {
        int i = Mathf.Clamp(score, -3, 3) + 3;
        string path = "Art/Houses/house_" + houseId + "_" + Names[i] + (back ? "_back" : "");
        if (cache.TryGetValue(path, out Sprite s)) return s;

        s = Resources.Load<Sprite>(path);
        if (s == null)
        {
            // not imported as a sprite yet: build one from the texture (16 pixels per unit, centered)
            Texture2D tex = Resources.Load<Texture2D>(path);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f);
            }
        }
        cache[path] = s;   // null is cached too, so a missing file only gets looked up once
        return s;
    }
}
