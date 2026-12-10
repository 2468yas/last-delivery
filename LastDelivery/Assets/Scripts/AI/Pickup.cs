using UnityEngine;

// Something a defeated enemy leaves behind. Walk over it to collect.
//   Memory Shard: +memory to the nearest faded house (it brightens, and it's saved)
//   Tips:         +$ to her tips
// Blinks and disappears if left too long.
public class Pickup : MonoBehaviour
{
    const float CollectRadius = 0.8f;
    const float MagnetRadius = 2.2f;     // round 3: pick-ups slide over to her so they're hard to miss
    const float Lifetime = 25f;

    EnemyDrop kind;
    int amount;
    float age;
    Vector3 basePosition;
    SpriteRenderer sr;

    public static void Spawn(EnemyDrop kind, int amount, Vector2 position)
    {
        Pickup p = new GameObject(kind + " Pickup").AddComponent<Pickup>();
        p.kind = kind;
        p.amount = amount;
        p.transform.position = StreetLayout.ClampToStreet(position);
        p.basePosition = p.transform.position;
        p.sr = p.gameObject.AddComponent<SpriteRenderer>();
        p.sr.sprite = kind == EnemyDrop.Tips
            ? EnemyArt.Get("tip_coin", new Color(1f, 0.85f, 0.3f), 8, 8)
            : EnemyArt.Get("memory_shard", new Color(0.7f, 0.9f, 1f), 8, 10);
        if (kind == EnemyDrop.SmallMemory) { p.sr.color = new Color(1f, 0.85f, 0.55f); p.transform.localScale = Vector3.one * 1.3f; }   // warm: one of hers
        p.sr.sortingOrder = 3;
    }

    void Update()
    {
        PlayerMovement player = PlayerMovement.Instance;
        if (player == null || !player.enabled) return;

        age += Time.deltaTime;
        float dist = Vector2.Distance(player.FeetPosition, basePosition);
        if (dist < MagnetRadius && age > 0.4f)
            basePosition = Vector3.MoveTowards(basePosition, player.FeetPosition, (MagnetRadius - dist + 1.5f) * 3f * Time.deltaTime);
        transform.position = basePosition + new Vector3(0f, 0.12f * Mathf.Sin(age * 4f), 0f);   // bob
        if (age > Lifetime - 4f) sr.enabled = Mathf.Repeat(age * 6f, 1f) > 0.3f;              // blink before vanishing
        if (age > Lifetime) { Destroy(gameObject); return; }

        if (Vector2.Distance(player.FeetPosition, basePosition) < CollectRadius) Collect();
    }

    void Collect()
    {
        GameState gs = GameState.Get();
        if (kind == EnemyDrop.SmallMemory)
        {
            MemoryFight.Refill(transform.position);
            Destroy(gameObject);
            return;
        }
        if (kind == EnemyDrop.Tips)
        {
            gs.AddTips(amount);
            FloatingText.Spawn("+$" + amount, transform.position + Vector3.up, new Color(1f, 0.85f, 0.3f));
            Toast.Show("+$" + amount + " tips");
            AudioManager.Play("coin");
        }
        else if (kind == EnemyDrop.MemoryShard)
        {
            HouseVisual house = NearestFadedHouse();
            if (house != null)
            {
                gs.ChangeHouseScore(house.houseId, amount);
                FloatingText.Spawn("A memory returns: " + house.displayName, transform.position + Vector3.up, new Color(1f, 0.8f, 0.5f));
                house.FlashVivid(2f);
                string extra = Upgrades.ShardTips > 0 ? "  (+$" + Upgrades.ShardTips + " good karma)" : "";
                Toast.Show("Memory shard: " + house.displayName + " gets a little brighter" + extra);
            }
            if (Upgrades.ShardTips > 0) gs.AddTips(Upgrades.ShardTips);
            AudioManager.Play("shard");
        }
        Destroy(gameObject);
    }

    // the closest house with a negative memory score, or the closest house if none are faded
    HouseVisual NearestFadedHouse()
    {
        GameState gs = GameState.Get();
        HouseVisual bestFaded = null, bestAny = null;
        float fadedDist = float.MaxValue, anyDist = float.MaxValue;
        foreach (HouseVisual h in HouseVisual.All)
        {
            float d = Vector2.Distance(h.DoorPosition, basePosition);
            if (d < anyDist) { anyDist = d; bestAny = h; }
            if (gs.GetHouseScore(h.houseId) < 0 && d < fadedDist) { fadedDist = d; bestFaded = h; }
        }
        return bestFaded != null ? bestFaded : bestAny;
    }
}
