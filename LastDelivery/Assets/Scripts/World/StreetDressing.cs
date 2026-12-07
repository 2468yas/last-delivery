using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Yasin: makes Bellrum street look like a real place, and makes it get stranger every day.
// Adds itself to the TestStreet scene at runtime, so nobody has to edit the scene.
//   - textured asphalt, sidewalk slabs and grass (on top of the flat colored blocks)
//   - props in the gaps: fences, benches, hydrants, bushes, flowers, trash cans, signs, a bus stop, manholes
//   - the neon (from the GDD): neon signs show up from Tuesday, more each day, and buzz and flicker
//   - weather: cloud shadows from Tuesday, rain from Wednesday (heavier each day), lightning on Friday
//     Shubh: on Thursday, Friday and the late (tutorial) shift the rain is neon: each drop's color
//     drifts slowly through green, cyan, blue, purple and pink (StoryData's weather setting)
//   - lamppost glow on the darker days
// Art: Resources/Art/Street (made by tools/generate_art_v2.py)
// Shubh, round 4: when the scene is the whole town (TownMap), the roads and sidewalks are already
// baked into the town's ground, so this only lays the grass, and takes the props, lamp glows and
// neon spots from the town layout (Resources/Town/town.json) instead of the old single street.
public class StreetDressing : MonoBehaviour
{
    const string Folder = "Art/Street/";

    // must match TestStreetSetup (lampposts and crosswalks)
    static readonly float[] Lamps = { 7f, 24f, 44f, 64f, 86f, 97f };
    const float NorthBase = 2.55f;    // where things on the north side stand
    const float SouthBase = -2.6f;    // south side

    int day;
    Camera cam;
    SpriteRenderer grass;

    // neon signs and their glows
    readonly List<SpriteRenderer> neonSigns = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> neonGlows = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> lampGlows = new List<SpriteRenderer>();

    // weather
    readonly List<Transform> drops = new List<Transform>();
    readonly List<SpriteRenderer> dropRenderers = new List<SpriteRenderer>();
    readonly List<float> dropAlpha = new List<float>();
    bool neonRain;
    int rainDay;                      // how stormy the rain is (the late shift rains like Friday)

    [Header("Neon rain (Shubh)")]
    public float hueSpeed = 0.04f;    // how fast the colors drift (about 25 s from green to pink)
    public float hueSpread = 0.12f;   // how far apart neighbouring drops are in the drift
    public float neonSaturation = 0.55f;
    readonly List<Transform> clouds = new List<Transform>();
    readonly List<SpriteRenderer> splashes = new List<SpriteRenderer>();
    readonly List<float> splashTimers = new List<float>();
    SpriteRenderer flash;
    float nextFlash, flashTime = -1f;

    // ---------- adds itself to the street scene ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryAdd(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode mode) { TryAdd(s); }

    static void TryAdd(Scene s)
    {
        if (s.name != "TestStreet") return;
        if (FindAnyObjectByType<StreetDressing>() != null) return;
        new GameObject("Street Dressing (Yasin)").AddComponent<StreetDressing>();
    }

    // ---------- build ----------
    void Start()
    {
        day = Mathf.Clamp(GameState.Get().data.currentDay, 1, 5);
        DayInfo info = StoryData.Current;
        neonRain = info.weather == Weather.NeonRain;
        rainDay = info.isTutorial ? 5 : day;
        cam = Camera.main;

        if (TownMap.Data != null)
        {
            BuildTown(TownMap.Data);
            BuildWeather();
            return;
        }

        float left = StreetLayout.Left - 8f, right = StreetLayout.Right + 8f;
        float cx = (left + right) / 2f, len = right - left;
        float curb = StreetLayout.CurbY;

        // ground textures (the markings at sorting -4 stay on top)
        grass = Tiled("tile_grass", new Vector2(cx, 0f), new Vector2(len, 40f), -10);
        Tiled("tile_asphalt", new Vector2(cx, 0f), new Vector2(len, curb * 2f), -5);
        Tiled("tile_sidewalk", new Vector2(cx, curb + 0.45f), new Vector2(len, 0.9f), -5);
        Tiled("tile_sidewalk", new Vector2(cx, -curb - 0.45f), new Vector2(len, 0.9f), -5);

        BuildProps();
        BuildNeon();
        BuildWeather();
    }

