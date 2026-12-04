using UnityEngine;

// The warm light from the bell (BellRing.SpawnGlow). Grows quickly, holds, then fades out.
public class BellGlow : MonoBehaviour
{
    SpriteRenderer sr;
    float radius, seconds, age;

    public void Begin(float radius, float seconds)
    {
        this.radius = radius;
        this.seconds = seconds;
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = UIArt.SoftGlow;           // 64 px at 16 PPU = 4 units wide
        sr.sortingOrder = 3;                  // over the road and houses, under the player (5)
        Update();
    }

    void Update()
    {
        age += Time.deltaTime;
        float grow = Mathf.Clamp01(age / 0.25f);
        float fade = 1f - Mathf.Clamp01((age - seconds * 0.6f) / (seconds * 0.4f));
        float size = Mathf.Lerp(0.5f, radius * 2f, Mathf.Sqrt(grow)) / 4f;
        transform.localScale = new Vector3(size, size * 0.75f, 1f);
        sr.color = new Color(1f, 0.78f, 0.42f, 0.38f * fade);
        if (age >= seconds) Destroy(gameObject);
    }
}
