# Tools

Scripts that generate the game's art and audio. Run them from the repo root (the folder with `LastDelivery` and `docs`).

```
pip install pillow numpy
python tools/generate_sprites.py    # -> LastDelivery/Assets/Art/Bellrum/*.png and Resources/Art/*.png (enemies, pick-ups)
python tools/generate_audio.py      # -> LastDelivery/Assets/Resources/Audio/*.wav
python tools/generate_ui_art.py     # -> LastDelivery/Assets/Resources/Art/UI/*.png (menus, notebook, HUD icons)
```

Both overwrite the existing files, so commit or back up anything you edited by hand first. Unity reimports the files when you switch back to it.

## Sprites (`generate_sprites.py`)
- **Houses:** edit the `HOUSES` dictionary (wall color, roof color, clue prop). Each house is drawn in three states (`vivid`, `normal`, `faded`) and two views: the front (north side of the street) and `_back` (south side, where we see the back of the house). Prop options: `garden`, `bikes`, `posters`, `nosolicit`, `forrent`, `scooter`, `hoop`, `cactus` (add new ones in `draw_house`).
- **A new house** also needs an entry in `TestStreetSetup.cs` (`Houses` list), its clue and notes in `StoryData.cs`, then **Tools > Last Delivery > Build Bellrum Street**.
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
