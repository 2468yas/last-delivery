using UnityEngine;
using UnityEngine.UI;

// Makes a HUD element "pop" when its value changes: a quick grow-and-settle and a color flash.
// Uses unscaled time so it still finishes if the game is paused right after.
public class HudPop : MonoBehaviour
{
    const float Duration = 0.35f;
    float t = Duration;
    Color flash, normal;
    Graphic graphic;
    Vector3 baseScale = Vector3.one;

    public static void Pop(Graphic g, Color flashColor, float strength = 0.35f)
    {
        if (g == null) return;
        HudPop p = g.GetComponent<HudPop>();
        if (p == null)
        {
            p = g.gameObject.AddComponent<HudPop>();
            p.graphic = g;
            p.baseScale = g.transform.localScale;
            p.normal = g.color;
        }
        else if (p.t >= Duration) p.normal = g.color;   // pick up color changes made between pops
        p.flash = flashColor;
        p.strength = strength;
        p.t = 0f;
    }

    float strength = 0.35f;

    void Update()
    {
        if (t >= Duration) return;
        t += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(t / Duration);
        float bump = Mathf.Sin(k * Mathf.PI) * strength * (1f - k * 0.5f);
        transform.localScale = baseScale * (1f + bump);
        graphic.color = Color.Lerp(flash, normal, k);
        if (k >= 1f) { transform.localScale = baseScale; graphic.color = normal; }
    }
}
