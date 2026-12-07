using System;
using UnityEngine;

// What the ground does to the pizza stack (round 4, the whole town of Bellrum):
//   Willow Pond   calm: less wobble, a lean runs away slower
//   Bell Hill     the stack leans downhill on each switchback leg, wobbles more, and a sharp
//                 turn on the hill jolts it ("steep!")
//   everywhere    normal
// The numbers live on TownMap (Inspector). This only passes them to Yasin's StackBalance each frame.
// It also tells the HUD when she walks into a new area (AreaEntered).
// ShiftManager adds this to the player at the start of a shift.
public class TerrainEffects : MonoBehaviour
{
    public static event Action<string> AreaEntered;

    PlayerMovement movement;
    StackBalance stack;
    Vector2 smoothedHeading;
    float turnCooldown;
    string lastArea = "";

    void Start()
    {
        movement = GetComponent<PlayerMovement>();
        stack = GetComponent<StackBalance>();
    }

    void OnDisable()
    {
        if (stack != null) { stack.terrainWobble = 1f; stack.terrainFall = 1f; stack.terrainLean = 0f; }
    }

    void Update()
    {
        TownMap town = TownMap.Instance;
        if (town == null || movement == null || stack == null) return;

        Vector2 feet = movement.FeetPosition;
        town.GetTerrain(feet, out float wobble, out float fall, out float lean);
        float speed = movement.Velocity.magnitude;
        stack.terrainWobble = wobble;
        stack.terrainFall = fall;
        stack.terrainLean = lean * (speed > 0.5f ? 1f : 0.5f);   // still leans a bit when she stops on a slope

        string area = TownMap.AreaAt(feet);
        if (area != "" && area != lastArea)
        {
            lastArea = area;
            AreaEntered?.Invoke(area);
        }

        // switchback corners: turning sharply on the hill throws the stack sideways
        if (turnCooldown > 0f) turnCooldown -= Time.deltaTime;
        bool carrying = PizzaStack.HasPizza && !PizzaStack.Crushed && movement.enabled;
        if (!carrying || speed < 1.6f || !TownMap.OnHill(feet))
        {
            smoothedHeading = speed > 0.1f ? movement.Velocity / speed : smoothedHeading;
            return;
        }
        Vector2 heading = movement.Velocity / speed;
        if (smoothedHeading == Vector2.zero) smoothedHeading = heading;
        if (turnCooldown <= 0f && Vector2.Angle(smoothedHeading, heading) > 65f)
        {
            float dir = Mathf.Abs(heading.x) > 0.2f ? -Mathf.Sign(heading.x) : (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            stack.Push(dir * town.switchbackJolt);
            movement.RumbleFor(0.3f, 0.2f, 0.12f);
            FloatingText.Spawn("steep!", feet + new Vector2(0f, 2.4f), new Color(1f, 0.8f, 0.5f));
            AudioManager.Play("wobble", 0.6f);
            turnCooldown = 0.8f;
            smoothedHeading = heading;
        }
        smoothedHeading = Vector2.Lerp(smoothedHeading, heading, Time.deltaTime * 3f).normalized;
    }
}
