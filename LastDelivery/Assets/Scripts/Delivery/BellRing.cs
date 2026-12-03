using UnityEngine;

// The expanding ring you see when the bell is rung.
public class BellRing : MonoBehaviour
{
    const float Duration = 0.35f;
    float targetRadius;
    float age;
    SpriteRenderer sr;

    public static void Spawn(Vector2 center, float radius)
    {
        BellRing ring = new GameObject("Bell Ring").AddComponent<BellRing>();
        ring.transform.position = center;
        ring.targetRadius = radius;
        ring.sr = ring.gameObject.AddComponent<SpriteRenderer>();
        ring.sr.sprite = EnemyArt.Get("bell_ring", new Color(1f, 0.95f, 0.6f, 0.5f), 48, 48);
        ring.sr.sortingOrder = 8;
    }

    // a soft warm light that blooms around her and fades (drawn over the street, under her)
    public static void SpawnGlow(Vector2 center, float radius, float seconds)
    {
        BellGlow glow = new GameObject("Bell Glow").AddComponent<BellGlow>();
        glow.transform.position = center;
        glow.Begin(radius, seconds);
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / Duration);
        // the ring sprite is 3 units wide (48 px at 16 PPU), so scale it to the bell's radius
        float size = Mathf.Lerp(0.3f, targetRadius * 2f, t) / 3f;
        transform.localScale = new Vector3(size, size, 1f);
        sr.color = new Color(1f, 1f, 1f, 1f - t);
        if (age >= Duration) Destroy(gameObject);
    }
}

