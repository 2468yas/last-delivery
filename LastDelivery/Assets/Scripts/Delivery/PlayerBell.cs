using UnityEngine;

// Her delivery bell: Q on keyboard, X / Square on a controller.
// Rings out in a circle: damages faded memories, knocks them back and pops static bolts.
// The catch: ringing it jiggles the pizza stack a little, and it has a cooldown,
// so it's a choice between fighting back and keeping the stack steady.
// ShiftManager adds this to the player at the start of a shift.
public class PlayerBell : MonoBehaviour
{
    [Header("Bell (tune here)")]
    public float radius = 2.4f;
    public int damage = 1;
    public float cooldown = 2.2f;
    public float stackJiggle = 0.18f;      // how much ringing shoves the stack

    public float CooldownLeft { get; private set; }
    public bool Ready => CooldownLeft <= 0f;

    PlayerMovement movement;
    StackBalance stack;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        stack = GetComponent<StackBalance>();
    }

    void Update()
    {
        if (movement == null || !movement.enabled) return;   // not during intro cards or notes
        if (CooldownLeft > 0f) CooldownLeft -= Time.deltaTime;
        if (GameInput.BellPressed() && Ready) Ring();
    }

    void Ring()
    {
        CooldownLeft = cooldown;
        Vector2 center = movement.FeetPosition + new Vector2(0f, 0.5f);

        AudioManager.Play("bell");
        BellRing.Spawn(center, radius);
        movement.RumbleFor(0.2f, 0.5f, 0.15f);

        // the cost: a small random jiggle to the stack
        if (stack == null) stack = GetComponent<StackBalance>();
        if (stack != null && PizzaStack.HasPizza && !PizzaStack.Crushed)
            stack.Push((Random.value < 0.5f ? -1f : 1f) * stackJiggle);

        // copy the lists: enemies and bolts remove themselves when destroyed
        foreach (Enemy e in Enemy.All.ToArray())
            if (e != null && !e.IsDead && Vector2.Distance(e.transform.position, center) <= radius)
                e.TakeDamage(damage, center);

        foreach (StaticBolt b in StaticBolt.All.ToArray())
            if (b != null && Vector2.Distance(b.transform.position, center) <= radius)
                b.Pop();
    }
}