    void BuildProps()
    {
        // north side, in the gaps between Corner Slice (0) and the houses (14, 34, 55, 77)
        North("hydrant", 10.5f); North("bench", 26.8f); North("fence", 18.6f); North("fence", 29.6f);
        North("bush", 38.2f); North("busstop", 47.4f); North("flowers", 51.2f); North("trashcan", 58.6f);
        North("parked_car", 61.2f); North("hydrant", 67.6f); North("bush", 73f); North("fence", 81f);
        North("flowers", 83.6f); North("bench", 91.5f); North("bush", 99f);

        // south side, between the houses (22, 42, 63, 90)
        South("bench", 9.5f); South("flowers", 15f); South("trashcan", 27.4f); South("hydrant", 33f);
        South("bush", 36.5f); South("fence", 51f); South("bench", 55.5f); South("flowers", 69f);
        South("hydrant", 85f); South("bush", 96.5f);

        // street signs next to each crosswalk, and a few manholes in the road
        if (StreetLayout.Instance != null)
            foreach (float x in StreetLayout.Instance.crosswalks) North("streetsign", x + 1.7f);
        foreach (float x in new[] { 11f, 38f, 60f, 83f })
            Place("manhole", new Vector2(x, (x % 2 < 1 ? 0.8f : -0.8f)), -4);
    }

    // ---------- the whole town (round 4) ----------
    void BuildTown(TownData town)
    {
        Rect b = town.Bounds;
        grass = Tiled("tile_grass", b.center, b.size + new Vector2(30f, 30f), -10);

        foreach (TownProp p in town.props)
        {
            SpriteRenderer sr = Place(p.name, Vector2.zero, 2);
            if (sr == null) continue;
            float half = sr.sprite.bounds.extents.y;
            sr.transform.position = new Vector3(p.x, p.north ? p.y + half : p.y - half, 0f);
            sr.gameObject.AddComponent<YSort>();
        }
        foreach (TownPoint m in town.manholes) Place("manhole", m.V, -4);

        // neon: Monday none, then more spots each day (on the shops downtown first, then the lampposts)
        string[] kinds = { "neon_open", "neon_wave", "neon_heart", "neon_slice" };
        int count = day <= 1 ? 0 : day == 2 ? 3 : day == 3 ? 6 : day == 4 ? 10 : town.neon.Length;
        for (int i = 0; i < count && i < town.neon.Length; i++)
        {
            string kind = kinds[i % kinds.Length];
            SpriteRenderer glow = Place(kind + "_glow", town.neon[i].V, 4);
            SpriteRenderer sign = Place(kind, town.neon[i].V, 5);
            if (glow != null) neonGlows.Add(glow);
            if (sign != null) neonSigns.Add(sign);
        }

        if (day >= 3)
            foreach (TownLamp l in town.lamps)
            {
                SpriteRenderer g = Place("lamp_glow", new Vector2(l.x, l.y + 1.35f), 4);
                if (g != null) lampGlows.Add(g);
            }
    }

    // ---------- neon (grows as the town decays) ----------
    void BuildNeon()
    {
        // one sign per lamppost plus two on Corner Slice; Monday none, Friday all of them
        string[] kinds = { "neon_open", "neon_wave", "neon_heart", "neon_slice" };
        var spots = new List<Vector2> { new Vector2(-1.6f, 4.35f), new Vector2(1.7f, 4.35f) };
        foreach (float x in Lamps) spots.Add(new Vector2(x + 0.55f, NorthBase + 1.35f));
        int count = day <= 1 ? 0 : day == 2 ? 2 : day == 3 ? 4 : day == 4 ? 6 : spots.Count;

        for (int i = 0; i < count; i++)
        {
            string kind = kinds[i % kinds.Length];
            SpriteRenderer glow = Place(kind + "_glow", spots[i], 4);
            SpriteRenderer sign = Place(kind, spots[i], 5);
            if (glow != null) neonGlows.Add(glow);
            if (sign != null) neonSigns.Add(sign);
        }

        // lamppost glow on the darker days
        if (day >= 3)
            foreach (float x in Lamps)
            {
                SpriteRenderer g = Place("lamp_glow", new Vector2(x, NorthBase + 1.35f), 4);
                if (g != null) lampGlows.Add(g);
            }
    }

