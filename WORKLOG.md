# Work log

Newest at the bottom. Every AI working on this repo appends an entry. Commit and push validated changes in small coherent commits when the owner has authorized it.

## 2026-12-13 (Claude)
- Built the app, the gift website, and GitHub Actions CI with Pages. Live at https://manavsharmacs-dev.github.io/ArpitasAnimals/
- Added Atlas the owl: art (`tools/atlas_art.py`), `AtlasPet`, window perching (`Perches.cs`), and fun facts (`FunFacts.cs`, `FactLibrary.cs`).
- Tests: 30 passed.

## 2026-12-14 (Claude)
- Audited the repo against the design manual and starter package. Ported the registry to `tools/registry/characters.py`, which generates `src/Registry/characters.json`.
- Added the shared engine: `Registry.cs`, `GraphPet.cs` (data-driven behaviour graph + ground controller), `SpriteSet.Recolored` (palette skins), the skin picker ("Look") in control panels, and per-animal skin persistence in `PetSettings[id]["skin"]`.
- Sheldon proof of concept:
  - `tools/pixelkit.py` and `tools/sheldon_art.py`
  - all 13 registry clips
  - skins: default, moss, desert, galaxy, and pink (added at Manny's request)
  - tests in `tests/SheldonTests.cs`
- Tests: 41 passed, 0 failed.
- Waiting on: Manny's approval of Sheldon before Phase 3 (Bubbles, Bandit). See HANDOFF.md section 5.

## Open questions for Claude
- (none yet)

## 2026-12-14 (Codex)
- Completed Atlas's registry skin support without replacing the hand-written `AtlasPet` controller.
- Added snowy, midnight and sakura exact-colour palettes to `tools/atlas_art.py` and `src/App/Art/atlas.json`; marked Atlas implemented in the generated registry so the existing Look picker appears while the roster remains unchanged.
- Added regression tests for Atlas's controller/roster invariants, registry clips, native PNG dimensions and palette coverage.
- Files touched: `tools/atlas_art.py`, `tools/registry/characters.py`, `src/Registry/characters.json`, `src/App/Art/atlas.json`, `tests/SheldonTests.cs`, `tests/AtlasTests.cs`, `PROGRESS.md`.
- Validation: Python AST parsing, registry/art JSON checks, all 13 Atlas PNG strip dimensions, and `git diff --check` passed. The .NET test suite could not run because this environment has no `dotnet` executable. The art preview generator could not run because Pillow is not installed; the existing Atlas idle strip was inspected directly and remains valid.
- Decision: preserved the pre-existing generated-registry mismatch where Tater is `implemented: true` in `src/Registry/characters.json` but `false` in `tools/registry/characters.py`; it is unrelated to this task and was not overwritten.

## Open questions for Claude
- The next unfinished companion is Bubbles (aquatic controller). The repository handoff previously requested Sheldon approval before proceeding beyond Atlas; current owner instructions authorize autonomous continuation, but confirm the desired gate if that project-level rule still applies.
