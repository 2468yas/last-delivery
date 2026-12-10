using UnityEngine;

// SHADE: a faded memory that drifts near houses whose deliveries went badly.
// It notices her, warns ("!" and glowing eyes), chases, then grabs on: slowing her down
// and tugging the pizza stack until it lets go or she rings the bell.
//
//   Drift --(player within detectionRange, cooldown over)--> Alert
//   Alert --(telegraphTime passed)--------------------------> Chase
//   Chase --(within attackRange)----------------------------> Grab
//   Chase --(player beyond loseRange)-----------------------> Recover
//   Grab  --(grabDuration passed, or hit by the bell)--------> Recover
//   Recover --(attackCooldown passed)------------------------> Drift
//   (any) --(health 0)--------------------------------------> Dissolve (drops a memory shard)
public class Shade : Enemy
{
    Vector2 wanderTarget;
    float lastAttackTime = -999f;
    float tugTimer;
    bool letGo;           // set when the bell hits it mid-grab

    static readonly Color EyesGlow = new Color(1f, 0.75f, 0.75f);

    protected override Sprite LoadSprite()
    {
        return EnemyArt.Get("shade", new Color(0.25f, 0.22f, 0.35f), 16, 24);
    }

    protected override State BuildStates()
    {
        State drift = new State("Drift",
            enter: () => wanderTarget = RandomPointNearHome(),
            tick: dt =>
            {
                MoveTowards(wanderTarget, Stats.moveSpeed, dt);
                if (Vector2.Distance(transform.position, wanderTarget) < 0.2f) wanderTarget = RandomPointNearHome();
            });

        State alert = new State("Alert",
            enter: () => Telegraph("!", new Color(1f, 0.4f, 0.4f), Stats.telegraphTime));

        State chase = new State("Chase",
            tick: dt => MoveTowards(PlayerFeet, Stats.chaseSpeed, dt));

        State grab = new State("Grab",
            enter: () =>
            {
                letGo = false;
                tugTimer = 0f;
                lastAttackTime = Time.time;
                AudioManager.Play("grab");
                FloatingText.Spawn("grabbed!", PlayerFeet + new Vector2(0f, 2.4f), new Color(0.8f, 0.7f, 1f));
            },
            tick: dt =>
            {
                // cling to her side and drag her speed down
                Vector2 side = PlayerFeet + new Vector2(body.flipX ? 0.45f : -0.45f, 0.2f);
                transform.position = Vector2.Lerp(transform.position, side, 12f * dt);
                SlowPlayer(Stats.grabSlow, dt);

                // tug the stack every 0.5 s, alternating sides
                tugTimer -= dt;
                if (tugTimer <= 0f)
                {
                    tugTimer = 0.5f;
                    HitPlayer(Stats.swayDamage * (Random.value < 0.5f ? -1f : 1f), 0f, 0f);
                }
            });

        State recover = new State("Recover",
            tick: dt => MoveAwayFrom(PlayerFeet, Stats.moveSpeed * 1.5f, dt));

        machine.AddTransition(drift, alert, () => DistanceToPlayer < Stats.detectionRange && Time.time - lastAttackTime > Stats.attackCooldown);
        machine.AddTransition(alert, chase, () => alert.TimeInState >= Stats.telegraphTime);
        machine.AddTransition(chase, grab, () => DistanceToPlayer < Stats.attackRange);
        machine.AddTransition(chase, recover, () => DistanceToPlayer > Stats.loseRange);
        machine.AddTransition(grab, recover, () => letGo || grab.TimeInState >= Stats.grabDuration);
        machine.AddTransition(recover, drift, () => recover.TimeInState >= Stats.recoverTime);

        return drift;
    }

    protected override void OnStoleMemory()
    {
        letGo = true;   // it got what it came for
    }

    protected override void OnHurt(Vector2 from)
    {
        letGo = true;   // the bell shakes it off
    }

    // eyes glow while it's warning or attacking
    protected override Color CurrentColor()
    {
        string s = StateName;
        return s == "Alert" || s == "Chase" || s == "Grab" ? EyesGlow : Stats.tint;
    }
}
