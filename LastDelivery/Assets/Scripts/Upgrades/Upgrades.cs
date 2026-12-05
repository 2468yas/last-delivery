using System.Collections.Generic;
using UnityEngine;

// All the upgrades in one place (round 3, from the Demo II reviews: "only 3 upgrades,
// no real choices, you can buy all of them after Monday").
//
// 4 branches, 3 tiers each:
//   tier 1  cheap, always available
//   tier 2  needs tier 1. Pick ONE of the two, the other one gets locked for this run
//   tier 3  needs tier 2 AND enough memory fragments (the story actually matters now)
//
// Gameplay code just asks Upgrades.Has("skateboard") etc. Ids are saved in SaveData.ownedUpgrades,
// so the 3 old ids (better_bag, grippy_shoes, box_holder) still work with old saves.
public class UpgradeInfo
{
    public string id, branch, name, effect, catchText, flavor;
    public int tier, cost, memoriesNeeded;
    public string requires;      // id needed first (null for tier 1)
    public string rival;         // tier 2: buying this one locks the rival

    public UpgradeInfo(string branch, int tier, string id, string name, int cost, string effect, string catchText,
                       string flavor, string requires = null, string rival = null, int memoriesNeeded = 0)
    {
        this.branch = branch; this.tier = tier; this.id = id; this.name = name; this.cost = cost;
        this.effect = effect; this.catchText = catchText; this.flavor = flavor;
        this.requires = requires; this.rival = rival; this.memoriesNeeded = memoriesNeeded;
    }
}

public enum UpgradeState { Owned, Buyable, TooExpensive, NeedsPrevious, NeedsMemories, LockedByChoice }

public static class Upgrades
{
    public static readonly string[] Branches = { "STACK", "FEET", "BELL", "BUSINESS" };

    public static readonly List<UpgradeInfo> All = new List<UpgradeInfo>
    {
        // STACK
        new UpgradeInfo("STACK", 1, "better_bag", "Better Bag", 20,
            "Stack sways 25% less", null, "Sal's old canvas bag. Smells like garlic."),
        new UpgradeInfo("STACK", 2, "box_holder", "Box Holder", 45,
            "Hands pull the stack back 30% harder", null, "A little wooden brace. Dad built one like it once.",
            "better_bag", "insulated_bag"),
        new UpgradeInfo("STACK", 2, "insulated_bag", "Insulated Bag", 45,
            "Order timers +30%, late costs half", "No help with balance", "Keeps it hot. Keeps you calm.",
            "better_bag", "box_holder"),
        new UpgradeInfo("STACK", 3, "steady_hands", "Steady Hands", 90,
            "Steadying barely slows you down", null, "You've done this route a thousand times. Haven't you?",
            "box_holder|insulated_bag", null, 2),

        // FEET
        new UpgradeInfo("FEET", 1, "grippy_shoes", "Grippy Shoes", 15,
            "Puddles barely make you slide", null, "Non-slip. Mostly."),
        new UpgradeInfo("FEET", 2, "running_shoes", "Running Shoes", 40,
            "+20% speed, carrying or not", null, "Boring, but they work.",
            "grippy_shoes", "skateboard"),
        new UpgradeInfo("FEET", 2, "skateboard", "Skateboard", 50,
            "+50% speed with empty hands", "Curbs jolt the stack 2x harder", "Faster runs back to Corner Slice.",
            "grippy_shoes", "running_shoes"),
        new UpgradeInfo("FEET", 3, "scooter", "Sal's Scooter", 110,
            "+70% speed empty, +35% carrying", "A car hit crushes the whole stack", "It was parked behind the shop. The key was in your pocket.",
            "running_shoes|skateboard", null, 3),

        // BELL
        new UpgradeInfo("BELL", 1, "louder_bell", "Louder Bell", 20,
            "Bell reaches 35% farther", null, "Polished brass. Very loud."),
        new UpgradeInfo("BELL", 2, "quick_bell", "Quick Bell", 40,
            "Bell recharges 40% faster", null, "Ring it all night.",
            "louder_bell", "heavy_bell"),
        new UpgradeInfo("BELL", 2, "heavy_bell", "Heavy Bell", 40,
            "Bell hits twice as hard", "Recharges 25% slower, shakes the stack more", "One ring and they're gone.",
            "louder_bell", "quick_bell"),
        new UpgradeInfo("BELL", 3, "old_bell", "The Old Bell", 100,
            "Ringing shows where your orders go", null, "It was hanging over your door the whole time.",
            "quick_bell|heavy_bell", null, 4),

        // BUSINESS (pay now, profit later)
        new UpgradeInfo("BUSINESS", 1, "regulars", "Regulars", 35,
            "+$2 on every intact delivery", "Pays for itself in ~3 shifts", "People start asking for you by name."),
        new UpgradeInfo("BUSINESS", 2, "combo_tips", "Combo Deal", 55,
            "Stacking bonus +$2 -> +$5 per box", "Only pays if you risk tall stacks", "Three pizzas, one trip, big tip.",
            "regulars", "good_karma"),
        new UpgradeInfo("BUSINESS", 2, "good_karma", "Good Karma", 55,
            "Memory shards also give +$4", "Only pays if you fight", "The town pays you back.",
            "regulars", "combo_tips"),
    };

