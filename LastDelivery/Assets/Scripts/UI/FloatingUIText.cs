using UnityEngine;
using UnityEngine.UI;

// Text on the HUD that floats up and fades, like "+$18 on time" under the tips counter.
public class FloatingUIText : MonoBehaviour
{
    const float Duration = 1.4f;
    const float Rise = 46f;
    Text text;
    Vector2 start;
    Color color;
    float age;

    public static void Spawn(Transform parent, string message, Vector2 position, Color color, int size = 22)
    {
        Text t = UIHelper.Outlined(UIHelper.MakeText(parent, message, position, size, color, UIHelper.Bold));
        FloatingUIText f = t.gameObject.AddComponent<FloatingUIText>();
        f.text = t;
        f.start = position;
        f.color = color;
    }

    void Update()
    {
        age += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(age / Duration);
        text.rectTransform.anchoredPosition = start + new Vector2(0f, Rise * (1f - (1f - k) * (1f - k)));
        text.color = new Color(color.r, color.g, color.b, 1f - Mathf.Clamp01((k - 0.6f) / 0.4f));
        if (age >= Duration) Destroy(gameObject);
    }
}
