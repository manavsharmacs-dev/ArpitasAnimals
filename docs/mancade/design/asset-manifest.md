> Historical static-sprite handoff. Use [the final manifest](sprite-manifest.json) for the current Floppy Cow lineup and asset names.

# Mancade asset manifest

Every file is a flat PNG in `src/App/Art/mancade/`, embedded as `ArpitasAnimals.Art.mancade.<name>.png` and loaded with `ArcadeAssets.Load("<name>")`. Art is authored at 1 art pixel = 2 logical units; the games stretch each image to the rectangle in "Drawn at", which is an exact 2x, so pixels stay square. Regenerate with `python3 tools/mancade_game_art.py` (cabinet and UI pieces: `python3 tools/mancade_art.py`).

## Game sprites (replace the placeholder shapes today)

| Load name | File | Pixels | Frames | Drawn at (logical) | Used by | Replaces |
|---|---|---|---|---|---|---|
| `quacky` | quacky.png | 24 x 20 | 1 (wing up) | 48 x 40 at (QuackyX-24, QuackyY-20) | Flappy Quacky | yellow ellipse |
| `olly` | olly.png | 28 x 32 | 1 (arms up to catch) | 56 x 64 at (OllyX-28, OllyY-56) | Banana Drop | orange ellipse |
| `banana` | banana.png | 16 x 16 | 1 | 32 x 32 (BananaR 16) | Banana Drop | yellow circle |
| `coconut` | coconut.png | 18 x 18 | 1 | 36 x 36 (CoconutR 18) | Banana Drop | brown circle |
| `papa` | papa.png | 40 x 50 | 1 (cheeky grin) | 80 x 100 at (laneX+20, bodyY) | Whack-a-Papa | tan ellipse |
| `mama` | mama.png | 40 x 50 | 1 | 80 x 100 at (laneX+20, bodyY) | Whack-a-Papa | pink ellipse |

All hitboxes are unchanged (Quacky 36 x 28, reed width 60, lane x 70 / 260 / 450). Every image is a bust or sprite with transparent edges and a 1 px outline in the cottage outline colour (#3a2630).

## Fairness: Mama vs Papa

| | Papa Soni | Mama Soni |
|---|---|---|
| Hair | short, black, cropped | long, wavy, brown, reaches the shoulders |
| Face | full black beard, big toothy lopsided grin, one raised brow | no beard, soft closed smile, bindi, blush |
| Clothes | tan collared shirt | pink kurta with gold trim and a red heart brooch |
| Extra | none | gold jhumka earrings and her velna (rolling pin) held up beside her |
| Silhouette | narrow head, wide square shoulders | tall, wide hair frame that reaches the bottom of the image |

They differ in silhouette, colour and props, so colour is never the only cue. Both are glasses-wearing, which matches the originals.

## Cabinet and menu pieces (from the earlier pass, not yet used by the host)

| File | Pixels | Frames | Notes |
|---|---|---|---|
| `cabinet-idle` | 26 x 35 | 1 | = `Cabinet.Bounds` / 4 |
| `cabinet-glow` | 104 x 35 | 4 | 0.5 s per frame, loops |
| `cabinet-hover` | 52 x 35 | 2 | 0.2 s per frame |
| `cabinet-activated` | 104 x 35 | 4 | 0.08 s per frame, plays once |
| `cabinet-return` | 78 x 35 | 3 | 0.1 s per frame, plays once |
| `heart-full`, `heart-empty` | 8 x 8 | 1 | lives and score icons |
| `padlock` | 12 x 12 | 1 | locked game slots |
| `card-9slice` | 96 x 24 | 4 states | 24 x 24 each (default, focus, selected, locked), 8 px corners |

Reduced motion: the game sprites are static, so nothing loops. For `cabinet-glow` the host should show only the first frame when reduced motion is on (or when Windows animations are off).

## Integration notes

Nothing below needs a contract change. These are optional swaps for the code owners.

- **Games already work:** the six names above are the ones the games request, so the sprites appear with no code change.
- **Whack-a-Papa (gameplay owner):** the bust ends in a flat edge, so it looks cut off when it rises out of the hole. Drawing the hole's front half after the sprite (the lower arc of the hole ellipse) would hide that. The existing focus rectangle (`x-8, 100, 136, 190`) already encloses the sprite, so the lane highlight needs no new art.
- **Banana Drop (gameplay owner):** Olly's feet end at `OllyY + 8` (318), while the ground band starts at `PlayH - 24` (336), so he stands about 18 logical units above the ground. Moving the band up or `OllyY` down would plant him; that touches gameplay layout, so it is left to you.
- **Flappy Quacky (gameplay owner):** the reeds and sky are still rectangles. A reed top/bottom sprite and a pond background are the next art to draw if wanted; they need a few lines in `FlappyQuackyGame.Render`.
- **Host (integration owner):** `Cabinet.Draw` can be replaced by drawing `cabinet-idle` (or the `cabinet-glow` frames) into `Cabinet.Bounds`; hover uses `cabinet-hover`. Menu cards can use `card-9slice`, `padlock` and the hearts. The host buttons strip is unchanged.

## Not drawn yet

Per-game animation frames (flap, catch, hurt, bonk), reeds, backgrounds, holes, the 5x7 bitmap font, menu thumbnails. The games load a single image per name today, so extra frames need either new load names (for example `quacky-flap`) or a small change in the games.

## Provenance

All art is original, drawn procedurally by `tools/mancade_game_art.py` and `tools/mancade_art.py` (standard library only). Character likenesses follow the existing Quacky, Olly, Mama and Papa art in this repo; no third-party sprites or Flappy Bird / Whac-A-Mole assets were used.
