using System;
using UnityEngine;

// The Bellrum town layout, as written by tools/generate_town.py into Resources/Town/town.json.
// Plain data (no logic): TownMap reads it at runtime, TownSetup reads it in the editor.
//
// walk grid characters (one per 0.5 x 0.5 cell, row 0 = bottom of the map):
//   .  solid (lawns, buildings, trees)    r  road            c  crosswalk     s  sidewalk
//   d  driveway                            p  park lawn       h  Bell Hill road
//   b  Mill Bridge                         g  bridge gate     f  path past the bridge
//   w  water
// zone grid characters: see areaCodes / areaNames (D downtown, P Willow Pond, E W N T Bell Hill,
// R Riverside Ln, M Mill Rd, B Mill Bridge, L Pine Ave, F past the bridge)
[Serializable]
public class TownData
{
    public float xMin, yMin, xMax, yMax, cell;
    public int width, height;
    public string[] walk;
    public string[] zone;
    public string areaCodes;
    public string[] areaNames;

    public int chunkSize, chunkCols, chunkRows, pixelsPerUnit;
    public TownShop shop;
    public TownPoint spawn;
    public TownHouse[] houses;
    public TownBuilding[] buildings;
    public TownPoint[] trees;
    public TownLamp[] lamps;
    public TownProp[] props;
    public TownPoint[] manholes;
    public TownPoint[] neon;
    public TownFog[] fog;
    public TownCarRoad[] carRoads;
    public TownPoint gate;
    public TownPoint bridgeApproach;
    public TownPoint unknownHouse;
    public TownPoint tutorialShade;
    public TownPoint pond;

    static TownData cached;

    // loads Resources/Town/town.json once (null if it's missing)
    public static TownData Load()
    {
        if (cached != null) return cached;
        TextAsset json = Resources.Load<TextAsset>("Town/town");
        if (json == null)
        {
            Debug.LogWarning("TownData: Resources/Town/town.json is missing (run tools/generate_town.py)");
            return null;
        }
        cached = JsonUtility.FromJson<TownData>(json.text);
        return cached;
    }

    public Rect Bounds => Rect.MinMaxRect(xMin, yMin, xMax, yMax);
}

[Serializable] public class TownPoint { public float x, y; public Vector2 V => new Vector2(x, y); }
[Serializable] public class TownShop { public float x, bottom; public TownPoint door; }
[Serializable] public class TownHouse { public string id, address, resident, area; public bool back; public float x, bottom, top; public TownPoint door, mailbox; }
[Serializable] public class TownBuilding { public string sprite, label; public float x, bottom; public bool back; }
[Serializable] public class TownLamp { public float x, y; public bool north; }
[Serializable] public class TownProp { public string name; public float x, y; public bool north; }
[Serializable] public class TownFog { public float x, y, scale; }
[Serializable] public class TownCarRoad { public string name; public float y, xMin, xMax; }
