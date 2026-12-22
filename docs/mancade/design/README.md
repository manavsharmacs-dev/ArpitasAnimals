# Mancade presentation design

Visual design for the Mancade arcade: the cabinet in the cottage, the six-slot menu, and the art for the three launch games. Gameplay specs are in the sibling files (`../0*.md`); the host contract is `../architecture.md`.

| File | What it is |
|---|---|
| [VISUAL_SPEC.md](VISUAL_SPEC.md) | Cabinet, menu states, sprite and animation tables, palette, type, transitions, asset priorities, open questions |
| [sprite-manifest.json](sprite-manifest.json) | **Final manifest**: every shipped PNG with load name, cell size, frames, timing, draw position, gameplay state, and integration notes |
| [previews/](previews/) | 640 x 360 mock-ups of each game state and a magnified sprite sheet |

Art lives in `src/App/Art/mancade/` (embedded by `ArpitasAnimals.csproj`, loaded by name through `ArcadeAssets`). Regenerate from the repo root with `python3 tools/mancade_art.py` (cabinet and UI) and `python3 tools/mancade_game_art.py` (game sprites and previews); both use only the standard library.

**Status:** sprites for all three games are drawn, including state variants. The renderers still draw single static images, so using the variants, reeds and holes needs the small renderer changes listed under `integration` in the manifest.
