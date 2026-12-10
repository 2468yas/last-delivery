# Final Demo: Ending, Story, Longer Week

What changed after the Round 3 playtest, which showed three problems:
- The week was too short. Our own run took 10 to 15 minutes, and the final demo needs 30.
- The first nights were the hardest part of the game.
- Players skipped the story, so most testers couldn't say what it was about.

## The week ramps up (`StoryData`)
| Night | Orders | Timers | Stack | Special orders | Bell Hill guard |
|---|---|---|---|---|---|
| Tutorial | 4 | ×1.6 | 0.7 (gentle) | - | - |
| Monday | 4 (downtown + park) | ×1.6 | 0.75 | - | - |
| Tuesday | 6 | ×1.35 | 0.85 | 1 rush | - |
| Wednesday | 7 | ×1.15 | 1.0 | 1 rush, 1 fragile | yes |
| Thursday | 8 | ×1.0 | 1.1 | 2 rush, 1 fragile | yes |
| Friday | 8 + the last order | ×0.9 | 1.2 | 2 rush, 2 fragile | yes |

- **Stack:** `StackBalance.nightScale` scales how fast a lean runs away and the wobble.
- **Rush orders:** half the time, double the tip if on time.
- **Fragile orders:** a cake. The stack wobbles 1.6× while it's on it, and it's worth +$6 if it arrives intact.
- **Which orders are special:** picked at random each night, so replays differ.

## Bell Hill guard (`HillGate`)
- **When:** Wednesday to Friday, if June has an order.
- **What:** a Doorkeeper guards a barrier at the foot of Bell Hill instead of June's door, and June's slip says the way up is guarded.
- **Why:** players see it all night and can plan: fight it now, do downtown first, or eat the late tip.
- **Opening it:** beating the Doorkeeper opens the barrier.

## Pine Ave fog (`PineFog`)
Mist at the far end of the loop. Walking into it lets her out somewhere else, depending on the night:
- Monday and Tuesday: halfway up Bell Hill.
- Wednesday: the far side of Willow Pond.
- Thursday: the bottom of Riverside.
- Friday: by Mill Bridge.

The loop is finally useful, and the town feels like a memory.

## Story you can't skip (`StoryCards`)
- **A voice from her bedside:** a black card with a heart monitor before each night from Tuesday on. It can't be skipped for about 3.5 seconds.
- **Typed notes:** notes type out and can't be closed for the first second. Notes that carry the story are tinted dark red, with a monitor beep.
- **Dad:** on Wednesday, the note at her own place is signed "Dad". The note shakes, and she thinks: "...Dad has been gone for three years."
- **Clock out:** the memory she keeps or loses tonight gets its own full-screen moment.
- **New Thursday and Friday notes** point toward the hospital and the bridge.

## Story: darker, and her dad is the anchor (`StoryData`)
- Her mom is gone and her dad died three weeks before Monday. June (the neighbor) is the voice at her bedside.
- The residents are her own head talking. Some of them are cruel ("orphan", "good thing your dad isn't around to see this"), even after a perfect delivery. June and Theo stay kind.
- From Wednesday to Friday the note at 12 Mill Rd is from Dad, and it's always warm, even when the pizza is ruined.
- Mill Bridge is "closed for inspection" all week. Thursday's notes warn the river is at flood stage. It reopens Friday.

## Friday's last order: the boss fight (`MemoryFight`, `HillGate.CreateBridge`)
1. Taking the last order plays two thought cards: the warning ("If they touch me, I'll forget things") and her resolve ("I have to prove I can do at least this right. Even in this rain.").
2. From then on the stack can't fall (`PizzaStack.Unbreakable`): it leans, then she rights it.
3. A Doorkeeper guards a barrier where the CLOSED gate stood all week. Beat it to get onto the bridge.
4. Pale, flickering memory ghosts wait along Mill Rd and on the bridge. A hit takes one of 4 small, unimportant memories (shown under the top bar).
   - The first hit slows time and explains the rule.
   - When all 4 are gone, a warm memory from the week turns cold, and the 4 refill. The first time, time nearly stops, then that night's memory is shown going cold.
   - A beaten ghost has a 35% chance to drop a memory back. Walk over it.
5. Halfway across, the bridge collapses: rumble, shaking, the screen floods, a white flash.

## The three endings
Counted from the warm memories she still has:
- **4 to 5: Welcome Back.** She wakes up to June. The TV news: "Mill Bridge collapse: 5 dead, 30 injured… a delivery driver, 19, pulled from the water." The save is cleared, back to the title.
- **2 to 3: Still Dreaming.** A note from Dad: not yet, keep going (a different note each time around). The week starts again from Wednesday with shorter nights (5, 6, then 6 + the last order), keeping tips and upgrades. Monday and Tuesday come back warm, so waking up is still possible. On a repeat week, Dad's notes change and give hints, and the cruel notes get harsher.
- **0 to 1: One Last Delivery.** She stops fighting the current. Dad's last note: "One last delivery, kiddo. Bring it home to me." Then, in the hospital, the monitor goes quiet. The save is cleared.

## Other fixes from the Round 3 surveys
- Walking animation (`WalkBob`).
- Bigger minimap.
- Clicking a volume setting on the left half turns it down and the right half up, stopping at 0% and 100% instead of wrapping around.

## Test checklist
1. **New Game:** the tutorial should feel gentle.
2. **Monday:** 4 orders, generous timers, the Pine Ave banner. The fog takes you up Bell Hill.
3. **Tuesday:** the bedside card plays first (beeping, can't skip right away). Look for a RUSH slip.
4. **Wednesday:**
   - The barrier and Doorkeeper at the foot of Bell Hill, and June's slip says GUARDED.
   - The note at 12 Mill Rd from Dad (it shakes).
   - A FRAGILE cake.
5. **Clock out:** the memory card shows, then the summary.
6. **Friday:**
   - After the regular orders, take the last order: two thought cards, then the MEMORIES row appears.
   - Get hit by a ghost on purpose: time slows and a memory is gone. Lose all 4 to see a warm memory turn cold.
   - Beat the guard at the bridge, cross, and the bridge collapses halfway. The ending plays.
   - To test endings quickly, edit `memoryFragments` in the save file before Friday. Each warm memory is that night's `goodMemory` text in `StoryData.cs`.
