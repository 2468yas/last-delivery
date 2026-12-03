# Round 3: Harder Stack, Stacked Orders, Tutorial Shift and UI Polish

Changes after Playtest 2. Testers rated the stack as too easy (mostly 1 or 2 out of 5 on "how hard was it to keep the stack from tipping"). Several didn't know what the bell was for. And once they figured out "go to the house and come back", they got bored.

Everything is added at runtime. **No scene rebuild is needed:** pull, open Unity and press Play from StartScreen.

## Gameplay

### Harder stack (`StackBalance.cs`)
| Value | Before | Now |
|---|---|---|
| gravity (how fast a lean runs away) | 4.2 | 4.7 |
| accelEffect (speeding up / braking tips it) | 0.16 | 0.2 |
| walkJitter (wobble while walking) | 0.35 | 0.5 |
| damping | 1.4 | 1.3 |
| extra wobble per hazard level | +25% | +30% |
| each extra box on the stack | - | +10% fall, +25% wobble and momentum |

In a quick simulation, a player who never steadies drops one box about 10 times more often than before. A player who holds SHIFT whenever the marker reaches yellow never drops a single box. Three boxes on Friday stay risky even when steadying. All of these are public fields on `StackBalance` and can be tuned in the Inspector.

### Stacking orders and tips that depend on time (`ShiftManager.cs`)
- At Corner Slice, every press of SPACE stacks one more order, up to **3**. The orders come in the day's order.
- Each extra pizza on the stack is worth **+$2**, and fewer trips saves time. In exchange, the stack falls faster and wobbles more. If it falls, **every** pizza on it is crushed.
- Every order has a time limit on its slip:
  - The limit is 20 s, plus 0.45 s per unit of distance from Corner Slice, plus 10 s for each order already on the stack.
  - **Early:** up to +$6.
  - **Late:** -$1 every 4 s, down to a minimum of $5.
  - **Crushed:** $2.
- These numbers are public fields on `ShiftManager`, under "Tips (round 2)".

### Tutorial shift (`StoryData.Tutorial`)
The tutorial plays once, right after **New Game**. It's a late, rainy, ordinary-looking shift that teaches by doing:
1. **Trip 1:** one order next door. An orange arrow shows Corner Slice's door, and the target house is highlighted.
2. **Trip 2:** two orders at once, one across the street. A single Shade waits on the way and the game prompts the bell. A one-time tip explains crosswalks.
3. **Trip 3:** one order "across Mill Bridge. Head east." Past x = 66 the screen **cuts to black with no sound**. After two seconds of silence, Monday's intro card starts.

The tutorial has no cutscene and doesn't say it's a flashback. Its deliveries and tips are wiped before Monday. The residents' notes are ordinary, with small hints that only make sense later ("Go straight home after this. The river's high tonight."). The pause notebook has **Skip ahead** during the tutorial. Nothing was added to the east end of the street.

## UI (assignment checklist)

| Requirement | Where |
|---|---|
| **HUD showing game state that responds to changes** | Top bar: day, clock, 5 memory polaroids, tips and deliveries. Tips and deliveries **pop and flash** when they change, and `+$18 on time, stacked x2` floats up. Order slips: food, clue and a **timer bar that goes green → yellow → red**, then flashes **LATE**; the slip grows when you're at its house. Bell dial: a dark wedge shrinks during the cooldown, and the icon pops when the bell is ready. **Red screen edges pulse** when the stack is about to fall. |
| **Main menu** | `StartScreen.cs`: Continue, New Game (asks before erasing a save), Settings, Quit (hidden in the browser build). |
| **Pause menu with settings and return to main menu** | `NotebookMenu.cs`: ESC / P / START. Resume, Settings (music volume, sound volume, fullscreen, saved in PlayerPrefs) and Main Menu (asks first: "Leave? (not saved)"). Pausing freezes everything (`Time.timeScale = 0`). |
| **Matches the art bible** | Pixel fonts everywhere (Pixelify Sans and Silkscreen). Pixel-art menus, slips and icons. Warm orange for good memories and buttons, cold blue for fading, the night/neon palette. |
| **Bonus: diegetic UI** | **Main menu = Corner Slice at night:** the neon sign flickers, it's raining, the menu is chalk on the sandwich board, and she waits at the door with a stack of boxes. That also shows players where pizzas come from. **Pause menu = her delivery notebook:** tonight's notes and the memories she has kept on the left page, options on the right. **Bell light:** ringing the bell casts a warm glow, houses inside it show their vivid version for 3 seconds, then flicker back to how she remembers them. |

The summary and shop screens also got the paper / neon look and the pixel fonts.

## New and changed files
- **New:**
  - `UI/NotebookMenu.cs`, `UI/GameSettings.cs`, `UI/UIArt.cs`, `UI/HudPop.cs`, `UI/FloatingUIText.cs`, `Delivery/BellGlow.cs`
  - `Resources/Art/UI/*.png` (from `tools/generate_ui_art.py`)
  - `Resources/Fonts/*.ttf`
- **Changed:**
  - Gameplay and story: `ShiftManager`, `StoryData`, `PizzaStack` (`Count`, `AddOne`, `Added` event), `GameState` (`inTutorial`, tips overload)
  - Yasin's files: `StackBalance` (harder, multiple boxes) and `HazardSpawner` (one line: reads `StoryData.Current`)
  - Bell and world: `PlayerBell`, `BellRing`, `HouseVisual` (`FlashVivid`)
  - Enemies: `EnemySpawner` (tutorial mode, `SpawnAt`), `Enemy` (frozen while paused)
  - Menus, input and audio: `StartScreen`, `ShiftSummary`, `UpgradeShop`, `UIHelper`, `AudioManager` (volume settings), `GameInput` (pause and back)

## Test checklist
1. Play from **StartScreen**. Check that the neon flickers, it rains, and the chalk buttons work with mouse, keyboard arrows and controller.
2. **Settings** on the main menu: change music and sound volume and toggle fullscreen. Back / ESC closes it.
3. **New Game.** The game should fade into the street with an arrow over Corner Slice.
4. Play the tutorial:
   - Deliver next door.
   - Stack 2 orders and cross the street. The curb tip should appear.
   - Ring the bell at the Shade. Nearby houses should light up, then flicker back.
   - Walk east with the last order. It should **cut to black**, then show Monday's card.
5. **Monday:**
   - Stack 3 orders and watch the stack get harder to hold.
   - Let one slip run out to see **LATE**.
   - Let the stack fall to see the red edges and every pizza crushed.
6. Press **ESC** mid-shift. Everything should stop. Resume with SPACE without picking up an order by accident. Try **Main Menu** (it asks first).
7. Finish a shift. The summary and shop should be styled, and the save should load from Continue.
