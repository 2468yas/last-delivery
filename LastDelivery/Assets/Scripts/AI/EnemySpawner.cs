using System.Collections.Generic;
using UnityEngine;

// Places tonight's faded memories on Bellrum street. ShiftManager creates it.
//   - How many of each comes from its EnemyStats (minHazardLevel, baseCount, extraPerLevel,
//     maxCount) and the day's hazardLevel, so Monday is gentle and Friday is crowded.
//   - Shades gather around houses with bad memories (negative score) when there are any.
//   - A Doorkeeper guards one house on tonight's order list (never the first order),
//     preferring a faded one.
//   - Shades and Wisps come back after respawnSeconds, but never right next to her.
// Everything is frozen while the player can't move (intro card, notes).
public class EnemySpawner : MonoBehaviour
{
    const float MinSpawnDistanceFromPlayer = 9f;

    class Slot
    {
        public EnemyStats stats;
        public int wanted;
        public readonly List<Enemy> alive = new List<Enemy>();
        public float respawnTimer;
    }

    readonly List<Slot> slots = new List<Slot>();
    int hazardLevel;

    void Start()
    {
        DayInfo day = StoryData.Current;
        hazardLevel = day.hazardLevel;

        // the tutorial shift places its one Shade by hand (ShiftManager calls SpawnAt)
        if (day.isTutorial) return;

        foreach (EnemyKind kind in new[] { EnemyKind.Shade, EnemyKind.StaticWisp })
        {
            EnemyStats stats = EnemyStats.Load(kind);
            Slot slot = new Slot { stats = stats, wanted = stats.CountForLevel(hazardLevel) };
            for (int i = 0; i < slot.wanted; i++) slot.alive.Add(SpawnRoaming(stats));
            slots.Add(slot);
        }

        SpawnDoorkeepers(day);
    }

    void Update()
    {
        PlayerMovement p = PlayerMovement.Instance;
        if (p == null || !p.enabled) return;

        foreach (Slot slot in slots)
        {
            slot.alive.RemoveAll(e => e == null);
            if (slot.alive.Count >= slot.wanted || slot.stats.respawnSeconds <= 0f) continue;

            slot.respawnTimer += Time.deltaTime;
            if (slot.respawnTimer >= slot.stats.respawnSeconds)
            {
                slot.respawnTimer = 0f;
                slot.alive.Add(SpawnRoaming(slot.stats));
            }
        }
    }

    // ---------------- spawning ----------------

    // one enemy at an exact spot (used by the tutorial shift)
    public Enemy SpawnAt(EnemyKind kind, Vector2 position)
    {
        return Create(EnemyStats.Load(kind), StreetLayout.ClampToStreet(position));
    }

    // final demo: a Doorkeeper at the bottom of Bell Hill, guarding the way up instead of a door
    // (also the one at the start of Mill Bridge on Friday's last order, with its own key)
    public Doorkeeper SpawnHillKeeper(Vector2 position, string guardKey = HillGate.GuardKey)
    {
        Doorkeeper keeper = (Doorkeeper)Create(EnemyStats.Load(EnemyKind.Doorkeeper), position);
        keeper.Guard(guardKey);
        return keeper;
    }

    Enemy SpawnRoaming(EnemyStats stats)
    {
        Vector2 pos = PickSpawnPoint(stats.kind == EnemyKind.Shade);
        return Create(stats, pos);
    }

    void SpawnDoorkeepers(DayInfo day)
    {
        EnemyStats stats = EnemyStats.Load(EnemyKind.Doorkeeper);
        int count = stats.CountForLevel(hazardLevel);
        if (count <= 0) return;

        // candidates: houses on tonight's route, skipping the first order so the shift starts gently
        List<HouseVisual> candidates = new List<HouseVisual>();
        for (int i = 1; i < day.orders.Count; i++)
        {
            if (day.hillGuard && day.orders[i].houseId == HillGate.HouseOnTheHill) continue;   // the hill has its own guard tonight
            HouseVisual h = FindHouse(day.orders[i].houseId);
            if (h != null && !candidates.Contains(h)) candidates.Add(h);
        }

        // faded houses first, then shuffle the rest
        GameState gs = GameState.Get();
        Shuffle(candidates);
        candidates.Sort((a, b) => gs.GetHouseScore(a.houseId).CompareTo(gs.GetHouseScore(b.houseId)));

        for (int i = 0; i < count && i < candidates.Count; i++)
        {
            HouseVisual house = candidates[i];
            Doorkeeper keeper = (Doorkeeper)Create(stats, house.DoorPosition);
            keeper.Guard(house.houseId);
        }
    }

