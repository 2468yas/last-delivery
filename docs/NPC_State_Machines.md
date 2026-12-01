# NPCs: Faded Memories (medium-grade enemies)

Last Delivery has three enemy types. In the story they are **faded memories**: pieces of the town she is losing, which gather around houses where deliveries went badly. They never hurt her directly. They attack the **pizza stack** (and her speed), which is what the whole game is about.

She fights back with her **delivery bell** (**Q** / controller **X**): a short-range ring that damages memories, knocks them back and pops static bolts. Ringing it jiggles the stack a little and has a cooldown, so fighting back always competes with keeping the stack steady.

| Enemy | Role | States | When defeated |
|---|---|---|---|
| **Shade** | Melee chaser | Drift, Alert, Chase, Grab, Recover, Dissolve | Drops a **memory shard**: +1 memory to the nearest faded house (it brightens and it's saved) |
| **Static Wisp** | Ranged | Hover, Alert, Aim, Fire, Reposition, Flee, Dissolve | Drops **tips** (+$3) |
| **Doorkeeper** | Guard | Guard, Alert, Block, Charge, Stunned, Dissolve | **Frees the door** it was blocking, and drops a memory shard |

Press **F1** while playing to show each enemy's current state above its head.

## How the code is organized

| File | What it does |
|---|---|
| `Scripts/AI/StateMachine.cs` | Reusable state machine: `State` (Enter / Tick / Exit, `TimeInState`) and `StateMachine` (`AddTransition`, `AddAnyTransition`, `Tick`) |
| `Scripts/AI/Enemy.cs` | Shared enemy code: health, bell damage, the **Dissolve** state, drops, telegraphs, hitting the player, freezing during notes, F1 labels |
| `Scripts/AI/Shade.cs`, `StaticWisp.cs`, `Doorkeeper.cs` | Each builds its states and transitions in `BuildStates()` (the whole behavior reads top to bottom) |
| `Scripts/AI/EnemyStats.cs` | **All the numbers** (data, no logic). One asset per type in `Assets/Resources/Enemies` |
| `Scripts/AI/EnemySpawner.cs` | How many of each spawn, scaled by the day's `hazardLevel`, plus respawning |
| `Scripts/AI/StaticBolt.cs`, `Pickup.cs` | Wisp projectile; shard and coin pick-ups |
| `Scripts/Delivery/PlayerBell.cs` | The player's bell (damage, radius, cooldown, stack jiggle) |

**Data is separate from logic.** Every value an enemy uses comes from its `EnemyStats` asset: health, damage (how hard it shoves the stack), speeds, detection / lose / attack ranges, telegraph time, cooldowns, recover time, and what it drops. Spawning rules (first day it appears, count per day, maximum, respawn time) are in the same asset. Select an asset in `Assets/Resources/Enemies` to tune it in the Inspector. **Tools > Last Delivery > Create Enemy Stats** makes the assets if they're missing.

Every enemy can reach **Dissolve** from any state as soon as its health hits 0 (`AddAnyTransition`). Dissolve fades it out, spawns its drop, runs its defeat effect and removes it.

## Shade (melee chaser)

Drifts near houses with bad memories. Warns with a "!" and glowing eyes, chases, then grabs on: it drags her speed down and tugs the stack side to side every half second. Ringing the bell makes it let go.

```mermaid
stateDiagram-v2
    [*] --> Drift
    Drift --> Alert: player within detectionRange<br/>and attackCooldown over
    Alert --> Chase: telegraphTime passed
    Chase --> Grab: within attackRange
    Chase --> Recover: player beyond loseRange
    Grab --> Recover: grabDuration passed<br/>or hit by the bell
    Recover --> Drift: recoverTime passed
    Drift --> Dissolve: health 0
    Alert --> Dissolve: health 0
    Chase --> Dissolve: health 0
    Grab --> Dissolve: health 0
    Recover --> Dissolve: health 0
    Dissolve --> [*]: drops a memory shard
```

## Static Wisp (ranged)

Keeps its distance. Aims with a flickering line toward the stack (the telegraph), fires a slow bolt that jolts the stack, then repositions to about `preferredRange` away. Runs if she gets close. The bell pops bolts inside its ring.

```mermaid
stateDiagram-v2
    [*] --> Hover
    Hover --> Alert: player within detectionRange
    Hover --> Flee: player within fleeRange
    Alert --> Aim: 0.4 s
    Aim --> Fire: telegraphTime passed
    Fire --> Reposition: bolt launched
    Reposition --> Aim: attackCooldown passed<br/>and player in range
    Reposition --> Flee: player within fleeRange
    Reposition --> Hover: player beyond loseRange
    Flee --> Reposition: player beyond fleeRange x 1.8
    Hover --> Dissolve: health 0
    Aim --> Dissolve: health 0
    Reposition --> Dissolve: health 0
    Flee --> Dissolve: health 0
    Dissolve --> [*]: drops tips
```

## Doorkeeper (guard)

Guards the door of one house on tonight's route (never the first order, and a faded house if there is one). While it's alive, that delivery is blocked. It steps between her and the door, winds up (red flash and shake), then charges, knocking her back and shoving the stack hard. After a charge it is **dazed** and takes **double damage** from the bell, so baiting the charge, dodging it and then ringing is the skillful way to beat it.

```mermaid
stateDiagram-v2
    [*] --> Guard
    Guard --> Alert: player within detectionRange
    Alert --> Block: 0.5 s
    Block --> Charge: within attackRange<br/>and attackCooldown over
    Block --> Guard: player beyond loseRange
    Charge --> Stunned: wind-up (telegraphTime)<br/>+ dash (chargeTime) finished
    Stunned --> Block: recoverTime passed
    Guard --> Dissolve: health 0
    Block --> Dissolve: health 0
    Charge --> Dissolve: health 0
    Stunned --> Dissolve: health 0
    Dissolve --> [*]: frees the door, drops a memory shard
```

## Starting values (from `EnemyStats.CreateDefault`)

| Stat | Shade | Static Wisp | Doorkeeper |
|---|---|---|---|
| Health | 2 | 1 | 4 |
| Stack shove (swayDamage) | 0.35 per tug | 0.6 per bolt | 0.9 + knockback 5 |
| Move / chase speed | 0.9 / 3.1 | 0.8 / 2.6 | 2.2 / 2.2 (charge 9) |
| Detection / lose / attack range | 5 / 8.5 / 0.8 | 7 / 10 / 7 | 4.5 / 7 / 3.2 |
| Telegraph time | 0.7 s | 1.0 s (aim line) | 0.8 s (wind-up) |
| Attack cooldown | 4 s | 2.8 s | 2.5 s |
| Recover / stunned time | 2 s | - | 1.6 s (double damage) |
| Drop | memory shard | $3 | memory shard + frees door |
| First day, count, max | Mon, 1 (+1/day), 5 | Tue, 1 (+1/day), 3 | Tue, 1, 1 |
| Respawn | 25 s | 35 s | never |

Bell: radius 2.4, damage 1, cooldown 2.2 s, stack jiggle 0.18 (in `PlayerBell`).

## Street changes that go with this
- **Houses on both sides** of a longer street, alternating sides, so most deliveries cross the road. South-side houses show their back; you deliver at their mailbox by the curb.
- **Curbs:** stepping on or off the sidewalk outside a crosswalk jolts the stack (`CurbJolt`). Five **crosswalks** cross smoothly.
- `StreetLayout` in the scene holds the street's size and crosswalks, and Yasin's `HazardSpawner` reads it.

## Testing checklist
1. Run **Tools > Last Delivery > Build Bellrum Street**, open StartScreen, press Play, start a **New Game**.
2. **Monday:** one Shade. Let it see you ("!"), get grabbed (slowed, stack tugged), ring the bell (Q) to shake it off, ring again to defeat it, pick up the shard (a faded house brightens).
3. Press **F1** to watch the state names change.
4. **Tuesday:** Static Wisps (aim line, bolt, flee when approached; ring the bell to pop a bolt) and a Doorkeeper on one house. Try delivering there ("Something is guarding the door"). Bait its charge, dodge, ring it while it's dazed (shows double damage).
5. Cross the street away from a crosswalk with a stack ("bump!"), then use a crosswalk (no bump).
