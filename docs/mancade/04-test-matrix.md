# Mancade Gameplay — Shared Test Matrix

Applies to all three games once implemented against Codex’s contract.

## A. Lifecycle (every game)

| Id | Case | Steps | Pass criteria |
|----|------|-------|---------------|
| L1 | Initialize | Construct + Initialize | No throw; Ready; score 0 |
| L2 | Start | Primary Pressed | Enter Playing |
| L3 | Pause | Host skips Update ≥3 frames | Simulation frozen |
| L4 | Resume | Host resumes Update | Motion/timers continue without jump > epsilon |
| L5 | Restart | New factory instance | Identical to fresh Initialize gameplay fields |
| L6 | Finished | Force fail condition | `Finished`; `Result.GameId` + `Score`; host persists once |
| L7 | Cleanup | Dispose twice | Idempotent; no leak of pooled objects |
| L8 | Repeated sessions | 50× new instances seeded | Stable score distributions; no alloc blow-up in pools |

## B. Timing / frame variability

| Id | Case | Pass criteria |
|----|------|---------------|
| T1 | Fixed 60 Hz vs 30 Hz | Positions within tolerance after same elapsed time (seeded) |
| T2 | dt=0 then normal | No NaN; no state corruption |
| T3 | dt=0.2 spike | Clamped; no tunnel-through collisions (Flappy/Banana) |
| T4 | Pause accumulates no sim time | elapsed/spawn timers unchanged while Paused |

## C. Fairness invariants (seeded stress)

| Game | Invariant | Method |
|------|-----------|--------|
| Flappy | GapHeight ≥ 76; consecutive gap Δ ≤ 70 | Generate 500 pairs |
| Banana | ≥2 safe columns each spawn; opening 4 bananas; ≤2 early coconuts | 500 spawns |
| Whack | No dual Mama; first 3 Papa; Mama Active ≥ Papa Active | 500 spawns |

## D. Score calculations

| Game | Checks |
|------|--------|
| Flappy | +1 per unique pair pass; no double count |
| Banana | +1 banana; lives on coconut; i-frame suppress |
| Whack | +2/+3 Papa; −3 Mama floor 0; empty miss 0 |

## E. Manual smoke (pre-merge)

Per game, ~2 minutes:

1. Keyboard-only clear rules.
2. Fair early game.
3. Readable fail.
4. One-press restart.
5. Pause safe.
6. Personality readable (Quacky flap, Olly catch, Papa/Mama contrast).

## F. Non-goals (do not test / do not build)

- Online leaderboards
- Monetization
- Mac/Swift ports
- ESP32 / external engines
- Future games (Fetch Frenzy, Memory Paws, Cow Conga)
