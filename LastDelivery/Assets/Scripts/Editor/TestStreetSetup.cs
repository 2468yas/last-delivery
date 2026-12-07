using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// menu: Tools > Last Delivery > Old > Build Single Street
// (Round 4: the game now uses the whole town, built by TownSetup: Tools > Last Delivery > Build Bellrum Town.
//  This older builder is kept for reference; it overwrites the same scene.)
// Builds Assets/Scenes/TestStreet.unity: a long street with houses on BOTH sides (so you
// have to cross the road), crosswalks, Corner Slice, mailboxes for the south-side houses,
// Willow Pond, the player (from Assets/Prefabs/Player.prefab), the StreetLayout and the ShiftManager.
// Also creates the enemy stats assets in Assets/Resources/Enemies if they're missing.
// Run it once, then commit the scene. Re-running replaces hand edits to the scene.
public static class TestStreetSetup
{
    const string ScenePath = "Assets/Scenes/TestStreet.unity";
    const string ArtFolder = "Assets/Art/Bellrum";
    const string SquarePath = "Assets/Art/Placeholder/square.png";
    const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";

    const float StreetLeft = -8f;
    const float StreetRight = 100f;
    const float StreetCenterX = (StreetLeft + StreetRight) / 2f;
    const float StreetLength = StreetRight - StreetLeft + 4f;
    const float BuildingBottom = 2.55f;   // north houses: where the front meets the sidewalk
    const float DoorY = 2.7f;             // north houses: where the player stands to deliver
    const float SouthRoofTop = -3.2f;     // south houses: top of the roof, just past the sidewalk
    const float SouthDoorY = -1.7f;       // south houses: delivery spot (at the mailbox)
    static readonly float[] Crosswalks = { 4f, 29f, 49f, 70f, 95f };

    struct HouseInfo
    {
        public string id, address, resident;
        public float x;
        public bool south;   // true = below the road (we see its back; deliver at the mailbox)
        public HouseInfo(string id, string address, string resident, float x, bool south)
        {
            this.id = id; this.address = address; this.resident = resident; this.x = x; this.south = south;
        }
    }

    // spread out and alternating sides, so most trips cross the road
    static readonly HouseInfo[] Houses =
    {
        new HouseInfo("nate_1_elm",      "1 Elm St",     "Nate",        14f, false),
        new HouseInfo("dana_7_elm",      "7 Elm St",     "Dana",        22f, true),
        new HouseInfo("june_14_elm",     "14 Elm St",    "June",        34f, false),
        new HouseInfo("theo_5_willow",   "5 Willow Ln",  "Theo",        42f, true),
        new HouseInfo("parks_22_elm",    "22 Elm St",    "The Parks",   55f, false),
        new HouseInfo("rourke_3_river",  "3 Riverside",  "Mr. Rourke",  63f, true),
        new HouseInfo("kessler_9_river", "9 Riverside",  "Mr. Kessler", 77f, false),
        new HouseInfo("home_12_mill",    "12 Mill Rd",   "???",         90f, true),
    };

