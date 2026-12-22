# Provisional Codex Engine Contract Assumptions

> **Status:** ASSUMPTIONS — replace with Codex’s published contract when available.  
> Games must compile against the **published** names/signatures. If Codex differs, Grok adapts game modules only; do not fork a parallel engine.

## 1. Proposed module layout

```
src/
  Mancade/
    Contract/          # thin wrappers / aliases if Codex publishes elsewhere — prefer Codex types
    Games/
      FlappyQuacky/
      BananaDrop/
      WhackAPapa/
    Shared/            # game-local helpers only (AABB, seeded RNG wrapper) — no host UI
tests/
  Mancade/
    FlappyQuackyTests.cs
    BananaDropTests.cs
    WhackAPapaTests.cs
```

Exact paths follow Codex’s choice. Grok will not create a second host loop.

## 2. Required game lifecycle interface

Games expose a single class implementing Codex’s game interface. Expected capabilities:

| Capability | Purpose |
|------------|---------|
| `Initialize(IGameContext ctx)` | Bind playfield size, assets hooks, score reporter, RNG seed |
| `Update(double dt)` | Simulate; `dt` in seconds, clamped by host (e.g. 0…0.05) |
| `Render(IGameRenderer r)` | Issue draw commands / sprite requests — **no** WinForms controls inside games |
| `Pause()` / `Resume()` | Freeze/unfreeze simulation clock; retain state |
| `Restart()` | Full reset to Ready/Playing without reallocating pools if possible |
| `HandleAction(GameAction action, ActionPhase phase)` | Press / Hold / Release |
| `GetScore()` / score events | Current run score for HUD + high-score submit |
| `IsGameOver` / `OnGameOver` | Terminal state signal |
| `Dispose()` / `Cleanup()` | Deterministic teardown |

### Suggested state enum (game-local, mirrored in HUD)

```
Ready → Playing → Paused → Playing
                 ↘ GameOver → Ready (via Restart / Confirm)
```

`Ready` may be a 1-beat countdown or immediate play on first `PrimaryAction` — per-game choice documented below.

## 3. Abstract input actions

Games **only** consume these actions (device mapping is Codex):

| Action | Typical keyboard | Typical mouse | DualSense (future) |
|--------|------------------|---------------|--------------------|
| `MoveLeft` | A / ← | — | D-pad / stick left |
| `MoveRight` | D / → | — | D-pad / stick right |
| `MoveUp` | W / ↑ | — | D-pad / stick up |
| `MoveDown` | S / ↓ | — | D-pad / stick down |
| `PrimaryAction` | Space / Enter | LMB | × / R2 |
| `SecondaryAction` | Shift | RMB | ○ |
| `Confirm` | Enter | LMB on UI | × |
| `Back` | Esc | — | ○ / Options back |
| `Pause` | P / Esc* | — | Options |

\*Esc routing: Codex decides Pause vs Back when paused/menu. Games treat `Pause` as toggle request while `Playing`/`Paused`.

**Pointer:** For Whack-a-Papa, Codex may also deliver `PointerDown(x,y)` / lane hit tests. Games should accept **either** lane actions (`MoveLeft`/`MoveRight`/`PrimaryAction` on focused lane) **or** pointer hits mapped by Codex to a lane index via `HitLane(int)` if provided. Prefer a `BonkLane(int lane)` method on the game if Codex supplies pointer→lane.

## 4. Timing model

- Host calls `Update(dt)` with real elapsed seconds.
- Games must tolerate variable `dt` (30–120 Hz targets, hitch spikes).
- Clamp internal integration: `safeDt = Min(dt, MaxDelta)` with `MaxDelta = 1/20` (0.05 s) default.
- No `Thread.Sleep` in games; no background workers; no unbounded `new` in hot paths (pool obstacles/objects).

## 5. Coordinate space

- Logical playfield: origin **top-left**, **y-down**, units = logical pixels (match GDI+/sprite sheets Claude delivers).
- Default logical size request: **480 × 320** (scales with host). Games read `ctx.Width` / `ctx.Height` and scale params from design resolution.
- Collision uses AABB in logical space. Hitboxes inset from art bounds for fairness (per-game).

> Note: Desktop pets use y-up in OllyCore. Mancade playfields are independent and y-down unless Codex mandates otherwise. **Follow Codex.** Specs below assume y-down.

## 6. Scoring & high scores

- Games maintain `int Score` (≥ 0 unless a game explicitly allows negative — Whack-a-Papa floor is 0).
- On GameOver, call Codex reporter once: `ctx.Scores.Submit(gameId, score)`.
- Games do **not** read/write disk.
- New high-score presentation is Claude/Codex HUD.

Game ids (stable strings):

- `mancade.flappy_quacky`
- `mancade.banana_drop`
- `mancade.whack_a_papa`

## 7. Presentation hooks (Claude / Codex)

Games raise lightweight events; they do not load PNGs themselves if Codex provides an asset service:

| Hook | Examples |
|------|----------|
| `PlaySfx(string id)` | `flap`, `pass`, `bonk`, `miss`, `banana`, `coconut`, `game_over`, `ui_confirm` |
| `PlayAnim(string actor, string clip)` | Quacky `flap`/`hit`, Olly `catch`/`ouch`, Papa `pop`/`bonked`, Mama `pop`/`oops` |
| `FlashFeedback(FeedbackKind)` | Score+ popup, penalty flash, heart |

If Codex instead requires games to call `renderer.DrawSprite(...)`, games will do that with asset ids from Claude’s manifest.

## 8. Fairness utilities (game-local)

Shared helpers living under Grok modules (not engine):

- `Aabb.Intersects`
- `ObjectPool<T>`
- `SeededRandom` (or wrap `OllyCore.Rng` with injectable `Random` for tests)
- Difficulty lerp helpers: `Lerp(a,b,t)`, `Smoothstep`

## 9. Open questions for Codex (blocking implementation)

1. Exact interface type name and namespace (`IMancadeGame`?).
2. y-up vs y-down playfield.
3. Whether pointer hits are remapped to lanes before reaching games.
4. Score submit API + whether score can update live each point.
5. Asset/draw API vs event hooks.
6. Pause ownership (host vs game).
7. Max `dt` clamp responsibility.
8. Assembly / csproj placement for game modules.

## 10. Change-request protocol

If an engine gap blocks fairness or input abstraction, Grok files a short report:

- Title, repro steps, expected vs actual, proposed interface delta, non-goals.
- No unilateral engine edits.
