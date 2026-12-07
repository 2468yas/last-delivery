# Tools

Scripts that generate the game's art and audio. Run them from the repo root (the folder with `LastDelivery` and `docs`).

```
pip install pillow numpy
python tools/generate_sprites.py    # -> LastDelivery/Assets/Art/Bellrum/*.png and Resources/Art/*.png (enemies, pick-ups)
python tools/generate_audio.py      # -> LastDelivery/Assets/Resources/Audio/*.wav
python tools/generate_ui_art.py     # -> LastDelivery/Assets/Resources/Art/UI/*.png (menus, notebook, HUD icons)
python tools/generate_town.py       # -> Resources/Town/town.json + Resources/Art/Town/*.png (the town layout) + tools/town_preview.png
```

Both overwrite the existing files, so commit or back up anything you edited by hand first. Unity reimports the files when you switch back to it.

## Sprites (`generate_sprites.py`)
- **Houses:** edit the `HOUSES` dictionary (wall color, roof color, clue prop). Each house is drawn in three states (`vivid`, `normal`, `faded`) and two views: the front (north side of the street) and `_back` (south side, where we see the back of the house). Prop options: `garden`, `bikes`, `posters`, `nosolicit`, `forrent`, `scooter`, `hoop`, `cactus` (add new ones in `draw_house`).
- **A new house** also needs an entry in `generate_town.py` (`HOUSES`), its clue and notes in `StoryData.cs`, then run the town generator and **Tools > Last Delivery > Build Bellrum Town**.
- **Enemies and pick-ups** (`shade`, `wisp`, `doorkeeper`, `memory_shard`, `tip_coin`, `static_bolt`, `bell_ring`) go to `Resources/Art` and are loaded at runtime by `EnemyArt`, so they don't need import settings.
- Sizes are in real pixels at 16 pixels per unit: houses 64x56, player 16x32, Corner Slice 80x60, Shade 16x24, Doorkeeper 20x30.

## UI art (`generate_ui_art.py`)
- `menu_storefront.png` (320x180): the main menu, Corner Slice at night. The neon sign text, OPEN sign and chalk menu are added in Unity by `StartScreen.cs`, so the picture leaves those areas blank.
- `notebook.png` (260x160): the pause menu notebook. `slip.png`: order slips. `bell.png`, `memory_full.png`, `memory_empty.png`: HUD icons.
- Loaded at runtime by `UIArt` (point filtered), so no import settings needed. Fonts are in `Resources/Fonts` (Pixelify Sans and Silkscreen, SIL Open Font License, see `FONT_LICENSES.txt`).

## Audio (`generate_audio.py`)
- **Sound effects** are built from square/triangle waves and noise. Each `save("name", ...)` line makes `name.wav`. The enemy, bell and curb sounds are at the end, after the music, with their own random seed (so editing them doesn't change the older sounds).
- **Music:** `song(bpm, chords, melody, ...)`. Chords are lists of note offsets, melody notes are MIDI numbers (60 = middle C), `None` = rest, a negative number = held twice as long.
  - `music_calm`: C major, 118 BPM (Monday)
  - `music_uneasy`: A minor, 92 BPM, detuned lead (Tuesday onward)
- Which track plays on which day is set by `music` in `StoryData.cs`.

## Art v2 (`generate_art_v2.py`, Yasin)
```
python tools/generate_art_v2.py
```
- Redraws the street sprites with more detail (shingles, siding, shutters, sills, porch lamps, brick shop front, shaded player/tree/car) and the enemies and pick-ups (shaded Shade, layered Wisp glow, Doorkeeper with coat buttons and a key). Same file names and sizes, so nothing in the scenes moves.
- **7 memory stages per house** in `Resources/Art/Houses`: `faded3, faded2, faded1, normal, vivid1, vivid2, vivid3` (score -3 to +3), front and `_back`. `HouseVisual` picks the stage from the saved score through `HouseStageArt`, so every delivery visibly changes the house.
  - vivid: warm lit windows and curtains, flowers, then flower boxes, then string lights and sparkles at +3
  - faded: greying out, cracks, then a missing roof chunk and a boarded window, then the house dissolving at the edges at -3
- `PixelArtImporter` (Editor) gives anything in `Resources/Art` the art bible import settings automatically.
- Run this after `generate_sprites.py` if you run both, since it overwrites the same street files.

## Round 3 (after the Demo II playtests, Yasin)

```
pip install numpy scipy        # plus ffmpeg on your PATH (brew install ffmpeg) for the .ogg files
python tools/generate_music.py # -> Resources/Audio/music_*.ogg (title, monday..friday, shop, late)
python tools/generate_art_v2.py
```

- **Music:** one theme that falls apart over the week (warm lo-fi Monday -> minor and rainy midweek -> neon synthwave storm Friday), plus a title music box, a bossa shop track and the tutorial's rainy night. Replaces the old `music_calm` / `music_uneasy` loops.
- **Houses:** every house is its own building now (Nate's ranch + garage, June's cottage, Dana's modern box, the Parks' two-story, Theo's townhouse, Kessler's colonial, Rourke's brick rental, and her own dark little house) with a house number by the door.

## The town (`generate_town.py`)
The whole town of Bellrum, from the world atlas map, is one layout at the top of this script (world units, 1 unit = 16 px):
streets (`STREETS`), Bell Hill's switchbacks (`SWITCHBACKS`), Willow Pond (`PARK`, `POND`), Mill River and Mill Bridge
(`RIVER`, `BRIDGE`, `GATE`), crosswalks, houses (`HOUSES`), downtown buildings (`BUILDINGS`) and trees.
- Writes `Resources/Town/town.json`: the walk grid (what's road, sidewalk, crosswalk, park, hill, water, solid) and the
  terrain zones (Downtown, Willow Pond = calm, Bell Hill legs = which way the stack leans), plus every house door, tree,
  lamppost, prop, neon spot, fog puff and the streets cars drive on. `TownMap` reads it in game, `TownSetup` in the editor.
- Bakes the ground (roads, sidewalks, curbs, crosswalk stripes, the hill's contour bands, the park, pond, river and bridge)
  into `Resources/Art/Town/ground_C_R.png` (1024 px chunks, drawn over the grass), using Yasin's street tiles.
- Draws the downtown buildings (`bld_*.png`), the fog puff, the bridge gate, the unknown house past the bridge and the HUD minimap.
- Saves `tools/town_preview.png` so you can check the layout without opening Unity.
After running it, open Unity and use **Tools > Last Delivery > Build Bellrum Town** to rebuild the scene.
