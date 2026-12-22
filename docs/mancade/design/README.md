# Mancade presentation design

Visual design for the Mancade arcade: the cabinet in the cottage, the six-slot menu, and the art for the three launch games. Gameplay specs are in the sibling files (`../0*.md`); the host contract is `../architecture.md`.

| File | What it is |
|---|---|
| [VISUAL_SPEC.md](VISUAL_SPEC.md) | Cabinet, menu states, sprite and animation tables, palette, type, transitions, asset priorities, open questions |
| [asset-manifest.md](asset-manifest.md) | Every shipped PNG: size, frames, load name, game, what it replaces, integration notes |
| [previews/](previews/) | Magnified sprite sheet and mock-ups of the three games with the new art |

Art lives in `src/App/Art/mancade/` (embedded by `ArpitasAnimals.csproj`, loaded by name through `ArcadeAssets`). Regenerate from the repo root with `python3 tools/mancade_art.py` (cabinet and UI) and `python3 tools/mancade_game_art.py` (game sprites and previews); both use only the standard library.

**Status:** the six game sprites replace the placeholders in all three games. Cabinet, hearts, padlock and card frame exist as placeholders the host does not use yet. Animation frames, reeds, backgrounds and the font are still to draw.
