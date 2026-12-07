using System.Collections.Generic;
using UnityEngine;

// Bellrum as a whole town (round 4), built from the world atlas map.
// TownSetup puts one of these in the street scene; everything else asks it about the town:
//   - where she can walk, which cells are road / sidewalk / crosswalk (CurbJolt, cars, enemies)
//   - which area she's in (HUD banner, minimap, order slips)
//   - how the ground treats the stack (TerrainEffects -> StackBalance):
//       Willow Pond is calm, Bell Hill leans the stack downhill and its switchbacks jolt it
//   - how far each house is from Corner Slice along the streets (order timers)
//   - Mill Bridge: the gate is shut every day except Friday
// The layout itself is data: Resources/Town/town.json from tools/generate_town.py.
public class TownMap : MonoBehaviour
{
    public static TownMap Instance { get; private set; }
    public static TownData Data => Instance != null ? Instance.data : null;

    [Header("Willow Pond: calm")]
    public float parkWobble = 0.55f;
    public float parkFall = 0.85f;

    [Header("Bell Hill: the stack leans downhill")]
    public float hillWobble = 1.45f;        // more wobble on every leg of the hill
    public float hillFall = 1.2f;           // and a lean runs away faster
    public float hillLean = 0.35f;          // constant push downhill on the east-west legs
    public float climbWobble = 1.7f;        // the short straight-up legs
    public float hilltopWobble = 1.2f;      // windy at the top
    public float switchbackJolt = 0.3f;     // sharp turn on the hill (TerrainEffects)

    [Header("Mill Bridge")]
    public GameObject gate;                 // set by TownSetup: sprite + collider across the bridge
    public int bridgeOpensOnDay = 5;        // Friday

    public bool BridgeOpen { get; private set; }

    TownData data;
    int[] distance;                         // steps from Corner Slice's door along walkable cells (-1 = unreachable)
    const string WalkableChars = "rcsdphbf";