    // ---------- weather ----------
    void BuildWeather()
    {
        Rect area = TownMap.Data != null ? TownMap.Data.Bounds : Rect.MinMaxRect(-10f, -6f, 100f, 6f);
        int cloudCount = (4 + day) * (TownMap.Data != null ? 3 : 1);
        if (day >= 2)   // cloud shadows drifting over the street
            for (int i = 0; i < cloudCount; i++)
            {
                SpriteRenderer c = Place("cloud_shadow", new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax)), 30);
                if (c == null) break;
                c.color = new Color(0f, 0f, 0f, 0.06f + 0.025f * day);
                c.transform.localScale = Vector3.one * Random.Range(3f, 5f);
                clouds.Add(c.transform);
            }

        int rain = rainDay == 3 ? 70 : rainDay == 4 ? 150 : rainDay >= 5 ? 230 : 0;
        for (int i = 0; i < rain; i++)
        {
            SpriteRenderer d = Place("raindrop", Vector2.zero, 40);
            if (d == null) break;
            d.color = new Color(1f, 1f, 1f, Random.Range(0.35f, 0.8f));
            drops.Add(d.transform);
            dropRenderers.Add(d);
            dropAlpha.Add(d.color.a);
            Respawn(d.transform, true);
        }
        for (int i = 0; i < (rain > 0 ? 24 : 0); i++)
        {
            SpriteRenderer s = Place("splash", Vector2.zero, 6);
            if (s == null) break;
            s.enabled = false;
            splashes.Add(s);
            splashTimers.Add(0f);
        }

        if (day >= 5)   // lightning: a white flash over the whole view
        {
            GameObject f = new GameObject("Lightning");
            f.transform.SetParent(transform);
            flash = f.AddComponent<SpriteRenderer>();
            flash.sprite = BellrumArt.White;
            flash.sortingOrder = 60;
            flash.color = new Color(1f, 1f, 1f, 0f);
            nextFlash = Time.time + Random.Range(5f, 10f);
        }
    }

    // ---------- every frame ----------
    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        // grass follows the day's grass color (ShiftManager sets the camera background)
        if (grass != null) grass.color = cam.backgroundColor * 1.12f;

        float t = Time.time;

        // neon buzz: a slow pulse, and now and then a sign cuts out for a moment
        for (int i = 0; i < neonSigns.Count; i++)
        {
            float n = Mathf.PerlinNoise(t * 3f, i * 7.3f);
            bool off = n < 0.18f;
            float a = off ? 0.25f : 1f;
            neonSigns[i].color = new Color(1f, 1f, 1f, a);
            if (i < neonGlows.Count) neonGlows[i].color = new Color(1f, 1f, 1f, off ? 0.1f : 0.65f + 0.35f * Mathf.Sin(t * 2f + i));
        }
        for (int i = 0; i < lampGlows.Count; i++)
            lampGlows[i].color = new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(t * 1.3f + i));

        // clouds drift right and wrap around the street
        foreach (Transform c in clouds)
        {
            c.position += Vector3.right * (0.4f + 0.1f * day) * Time.deltaTime;
            if (TownMap.Data != null)
            {
                Rect a = TownMap.Data.Bounds;
                if (c.position.x > a.xMax + 6f) c.position = new Vector3(a.xMin - 6f, Random.Range(a.yMin, a.yMax), 0f);
            }
            else if (c.position.x > StreetLayout.Right + 12f) c.position = new Vector3(StreetLayout.Left - 12f, Random.Range(-6f, 6f), 0f);
        }

        // rain falls in the camera view; a few drops make a splash where they land
        Vector3 cp = cam.transform.position;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        float speed = 14f + 3f * rainDay, wind = 1.5f + rainDay * 0.6f;
        for (int k = 0; k < drops.Count; k++)
        {
            Transform d = drops[k];
            d.position += new Vector3(-wind, -speed, 0f) * Time.deltaTime;
            if (neonRain) dropRenderers[k].color = NeonColor((d.position.x - cp.x) / (halfW * 2f) + k * 0.0007f, dropAlpha[k]);
            if (d.position.y < cp.y - halfH - 1f || d.position.x < cp.x - halfW - 2f)
            {
                if (Random.value < 0.15f)
                    Splash(new Vector2(d.position.x, TownMap.Data != null ? Random.Range(cp.y - halfH, cp.y + halfH) : Random.Range(-2.4f, 2.4f)));
                Respawn(d, false);
            }
        }
        for (int i = 0; i < splashes.Count; i++)
        {
            if (!splashes[i].enabled) continue;
            splashTimers[i] -= Time.deltaTime;
            if (splashTimers[i] <= 0f) splashes[i].enabled = false;
        }

        // lightning (Friday): a double flash every few seconds
        if (flash != null)
        {
            flash.transform.position = new Vector3(cp.x, cp.y, 0f);
            flash.transform.localScale = new Vector3(halfW * 2f + 2f, halfH * 2f + 2f, 1f);
            if (t >= nextFlash) { flashTime = t; nextFlash = t + Random.Range(7f, 14f); }
            float since = t - flashTime;
            float a = flashTime < 0f ? 0f : since < 0.08f ? 0.55f : since < 0.16f ? 0f : since < 0.24f ? 0.4f : Mathf.Max(0f, 0.4f - (since - 0.24f) * 1.5f);
            flash.color = new Color(1f, 1f, 1f, a);
        }
    }

    void Respawn(Transform d, bool anywhere)
    {
        if (cam == null) return;
        Vector3 cp = cam.transform.position;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        float y = anywhere ? Random.Range(cp.y - halfH, cp.y + halfH) : cp.y + halfH + Random.Range(0f, 3f);
        d.position = new Vector3(Random.Range(cp.x - halfW, cp.x + halfW + 6f), y, 0f);
    }

    void Splash(Vector2 p)
    {
        for (int i = 0; i < splashes.Count; i++)
        {
            if (splashes[i].enabled) continue;
            splashes[i].transform.position = p;
            splashes[i].enabled = true;
            if (neonRain) splashes[i].color = NeonColor(0.5f, 0.8f);
            splashTimers[i] = 0.15f;
            return;
        }
    }

    // slow neon drift between green and pink (skips red / orange / yellow), never flashing RGB
    Color NeonColor(float across, float alpha)
    {
        float t = Mathf.PingPong(Time.time * hueSpeed + across * hueSpread, 1f);
        Color c = Color.HSVToRGB(Mathf.Lerp(0.33f, 0.92f, t), neonSaturation, 1f);
        c.a = alpha;
        return c;
    }

    // ---------- helpers ----------
    static readonly System.Collections.Generic.Dictionary<string, Sprite> cache = new System.Collections.Generic.Dictionary<string, Sprite>();

    static Sprite Load(string name)
    {
        if (cache.TryGetValue(name, out Sprite cached) && cached != null) return cached;
        Sprite s = Resources.Load<Sprite>(Folder + name);
        if (s == null)
        {
            // backup: if Unity imported the png as a plain texture, build the sprite ourselves
            // (16 px per unit, crisp pixels, full rect so Tiled ground still works)
            Texture2D tex = Resources.Load<Texture2D>(Folder + name);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                if (name.StartsWith("tile_")) tex.wrapMode = TextureWrapMode.Repeat;
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
                s.name = name;
            }
        }
        if (s == null) Debug.LogWarning("StreetDressing: missing Resources/" + Folder + name);
        else cache[name] = s;
        return s;
    }

    SpriteRenderer Place(string name, Vector2 pos, int order)
    {
        Sprite s = Load(name);
        if (s == null) return null;
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform);
        go.transform.position = pos;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = order;
        return sr;
    }

    // stands on the north sidewalk edge (bottom of the sprite at NorthBase)
    void North(string name, float x)
    {
        SpriteRenderer sr = Place(name, Vector2.zero, 2);
        if (sr == null) return;
        sr.transform.position = new Vector3(x, NorthBase + sr.sprite.bounds.extents.y, 0f);
    }

    // stands just below the south sidewalk
    void South(string name, float x)
    {
        SpriteRenderer sr = Place(name, Vector2.zero, 2);
        if (sr == null) return;
        sr.transform.position = new Vector3(x, SouthBase - sr.sprite.bounds.extents.y, 0f);
    }

    SpriteRenderer Tiled(string name, Vector2 center, Vector2 size, int order)
    {
        SpriteRenderer sr = Place(name, center, order);
        if (sr == null) return null;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = size;
        return sr;
    }
}
