using UnityEngine;

// The shape of Bellrum street, in one place, for everything that needs it:
// Yasin's HazardSpawner (where cars start and stop), the enemies (where they can walk),
// CurbJolt (where the curbs and crosswalks are) and the camera.
// TestStreetSetup puts one in the scene. If it's missing, the defaults below are used.
// Round 4: the street became a whole town (TownMap). When the town is loaded, the helpers below
// answer for the town instead, so enemies and pick-ups keep working without changes.
public class StreetLayout : MonoBehaviour
{
    public static StreetLayout Instance { get; private set; }

    [Header("Street ends (x)")]
    public float left = -8f;
    public float right = 100f;

    [Header("Rows (y)")]
    public float curbY = 1.6f;             // road edge; the road runs from -curbY to +curbY
    public float sidewalkWidth = 0.9f;
    public float walkLimitY = 2.4f;         // enemies stay between -walkLimitY and +walkLimitY

    [Header("Crosswalks: x positions, and how wide each one is")]
    public float[] crosswalks = { 4f, 29f, 49f, 70f, 95f };
    public float crosswalkHalfWidth = 1.2f;

    void OnEnable() { Instance = this; }
    void OnDisable() { if (Instance == this) Instance = null; }

    // static helpers that work even without a StreetLayout in the scene
    public static float Left => TownMap.Data != null ? TownMap.Data.xMin : Instance != null ? Instance.left : -8f;
    public static float Right => TownMap.Data != null ? TownMap.Data.xMax : Instance != null ? Instance.right : 62f;
    public static float CurbY => Instance != null ? Instance.curbY : 1.6f;
    public static float WalkLimitY => Instance != null ? Instance.walkLimitY : 2.4f;

    public static bool OnCrosswalk(float x)
    {
        if (Instance == null) return false;
        foreach (float c in Instance.crosswalks)
            if (Mathf.Abs(x - c) <= Instance.crosswalkHalfWidth) return true;
        return false;
    }

    // keeps a point on the street (road + sidewalks)
    public static Vector2 ClampToStreet(Vector2 p)
    {
        if (TownMap.Data != null) return TownMap.ClampToWalkable(p);
        return new Vector2(Mathf.Clamp(p.x, Left + 0.5f, Right - 0.5f), Mathf.Clamp(p.y, -WalkLimitY, WalkLimitY));
    }
}
