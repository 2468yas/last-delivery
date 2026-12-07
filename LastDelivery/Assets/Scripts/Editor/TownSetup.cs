using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// menu: Tools > Last Delivery > Build Bellrum Town   (round 4)
// Builds Assets/Scenes/TestStreet.unity as the whole town of Bellrum from the world atlas:
// Downtown around Corner Slice, Bell Hill's switchbacks, Willow Pond, the Pine Ave loop,
// Riverside Ln, Mill Rd and Mill Bridge (gated until Friday), with fog at the edges.
//
// The layout is data from tools/generate_town.py (Resources/Town/town.json + Resources/Art/Town).
// This script only places things: the baked ground, invisible walls from the walk grid, Corner Slice,
// the houses (HouseVisual), the other buildings, trees, lampposts, fog, the bridge gate, the player,
// the camera, TownMap and the ShiftManager. Same scene name as before, so nothing else changes.
// Re-run it after changing the layout. It replaces hand edits to the scene.
public static class TownSetup
{
    const string ScenePath = "Assets/Scenes/TestStreet.unity";
    const string TownArt = "Assets/Resources/Art/Town/";
    const string SquarePath = "Assets/Art/Placeholder/square.png";

    [MenuItem("Tools/Last Delivery/Build Bellrum Town")]
    public static void Build()
    {
        if (File.Exists(ScenePath) &&
            !EditorUtility.DisplayDialog("Build the town?",
                "This replaces Assets/Scenes/TestStreet.unity with the whole town of Bellrum (hand edits to the scene are lost).", "Build", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        AssetDatabase.Refresh();
        TownData town = LoadTown();
        if (town == null) { Debug.LogError("Missing Assets/Resources/Town/town.json (run tools/generate_town.py)."); return; }
        TestStreetSetup.ConfigurePixelArt();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Rect bounds = town.Bounds;

        // ground: a plain grass color underneath (Yasin's StreetDressing lays textured grass on top),
        // then the baked roads / hill / park / river in 1024 px chunks
        Sprite square = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
        if (square != null)
            Block("Grass (base)", square, bounds.center, bounds.size + new Vector2(40f, 40f), new Color(0.42f, 0.66f, 0.31f), -12);
        GameObject ground = new GameObject("Ground");
        float chunkUnits = town.chunkSize / (float)town.pixelsPerUnit;
        for (int c = 0; c < town.chunkCols; c++)
            for (int r = 0; r < town.chunkRows; r++)
            {
                Sprite s = TownSprite("ground_" + c + "_" + r);
                if (s == null) continue;
                Vector2 center = new Vector2(town.xMin + (c + 0.5f) * chunkUnits, town.yMax - (r + 0.5f) * chunkUnits);
                Place(ground, "Ground " + c + "," + r, s, center, -6);
            }

        // invisible walls: every solid cell of the walk grid, merged into rectangles
        BuildWalls(town);

        // town map (queries, terrain, the bridge gate)
        TownMap map = new GameObject("Town").AddComponent<TownMap>();
        GameObject gate = new GameObject("Mill Bridge Gate");
        gate.transform.SetParent(map.transform, false);
        gate.transform.position = town.gate.V;
        SpriteRenderer gateSr = gate.AddComponent<SpriteRenderer>();
        gateSr.sprite = TownSprite("gate");
        gateSr.sortingOrder = 3;
        gate.AddComponent<BoxCollider2D>().size = new Vector2(1.2f, 4.6f);
        map.gate = gate;

        // Corner Slice
        Sprite shopSprite = TestStreetSetup.Art("corner_slice");
        GameObject shop = BottomAligned(null, "Corner Slice", shopSprite, new Vector2(town.shop.x, town.shop.bottom), 1);
        shop.AddComponent<CornerSlice>().doorOffset = town.shop.door.V - (Vector2)shop.transform.position;

        // houses
        GameObject houseParent = new GameObject("Houses");
        Sprite mailbox = TestStreetSetup.Art("mailbox");
        foreach (TownHouse h in town.houses)
        {
            string suffix = h.back ? "_back" : "";
            Sprite normal = TestStreetSetup.Art("house_" + h.id + "_normal" + suffix);
            GameObject house = BottomAligned(houseParent, h.address, normal, new Vector2(h.x, h.bottom), 1);
            HouseVisual hv = house.AddComponent<HouseVisual>();
            hv.houseId = h.id;
            hv.displayName = h.address;
            hv.residentName = h.resident;
            hv.labelBelow = h.back;
            hv.normalSprite = normal;
            hv.vividSprite = TestStreetSetup.Art("house_" + h.id + "_vivid" + suffix);
            hv.fadedSprite = TestStreetSetup.Art("house_" + h.id + "_faded" + suffix);
            hv.doorOffset = h.door.V - (Vector2)house.transform.position;
            if (h.back && mailbox != null) Place(houseParent, "Mailbox", mailbox, h.mailbox.V, 2);
        }

        // the rest of downtown
        GameObject buildings = new GameObject("Buildings");
        foreach (TownBuilding b in town.buildings)
            BottomAligned(buildings, b.label, TownSprite(b.sprite), new Vector2(b.x, b.bottom), 1);
        GameObject unknown = BottomAligned(buildings, "The last address", TownSprite("unknown_house"), town.unknownHouse.V, 1);
        unknown.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0.75f);

        // trees and lampposts (drawn in front of her when she walks behind them)
        GameObject decor = new GameObject("Decor");
        Sprite tree = TestStreetSetup.Art("tree"), lamp = TestStreetSetup.Art("lamppost");
        foreach (TownPoint t in town.trees)
            BottomAligned(decor, "Tree", tree, t.V, 4).AddComponent<YSort>();
        foreach (TownLamp l in town.lamps)
            BottomAligned(decor, "Lamppost", lamp, new Vector2(l.x, l.y), 4).AddComponent<YSort>();

        // fog: the edges of her memory
        GameObject fog = new GameObject("Fog");
        Sprite fogSprite = TownSprite("fog");
        foreach (TownFog f in town.fog)
        {
            GameObject g = Place(fog, "Fog", fogSprite, new Vector2(f.x, f.y), 40);
            if (g == null) continue;
            g.transform.localScale = Vector3.one * f.scale;
            g.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 0.9f);
        }

        // player
        GameObject prefab = TestStreetSetup.GetOrMakePlayerPrefab();
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.transform.position = town.spawn.V;

        // camera: follows her around the whole town
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.42f, 0.66f, 0.31f);
            cam.transform.position = new Vector3(town.spawn.x, town.spawn.y, -10f);
            CameraFollow follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.followY = true;
            follow.minX = town.xMin; follow.maxX = town.xMax;
            follow.minY = town.yMin; follow.maxY = town.yMax;
            follow.lookAhead = 0.6f;
        }

        new GameObject("Shift Manager", typeof(ShiftManager));

        TestStreetSetup.CreateEnemyStatsAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        TestStreetSetup.AddToBuildSettings();
        Debug.Log("Bellrum town built (" + town.houses.Length + " houses, " + town.trees.Length + " trees). Open StartScreen and press Play.");
    }

    // ---------------- helpers ----------------

    static TownData LoadTown()
    {
        TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Town/town.json");
        return json != null ? JsonUtility.FromJson<TownData>(json.text) : null;
    }

    static Sprite TownSprite(string name)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(TownArt + name + ".png");
        if (s == null) Debug.LogWarning("Missing sprite " + TownArt + name + ".png (run tools/generate_town.py, then let Unity import it)");
        return s;
    }

    // solid cells ('.' and water) become BoxCollider2Ds, merged into as few rectangles as possible.
    // The bridge gate ('g') has its own collider, so TownMap can open it on Friday.
    static void BuildWalls(TownData town)
    {
        GameObject walls = new GameObject("Town Walls");
        var open = new Dictionary<(int, int), int>();     // run (start col, end col) -> first row
        int boxes = 0;
        for (int r = 0; r <= town.height; r++)
        {
            var runs = new HashSet<(int, int)>();
            if (r < town.height)
            {
                string row = town.walk[r];
                int c = 0;
                while (c < town.width)
                {
                    if (!Solid(row[c])) { c++; continue; }
                    int start = c;
                    while (c < town.width && Solid(row[c])) c++;
                    runs.Add((start, c));
                }
            }
            var finished = new List<(int, int)>();
            foreach (var kv in open) if (!runs.Contains(kv.Key)) finished.Add(kv.Key);
            foreach (var run in finished)
            {
                int firstRow = open[run];
                float x0 = town.xMin + run.Item1 * town.cell, x1 = town.xMin + run.Item2 * town.cell;
                float y0 = town.yMin + firstRow * town.cell, y1 = town.yMin + r * town.cell;
                BoxCollider2D box = walls.AddComponent<BoxCollider2D>();
                box.offset = new Vector2((x0 + x1) / 2f, (y0 + y1) / 2f);
                box.size = new Vector2(x1 - x0, y1 - y0);
                open.Remove(run);
                boxes++;
            }
            foreach (var run in runs) if (!open.ContainsKey(run)) open[run] = r;
        }

        // and a frame around the whole map
        Rect b = town.Bounds;
        AddBox(walls, new Vector2(b.center.x, b.yMax + 1f), new Vector2(b.width + 4f, 2f));
        AddBox(walls, new Vector2(b.center.x, b.yMin - 1f), new Vector2(b.width + 4f, 2f));
        AddBox(walls, new Vector2(b.xMin - 1f, b.center.y), new Vector2(2f, b.height + 4f));
        AddBox(walls, new Vector2(b.xMax + 1f, b.center.y), new Vector2(2f, b.height + 4f));
        Debug.Log("Town walls: " + boxes + " boxes");
    }

    static bool Solid(char c) => c == '.' || c == 'w';

    static void AddBox(GameObject go, Vector2 center, Vector2 size)
    {
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.offset = center;
        box.size = size;
    }

    static GameObject Place(GameObject parent, string name, Sprite sprite, Vector2 pos, int order)
    {
        if (sprite == null) return null;
        GameObject go = new GameObject(name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        go.transform.position = pos;
        if (parent != null) go.transform.SetParent(parent.transform, true);
        return go;
    }

    // a sprite standing on `bottom` (its lowest pixel row there)
    static GameObject BottomAligned(GameObject parent, string name, Sprite sprite, Vector2 bottom, int order)
    {
        GameObject go = new GameObject(name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        float half = sprite != null ? sprite.bounds.extents.y - sprite.bounds.center.y : 1.75f;
        go.transform.position = new Vector3(bottom.x, bottom.y + half, 0f);
        if (parent != null) go.transform.SetParent(parent.transform, true);
        return go;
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
}
