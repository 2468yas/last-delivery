using System.Collections.Generic;
using UnityEngine;

// Shared code for every enemy (the faded memories): health, taking damage from the bell,
// dissolving and dropping loot, freezing while the player can't move, warnings ("telegraphs"),
// hitting the player, and an optional debug label showing the current state (F1).
//
// Each enemy type only has to build its states and transitions in BuildStates().
// All numbers come from its EnemyStats asset.
public abstract class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> All = new List<Enemy>();
    public static bool ShowStateLabels;          // toggled with F1 in ShiftManager

    // final demo (Shubh): on Friday's last order, a hit takes one of her memories instead of shoving the stack
    public bool memoryThief;
    static readonly Color ThiefGlow = new Color(0.78f, 0.9f, 1f, 0.8f);

    public EnemyStats Stats { get; private set; }
    public int Health { get; private set; }
    public bool IsDead => Health <= 0;
    public string StateName => machine != null && machine.Current != null ? machine.Current.Name : "";

    protected StateMachine machine;
    protected SpriteRenderer body;               // on a child object, so shaking it doesn't move the enemy
    protected Vector2 home;                      // where it spawned / what it guards

    TextMesh stateLabel;
    float hurtFlash;
    float shake;
    Rigidbody2D playerBody;
    StackBalance playerStack;

    // ---------------- setup ----------------

    public void Init(EnemyStats stats, Vector2 homePosition)
    {
        Stats = stats;
        Health = stats.maxHealth;
        home = homePosition;
        transform.position = homePosition;

        body = new GameObject("Sprite").AddComponent<SpriteRenderer>();
        body.transform.SetParent(transform, false);
        body.sprite = LoadSprite();
        body.color = stats.tint;
        body.sortingOrder = 4;

        stateLabel = BellrumArt.MakeText(transform, new Vector3(0f, 1.4f, 0f), "", new Color(1f, 1f, 0.6f), 40);

        machine = new StateMachine();
        State dissolve = MakeDissolveState();
        State first = BuildStates();
        machine.AddAnyTransition(dissolve, () => IsDead);   // health 0 -> Dissolve, from any state
        machine.Changed += (from, to) => stateLabel.text = to.Name;
        machine.Start(first);
    }

    // subclasses: create the states, add the transitions, return the starting state
    protected abstract State BuildStates();

    protected abstract Sprite LoadSprite();

    // states can change the color (e.g. glowing eyes while alert); default is the stats tint
    protected virtual Color CurrentColor() { return Stats.tint; }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // ---------------- every frame ----------------

    void Update()
    {
        if (machine == null || Paused) return;   // frozen during intro cards and notes

        machine.Tick(Time.deltaTime);
        if (this == null || IsDead) return;   // Dissolve handles its own fading

        // red flash when hit, otherwise whatever color the current state wants
        if (hurtFlash > 0f) hurtFlash -= Time.deltaTime;
        Color c = CurrentColor();
        if (memoryThief) c = Color.Lerp(c, ThiefGlow, 0.55f + 0.2f * Mathf.Sin(Time.time * 5f));   // pale, flickering: a memory ghost
        body.color = hurtFlash > 0f ? Color.Lerp(c, new Color(1f, 0.35f, 0.35f), 0.7f) : c;
        if (shake > 0f) shake -= Time.deltaTime;
        body.transform.localPosition = Vector3.zero;

        // top-down depth: draw in front of the player when lower on screen
        PlayerMovement p = Player;
        if (p != null) body.sortingOrder = transform.position.y < p.FeetPosition.y ? 6 : 4;

        stateLabel.gameObject.SetActive(ShowStateLabels);
    }

    void LateUpdate()
    {
        // shake the sprite only (not the logical position)
        if (shake > 0f && body != null)
            body.transform.localPosition = (Vector3)(Random.insideUnitCircle * 0.06f);
    }

    // ---------------- helpers for the states ----------------

    protected PlayerMovement Player => PlayerMovement.Instance;
    protected bool Paused => Player == null || !Player.enabled || NotebookMenu.IsPaused;

    protected Vector2 PlayerFeet => Player != null ? Player.FeetPosition : (Vector2)transform.position;
    protected float DistanceToPlayer => Player != null ? Vector2.Distance(transform.position, PlayerFeet) : float.MaxValue;
    protected bool PlayerCarrying => PizzaStack.HasPizza && !PizzaStack.Crushed;

    protected void MoveTowards(Vector2 target, float speed, float dt)
    {
        Vector2 next = Vector2.MoveTowards(transform.position, target, speed * dt);
        transform.position = StreetLayout.ClampToStreet(next);
        if (Mathf.Abs(target.x - transform.position.x) > 0.05f) body.flipX = target.x < transform.position.x;
    }

    protected void MoveAwayFrom(Vector2 point, float speed, float dt)
    {
        Vector2 away = ((Vector2)transform.position - point).normalized;
        if (away == Vector2.zero) away = Vector2.right;
        MoveTowards((Vector2)transform.position + away, speed, dt);
    }

    // a random point near home, for wandering
    protected Vector2 RandomPointNearHome()
    {
        return StreetLayout.ClampToStreet(home + Random.insideUnitCircle * Stats.wanderRadius);
    }

    // the visible warning before an attack: floating text, sound and a shake
    protected void Telegraph(string text, Color color, float shakeSeconds)
    {
        FloatingText.Spawn(text, (Vector2)transform.position + new Vector2(0f, 1.1f), color);
        AudioManager.Play("enemy_alert", 0.6f);
        shake = shakeSeconds;
    }

    // shove the stack (and optionally knock her back / stun her)
    protected void HitPlayer(float swayDamage, float knockback, float stunSeconds)
    {
        PlayerMovement p = Player;
        if (p == null) return;
        if (memoryThief && MemoryFight.Active)
        {
            if (MemoryFight.Steal(transform.position)) OnStoleMemory();
            return;
        }
        float dir = Mathf.Sign(p.FeetPosition.x - transform.position.x);
        if (dir == 0f) dir = 1f;

        if (playerStack == null) playerStack = p.GetComponent<StackBalance>();
        if (playerStack != null && PlayerCarrying) playerStack.Push(dir * swayDamage);

        if (knockback > 0f) p.Knockback(((Vector2)p.FeetPosition - (Vector2)transform.position).normalized * knockback, stunSeconds);
        p.RumbleFor(0.4f, 0.6f, 0.2f);
    }

    // drag her speed down (Shade grab)
    protected void SlowPlayer(float amount, float dt)
    {
        PlayerMovement p = Player;
        if (p == null) return;
        if (playerBody == null) playerBody = p.GetComponent<Rigidbody2D>();
        if (playerBody != null) playerBody.linearVelocity = Vector2.MoveTowards(playerBody.linearVelocity, Vector2.zero, amount * dt);
    }

    // ---------------- damage and death ----------------

    // called by the player's bell
    public void TakeDamage(int amount, Vector2 from)
    {
        if (IsDead) return;
        int dealt = Mathf.Max(1, Mathf.RoundToInt(amount * DamageMultiplier()));
        Health = Mathf.Max(0, Health - dealt);
        hurtFlash = 0.2f;
        OnHurt(from);
        if (!IsDead)
        {
            FloatingText.Spawn(dealt > amount ? "-" + dealt + "!" : "-" + dealt, (Vector2)transform.position + new Vector2(0f, 1.2f), new Color(1f, 0.7f, 0.5f));
            // knocked back a little by the ring
            Vector2 push = ((Vector2)transform.position - from).normalized * 0.8f;
            transform.position = StreetLayout.ClampToStreet((Vector2)transform.position + push);
        }
    }

    // Doorkeeper takes extra damage while stunned
    protected virtual float DamageMultiplier() { return 1f; }

    // reaction to being hit (e.g. Shade lets go)
    protected virtual void OnHurt(Vector2 from) { }

    // a memory ghost got her (Shade lets go so it can't take them all at once)
    protected virtual void OnStoleMemory() { }

    // what happens when it dies, besides the drop (e.g. Doorkeeper frees the door)
    protected virtual void OnDefeated() { }

    // fade out, drop loot, remove itself
    State MakeDissolveState()
    {
        const float duration = 0.6f;
        bool done = false;
        State dissolve = null;
        dissolve = new State("Dissolve",
            enter: () =>
            {
                AudioManager.Play("dissolve");
                FloatingText.Spawn(Stats.displayName + " fades...", (Vector2)transform.position + new Vector2(0f, 1.2f), new Color(0.75f, 0.85f, 1f));
            },
            tick: dt =>
            {
                float t = Mathf.Clamp01(dissolve.TimeInState / duration);
                body.color = new Color(Stats.tint.r, Stats.tint.g, Stats.tint.b, 1f - t);
                transform.localScale = new Vector3(1f + t * 0.5f, 1f - t * 0.6f, 1f);
                if (t >= 1f && !done)
                {
                    done = true;
                    DropLoot();
                    OnDefeated();
                    Destroy(gameObject);
                }
            });
        return dissolve;
    }

    void DropLoot()
    {
        if (memoryThief)
        {
            // Friday's bridge: sometimes a beaten ghost lets go of a memory it took
            if (Random.value < MemoryFight.DropChance)
            {
                Pickup.Spawn(EnemyDrop.SmallMemory, 1, transform.position);
                Toast.Show("It let go of a memory. Grab it to get it back!");
            }
            return;
        }
        if (Stats.drop == EnemyDrop.None) return;
        Pickup.Spawn(Stats.drop, Stats.dropAmount, transform.position);
        Toast.Show(Stats.drop == EnemyDrop.MemoryShard
            ? "It left a memory shard behind. Grab it to brighten a faded house!"
            : "It dropped $" + Stats.dropAmount + " in tips. Grab it!");
    }
}
