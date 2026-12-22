# Mancade presentation design

Visual design for the Mancade arcade: the cabinet in the cottage, the six-slot menu, and the art for the three launch games. Gameplay specs are in the sibling files (`../0*.md`); the host contract is `../architecture.md`.

| File | What it is |
|---|---|
| [VISUAL_SPEC.md](VISUAL_SPEC.md) | Cabinet, menu states, sprite and animation tables, palette, type, transitions, asset priorities, open questions |
| [sprite-manifest.json](sprite-manifest.json) | Sprite sizes, frame counts and timings (same strip convention as `src/App/Art/*.json`) |

Art lives in `src/App/Art/mancade/` (embedded by `ArpitasAnimals.csproj`, loaded by name through `ArcadeAssets`). Regenerate the placeholders from the repo root with `python3 tools/mancade_art.py` (standard library only).

**Status:** the cabinet, hearts, padlock and card frame exist as placeholders. Game sprites, backgrounds and the font are still to draw (see section 9 of the spec).
