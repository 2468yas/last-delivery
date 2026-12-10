using UnityEngine;

// STATIC WISP: a flickering ball of static that keeps its distance and shoots.
// It aims with a visible line (the telegraph), fires a slow bolt that jolts the
// pizza stack, and runs away if she gets close. The bell destroys bolts in range.
//
//   Hover      --(player within detectionRange)-----------------> Alert
//   Alert      --(0.4 s)--------------------------------------------> Aim
//   Aim        --(telegraphTime passed)-------------------------> Fire
//   Fire       --(bolt launched, next frame)----------------------> Reposition
//   Reposition --(attackCooldown passed, player in range)--------> Aim
//   Reposition --(player beyond loseRange)----------------------> Hover
//   Hover / Reposition --(player within fleeRange)---------------> Flee
//   Flee       --(player beyond fleeRange x 1.8)-----------------> Reposition
//   (any)      --(health 0)----------------------------------------> Dissolve (drops tips)
public class StaticWisp : Enemy
{
    const float AlertTime = 0.4f;

    Vector2 wanderTarget;
    Vector2 aimPoint;
    bool fired;
    SpriteRenderer aimLine;

    protected override Sprite LoadSprite()
    {
        return EnemyArt.Get("wisp", new Color(0.5f, 0.9f, 1f), 12, 12);
    }

    protected override State BuildStates()
    {
        // thin line showing where it's about to shoot
        aimLine = new GameObject("Aim Line").AddComponent<SpriteRenderer>();
        aimLine.transform.SetParent(transform, false);
        aimLine.sprite = BellrumArt.White;
        aimLine.color = new Color(0.55f, 0.95f, 1f, 0.6f);
        aimLine.sortingOrder = 3;
        aimLine.enabled = false;

        State hover = new State("Hover",
            enter: () => wanderTarget = RandomPointNearHome(),
            tick: dt =>
            {
                MoveTowards(wanderTarget, Stats.moveSpeed, dt);
                if (Vector2.Distance(transform.position, wanderTarget) < 0.2f) wanderTarget = RandomPointNearHome();
            });

        State alert = new State("Alert",
            enter: () => Telegraph("?!", new Color(0.6f, 0.95f, 1f), AlertTime));

        State aim = new State("Aim",
            enter: () => { aimLine.enabled = true; AudioManager.Play("zap_charge", 0.6f); },
            tick: dt =>
            {
                aimPoint = PlayerFeet + new Vector2(0f, 0.6f);   // aim at the stack, not her feet
                DrawAimLine(aimPoint);
            },
            exit: () => aimLine.enabled = false);

        State fire = new State("Fire",
            enter: () =>
            {
                fired = true;
                StaticBolt.Spawn(transform.position, aimPoint, Stats.projectileSpeed, Stats.swayDamage, memoryThief);
                AudioManager.Play("zap");
            });

        State reposition = new State("Reposition",
            tick: dt =>
            {
                // drift to about preferredRange away from her
                float d = DistanceToPlayer;
                if (d < Stats.preferredRange - 0.5f) MoveAwayFrom(PlayerFeet, Stats.chaseSpeed * 0.6f, dt);
                else if (d > Stats.preferredRange + 0.5f) MoveTowards(PlayerFeet, Stats.chaseSpeed * 0.6f, dt);
            });

        State flee = new State("Flee",
            tick: dt => MoveAwayFrom(PlayerFeet, Stats.chaseSpeed, dt));

        machine.AddTransition(hover, flee, () => DistanceToPlayer < Stats.fleeRange);
        machine.AddTransition(hover, alert, () => DistanceToPlayer < Stats.detectionRange);
        machine.AddTransition(alert, aim, () => alert.TimeInState >= AlertTime);
        machine.AddTransition(aim, fire, () => aim.TimeInState >= Stats.telegraphTime);
        machine.AddTransition(fire, reposition, () => fired);
        machine.AddTransition(reposition, flee, () => DistanceToPlayer < Stats.fleeRange);
        machine.AddTransition(reposition, hover, () => DistanceToPlayer > Stats.loseRange);
        machine.AddTransition(reposition, aim, () => reposition.TimeInState >= Stats.attackCooldown && DistanceToPlayer < Stats.attackRange);
        machine.AddTransition(flee, reposition, () => DistanceToPlayer > Stats.fleeRange * 1.8f);

        return hover;
    }

    void DrawAimLine(Vector2 target)
    {
        Vector2 from = transform.position;
        Vector2 delta = target - from;
        aimLine.transform.position = from + delta / 2f;
        aimLine.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        aimLine.transform.localScale = new Vector3(delta.magnitude, 0.06f, 1f);
        // flickers faster as the shot gets closer
        float flicker = Mathf.PingPong(Time.time * 12f, 1f);
        aimLine.color = new Color(0.55f, 0.95f, 1f, 0.3f + 0.5f * flicker);
    }

    // pulses brighter while aiming
    protected override Color CurrentColor()
    {
        if (StateName == "Aim") return Color.Lerp(Stats.tint, new Color(1f, 1f, 0.6f), Mathf.PingPong(Time.time * 6f, 1f));
        return Stats.tint;
    }
}
