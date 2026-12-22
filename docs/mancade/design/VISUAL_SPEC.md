# Mancade Visual Spec

**Status:** design spec plus rough P0 placeholder sprites in `src/App/Art/mancade/`. This is the early design. For shipped files, sizes, frames, timings and integration, `sprite-manifest.json` wins.

## 0. Existing art and conventions
- Windows app: `src/` (C# WinForms, .NET Framework 4.8). The Mac Swift side is out of scope.
- Sprite sheets are horizontal strips, one PNG per clip, plus `<name>.json` `{cellW, cellH, groundY, anchorX, anims{clip:{frames,seconds}}}`. Quacky = 16x16 cells (idle 6, walk 2, run 2, fly 4, talk 2, sleep 1). Olly = 64x64 cells (idle 6, sit 4, walk 4, run 4, sleep 1). Quacky's clip is also the "fly" source — reuse it.
- Mama Soni has a `mad` clip; Papa Soni has `laugh`/`smile`/`hug`/`pet` but no `mad`. Both ship in outfit variants (mama: pink/saffron/teal; papa: denim/olive/tan). VERIFIED in `ArpitasAnimals-family/src/App/Art/{mama,papa}.json`: cells are **120x112, groundY 107, anchorX 60, `fine: 2`** (drawn at half-size art pixels, i.e. ~60x56 at normal density), 4-10 frames per clip. Outfits map `default`->pink (Mama) / tan (Papa). Mama clips: idle 10, walk 4, pet 2, hug 1, laugh 4, smile 1, swim 4, mad 4, swing 3. Papa: same minus mad/swing.
- `things/banana.png` is 12x8 and exists. No coconut yet.
- Rendering: `Theme.Setup` uses NearestNeighbor + PixelOffsetMode.Half. Cottage = scale 2 (W132 H104 art px), animals' homes = 1.5. UI font = Segoe UI bold in px; palette in `Theme.cs` (Crimson, Cream, Ink, Gold, Green, BgTop/BgBottom pink gradient).
- Note: the Soni art lives on the `family` branch, not on `main`. The integration owner needs to confirm the base branch.

## 1. Pixel scaling
- The host contract (`docs/mancade/architecture.md`) renders games into **640 x 400 logical units**, letterboxed with nearest-neighbour scaling. The bottom **40 logical units are reserved for host controls**.
- Arcade art is authored on a **320 x 200 art-pixel canvas drawn at exactly 2x**. Usable play area: 320 x 180 art px; the bottom 20 art px belong to the host. Never draw at a fractional scale.
- Exception, matching the gameplay specs: Quacky (16 x 16) is drawn at **3x** (48 x 48 logical; the Floppy Cow spec assumes ~48 x 40). Characters only, never background tiles.
- Cottage-room art (the cabinet) is drawn at 4x by `CottageUi` into its 960 x 600 view.
- Safe margin 8 art px on all sides.

## 2. Palette (reused, plus arcade-only colours)
Reuse Theme values: Crimson(150,24,40), CrimsonDark(98,12,24), Cream(255,250,244), CreamText(255,236,214), Ink(92,52,44), Gold(246,196,64), Green(96,170,92), Red(214,40,58), Locked(240,226,218)/LockedText(170,140,130).
New arcade-only (all warm, no pure black/white):
| name | hex | use |
|---|---|---|
| ScreenNight | #2A1830 | cabinet screen / menu bg |
| ScreenMid | #4A2850 | menu panels |
| Glow | #FF9EC0 | cabinet glow, selection ring |
| ReedGreen | #5E9E5A | Floppy Cow reeds (mid) |
| ReedDark | #3C6E44 | reed shade |
| WaterBlue | #8CC8E0 | Floppy Cow bg, hole highlights |
| Coconut | #7A4A2E | coconut base |
Max 16 colors per sprite, 1px #3a2630 (the cottage outline colour, NOT Theme.Ink) outline on characters only; props get a darker-shade outline.

## 3. Typography
- Prefer an original 5x7 bitmap font in the atlas (`font5x7.png`, ASCII 32-126, 1px spacing), drawn by the arcade renderer, so text is crisp at integer scales. Fallback if the integration owner declines: Segoe UI Bold at 16/24/40 px, no anti-aliased tiny text.
- Sizes (at the 2x canvas): a 5 x 7 glyph is 10 x 14 logical units. Use it for body text and hints (never smaller), 2x of it (20 x 28 logical) for titles and score digits.
- Hierarchy: Title (Gold, shadow Ink) > selected item (Cream on Crimson) > other items (CreamText) > hints (InkSoft on ScreenMid). Hint text always one line, max 32 chars.

## 4. Cabinet (in the cottage)
Cell **26 x 35 art px**, exactly `Cabinet.Bounds` (104 x 140 at 4x) in the cottage room. The body is 24 x 34 with a 1 px margin. Hover is a brighter screen and marquee, not an outline, so nothing leaves the cell. It stays small next to the fireplace and does not dominate the room.
Look: warm wood body in the room's browns (sampled from `cottage_room.png`), rounded top, red marquee with gold lights (letters are a stand-in until the font decision), 14 x 10 screen (ScreenNight), joystick and two round buttons on a rose panel, and a 6 x 3 coin door with a heart-coloured slot. "INSERT LOVE" does not fit at this size, so the heart and coin slot carry the joke.
Sheets (26 x 35 cells, one flat PNG strip per state in `src/App/Art/mancade/`, listed in `sprite-manifest.json`):
| state | frames | seconds/frame | notes |
|---|---|---|---|
| idle | 1 | - | screen shows static attract icon (tiny banana) |
| glow | 4 | 0.5 | screen + marquee pulse Glow <-> ScreenMid, loops; only 2 colors change |
| hover | 2 | 0.2 | marquee brightens, 1px outline Glow around cabinet |
| activated | 4 | 0.08 | screen flashes Cream once, buttons depress, heart pops from coin slot |
| transition | n/a | see 7 | uses `activated` last frame, then zoom (engine-side, no new art) |
| return | 3 | 0.1 | screen fades ScreenNight, glow resumes |
That is 6 strips, ~15 cells total. Minimal.

Ambient (all optional, off when the user disables Mancade extras; each triggers at most once per ~10 min and never while another visit is active):
1. Quacky "watches": uses existing `idle` clip, flipped to face the cabinet, head-tilt via existing `talk` clip 1 frame. No new art.
2. Papa Soni sneaks up and nudges Mama Soni's glow-lit seat; Mama uses existing `mad` clip. No new art.
3. Olly presses the cabinet's side, cabinet plays `hover` once.

## 5. Arcade menu (320 x 200 art canvas, drawn at 2x)
Layout:
- Top: title bar y 6-24, "MANCADE" Gold centred, small hearts at both ends.
- Grid 3 columns x 2 rows, each card **88 x 52**, gutters 8, origin x 20, y 30 (rows at y 30-82 and 90-142; 3x88+2x8 = 280, margin 20).
- Card contents: top 36 px = key art thumbnail (see 6), bottom 16 px = name label. Row 1 = available games (Floppy Cow, Banana Drop, Whack-a-Papa), row 2 = locked (Fetch Frenzy, Memory Paws, Cow Conga).
- Hint bar y 148-176 (the host owns y 180-200): hint text left (`ARROWS MOVE  ENTER PLAY  ESC BACK`), high score of focused game right.
Controls: arrows/WASD move focus (wraps), Enter/Space/click = select, Esc = back to cottage, mouse hover moves focus, Tab cycles. Gamepad later: D-pad = arrows, A = Enter, B = Esc, Start = pause. Navigation is a pure grid index (0-5) in logic so a gamepad is just another input source.
States (card):
| state | look |
|---|---|
| default | ScreenMid fill, 1px Ink border, name CreamText |
| hover/focus | 2px Glow border, card lifts 1 art px, name Cream on Crimson |
| selected | border Gold, thumbnail 1 frame of "happy" animation, 0.12s press scale 0.97 (skip in reduced motion) |
| locked | Locked fill, LockedLine border, thumbnail replaced by padlock 12x12 glyph, label "COMING SOON" in LockedText. Focusable but Enter plays a soft "nope" bounce (2px horizontal, 0.15s) — no error dialog |
Overlays (all share one **panel 200x110, centred**, ScreenNight 90% alpha, Cream 2px frame, Crimson title strip):
- Instructions: game name, 3 icon+text lines max, "PRESS ENTER". Shown first run per game, then `?` toggles it.
- Pause: PAUSED / RESUME / RESTART / BACK TO MENU (list nav).
- Game over: "GAME OVER" (Crimson), SCORE, BEST, RETRY / MENU.
- New high score: "NEW BEST!" Gold, score count-up, 8 pixel hearts burst; RETRY / MENU.
- Return to cottage: Esc from menu -> exit transition (section 7).
No flashing >2 Hz anywhere, no full-screen white flashes. Focus must be visible without colour alone (border thickness + lift).

## 6. Sprites and animations — first three games
Standard: one strip PNG per clip + the shared `sprite-manifest.json`. Reused existing art is marked REUSE; NEW means to draw.

### Floppy Cow (formerly Flappy Quacky; play area 320 x 180, scrolls left)
The hero is now **Arpa the cow** (`arpa`, `arpa-down`, `arpa-hit`, 24 x 20 art px, see `sprite-manifest.json`). The Quacky rows below are the superseded first design; the reed, background and score-feedback rows still apply.

| asset | size | frames | notes |
|---|---|---|---|
| quacky fly | 16x16 | 4 @0.09s | REUSE `quacky/fly.png`, drawn 3x |
| quacky idle (menu/pre-start) | 16x16 | 6 @0.35 | REUSE |
| quacky hit | 16x16 | 3 @0.08 | NEW: eyes squeezed shut X, feathers pop, then tumble (rotate in engine, no extra art) |
| reed top/bottom | 32 x variable (64 logical; collision 60) | body tile 32x8 + cap 32x10 | NEW: reeds as obstacle pair; cattail head on cap. Gap size is gameplay-owned |
| reed sway (decor) | 8x24 | 3 @0.4 | NEW fg grass, no collision, 2 rows max |
| bg far | 320x180 | tiling 160 wide | NEW pond sky, WaterBlue->cream gradient, 3 colors; scroll 0.2x |
| bg mid | 320x60 | tiling | NEW reed line silhouette ReedDark; scroll 0.5x |
| fg | 320x20 | tiling | NEW water/grass edge, scroll 1.2x |
| score pop | text | - | "+1" Gold 5x7, rises 6px over 0.4s, fades |
Score feedback: counter top-centre, 2x; milestone every 10: counter pulses (scale 1.15, 0.2s) and one tiny heart rises from Quacky.

### Banana Drop
| asset | size | frames | notes |
|---|---|---|---|
| olly idle | 64x64 | 6 | REUSE (menu/pre-start) |
| olly move L/R | 64x64 | 4 @0.15 | REUSE `walk` (flip for left); `run` @0.08 when speed boosted |
| olly catch | 64x64 | 3 @0.07 | NEW: arms up, grabs, grin; returns to idle |
| olly hurt | 64x64 | 3 @0.1 | NEW: coconut bonk, stars circle head, 0.3s invulnerable blink at 4 Hz |
| banana | 12x8 | 1 (+3 spin @0.12 optional) | REUSE `things/banana.png`; spin frames deferred |
| golden banana | 12x8 | 1 | NEW recolor Gold, 2px sparkle |
| coconut | 12x12 | 2 @0.2 (wobble) | NEW, Coconut brown + face-less to stay unscary |
| bg | 320x180 | 1 + palm fronds tile | NEW jungle canopy, ScreenMid-to-green, low contrast so falling items pop |
| ground strip | 320x14 | 1 | NEW |
Difficulty feedback: speed tiers every 20 pts show a "FASTER!" tag (Gold, 0.8s, no flash) and the canopy sways 1px; lives = 3 heart icons (8x8, Red/empty Locked).

### Whack-a-Papa
| asset | size | frames | notes |
|---|---|---|---|
| hole | 40x20 | 1 back + 1 front lip | NEW, two layers so a character pops between them. Three holes in a band at y 140-340 logical (see `03-whack-a-papa.md`) |
| papa bust pop-up | 32x32 | rise 3, up-idle 2, whacked 3, hide 2 | NEW. The full Soni sheets (120x112, `fine:2`) are far too big and a different pixel density for a 40px hole, so draw dedicated busts at arcade density using `papa/tan-smile` and `laugh` as the likeness reference. Do NOT downscale the existing sheets (breaks pixel crispness). Whacked = swirl eyes + hat askew |
| mama bust pop-up | 32x32 | rise 3, up-idle 2, whacked(angry) 3, hide 2 | NEW bust, matched to `mama/pink-mad` for the angry frame |
| mallet | 24x24 | idle 1, swing 3 @0.04 | NEW toy mallet, Crimson head with heart |
| hit star | 12x12 | 3 @0.05 | NEW burst |
Distinguishing rule (fairness): Papa = **tan outfit variant, mischievous grin, jaunty hat, rises with a little bounce**. Mama = **pink outfit variant (default), hair/dupatta silhouette (no hat), a pink heart badge floating above her head every frame (always visible), rises slowly and steadier**. Colour is never the only cue: shape (hat vs hair bun/dupatta), heart badge, and a different rise sound/motion. Hitting Mama: she plays `mad`, -1 life, screen does a 2px shake (skipped in reduced motion). Humour stays affectionate: Papa pokes out his tongue, Mama wags a finger.

## 7. Transitions and effects (timings for the host to implement)
| name | duration | spec | reduced-motion |
|---|---|---|---|
| Entrance zoom | 0.6s | cottage view eases (cubic out) to cabinet screen, scale 1->~6, then crossfade 0.15s to menu | instant 0.15s crossfade |
| Menu in | 0.25s | cards fade in, stagger 0.03s | instant |
| Selection | 0.12s | border/lift snap | colour/border change only |
| Game start | 0.4s | iris-wipe from centre in pixel-stepped circle (8 steps) | crossfade 0.2s |
| Score | 0.4s | float-up text | static number tint 0.2s |
| Game over | 0.5s | screen dims to ScreenNight 60%, panel drops 8px in 0.25s | panel appears |
| New high score | 1.2s max | 8 hearts burst + Gold title shimmer 2 Hz max | static Gold title + hearts shown, no motion |
| Exit | 0.5s | reverse of entrance zoom | 0.15s crossfade |
Reduced motion = one setting `arcade.reducedMotion` (also follow Windows `SystemParameters.ClientAreaAnimation` = false). Nothing animates during gameplay except gameplay objects and the small feedback above; transitions never block input for more than 0.6s, and Esc skips any transition.

## 8. Integration (contract published in `docs/mancade/architecture.md`)
This branch touches only `docs/mancade/design/`, `src/App/Art/mancade/` and `tools/mancade_art.py`.
- **Loading:** `ArcadeAssets.Load(name)` reads the embedded resource `ArpitasAnimals.Art.mancade.<name>.png` (lower-case letters, digits, `-`, `_`; at most 64 characters). `ArpitasAnimals.csproj` already embeds `Art/mancade/*.png`, so sprites are flat PNGs named `<sprite>-<state>.png`. Frame counts and timings are in `sprite-manifest.json` for game code to mirror.
- **Cabinet:** `Cabinet.Draw` currently paints rectangles. Using the new sprites means drawing the `cabinet-*` strips into `Cabinet.Bounds`. That file belongs to the integration owner, so the swap is requested, not made.
- **Menu and overlays:** drawn by the host (`ArcadeWindow`). Section 5 is the layout, at 2x in the 640 x 400 view with the bottom 40 units left to the host.
- **Reduced motion:** needs a host setting that is not in the contract yet.
- **Audio cue names needed:** select, nope, catch, hit, pop, highscore.

## 9. Minimum asset list, priority order
P0, placeholders done in `src/App/Art/mancade/`: cabinet (idle, glow, hover, activated, return), full and empty heart, padlock, 9-slice card frame (4 states).

P0, still to draw (unblocks the games):
1. `font5x7` bitmap font, or confirm Segoe UI
2. Quacky hit (3), reed pair tiles (2)
3. Olly catch (3), hurt (3), coconut (2), hole back/front (2), mallet (4)
4. Papa and Mama busts, 10 cells each, new art (the existing sheets are 120 x 112, `fine:2`, too big)

P1: backgrounds (3 Floppy Cow layers, 1 Banana, 1 Whack), golden banana, hit star, score FX.
P2: menu thumbnails (6, one in-game frame each), cottage ambient behaviours, banana spin.

Roughly 70 new frames plus 6 backgrounds; everything else is reused.

## 10. Open questions
Gameplay owner: Banana Drop item sizes (12 x 8 and 12 x 12 art px assumed) and Whack-a-Papa pop-up timings, so frame counts can match.

Integration owner:
1. Will `Cabinet.Draw` switch to the sprite strips, and who owns the hover/activate animation timing?
2. Font: a bitmap 5x7 PNG through `ArcadeAssets`, or Segoe UI through `Theme.F`?
3. Where does the reduced-motion setting live?
4. The Mama and Papa sheets are 120 x 112 with `fine: 2`, so the busts are new art. Is that acceptable, or should the arcade load the existing sheets?

## 11. Cottage room facts (verified)
- Interior: `src/App/Art/homes/cottage_room.png`, 240 x 150 art px drawn at 4x (960 x 600). Hotspots in `CottageUi`: frame (80,13,76,57), plaque (92,79,52,8), calendar (181,9,38,33), letter (24,73,24,15), window (15,18,38,40). The cabinet sits at art px (206, 99.5).
- Room palette: outline #3a2630, wood #8a5232 / #b5764a / #cb8f5c, rose #e4697a, gold #e0a93c, cream #fff7ea, red #b8283e.
