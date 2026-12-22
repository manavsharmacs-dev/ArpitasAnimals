# Companion expansion: progress

Resume here instead of re-auditing. Design manual: `Claude_Companion_Design_Manual.pdf` (pages 3–24, one spread per animal). The starter package's `characters.py` lives at `tools/registry/characters.py`.

## Architecture

The app is C# on .NET 4.8 WinForms. The Python starter code is ported, not added.

| Starter piece | Where it lives here |
|---|---|
| `characters.py` / `characters.json` | `tools/registry/characters.py` → `src/Registry/characters.json`, embedded in the exe and tests. Its `EXTENSIONS` dict adds a behaviour graph, panel actions, extra clips and app info (bio, stats, speeds) per implemented animal. |
| `engine.py` `Companion` | `src/Core/GraphPet.cs`. Plays registry clips and runs the per-animal transition graph (states, durations, weights, click/startled events). This graph is the configurable personality, and it's all data. |
| Skins (palette / mask / accessory) | `SpriteSet.Recolored()` with exact colour maps from each sprite json's `palettes`. A pattern mask is a marker colour that looks identical in the default skin and is mapped differently per skin (e.g. Sheldon's Galaxy stars). Accessory layers aren't needed yet. |
| `step_toward` / `hop_position` | `GraphPet.Step` (ground) and the existing hop maths. |
| Safe window geometry | `src/App/Perches.cs` (window tops, covered parts cut out, never reads content). |
| Persistence | `state.json` → `PetSettings[id]["skin"]` (identity and skin, kept separate from animation state). |

Asset format: per animal, one strip per clip, `src/App/Art/<id>/<clip>.png` (60×50 cells, feet on row 48) plus `src/App/Art/<id>.json`. This is the same as Zorro, Bruno and Atlas. It's not the manual's per-frame folders, because the renderer already uses strips. Only the right-facing view is drawn; the engine mirrors it to face left.

Each new animal is drawn by its own `tools/<id>_art.py`, using `tools/pixelkit.py`. The script checks its clips against the registry (frame counts, every skin has a palette) before writing anything.

## Adding the next animal (checklist)

1. Add `EXTENSIONS["<id>"]` to `tools/registry/characters.py` (`implemented: True`, `app`, `graph`, `actions`), then run it.
2. Write `tools/<id>_art.py` (copy `sheldon_art.py`) covering every registry clip and a palette for every skin. Run it with `--preview`.
3. Add `<EmbeddedResource Include="Art/<id>/*.png" .../>` to `src/App/ArpitasAnimals.csproj`.
4. Add a chip colour in `MainUi.ChipColors` (optional).
5. If the animal isn't a ground walker, add its controller to `GraphPet` (see below).
6. Add tests: copy `tests/SheldonTests.cs`, which already includes the art checks.

## Status

| # | Animal | Status |
|---|---|---|
| 01 | Atlas (owl) | Done. Custom `AtlasPet` flight/perching/study/nap/fun-fact behavior plus snowy, midnight and sakura palette skins exposed through the shared Look picker. The manual's extra clips (takeoff, landing, perch, read) are covered by existing ones. |
| 02 | Sheldon (turtle) | **Proof of concept done.** All 13 registry clips, 4 skins (default, moss, desert, galaxy), transition graph retract → hidden → peek/emerge → idle, click-to-peek, hides when a chase passes, slow walk, panel (hide, snack, look picker). 11 tests. **Waiting for approval.** |
| 03 | Bubbles (dolphin) | Done. Shared aquatic controller with safe waterline, swimming bob, bounded leap/flip arcs, dive/surface movement, splash frames, four skins, panel actions and screenshot coverage. |
| 04 | Bandit (raccoon) | Done. Shared screen-edge climb controller, scurry/wander behavior, drawn-only box/apple props, four skins, panel actions and screenshot coverage. |
| 05 | Noodle (ball python) | Done. Ground slither controller, constant-length body, no-blink behavior, four skins, tongue/raise-head/coil actions and screenshot coverage. |
| 06 | Mochi (cat) | Done. Shared ground graph plus pounce hop arc, tabby/tuxedo/orange/void skins, panel actions and screenshot coverage. |
| 07 | Gilly (axolotl) | Done. Reuses the aquatic controller with slow swimming, floating, gill-wiggle and bubble actions, four skins and screenshot coverage. |
| 08 | Sprout (frog) | Done. Shared bounded hop arc with crouch/land sequence, strawberry/blueberry/golden skins, panel actions and screenshot coverage. |
| 09 | Pebble (penguin) | Done. Ground waddle plus friction-based belly slide, spin/flap/snow actions, four skins and screenshot coverage. |
| 10 | Pudding (seal) | Done. Amphibious ground scoot and aquatic float/surface behavior, ball-balance/clap actions, four skins and screenshot coverage. |
| 11 | Tater (capybara) | Done. Calm ground waddle, long lounge/social states, nibble/wake actions, four skins and screenshot coverage. |

## Known gaps / fine-tuning later
- Sheldon: the head could be a little bigger (chibi), and peek → hidden snaps rather than easing. "Come here" while he's hidden makes him walk immediately, without emerging first.
- The nibble leaf and the Zs are drawn into the frames, not as separate prop layers. They should become layers if props need to move independently.
- Front, back and 3/4 views from the manual aren't used by the renderer yet (side view plus mirroring only).
- Personalities and social behaviour are provisional. Tune them in the graph weights in `characters.py`, with no code changes.


## Art pass (2026-12-14, Claude)
Redrawn: Gilly, Mochi, Bandit, Pudding, Noodle. Signature-motion pass: Bubbles (leap, flip, dive), Pebble (belly slide, spin). Remaining polish candidates: Sprout, Pebble's flippers, Tater, and Mochi's leg length.

## Realistic pass (2026-12-14, Claude)
Tater, Pudding, Pebble, Sprout, Bandit and Bubbles redrawn in the Zorro/Bruno realistic style via `tools/realkit.py`.

## Next requested
- **Cow:** swims, and jumps out of the water together with Bubbles. Needs a 16th roster slot (the grid is full at 15). See WORKLOG.

## Mancade Windows integration

The three catalog entries are playable on feature/mancade-integration. See
[the host contract](docs/mancade/architecture.md) for the pointer input addition
and outstanding sprite work. The Windows smoke suite exercises the cottage cabinet,
all three game lifecycles and the reserved host controls.

The art integration includes all six game images from Claude’s commit 08acfdb.
The Windows host uses the cabinet animation sheets, six selection cards, motion
preference and pause, help and results panels. See docs/mancade/architecture.md
for asset and sound decisions.

Floppy Cow replaces Flappy Quacky in the first playable slot. Existing best scores carry forward via the original catalog ID. The host uses Arpa on the card, and the three games load the final sprite variants.

Windows release checks and the final desktop checklist are documented in [the release handoff](docs/mancade/release.md). The integration PR requires owner approval before publication.
