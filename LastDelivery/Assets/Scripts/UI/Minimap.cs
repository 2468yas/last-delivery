using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The town map in the corner of the HUD (round 4). Bellrum is a whole town now, so she needs
// to know where she is: a small picture of the town (Resources/Art/Town/minimap.png, made by
// tools/generate_town.py), a blinking dot for her, Corner Slice, and the houses she's delivering to
// once ShiftManager decides she's earned the hint (the same rule as the glowing house labels).
// The area she's in is written under the map.
public class Minimap : MonoBehaviour
{
    RectTransform map;
    Vector2 size;
    Image playerDot;
    readonly List<Image> targetDots = new List<Image>();
    Text areaText;
    Func<List<Vector2>> targets;
    TownData town;

    public static Minimap Create(Transform parent, Vector2 center, float width, Func<List<Vector2>> targets)
    {
        TownData town = TownMap.Data;
        if (town == null) return null;
        float height = width * (town.yMax - town.yMin) / (town.xMax - town.xMin);

        GameObject go = new GameObject("Minimap", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Minimap m = go.AddComponent<Minimap>();
        m.town = town;
        m.targets = targets;
        m.size = new Vector2(width, height);
        ((RectTransform)go.transform).anchoredPosition = center;

        // frame
        UIHelper.Outlined(UIHelper.MakeImage(go.transform, null, Vector2.zero, m.size + new Vector2(10, 10), new Color(0.04f, 0.05f, 0.11f, 0.9f)), 2f, 1f);
        Texture2D tex = Resources.Load<Texture2D>("Art/Town/minimap");
        Sprite sprite = null;
        if (tex != null)
        {
            tex.filterMode = FilterMode.Point;
            sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f);
        }
        Image img = UIHelper.MakeImage(go.transform, sprite, Vector2.zero, m.size, sprite != null ? new Color(1f, 1f, 1f, 0.92f) : new Color(0.2f, 0.35f, 0.2f));
        m.map = img.rectTransform;

        UIHelper.Outlined(UIHelper.MakeImage(m.map, null, m.ToMap(town.shop.door.V), new Vector2(9, 9), new Color(1f, 0.45f, 0.15f)), 1f, 1f);
        m.playerDot = UIHelper.Outlined(UIHelper.MakeImage(m.map, UIArt.Circle, Vector2.zero, new Vector2(10, 10), Color.white), 1f, 1f);
        m.areaText = UIHelper.Outlined(UIHelper.MakeText(go.transform, "", new Vector2(0, -height / 2f - 16f), 16, UIHelper.WarmLight, UIHelper.Sign));
        return m;
    }

    Vector2 ToMap(Vector2 world)
    {
        float u = (world.x - town.xMin) / (town.xMax - town.xMin) - 0.5f;
        float v = (world.y - town.yMin) / (town.yMax - town.yMin) - 0.5f;
        return new Vector2(u * size.x, v * size.y);
    }

    void Update()
    {
        PlayerMovement p = PlayerMovement.Instance;
        if (p == null) return;
        Vector2 feet = p.FeetPosition;
        playerDot.rectTransform.anchoredPosition = ToMap(feet);
        playerDot.color = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.55f ? Color.white : UIHelper.Warm;

        string area = TownMap.AreaAt(feet);
        if (area != "") areaText.text = area.ToUpper();

        List<Vector2> points = targets != null ? targets() : null;
        int n = points != null ? points.Count : 0;
        while (targetDots.Count < n)
            targetDots.Add(UIHelper.Outlined(UIHelper.MakeImage(map, UIArt.Circle, Vector2.zero, new Vector2(11, 11), new Color(1f, 0.86f, 0.2f)), 1f, 1f));
        float pulse = 1f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
        for (int i = 0; i < targetDots.Count; i++)
        {
            bool on = i < n;
            targetDots[i].enabled = on;
            if (!on) continue;
            targetDots[i].rectTransform.anchoredPosition = ToMap(points[i]);
            targetDots[i].rectTransform.localScale = Vector3.one * pulse;
        }
        playerDot.transform.SetAsLastSibling();
    }
}
