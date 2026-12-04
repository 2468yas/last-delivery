using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// little helper so each screen can build its UI in code (no prefabs to wire up)
//
// Round 2 polish: every screen now uses the pixel fonts from Resources/Fonts (Pixelify Sans for
// text, Silkscreen for neon signs and small labels) and buttons in the art bible's warm orange
// with a dark ink outline, so the menus match the pixel art instead of Unity's default look.
public static class UIHelper
{
    // art bible colors used across the UI
    public static readonly Color Ink = new Color(0.09f, 0.07f, 0.12f);
    public static readonly Color Warm = new Color(1f, 0.62f, 0.25f);         // good memories, buttons
    public static readonly Color WarmLight = new Color(1f, 0.82f, 0.45f);
    public static readonly Color Cold = new Color(0.55f, 0.66f, 0.95f);       // fading memories
    public static readonly Color Paper = new Color(0.96f, 0.92f, 0.82f);
    public static readonly Color Night = new Color(0.05f, 0.06f, 0.14f);

    static Font regular, bold, sign;

    public static Font Regular => regular != null ? regular : (regular = LoadFont("Fonts/PixelifySans-Regular"));
    public static Font Bold => bold != null ? bold : (bold = LoadFont("Fonts/PixelifySans-Bold"));
    public static Font Sign => sign != null ? sign : (sign = LoadFont("Fonts/Silkscreen-Regular"));

    static Font LoadFont(string path)
    {
        Font f = Resources.Load<Font>(path);
        return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    // canvas that scales with the screen + an event system so buttons work
    public static Canvas MakeCanvas(Color background, int sortingOrder = 0)
    {
        GameObject go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        // full screen background color
        if (background.a > 0)
        {
            Image bg = new GameObject("Background", typeof(Image)).GetComponent<Image>();
            bg.transform.SetParent(go.transform, false);
            bg.color = background;
            bg.raycastTarget = false;
            Stretch(bg.rectTransform);
        }

        if (Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        return canvas;
    }

    // text placed by its center (0,0 = middle of the screen)
    public static Text MakeText(Canvas canvas, string text, Vector2 pos, int size, Color color)
    {
        return MakeText(canvas.transform, text, pos, size, color);
    }

    public static Text MakeText(Transform parent, string text, Vector2 pos, int size, Color color, Font font = null)
    {
        Text t = new GameObject("Text", typeof(Text)).GetComponent<Text>();
        t.transform.SetParent(parent, false);
        t.font = font != null ? font : Regular;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = new Vector2(900, size * 2);
        return t;
    }

    // dark outline around text so it reads on any background
    public static T Outlined<T>(T graphic, float size = 2f, float alpha = 0.85f) where T : Graphic
    {
        Outline o = graphic.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(Ink.r, Ink.g, Ink.b, alpha);
        o.effectDistance = new Vector2(size, -size);
        return graphic;
    }

    public static Image MakeImage(Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Color color)
    {
        Image img = new GameObject(sprite != null ? sprite.name : "Image", typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(parent, false);
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.sizeDelta = size;
        return img;
    }

    public static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    // warm orange pixel button with an ink outline (same name and arguments as before)
    public static Button MakeButton(Canvas canvas, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        return MakeButton(canvas.transform, label, pos, onClick);
    }

    public static Button MakeButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(label + " Button", typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = Color.white;
        Outlined(img, 3f, 1f);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(320, 60);

        Text t = MakeText(go.transform, label, Vector2.zero, 26, Ink, Bold);
        t.rectTransform.anchoredPosition = new Vector2(0, 2);

        Button b = go.GetComponent<Button>();
        ColorBlock colors = b.colors;
        colors.normalColor = Warm;
        colors.highlightedColor = WarmLight;
        colors.selectedColor = WarmLight;
        colors.pressedColor = new Color(0.85f, 0.45f, 0.2f);
        colors.disabledColor = new Color(0.45f, 0.48f, 0.6f, 0.8f);
        colors.fadeDuration = 0.06f;
        b.colors = colors;
        b.onClick.AddListener(onClick);
        b.onClick.AddListener(() => AudioManager.Play("pickup", 0.5f));
        return b;
    }

    // text-only button (chalk on the menu board, ink in the notebook): the label itself changes color
    public static Button MakeTextButton(Transform parent, string label, Vector2 pos, int size, Color normal, Color highlight, Font font, UnityEngine.Events.UnityAction onClick)
    {
        Text t = MakeText(parent, label, pos, size, Color.white, font);
        t.raycastTarget = true;
        t.name = label + " Button";
        t.rectTransform.sizeDelta = new Vector2(Mathf.Max(220, label.Length * size * 0.62f), size * 1.5f);
        Button b = t.gameObject.AddComponent<Button>();
        b.targetGraphic = t;
        ColorBlock colors = b.colors;
        colors.normalColor = normal;
        colors.highlightedColor = highlight;
        colors.selectedColor = highlight;
        colors.pressedColor = highlight * 0.8f;
        colors.disabledColor = new Color(normal.r, normal.g, normal.b, 0.3f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.05f;
        b.colors = colors;
        b.onClick.AddListener(onClick);
        b.onClick.AddListener(() => AudioManager.Play("pickup", 0.5f));
        return b;
    }

    // makes keyboard arrows / d-pad move between these buttons in order (top to bottom)
    public static void LinkVertical(params Selectable[] items)
    {
        for (int i = 0; i < items.Length; i++)
        {
            Navigation n = new Navigation { mode = Navigation.Mode.Explicit };
            n.selectOnUp = items[(i - 1 + items.Length) % items.Length];
            n.selectOnDown = items[(i + 1) % items.Length];
            items[i].navigation = n;
        }
    }

    public static void Select(Selectable s)
    {
        if (s != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(s.gameObject);
    }
}
