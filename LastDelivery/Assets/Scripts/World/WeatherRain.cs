using UnityEngine;
using UnityEngine.UI;

// Rain over the street, drawn on the shift's canvas under the HUD (ShiftManager creates it).
//   Weather.Rain:     ordinary blue-grey rain (Wednesday)
//   Weather.NeonRain: heavier, windier rain whose color slowly drifts through pink, purple,
//                     blue, cyan and green (Thursday, Friday and the late shift), as in the art bible.
//                     The drift is slow (about 25 s from pink to green) and each drop is a little
//                     ahead or behind its neighbours, so it reads as a soft wave, not flashing RGB.
// Uses Time.deltaTime, so the rain freezes while the notebook is open.
public class WeatherRain : MonoBehaviour
{
    [Header("Neon color drift (tune here)")]
    public float hueSpeed = 0.04f;          // how fast the colors drift (lower = slower)
    public float hueSpread = 0.12f;         // how different neighbouring drops are
    public float neonSaturation = 0.55f;    // pastel neon, not pure RGB
    const float HueGreen = 0.33f, HuePink = 0.92f;   // drift between these (skips red / orange / yellow)

    RectTransform[] drops;
    Image[] images;
    float[] speed, offset, alpha;
    bool neon;
    float angle;

    public static WeatherRain Create(Transform canvas, DayInfo day)
    {
        if (day.weather == Weather.Clear) return null;
        GameObject go = new GameObject("Rain", typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        go.transform.SetSiblingIndex(Mathf.Min(1, canvas.childCount - 1));   // just above the day's tint, under everything else
        UIHelper.Stretch((RectTransform)go.transform);
        WeatherRain rain = go.AddComponent<WeatherRain>();
        rain.Build(day.weather == Weather.NeonRain, day.rainDrops > 0 ? day.rainDrops : 90);
        return rain;
    }

    void Build(bool neonRain, int count)
    {
        neon = neonRain;
        angle = neon ? -20f : -12f;                    // the storm days are windier
        drops = new RectTransform[count];
        images = new Image[count];
        speed = new float[count];
        offset = new float[count];
        alpha = new float[count];
        for (int i = 0; i < count; i++)
        {
            float length = Random.Range(12f, neon ? 24f : 18f);
            Image img = UIHelper.MakeImage(transform, null, new Vector2(Random.Range(-700f, 760f), Random.Range(-380f, 380f)), new Vector2(neon ? 3f : 2f, length), Color.white);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            drops[i] = img.rectTransform;
            images[i] = img;
            speed[i] = Random.Range(neon ? 700f : 520f, neon ? 980f : 760f);
            alpha[i] = Random.Range(neon ? 0.3f : 0.18f, neon ? 0.55f : 0.38f);
            offset[i] = Random.value;
            images[i].color = neon ? NeonColor(i) : new Color(0.7f, 0.8f, 1f, alpha[i]);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Vector2.down;
        for (int i = 0; i < drops.Length; i++)
        {
            Vector2 p = drops[i].anchoredPosition + dir * speed[i] * dt;
            if (p.y < -390f) p = new Vector2(Random.Range(-700f, 760f), 390f);
            drops[i].anchoredPosition = p;
            if (neon) images[i].color = NeonColor(i);
        }
    }

    Color NeonColor(int i)
    {
        // each drop's place in the wave depends on where it is across the screen
        float x = (drops[i].anchoredPosition.x + 700f) / 1460f;
        float t = Mathf.PingPong(Time.time * hueSpeed + x * hueSpread + offset[i] * 0.05f, 1f);
        Color c = Color.HSVToRGB(Mathf.Lerp(HueGreen, HuePink, t), neonSaturation, 1f);
        c.a = alpha[i];
        return c;
    }
}
