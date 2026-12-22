# Binding notes against Codex’s published Mancade contract

> **Source of truth:** [`architecture.md`](architecture.md) + [`src/App/Mancade/ArcadeGame.cs`](../../src/App/Mancade/ArcadeGame.cs) on `feature/mancade-foundation` (merged into this branch).  
> Older provisional assumptions below are **retired** where they conflict.

## Published contract (summary)

| Item | Codex value |
|------|-------------|
| Interface | `ArpitaApp.Mancade.IArcadeGame` |
| Lifecycle | `Initialize()` → `Update(seconds, ArcadeInput)` → `Render(Graphics)` → `Dispose()` |
| Finished | `bool Finished` + `ArcadeResult Result` (`GameId`, nonnegative `Score`) |
| Input | `ArcadeInput { Held, Pressed }` over `ArcadeAction` flags: `Up Down Left Right Primary Secondary` |
| Pause / reset | **Host-owned.** Games do not implement Pause/Resume/Restart methods. Restart = new factory instance. |
| Logical size | **640 × 400**; host letterboxes + nearest-neighbor scale |
| Drawing | `System.Drawing.Graphics` in logical coords; do not dispose shared images |
| Persistence | Host stores local best scores after completion from `ArcadeResult` |
| Catalog ids | `flappy-quacky`, `banana-drop`, `whack-a-papa` |
| Game modules | `src/App/Mancade/Games/` |
| Tests | `tests/Mancade/` |
| Registration | Factories via catalog; **ask Codex** to wire `ArcadeEntry.Create` / catalog changes |

## Grok implementation layout

```
src/App/Mancade/
  ArcadeGame.cs              # Codex — do not edit without ask
  Games/
    FlappyQuackyGame.cs
    BananaDropGame.cs
    WhackAPapaGame.cs
    Shared/                  # optional AABB/pool helpers local to games
tests/Mancade/
  FlappyQuackyTests.cs
  BananaDropTests.cs
  WhackAPapaTests.cs
```

## Input mapping used by gameplay specs

| Spec language | `ArcadeAction` |
|---------------|----------------|
| MoveUp | `Up` |
| MoveDown | `Down` |
| MoveLeft | `Left` |
| MoveRight | `Right` |
| PrimaryAction | `Primary` |
| SecondaryAction | `Secondary` |

- **Press** = bit set in `input.Pressed` this frame.  
- **Hold** = bit set in `input.Held`.  
- Host clears holds on focus loss. Escape / Back / menu navigation stay in the host.

Whack-a-Papa mouse: until Codex exposes pointer→lane, games may hit-test in `Update` only if Codex later adds pointer to `ArcadeInput`. **v1 keyboard:** `Left`/`Right` change focus lane; `Primary` bonks. Request for Codex: optional lane/pointer fields or a host-side click→`Primary` on focused lane.

## Timing

- `seconds` is elapsed time; games clamp internally (`MaxDt = 0.05`) if host does not.
- Host skips `Update` while paused — games simply are not called.

## Scoring

- Expose live score via fields for HUD if Codex later asks; **required** path is `Finished == true` and `Result` with catalog `GameId` and `Score >= 0`.
- Do not touch filesystem or network.

## Still ask Codex before changing

1. Catalog `Create` factory registration for each game.
2. Any addition to `ArcadeInput` (pointer, lane index).
3. Shared HUD hooks beyond `Graphics` drawing inside the game.
4. Asset loading helper for Claude’s `src/App/Art/mancade/` images.

## Retired assumptions

- Custom `IGameContext`, game-owned Pause/Resume/Restart APIs.
- Design resolution 480×320 → use **640×400** (scale prior tables by `640/480` and `400/320`, or keep ratios from center).
- Game ids `mancade.flappy_quacky` → use **`flappy-quacky`** (etc.).
- Confirm/Back/Pause as game actions → host concerns.
