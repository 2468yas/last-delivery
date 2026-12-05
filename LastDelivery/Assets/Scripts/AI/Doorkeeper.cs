using System.Collections.Generic;
using UnityEngine;

// DOORKEEPER: a tall faded figure that guards the door of one house on tonight's route.
// While it's alive, that delivery is blocked. It steps in front of her, winds up (red flash
// and shake), then charges. After a charge it's dazed for a moment and takes double
// damage from the bell, so baiting the charge and dodging it is the skillful way to win.
//
//   Guard   --(player within detectionRange)--------------------> Alert
//   Alert   --(0.5 s)--------------------------------------------> Block
//   Block   --(player within attackRange, cooldown over)--------> Charge
//   Block   --(player beyond loseRange)--------------------------> Guard
//   Charge  --(wind-up + dash finished)--------------------------> Stunned
//   Stunned --(recoverTime passed)-------------------------------> Block
//   (any)   --(health 0)------------------------------------------> Dissolve (frees the door, drops a shard)
public class Doorkeeper : Enemy
{
    const float AlertTime = 0.5f;

    // houses that are blocked right now (ShiftManager checks this before a delivery)
    static readonly Dictionary<string, Doorkeeper> guarding = new Dictionary<string, Doorkeeper>();
    public static bool IsGuarding(string houseId)
    {
        return guarding.TryGetValue(houseId, out Doorkeeper d) && d != null && !d.IsDead;
    }

    public string GuardedHouseId { get; private set; }

    Vector2 chargeDirection;
    bool hitThisCharge;
    float lastChargeEnd = -999f;

    public void Guard(string houseId)
    {
        GuardedHouseId = houseId;
        guarding[houseId] = this;
    }

    void OnDestroy()
    {
        if (GuardedHouseId != null && guarding.TryGetValue(GuardedHouseId, out Doorkeeper d) && d == this)
            guarding.Remove(GuardedHouseId);
    }

    protected override Sprite LoadSprite()
    {
        return EnemyArt.Get("doorkeeper", new Color(0.45f, 0.45f, 0.55f), 20, 30);
    }

    protected override State BuildStates()
    {
        State guard = new State("Guard",
            tick: dt => MoveTowards(home, Stats.moveSpeed, dt));

        State alert = new State("Alert",
            enter: () => Telegraph("...!", new Color(1f, 0.6f, 0.4f), AlertTime));

        State block = new State("Block",
            tick: dt =>
            {
                // stay between her and the door: follow her x, but never stray far from the door
                float x = Mathf.Clamp(PlayerFeet.x, home.x - Stats.wanderRadius, home.x + Stats.wanderRadius);
                float y = Mathf.Lerp(home.y, PlayerFeet.y, 0.35f);
                MoveTowards(new Vector2(x, y), Stats.moveSpeed, dt);
            });

        State charge = null;
        charge = new State("Charge",
            enter: () =>
            {
                hitThisCharge = false;
                chargeDirection = (PlayerFeet - (Vector2)transform.position).normalized;   // locked in at the start
                Telegraph("!!", new Color(1f, 0.3f, 0.3f), Stats.telegraphTime);
                AudioManager.Play("charge", 0.8f);
            },
            tick: dt =>
            {
                // first telegraphTime seconds: wind-up (standing still, flashing). Then the dash.
                if (charge.TimeInState < Stats.telegraphTime) return;

                Vector2 next = (Vector2)transform.position + chargeDirection * Stats.chargeSpeed * dt;
                transform.position = StreetLayout.ClampToStreet(next);
                if (!hitThisCharge && DistanceToPlayer < 0.9f)
                {
                    hitThisCharge = true;
                    HitPlayer(Stats.swayDamage * Mathf.Sign(chargeDirection.x == 0f ? 1f : chargeDirection.x), Stats.knockback, Stats.stunTime);
                    FloatingText.Spawn("SHOVE!", PlayerFeet + new Vector2(0f, 2.4f), new Color(1f, 0.5f, 0.4f));
                }
            },
            exit: () => lastChargeEnd = Time.time);

        State stunned = new State("Stunned",
            enter: () => FloatingText.Spawn("dazed", (Vector2)transform.position + new Vector2(0f, 1.6f), new Color(1f, 1f, 0.6f)));

        machine.AddTransition(guard, alert, () => DistanceToPlayer < Stats.detectionRange);
        machine.AddTransition(alert, block, () => alert.TimeInState >= AlertTime);
        machine.AddTransition(block, charge, () => DistanceToPlayer < Stats.attackRange && Time.time - lastChargeEnd > Stats.attackCooldown);
        machine.AddTransition(block, guard, () => DistanceToPlayer > Stats.loseRange);
        machine.AddTransition(charge, stunned, () => charge.TimeInState >= Stats.telegraphTime + Stats.chargeTime);
        machine.AddTransition(stunned, block, () => stunned.TimeInState >= Stats.recoverTime);

        return guard;
    }

    // dazed after charging: the bell hits twice as hard (rewards dodging the charge)
    protected override float DamageMultiplier()
    {
        return StateName == "Stunned" ? Stats.stunnedDamageMultiplier : 1f;
    }

    protected override Color CurrentColor()
    {
        string s = StateName;
        if (s == "Charge") return Color.Lerp(Stats.tint, new Color(1f, 0.4f, 0.4f), Mathf.PingPong(Time.time * 8f, 1f));
        if (s == "Stunned") return Color.Lerp(Stats.tint, new Color(1f, 1f, 0.6f), 0.4f);
        return Stats.tint;
    }

    protected override void OnDefeated()
    {
        if (GuardedHouseId != null) guarding.Remove(GuardedHouseId);
        FloatingText.Spawn("The door is clear", (Vector2)transform.position + new Vector2(0f, 2f), new Color(0.7f, 1f, 0.7f));
        Toast.Show("The door is clear, you can deliver there now. It left a memory shard too.");
        AudioManager.Play("door_open");
    }
}