    [MenuItem("Tools/Last Delivery/Old/Build Single Street")]
    public static void Build()
    {
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Rebuild the street?",
                "This replaces Assets/Scenes/TestStreet.unity (any hand edits to it are lost).", "Rebuild", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        ConfigurePixelArt();
        Sprite square = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
        if (square == null) { Debug.LogError("Missing " + SquarePath + " (pull Yasin's commit)."); return; }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // ground
        Block("Road", square, new Vector2(StreetCenterX, 0f), new Vector2(StreetLength, 3.2f), new Color(0.45f, 0.45f, 0.48f), -6);
        Block("Sidewalk North", square, new Vector2(StreetCenterX, 2.05f), new Vector2(StreetLength, 0.9f), new Color(0.82f, 0.82f, 0.82f), -5);
        Block("Sidewalk South", square, new Vector2(StreetCenterX, -2.05f), new Vector2(StreetLength, 0.9f), new Color(0.82f, 0.82f, 0.82f), -5);
        Block("Curb North", square, new Vector2(StreetCenterX, 1.6f), new Vector2(StreetLength, 0.12f), new Color(0.6f, 0.6f, 0.62f), -4);
        Block("Curb South", square, new Vector2(StreetCenterX, -1.6f), new Vector2(StreetLength, 0.12f), new Color(0.6f, 0.6f, 0.62f), -4);
        GameObject dashes = new GameObject("Lane Dashes");
        for (float x = StreetLeft; x <= StreetRight; x += 3f)
        {
            if (OnCrosswalk(x)) continue;
            Block("Dash", square, new Vector2(x, 0f), new Vector2(1.2f, 0.12f), new Color(0.95f, 0.9f, 0.6f), -4).transform.SetParent(dashes.transform);
        }

        // crosswalks: white stripes across the road, no curb bump here (see CurbJolt)
        GameObject crosswalkParent = new GameObject("Crosswalks");
        foreach (float cx in Crosswalks)
            for (float y = -1.35f; y <= 1.36f; y += 0.45f)
                Block("Stripe", square, new Vector2(cx, y), new Vector2(2.2f, 0.25f), new Color(0.95f, 0.95f, 0.95f), -4).transform.SetParent(crosswalkParent.transform);

        // invisible walls: the player stays on the road and sidewalks
        GameObject walls = new GameObject("Walls");
        Wall(walls, "North", new Vector2(StreetCenterX, BuildingBottom + 0.5f), new Vector2(StreetLength, 1f));
        Wall(walls, "South", new Vector2(StreetCenterX, -BuildingBottom - 0.5f), new Vector2(StreetLength, 1f));
        Wall(walls, "West", new Vector2(StreetLeft - 0.5f, 0f), new Vector2(1f, 10f));
        Wall(walls, "East", new Vector2(StreetRight + 0.5f, 0f), new Vector2(1f, 10f));

        // street shape for the hazards, enemies, curbs and camera
        StreetLayout layout = new GameObject("Street Layout").AddComponent<StreetLayout>();
        layout.left = StreetLeft;
        layout.right = StreetRight;
        layout.crosswalks = (float[])Crosswalks.Clone();

        // Corner Slice
        Sprite shopSprite = Art("corner_slice");
        GameObject shop = Building("Corner Slice", shopSprite, 0f);
        CornerSlice cs = shop.AddComponent<CornerSlice>();
        cs.doorOffset = new Vector2(0f, DoorY - shop.transform.position.y);

        // houses
        GameObject houseParent = new GameObject("Houses");
        Sprite mailbox = Art("mailbox");
        foreach (HouseInfo info in Houses)
        {
            // south-side houses show their back (we look at the town from the south)
            string suffix = info.south ? "_back" : "";
            Sprite normal = Art("house_" + info.id + "_normal" + suffix);
            GameObject house = info.south ? SouthBuilding(info.address, normal, info.x) : Building(info.address, normal, info.x);
            house.transform.SetParent(houseParent.transform);

            HouseVisual hv = house.AddComponent<HouseVisual>();
            hv.houseId = info.id;
            hv.displayName = info.address;
            hv.residentName = info.resident;
            hv.labelBelow = info.south;
            hv.normalSprite = normal;
            hv.vividSprite = Art("house_" + info.id + "_vivid" + suffix);
            hv.fadedSprite = Art("house_" + info.id + "_faded" + suffix);
            hv.doorOffset = new Vector2(0f, (info.south ? SouthDoorY : DoorY) - house.transform.position.y);

            // the mailbox at the curb is where you deliver to a south-side house
            if (info.south) Decor(house, "Mailbox", mailbox, new Vector2(info.x + 1.3f, SouthRoofTop + 0.35f), 2);
        }

        // decoration
        GameObject decor = new GameObject("Decor");
        Sprite tree = Art("tree"), lamp = Art("lamppost"), pond = Art("pond");
        // trees in the gaps on the south side (away from houses), and around Willow Pond
        for (float x = StreetLeft + 1f; x < StreetRight; x += 4.5f)
        {
            bool nearHouse = false;
            foreach (HouseInfo h in Houses) if (h.south && Mathf.Abs(h.x - x) < 4f) nearHouse = true;
            if (nearHouse || (x > 72f && x < 84f)) continue;
            Decor(decor, "Tree", tree, new Vector2(x + Mathf.Sin(x) * 0.8f, -4.4f + Mathf.Cos(x * 1.7f) * 0.3f), 0);
        }
        Decor(decor, "Willow Pond", pond, new Vector2(78f, -4.6f), -3);
        foreach (float x in new[] { 7f, 24f, 44f, 64f, 86f, 97f })
            Decor(decor, "Lamppost", lamp, new Vector2(x, BuildingBottom + 0.6f), 3);

        // player (prefab, so Yasin can add his balancing scripts without touching this scene)
        GameObject prefab = GetOrMakePlayerPrefab();
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.transform.position = new Vector3(0f, 0.6f, 0f);

        // camera
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;   // tall enough to see both rows of houses
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.42f, 0.66f, 0.31f);
            cam.transform.position = new Vector3(StreetLeft + 7.5f * 16f / 9f, 0f, -10f);
            CameraFollow follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.minX = StreetLeft;
            follow.maxX = StreetRight;
            follow.fixedY = 0f;
        }

        new GameObject("Shift Manager", typeof(ShiftManager));

        CreateEnemyStatsAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        Debug.Log("Bellrum street built. Open StartScreen and press Play. Commit TestStreet.unity, Assets/Art/Bellrum, Assets/Prefabs and Assets/Resources.");
    }

    // ---------------- helpers ----------------

    static GameObject Building(string name, Sprite sprite, float x)
    {
        float height = sprite != null ? sprite.bounds.size.y : 3.5f;
        GameObject go = new GameObject(name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        go.transform.position = new Vector3(x, BuildingBottom + height / 2f, 0f);
        go.AddComponent<BoxCollider2D>();
        return go;
    }

    // a house below the road: the top of its roof sits just past the south sidewalk
    static GameObject SouthBuilding(string name, Sprite sprite, float x)
    {
        float height = sprite != null ? sprite.bounds.size.y : 3.5f;
        GameObject go = new GameObject(name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 1;
        go.transform.position = new Vector3(x, SouthRoofTop - height / 2f, 0f);
        go.AddComponent<BoxCollider2D>();
        return go;
    }

    static bool OnCrosswalk(float x)
    {
        foreach (float c in Crosswalks) if (Mathf.Abs(x - c) < 1.4f) return true;
        return false;
    }

    // one EnemyStats asset per enemy type, so the numbers can be tuned in the Inspector
    [MenuItem("Tools/Last Delivery/Create Enemy Stats")]
    public static void CreateEnemyStatsAssets()
    {
        const string folder = "Assets/Resources/Enemies";
        Directory.CreateDirectory(folder);
        foreach (EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind)))
        {
            string path = folder + "/" + kind + ".asset";
            if (AssetDatabase.LoadAssetAtPath<EnemyStats>(path) != null) continue;   // keep tuned values
            AssetDatabase.CreateAsset(EnemyStats.CreateDefault(kind), path);
        }
        AssetDatabase.SaveAssets();
    }

    static GameObject Block(string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, int order)
    {
        GameObject go = new GameObject(name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        return go;
    }

    static void Decor(GameObject parent, string name, Sprite sprite, Vector2 pos, int order)
    {
        GameObject go = new GameObject(name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        go.transform.position = pos;
        go.transform.SetParent(parent.transform, true);   // keep the world position
    }

    static void Wall(GameObject parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject("Wall " + name);
        go.transform.position = pos;
        go.AddComponent<BoxCollider2D>().size = size;
        go.transform.SetParent(parent.transform);
    }

    internal static Sprite Art(string name)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/" + name + ".png");
        if (s == null) Debug.LogWarning("Missing sprite " + ArtFolder + "/" + name + ".png");
        return s;
    }

    internal static GameObject GetOrMakePlayerPrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (existing != null) return existing;   // never overwrite Yasin's changes to the prefab

        Directory.CreateDirectory(Path.GetDirectoryName(PlayerPrefabPath));
        GameObject go = new GameObject("Player");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Art("player");
        sr.sortingOrder = 5;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();   // feet only, for the top-down look
        col.size = new Vector2(0.7f, 0.45f);
        col.offset = new Vector2(0f, -0.75f);
        go.AddComponent<PlayerMovement>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PlayerPrefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // pixel art import settings from the art bible: 16 PPU, point filter, no compression
    internal static void ConfigurePixelArt()
    {
        if (!Directory.Exists(ArtFolder)) { Debug.LogError("Missing " + ArtFolder); return; }
        foreach (string file in Directory.GetFiles(ArtFolder, "*.png"))
        {
            string path = file.Replace("\\", "/");
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            bool changed = ti.textureType != TextureImporterType.Sprite || ti.spritePixelsPerUnit != 16f ||
                           ti.filterMode != FilterMode.Point || ti.textureCompression != TextureImporterCompression.Uncompressed ||
                           ti.spriteImportMode != SpriteImportMode.Single || ti.mipmapEnabled;
            if (!changed) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 16f;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }
        AssetDatabase.Refresh();
    }

    internal static void AddToBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (list.Exists(s => s.path == ScenePath)) return;
        list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