    void Awake()
    {
        Instance = this;
        data = TownData.Load();
        GameState gs = GameState.Get();
        BridgeOpen = !gs.inTutorial && gs.data.currentDay >= bridgeOpensOnDay;
        if (gate != null) gate.SetActive(!BridgeOpen);
        if (data != null) BuildDistanceField();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------------- cells ----------------

    static bool Cell(Vector2 p, out int row, out int col)
    {
        TownData d = Data;
        row = col = 0;
        if (d == null) return false;
        col = Mathf.FloorToInt((p.x - d.xMin) / d.cell);
        row = Mathf.FloorToInt((p.y - d.yMin) / d.cell);
        return row >= 0 && row < d.height && col >= 0 && col < d.width;
    }

    static Vector2 CellCenter(int row, int col)
    {
        TownData d = Data;
        return new Vector2(d.xMin + (col + 0.5f) * d.cell, d.yMin + (row + 0.5f) * d.cell);
    }

    // the ground under a point ('.' outside the town)
    public static char SurfaceAt(Vector2 p)
    {
        return Cell(p, out int r, out int c) ? Data.walk[r][c] : '.';
    }

    static bool WalkableChar(char ch)
    {
        return WalkableChars.IndexOf(ch) >= 0 || (ch == 'g' && Instance != null && Instance.BridgeOpen);
    }

    public static bool IsWalkable(Vector2 p) => WalkableChar(SurfaceAt(p));
    public static bool IsCrosswalk(Vector2 p) => SurfaceAt(p) == 'c';
    public static bool IsRoad(Vector2 p) { char c = SurfaceAt(p); return c == 'r' || c == 'c'; }

    // 0 = solid, 1 = road (asphalt), 2 = curbed walkway (sidewalk, driveway, park lawn), 3 = smooth (crosswalk, hill, bridge)
    public static int StepKind(Vector2 p)
    {
        switch (SurfaceAt(p))
        {
            case 'r': return 1;
            case 's': case 'd': case 'p': return 2;
            case 'c': case 'h': case 'b': case 'f': case 'g': return 3;
            default: return 0;
        }
    }

    public static char ZoneAt(Vector2 p)
    {
        return Cell(p, out int r, out int c) ? Data.zone[r][c] : '0';
    }

    // "Bell Hill", "Downtown"... ("" outside the town's areas)
    public static string AreaAt(Vector2 p)
    {
        TownData d = Data;
        if (d == null) return "";
        int i = d.areaCodes.IndexOf(ZoneAt(p));
        return i >= 0 && i < d.areaNames.Length ? d.areaNames[i] : "";
    }

    public static bool OnHill(Vector2 p) => "EWNT".IndexOf(ZoneAt(p)) >= 0;

    // ---------------- terrain (read by TerrainEffects) ----------------

    public void GetTerrain(Vector2 p, out float wobble, out float fall, out float lean)
    {
        wobble = 1f; fall = 1f; lean = 0f;
        switch (ZoneAt(p))
        {
            case 'P': wobble = parkWobble; fall = parkFall; break;
            case 'E': wobble = hillWobble; fall = hillFall; lean = hillLean; break;    // downhill is east
            case 'W': wobble = hillWobble; fall = hillFall; lean = -hillLean; break;   // downhill is west
            case 'N': wobble = climbWobble; fall = hillFall; break;
            case 'T': wobble = hilltopWobble; break;
        }
    }

    // ---------------- finding places ----------------

    // the nearest point she could stand on (searches outward up to `maxDistance`)
    public static Vector2 ClampToWalkable(Vector2 p, float maxDistance = 6f)
    {
        TownData d = Data;
        if (d == null) return p;
        p = ClampToBounds(p);
        if (IsWalkable(p)) return p;
        Cell(p, out int r0, out int c0);
        int maxRing = Mathf.CeilToInt(maxDistance / d.cell);
        for (int ring = 1; ring <= maxRing; ring++)
        {
            Vector2 best = p; float bestD = float.MaxValue;
            for (int dr = -ring; dr <= ring; dr++)
                for (int dc = -ring; dc <= ring; dc++)
                {
                    if (Mathf.Abs(dr) != ring && Mathf.Abs(dc) != ring) continue;   // ring edge only
                    int r = r0 + dr, c = c0 + dc;
                    if (r < 0 || c < 0 || r >= d.height || c >= d.width || !WalkableChar(d.walk[r][c])) continue;
                    Vector2 q = CellCenter(r, c);
                    float dist = (q - p).sqrMagnitude;
                    if (dist < bestD) { bestD = dist; best = q; }
                }
            if (bestD < float.MaxValue) return best;
        }
        return p;
    }

    public static Vector2 ClampToBounds(Vector2 p)
    {
        TownData d = Data;
        if (d == null) return p;
        return new Vector2(Mathf.Clamp(p.x, d.xMin + 1f, d.xMax - 1f), Mathf.Clamp(p.y, d.yMin + 1f, d.yMax - 1f));
    }

    // a random spot on a street/path between minR and maxR from `center` (enemies, puddles)
    public static bool RandomWalkableNear(Vector2 center, float minR, float maxR, string surfaces, out Vector2 result)
    {
        for (int i = 0; i < 60; i++)
        {
            Vector2 q = center + Random.insideUnitCircle.normalized * Random.Range(minR, maxR);
            char s = SurfaceAt(q);
            if (surfaces.IndexOf(s) >= 0 && WalkableChar(s)) { result = q; return true; }
        }
        result = center;
        return false;
    }

    public static Vector2 RandomWalkable(string surfaces)
    {
        TownData d = Data;
        for (int i = 0; i < 400; i++)
        {
            int r = Random.Range(0, d.height), c = Random.Range(0, d.width);
            if (surfaces.IndexOf(d.walk[r][c]) >= 0) return CellCenter(r, c);
        }
        return d.spawn.V;
    }

    // ---------------- distances and directions ----------------

    // walking distance from Corner Slice's door to `p` along streets and paths (for order timers)
    public static float PathDistanceFromShop(Vector2 p)
    {
        TownMap m = Instance;
        if (m == null || m.distance == null) return Vector2.Distance(p, Data != null ? Data.shop.door.V : Vector2.zero) * 1.3f;
        Vector2 q = ClampToWalkable(p, 3f);
        if (!Cell(q, out int r, out int c)) return 0f;
        int steps = m.distance[r * m.data.width + c];
        if (steps < 0) return Vector2.Distance(p, m.data.shop.door.V) * 1.3f;
        return steps * m.data.cell * 0.85f;   // grid steps go in an L, real paths cut corners a little
    }

    void BuildDistanceField()
    {
        int w = data.width, h = data.height;
        distance = new int[w * h];
        for (int i = 0; i < distance.Length; i++) distance[i] = -1;
        Vector2 start = ClampToWalkable(data.shop.door.V, 3f);
        if (!Cell(start, out int sr, out int sc)) return;

        Queue<int> queue = new Queue<int>();
        distance[sr * w + sc] = 0;
        queue.Enqueue(sr * w + sc);
        int[] dr = { 1, -1, 0, 0 }, dc = { 0, 0, 1, -1 };
        while (queue.Count > 0)
        {
            int cur = queue.Dequeue();
            int r = cur / w, c = cur % w;
            for (int k = 0; k < 4; k++)
            {
                int nr = r + dr[k], nc = c + dc[k];
                if (nr < 0 || nc < 0 || nr >= h || nc >= w) continue;
                int ni = nr * w + nc;
                if (distance[ni] >= 0 || WalkableChars.IndexOf(data.walk[nr][nc]) < 0) continue;
                distance[ni] = distance[cur] + 1;
                queue.Enqueue(ni);
            }
        }
    }

    // "north", "south-east"... from one point to another (order slips)
    public static string DirectionWord(Vector2 from, Vector2 to)
    {
        Vector2 d = to - from;
        if (d.magnitude < 0.01f) return "";
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        string[] names = { "east", "north-east", "north", "north-west", "west", "south-west", "south", "south-east" };
        int i = Mathf.RoundToInt(((angle + 360f) % 360f) / 45f) % 8;
        return names[i];
    }

    public static string HouseArea(string houseId)
    {
        TownData d = Data;
        if (d == null) return "";
        foreach (TownHouse h in d.houses) if (h.id == houseId) return h.area;
        return "";
    }
}
