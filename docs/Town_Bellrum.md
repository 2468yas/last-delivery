# Bellrum: the Whole Town (Round 4)

The single street has been replaced by the whole half-remembered town from the world atlas map. It has easier and harder parts, and the ground itself changes how hard the stack is to hold.

![Town preview](../tools/town_preview.png)

## Areas
| Area | Where | What it does |
|---|---|---|
| **Downtown** | Grid of Main St, Elm St, Hill Rd, Center St and East Ave around Corner Slice | Flat and normal. Only Main St and Elm St have traffic, and drivers stop for you on crosswalks. Library, Diner, Gas, the laundromat, the hardware store and a boarded-up "?????". |
| **Bell Hill** | North-west, up a narrow switchback road | **Hardest.** On each east-west leg the stack **leans downhill**, it wobbles more, and leans run away faster. The short straight-up legs wobble the most. Sharp turns on the hill jolt the stack ("steep!"). No cars. June's cottage is at the top. |
| **Willow Pond** | South-west park | **Easiest.** Calm: about half the wobble, and leans run away slower. Theo lives on the far side of the pond, so you walk around it. |
| **Pine Ave** | West loop | Loops from Main St back onto Elm St, like the atlas says ("it shouldn't"). |
| **Riverside Ln** | Winds south from East Ave into the fog | Rourke's and Kessler's houses, up their own driveways. |
| **Mill Rd** | Main St's east end | Her own place (12 Mill Rd), then Mill Bridge. |
| **Mill Bridge** | Over Mill River | **Gated every day except Friday.** Past it, a path into the fog and a house she can't quite remember. |
| **Fog** | All edges | The edges of her memory. The ground fades out under it. |

Houses were placed to match the atlas: June on Bell Hill, Theo at Willow Pond, the Parks at the foot of the hill, Nate and Dana on Elm St, Rourke and Kessler down Riverside, and her home on Mill Rd. Save keys (`houseId`) didn't change, only the addresses shown in game.

## Tuning (all in the Inspector)
- **`TownMap`** (the "Town" object):
  - Park calm: `parkWobble` 0.55, `parkFall` 0.85.
  - Hill: `hillWobble` 1.45, `hillFall` 1.2, `hillLean` 0.35 (downhill push), `climbWobble` 1.7, `hilltopWobble` 1.2, `switchbackJolt` 0.3.
  - `bridgeOpensOnDay` 5.
- `StackBalance` gets these each frame through `terrainWobble`, `terrainFall` and `terrainLean`, set by `TerrainEffects`. Holding steady on the hill keeps the lean small; letting go lets it run.

## Finding your way
- **Order slips** now say which part of town the house is in ("House with a vegetable garden (Bell Hill)"), plus a compass direction ("north-west").
- **Minimap** in the top-right corner shows you, Corner Slice, and your orders' houses once the hint kicks in (after 20 s, same as the glowing labels, or right away in the tutorial or with the Old Bell).
- **Area banner** when you walk into a new area. The first time each shift on Bell Hill or at Willow Pond, it says what's different there.
- Order timers use the **walking distance** along the streets from Corner Slice, not a straight line.

## Other systems that moved to the town
- **Cars:** on Main St / Mill Rd and Elm St, usually the one nearest to you (`HazardSpawner`, `Car`).
- **Puddles:** anywhere on the streets and in the park, 3× as many as before.
- **Curbs:** stepping between asphalt and a sidewalk, driveway or park lawn jolts the stack. Crosswalks, the hill road and the bridge are smooth (`CurbJolt`).
- **Enemies:** spawn on streets 9 to 30 units from you, or at faded houses' doors (`EnemySpawner`).
- **Camera:** follows you up and down as well as sideways (`CameraFollow.followY`).
- **Street dressing (Yasin):** grass, props, neon spots and lamp glows come from the town layout. Rain and lightning are unchanged.
- **Tutorial shift:**
  - Trip 1 is Nate next door.
  - Trip 2 is Dana across Elm St plus Theo at Willow Pond, with a Shade on Elm St on the way.
  - The last order heads east down Main St toward Mill Bridge. It cuts to black on Mill Rd, with the bridge in sight.

## Files
- **Layout:**
  - `tools/generate_town.py` makes `Resources/Town/town.json`, `Resources/Art/Town/*.png` and `tools/town_preview.png`.
  - **Tools > Last Delivery > Build Bellrum Town** (`Editor/TownSetup.cs`) builds `Assets/Scenes/TestStreet.unity` from it. The scene name is unchanged.
- **New scripts:**
  - `World/TownData.cs`, `World/TownMap.cs`, `World/TerrainEffects.cs`, `World/YSort.cs`
  - `UI/Minimap.cs`, `Editor/TownSetup.cs`
- **Changed scripts:**
  - `StackBalance` (3 terrain fields), `CurbJolt`, `Car`, `HazardSpawner`, `EnemySpawner`
  - `StreetLayout` (delegates to the town), `CameraFollow`, `StreetDressing`, `ShiftManager`, `StoryData` (tutorial orders)
  - `TestStreetSetup` (old builder kept under **Tools > Last Delivery > Old**)

## Test checklist
1. Run **Tools > Last Delivery > Build Bellrum Town**, open StartScreen and press Play.
2. **New Game (tutorial):**
   - Deliver to Nate.
   - Stack Dana and Theo, cross Elm St on a crosswalk, ring the bell at the Shade.
   - Walk into Willow Pond and see the "calm" banner. Walk around the pond to Theo's door.
   - Take the last order east down Main St. It should cut to black on Mill Rd, then show Monday.
3. **Monday:**
   - Take June's order up **Bell Hill**: the stack should lean downhill on each leg, and turns should say "steep!".
   - Check the minimap dot appears after about 20 s.
   - Check the bridge gate is shut.
4. Cars only on Main St and Elm St, and they stop for you on crosswalks. Curb bumps when cutting across.
5. On **Friday**, the bridge gate is open.