    public static bool Has(string id)
    {
        return GameState.Get().data.ownedUpgrades.Contains(id);
    }

    public static UpgradeInfo Find(string id)
    {
        return All.Find(u => u.id == id);
    }

    public static UpgradeState StateOf(UpgradeInfo u)
    {
        SaveData d = GameState.Get().data;
        if (d.ownedUpgrades.Contains(u.id)) return UpgradeState.Owned;
        if (u.rival != null && d.ownedUpgrades.Contains(u.rival)) return UpgradeState.LockedByChoice;
        if (u.requires != null)
        {
            bool any = false;
            foreach (string r in u.requires.Split('|')) if (d.ownedUpgrades.Contains(r)) any = true;
            if (!any) return UpgradeState.NeedsPrevious;
        }
        if (d.memoryFragments.Count < u.memoriesNeeded) return UpgradeState.NeedsMemories;
        if (d.tips < u.cost) return UpgradeState.TooExpensive;
        return UpgradeState.Buyable;
    }

    public static bool Buy(UpgradeInfo u)
    {
        if (StateOf(u) != UpgradeState.Buyable) return false;
        SaveData d = GameState.Get().data;
        d.tips -= u.cost;
        d.ownedUpgrades.Add(u.id);
        return true;
    }

    // ---- numbers the gameplay scripts read (kept here so balancing is one file) ----

    public static float EmptySpeedMultiplier => Has("scooter") ? 1.7f : Has("skateboard") ? 1.5f : Has("running_shoes") ? 1.2f : 1f;
    public static float CarrySpeedMultiplier => Has("scooter") ? 1.35f : Has("running_shoes") ? 1.2f : 1f;
    public static float CurbJoltMultiplier => Has("scooter") || Has("skateboard") ? 2f : 1f;
    public static float BellRadiusMultiplier => Has("louder_bell") ? 1.35f : 1f;
    public static float BellCooldownMultiplier => Has("quick_bell") ? 0.6f : Has("heavy_bell") ? 1.25f : 1f;
    public static int BellBonusDamage => Has("heavy_bell") ? 1 : 0;
    public static float TimerMultiplier => Has("insulated_bag") ? 1.3f : 1f;
    public static float LatePenaltyMultiplier => Has("insulated_bag") ? 0.5f : 1f;
    public static int IntactBonus => Has("regulars") ? 2 : 0;
    public static int StackBonusPerBox => Has("combo_tips") ? 5 : 2;
    public static int ShardTips => Has("good_karma") ? 4 : 0;
    public static float SteadySpeed => Has("steady_hands") ? 0.85f : 0.5f;
}
