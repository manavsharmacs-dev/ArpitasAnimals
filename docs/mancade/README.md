# Mancade — Gameplay Specifications (Grok)

**Owner:** Senior Gameplay Engineer (Grok)  
**Platform:** Windows · C# WinForms · .NET Framework 4.8  
**Branch:** `feature/mancade-gameplay`  
**Status:** Specs ready against Codex’s published `IArcadeGame` contract (`feature/mancade-foundation` merged). Implementation next.

## Games (approved)

| # | Id | Title | Character(s) | Session target |
|---|----|-------|--------------|----------------|
| 1 | `flappy_quacky` | Flappy Quacky | Quacky | 30–90 s |
| 2 | `banana_drop` | Banana Drop | Olly | 30–90 s |
| 3 | `whack_a_papa` | Whack-a-Papa | Papa Soni, Mama Soni | 30–90 s |

Future slots (Claude menu only; **do not implement**): Fetch Frenzy, Memory Paws, Cow Conga.

## Document map

| File | Contents |
|------|----------|
| [architecture.md](architecture.md) | **Codex** published Windows host contract |
| [00-engine-contract-assumptions.md](00-engine-contract-assumptions.md) | Grok binding notes vs published `IArcadeGame` |
| [01-flappy-quacky.md](01-flappy-quacky.md) | Full Flappy Quacky design |
| [02-banana-drop.md](02-banana-drop.md) | Full Banana Drop design |
| [03-whack-a-papa.md](03-whack-a-papa.md) | Full Whack-a-Papa design |
| [04-test-matrix.md](04-test-matrix.md) | Shared automated + manual test matrix |

## Collaboration boundaries

**Grok owns:** game modules, balancing constants, game-specific logic, scoring/difficulty, gameplay tests.

**Codex owns:** shared engine, WinForms host, cottage/Mancade shell, high-score persistence, input mapping, audio/render adapters, release.

**Claude owns:** cabinet/menu art, character game sprites, VFX presentation, audio cue assets, visual readability.

Grok does **not** modify: shared engine, main form, cottage rendering, score persistence, OllyCore/QuackyArt packages beyond consuming public types.

## Design principles (all three)

1. One clear verb per game; abstract input actions only (`PrimaryAction`, `MoveLeft`, …).
2. Delta-time simulation; no frame-count physics.
3. Configurable constants in one place per game (`*Config` static class or sealed config object).
4. Seeded RNG for tests; production uses host-provided or local `Random`.
5. Fair spawn rules that forbid impossible layouts.
6. Instant restart; score reports to Codex’s local high-score API.
7. No monetization, ads, online leaderboards, or play limits.
8. Keyboard accessible; mouse optional where relevant; DualSense-ready via action layer.

## Implementation order (after Codex contract)

1. Shared stub adapters matching published contract (thin; no parallel engine).
2. Flappy Quacky + tests.
3. Banana Drop + tests.
4. Whack-a-Papa + tests.
5. Balance pass using documented tuning table; parameter changes only.