    Enemy Create(EnemyStats stats, Vector2 position)
    {
        GameObject go = new GameObject(stats.displayName);
        go.transform.SetParent(transform, false);
        Enemy enemy;
        switch (stats.kind)
        {
            case EnemyKind.StaticWisp: enemy = go.AddComponent<StaticWisp>(); break;
            case EnemyKind.Doorkeeper: enemy = go.AddComponent<Doorkeeper>(); break;
            default: enemy = go.AddComponent<Shade>(); break;
        }
        enemy.Init(stats, position);
        if (MemoryFight.Active && stats.kind != EnemyKind.Doorkeeper) enemy.memoryThief = true;   // Friday's bridge: every new one is a memory ghost
        return enemy;
    }

    // somewhere on the street, away from her; Shades prefer the doors of faded houses
    Vector2 PickSpawnPoint(bool nearFadedHouses)
    {
        if (TownMap.Data != null) return PickTownSpawnPoint(nearFadedHouses);
        Vector2 playerPos = PlayerMovement.Instance != null ? PlayerMovement.Instance.FeetPosition : Vector2.zero;
        GameState gs = GameState.Get();

        List<Vector2> preferred = new List<Vector2>();
        if (nearFadedHouses)
            foreach (HouseVisual h in HouseVisual.All)
                if (gs.GetHouseScore(h.houseId) < 0) preferred.Add(h.DoorPosition);

        for (int tries = 0; tries < 40; tries++)
        {
            Vector2 p = preferred.Count > 0 && Random.value < 0.7f
                ? preferred[Random.Range(0, preferred.Count)] + Random.insideUnitCircle * 2f
                : new Vector2(Random.Range(StreetLayout.Left + 6f, StreetLayout.Right - 4f), Random.Range(-StreetLayout.WalkLimitY, StreetLayout.WalkLimitY));
            p = StreetLayout.ClampToStreet(p);
            if (Vector2.Distance(p, playerPos) >= MinSpawnDistanceFromPlayer) return p;
        }
        return StreetLayout.ClampToStreet(playerPos + new Vector2(MinSpawnDistanceFromPlayer + 2f, 0f));
    }

    // round 4 (whole town): faded doors anywhere, otherwise a street 9-30 units from her,
    // so the enemies are where she's delivering instead of spread over the whole map
    Vector2 PickTownSpawnPoint(bool nearFadedHouses)
    {
        Vector2 playerPos = PlayerMovement.Instance != null ? PlayerMovement.Instance.FeetPosition : TownMap.Data.spawn.V;
        GameState gs = GameState.Get();
        if (nearFadedHouses && Random.value < 0.6f)
        {
            List<Vector2> faded = new List<Vector2>();
            foreach (HouseVisual h in HouseVisual.All)
                if (gs.GetHouseScore(h.houseId) < 0 && Vector2.Distance(h.DoorPosition, playerPos) >= MinSpawnDistanceFromPlayer)
                    faded.Add(h.DoorPosition);
            if (faded.Count > 0) return TownMap.ClampToWalkable(faded[Random.Range(0, faded.Count)] + Random.insideUnitCircle * 2f);
        }
        if (TownMap.RandomWalkableNear(playerPos, MinSpawnDistanceFromPlayer, 30f, "rcsdph", out Vector2 p)) return p;
        return TownMap.RandomWalkable("rs");
    }

    static HouseVisual FindHouse(string houseId)
    {
        foreach (HouseVisual h in HouseVisual.All) if (h.houseId == houseId) return h;
        return null;
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = list[i]; list[i] = list[j]; list[j] = tmp;
        }
    }
}
