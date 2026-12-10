using UnityEngine;

public enum EnemyKind { Shade, StaticWisp, Doorkeeper }

public enum EnemyDrop { None, MemoryShard, Tips, SmallMemory }   // SmallMemory: Friday's bridge fight only (Shubh)

// All the numbers for one enemy type, kept out of the behavior code.
// One asset per type lives in Assets/Resources/Enemies (made by
// Tools > Last Delivery > Create Enemy Stats), so they can be tuned in the Inspector.
// If an asset is missing, the defaults below are used so the game still runs.
[CreateAssetMenu(menuName = "Last Delivery/Enemy Stats", fileName = "EnemyStats")]
public class EnemyStats : ScriptableObject
{
    [Header("Identity")]
    public EnemyKind kind = EnemyKind.Shade;
    public string displayName = "Shade";
    public Color tint = Color.white;

    [Header("Health and drops")]
    public int maxHealth = 2;
    public EnemyDrop drop = EnemyDrop.MemoryShard;
    public int dropAmount = 1;              // tips dollars, or memory points for a shard

    [Header("Movement (units per second)")]
    public float moveSpeed = 1.2f;          // wandering / patrolling
    public float chaseSpeed = 3.2f;         // chasing, fleeing or repositioning
    public float wanderRadius = 3f;         // how far from home it wanders

    [Header("Senses (units)")]
    public float detectionRange = 5f;       // notices the player inside this
    public float loseRange = 8f;            // gives up outside this
    public float attackRange = 0.9f;        // starts its attack inside this

    [Header("Attack timing (seconds)")]
    public float telegraphTime = 0.6f;      // the visible warning before an attack
    public float attackCooldown = 3f;       // minimum time between attacks
    public float recoverTime = 1.5f;        // stunned / backing off after an attack

    [Header("Attack strength")]
    public float swayDamage = 0.5f;         // how hard a hit shoves the pizza stack
    public float knockback = 0f;            // shove on the player (0 = none)
    public float stunTime = 0f;             // seconds the player loses control

    [Header("Shade: grab")]
    public float grabDuration = 2f;
    public float grabSlow = 12f;            // how hard it drags her speed down while attached

    [Header("Static Wisp: ranged")]
    public float projectileSpeed = 5f;
    public float preferredRange = 5f;       // tries to stay about this far away
    public float fleeRange = 2.5f;          // runs if the player gets this close

    [Header("Doorkeeper: charge")]
    public float chargeSpeed = 9f;
    public float chargeTime = 0.45f;
    public float stunnedDamageMultiplier = 2f;   // bell does extra damage while it's dazed

    [Header("Spawning (by the day's hazardLevel, 1 = Monday)")]
    public int minHazardLevel = 1;          // first day it appears
    public int baseCount = 1;               // how many on that first day
    public int extraPerLevel = 1;           // + this many each later day
    public int maxCount = 4;
    public float respawnSeconds = 30f;      // 0 = never respawns this shift

    public int CountForLevel(int hazardLevel)
    {
        if (hazardLevel < minHazardLevel) return 0;
        return Mathf.Min(maxCount, baseCount + extraPerLevel * (hazardLevel - minHazardLevel));
    }

    // ---------------- loading ----------------

    public static EnemyStats Load(EnemyKind kind)
    {
        EnemyStats stats = Resources.Load<EnemyStats>("Enemies/" + kind);
        return stats != null ? stats : CreateDefault(kind);
    }

    // starting values for each type (also used to create the assets)
    public static EnemyStats CreateDefault(EnemyKind kind)
    {
        EnemyStats s = CreateInstance<EnemyStats>();
        s.kind = kind;
        s.name = kind.ToString();
        switch (kind)
        {
            case EnemyKind.Shade:
                s.displayName = "Shade";
                s.tint = Color.white;
                s.maxHealth = 2;
                s.drop = EnemyDrop.MemoryShard; s.dropAmount = 1;
                s.moveSpeed = 0.9f; s.chaseSpeed = 3.3f; s.wanderRadius = 3f;
                s.detectionRange = 5f; s.loseRange = 8.5f; s.attackRange = 0.8f;
                s.telegraphTime = 0.7f; s.attackCooldown = 4f; s.recoverTime = 2f;
                s.swayDamage = 0.45f;
                s.grabDuration = 2.2f; s.grabSlow = 14f;
                s.minHazardLevel = 1; s.baseCount = 1; s.extraPerLevel = 1; s.maxCount = 5; s.respawnSeconds = 25f;
                break;

            case EnemyKind.StaticWisp:
                s.displayName = "Static Wisp";
                s.tint = Color.white;
                s.maxHealth = 1;
                s.drop = EnemyDrop.Tips; s.dropAmount = 3;
                s.moveSpeed = 0.8f; s.chaseSpeed = 2.6f; s.wanderRadius = 2f;
                s.detectionRange = 7f; s.loseRange = 10f; s.attackRange = 7f;
                s.telegraphTime = 1.0f; s.attackCooldown = 2.8f; s.recoverTime = 0f;
                s.swayDamage = 0.6f;
                s.projectileSpeed = 5f; s.preferredRange = 5f; s.fleeRange = 2.6f;
                s.minHazardLevel = 2; s.baseCount = 1; s.extraPerLevel = 1; s.maxCount = 4; s.respawnSeconds = 35f;
                break;

            case EnemyKind.Doorkeeper:
                s.displayName = "Doorkeeper";
                s.tint = Color.white;
                s.maxHealth = 4;
                s.drop = EnemyDrop.MemoryShard; s.dropAmount = 1;
                s.moveSpeed = 2.2f; s.chaseSpeed = 2.2f; s.wanderRadius = 2.2f;
                s.detectionRange = 4.5f; s.loseRange = 7f; s.attackRange = 3.2f;
                s.telegraphTime = 0.8f; s.attackCooldown = 2.5f; s.recoverTime = 1.6f;
                s.swayDamage = 0.9f; s.knockback = 5f; s.stunTime = 0.3f;
                s.chargeSpeed = 9f; s.chargeTime = 0.45f; s.stunnedDamageMultiplier = 2f;
                s.minHazardLevel = 2; s.baseCount = 1; s.extraPerLevel = 0; s.maxCount = 2; s.respawnSeconds = 0f;
                break;
        }
        return s;
    }
}
