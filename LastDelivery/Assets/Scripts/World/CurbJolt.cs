using UnityEngine;

// Stepping up or down a curb jolts the pizza stack, unless she uses a crosswalk.
// Gives crossing the street a cost: take the safe crosswalk detour, or cut across and risk it.
// Round 4 (whole town): reads the ground from TownMap. Stepping between asphalt and a sidewalk,
// driveway or park lawn jolts; crosswalks, the hill road and the bridge are smooth.
// ShiftManager adds this to the player at the start of a shift.
public class CurbJolt : MonoBehaviour
{
    [Header("Jolt (tune here)")]
    public float jolt = 0.55f;              // shove at full carrying speed (was 0.4, testers ignored the crosswalks)
    public float minSpeed = 0.8f;           // slower than this: she steps carefully, no jolt

    PlayerMovement movement;
    StackBalance stack;
    int lastZone;                           // -1 south sidewalk, 0 road, +1 north sidewalk (old single street)
    int lastStep;                           // TownMap.StepKind: 1 road, 2 curbed walkway, 3 smooth

    void Start()
    {
        movement = GetComponent<PlayerMovement>();
        stack = GetComponent<StackBalance>();
        if (movement != null) lastZone = ZoneOf(movement.FeetPosition.y);
        if (movement != null && TownMap.Instance != null) lastStep = TownMap.StepKind(movement.FeetPosition);
    }

    void Update()
    {
        if (movement == null || !movement.enabled) return;

        Vector2 feet = movement.FeetPosition;
        if (TownMap.Instance != null)
        {
            int step = TownMap.StepKind(feet);
            if (step == 0 || step == lastStep) return;                       // solid ground: she bumped a wall, not a curb
            bool curb = (step == 1 && lastStep == 2) || (step == 2 && lastStep == 1);
            lastStep = step;
            if (!curb) return;                                               // crosswalk ramps, the hill road, the bridge
        }
        else
        {
            int zone = ZoneOf(feet.y);
            if (zone == lastZone) return;
            lastZone = zone;
            if (StreetLayout.OnCrosswalk(feet.x)) return;                   // smooth ramp, no bump
        }

        // crossed a curb
        if (!PizzaStack.HasPizza || PizzaStack.Crushed || stack == null) return;

        float speed = movement.Velocity.magnitude;
        if (speed < minSpeed) return;

        float strength = jolt * Upgrades.CurbJoltMultiplier * Mathf.Clamp01(speed / Mathf.Max(0.01f, movement.carryingSpeed));
        float dir = Mathf.Abs(movement.Velocity.x) > 0.3f ? -Mathf.Sign(movement.Velocity.x) : (Random.value < 0.5f ? -1f : 1f);
        stack.Push(dir * strength);
        movement.RumbleFor(0.3f, 0.2f, 0.12f);
        AudioManager.Play("curb", 0.7f);
        FloatingText.Spawn("bump!", feet + new Vector2(0f, 2.4f), new Color(1f, 0.9f, 0.6f));
    }

    static int ZoneOf(float y)
    {
        float curb = StreetLayout.CurbY;
        if (y > curb) return 1;
        if (y < -curb) return -1;
        return 0;
    }
}
