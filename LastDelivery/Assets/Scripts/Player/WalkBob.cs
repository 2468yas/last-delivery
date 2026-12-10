using UnityEngine;

// A small walking animation (playtesters asked for one): her sprite bobs and tilts a little
// with each step. The player's own SpriteRenderer stays where it is for the physics and the
// stack; this draws a copy on a child that bobs, so nothing else has to change.
// ShiftManager adds it to the player at the start of a shift.
public class WalkBob : MonoBehaviour
{
    public float stepsPerSecond = 4.5f;
    public float bobHeight = 0.07f;
    public float tilt = 4f;

    SpriteRenderer source, body;
    PlayerMovement movement;
    float phase;

    void Start()
    {
        source = GetComponent<SpriteRenderer>();
        movement = GetComponent<PlayerMovement>();
        if (source == null) { enabled = false; return; }
        GameObject child = new GameObject("Body (walk bob)");
        child.transform.SetParent(transform, false);
        body = child.AddComponent<SpriteRenderer>();
        source.enabled = false;
    }

    void LateUpdate()
    {
        if (body == null) return;
        // copy whatever the movement / hurt code set on the real sprite this frame
        body.sprite = source.sprite;
        body.flipX = source.flipX;
        body.color = source.color;
        body.sortingLayerID = source.sortingLayerID;
        body.sortingOrder = source.sortingOrder;

        float speed = movement != null && movement.enabled ? movement.Velocity.magnitude : 0f;
        float amount = Mathf.Clamp01(speed / 4f);
        if (amount > 0.05f) phase += Time.deltaTime * stepsPerSecond * Mathf.PI * Mathf.Lerp(0.6f, 1f, amount);
        else phase = Mathf.MoveTowards(phase, Mathf.Round(phase / Mathf.PI) * Mathf.PI, Time.deltaTime * 6f);

        float bob = Mathf.Abs(Mathf.Sin(phase)) * bobHeight * amount;
        body.transform.localPosition = new Vector3(0f, bob, 0f);
        body.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * tilt * amount);
    }

    void OnDisable()
    {
        if (source != null) source.enabled = true;
        if (body != null) body.enabled = false;
    }

    void OnEnable()
    {
        if (body != null) { body.enabled = true; if (source != null) source.enabled = false; }
    }
}
