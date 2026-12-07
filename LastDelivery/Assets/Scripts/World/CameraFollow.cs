using UnityEngine;

// Follows the player without showing past the edges of the map.
// Old single street: scrolls sideways only (fixedY). Round 4, the whole town: followY follows
// her up and down too, inside minY..maxY (TownSetup sets these from the town's bounds).
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float minX = -8f;      // left edge of the map
    public float maxX = 62f;      // right edge of the map
    public float fixedY = 1.2f;
    public float smooth = 6f;

    [Header("Whole town (round 4)")]
    public bool followY = false;
    public float minY = -50f;
    public float maxY = 50f;
    public float lookAhead = 0f;  // nudges the camera upward a little so she sees what's ahead

    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (target == null) return;
        float halfHeight = cam != null ? cam.orthographicSize : 7.5f;
        float halfWidth = cam != null ? halfHeight * cam.aspect : 10f;
        float x = ClampCentered(target.position.x, minX + halfWidth, maxX - halfWidth);
        float y = followY ? ClampCentered(target.position.y + lookAhead, minY + halfHeight, maxY - halfHeight) : fixedY;
        Vector3 goal = new Vector3(x, y, transform.position.z);
        transform.position = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-smooth * Time.deltaTime));
    }

    // clamp, but stay centred if the map is smaller than the view
    static float ClampCentered(float v, float lo, float hi)
    {
        return lo > hi ? (lo + hi) / 2f : Mathf.Clamp(v, lo, hi);
    }
}
