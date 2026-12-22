# Game 1 — Flappy Quacky

**Game id:** `mancade.flappy_quacky`  
**Character:** Quacky (duck)  
**Fantasy:** Guide Quacky through gaps in reeds by flapping. Short, bouncy, fair.

Design resolution: **480 × 320**. All positions scale with `scale = playfield.Width / 480`.

---

## 1. Core gameplay loop

```
Ready: Quacky bobbing mid-left; reeds frozen off-screen or first pair staged.
  └─ PrimaryAction (press) → Playing; apply first flap; start scroll.

Playing each tick:
  1. Integrate gravity into vertical velocity; clamp max fall speed.
  2. On PrimaryAction press → set flap velocity (edge-triggered; no hold boost).
  3. Move Quacky vertically; keep X fixed in world (camera/world scrolls).
  4. Scroll reeds left at current scroll speed.
  5. Spawn next reed pair when spacing elapsed (fair gap rules).
  6. Score +1 when Quacky’s X crosses a reed pair’s X (once per pair).
  7. Collide Quacky’s hitbox vs reed AABBs and ceiling/floor; → GameOver.
  8. Advance difficulty from score / elapsed time.

GameOver: freeze scroll; play hit reaction; await Restart/Confirm.
Restart: full reset → Ready (or immediate Playing if Codex prefers).
```

**Feel target:** first death teaches timing; skilled runs last ~60–90 s.

---

## 2. Input actions

| Action | Phase | Effect |
|--------|-------|--------|
| `PrimaryAction` | Press | Flap (set `vy = FlapVelocity`). In Ready, also starts run. In GameOver, Restart. |
| `PrimaryAction` | Hold/Release | Ignored for physics (no continuous thrust). |
| `Pause` | Press | Toggle pause while Playing. |
| `Confirm` | Press | Restart from GameOver; same as PrimaryAction on GameOver. |
| `Back` | Press | Exit to arcade menu (host); game Cleanup. |

Unused: Move\*, SecondaryAction.

Keyboard accessibility: Space / Enter flap; P pause; Esc back (host).

---

## 3. State model

```
enum FqState { Ready, Playing, Paused, GameOver }

Fields (logical, design res):
  double quackyX = 120;          // fixed
  double quackyY;                // center of body
  double vy;
  double scrollSpeed;
  int score;
  int nextPairId;
  List/Pool<ReedPair> pairs;
  HashSet scoredPairIds;
  double spawnAccumulator;       // distance since last spawn
  Random rng;
  FqState state;
```

`ReedPair`: `id`, `x`, `gapCenterY`, `gapHeight`, `passed`, top/bottom AABBs derived each frame.

Pause: freeze `Update` simulation; retain fields; Resume continues.

---

## 4. Scoring system

| Event | Score |
|-------|-------|
| Pass a reed pair (Quacky X ≥ pair X, once) | **+1** |
| Collision / bounds | GameOver (no score change) |

- Score never decreases.
- Report live score to HUD each pass; submit on GameOver.
- Compatible with local high-score (best single run).

No combos, no multipliers (keeps sessions readable).

---

## 5. Difficulty progression

Difficulty tier from `score` (pairs passed):

| Tier | Score range | ScrollSpeed (px/s) | GapHeight (px) | Vertical gap-center jitter (±px) |
|------|-------------|--------------------|----------------|----------------------------------|
| Learn | 0–2 | 90 | 110 | 40 |
| Ease | 3–6 | 105 | 100 | 55 |
| Mid | 7–12 | 120 | 90 | 70 |
| Firm | 13–20 | 135 | 82 | 80 |
| Peak | 21+ | 150 | 76 | 90 |

Interpolation: when crossing tier boundaries, lerp over **1.5 s** or next 2 spawns (whichever longer) so speed/gap don’t jump mid-pipe.

**Hard caps (fairness):**

- `GapHeight >= 76` always (Quacky hitbox height 28 + margin).
- Consecutive gap centers differ by at most `MaxGapCenterDelta = 70` px (player can reach with ≤2 flaps).
- First pair spawns at `x = Width + 40` with `gapCenterY = playfieldCenterY` (dead center).
- Second pair: gap center within ±30 of first.
- No overlapping pairs; min horizontal spacing `PairSpacing = 180` px (design), slightly decreasing to **160** at Peak only.

Scroll speed increases with tier; gap shrinks slowly; never below floor.

---

## 6. Collision logic

**Quacky hitbox:** AABB centered on body, **inset** from sprite:

- Design size: sprite ~36×32 → hitbox **28 × 22** (generous; beak/tail fluff ignored).

**Reeds:** each pair = top column + bottom column.

- Gap is empty band `[gapCenterY - gapHeight/2, gapCenterY + gapHeight/2]`.
- Top reed: `y=0 … gapTop`; bottom: `gapBottom … Height`.
- Reed width: **52** px; slight visual overhang OK; collision width **48**.

**World bounds:**

- Ceiling: `quackyTop < 0` → GameOver.
- Floor: `quackyBottom > Height` → GameOver.
- Optional soft ceiling pad of 2 px.

**Test:** AABB intersection only (no pixel-perfect). On overlap → GameOver immediately; stop velocity.

**Edge fairness:** if Quacky is fully inside the gap band and only overlaps reed by ≤1 px due to float error, treat as miss (epsilon `0.5` px inflate gap or deflate hitbox). Prefer deflating hitbox.

---

## 7. Failure and restart

**Failure:** any reed/bounds collision → `GameOver`.

**GameOver behavior:**

1. Set state; zero scroll; play `hit` / `game_over` hooks.
2. Quacky brief tumble/fall animation (Claude); simulation may settle y with gravity for 0.4 s then freeze.
3. `PrimaryAction` or `Confirm` → `Restart()`.

**Restart:**

- Score = 0; clear pairs; reset quackyY to center; vy = 0; tier Learn; seed optional retain or reseed.
- Return to Ready (bob) until first flap, **or** auto-Playing — prefer Ready so accidental double-tap doesn’t skip.

---

## 8. Configurable parameters

All in `FlappyQuackyConfig` (defaults at design resolution 480×320):

| Constant | Default | Notes |
|----------|---------|-------|
| `DesignWidth` / `DesignHeight` | 480 / 320 | |
| `QuackySpawnX` | 120 | |
| `QuackySpawnY` | 160 | center |
| `HitboxW` / `HitboxH` | 28 / 22 | |
| `Gravity` | 980 px/s² | strong arcade gravity |
| `FlapVelocity` | −280 px/s | y-down: negative = up |
| `MaxFallSpeed` | 420 px/s | |
| `ReedWidth` | 48 | collision |
| `PairSpacingMin` | 160 | |
| `PairSpacingDefault` | 180 | |
| `GapHeightLearn…Peak` | 110…76 | see table |
| `ScrollLearn…Peak` | 90…150 | |
| `MaxGapCenterDelta` | 70 | consecutive pairs |
| `FirstGapCenterJitter` | 0 | forced center |
| `MaxDt` | 0.05 | |
| `ReadyBobAmplitude` | 6 | cosmetic |
| `ReadyBobHz` | 1.2 | |

**Flap physics note:** edge-triggered velocity set (not impulse-add) so spam flaps have predictable apex — classic Flappy feel, easy to learn.

Vertical displacement per flap ≈ `FlapVelocity² / (2*Gravity)` ≈ 40 px — documented for designers.

---

## 9. Test scenarios

### Automated

| Id | Scenario | Expect |
|----|----------|--------|
| FQ-A1 | Start → PrimaryAction | Enter Playing; vy = FlapVelocity |
| FQ-A2 | Restart after GameOver | Score 0; Ready; no leftover pairs |
| FQ-A3 | Pause mid-air | Position frozen across Updates; Resume continues motion |
| FQ-A4 | Seeded spawn | Same seed → identical gap centers / spacings |
| FQ-A5 | Pass pair | Score +1 once; second Update no double count |
| FQ-A6 | Hitbox vs reed | Known overlapping AABBs → GameOver |
| FQ-A7 | Gap clearance | Quacky fully in gap, reeds beside → no GameOver |
| FQ-A8 | Consecutive gap delta | Generator never exceeds MaxGapCenterDelta |
| FQ-A9 | Gap floor | GapHeight never < 76 |
| FQ-A10 | dt spike | dt=0.2 clamped; no tunneling through reed (optional sweep or smaller MaxDt) |
| FQ-A11 | Gravity integrate | vy increases by Gravity*safeDt; y updates |
| FQ-A12 | Tier lerp | At score 3, speed between Learn and Ease during transition |

### Manual (30–60 s each)

1. Flap rhythm feels responsive; no input lag.
2. First 3 gaps are teachable without memorization.
3. Death feels fair (visible overlap).
4. Restart is one press; second run starts immediately.
5. Pause/resume does not teleport Quacky.
6. High score appears via host HUD after beat previous.

---

## 10. Technical dependencies on Codex

| Dependency | Use |
|------------|-----|
| Game interface + host Update/Render loop | Lifecycle |
| Action routing for PrimaryAction/Pause/Confirm/Back | Input |
| Playfield size + scale | Layout |
| Score submit `mancade.flappy_quacky` | Persistence |
| SFX/anim hooks or DrawSprite API | Feedback (Claude assets: flap, reed, splash/hit, bg layers) |
| dt clamp policy | Stability |

**Codex bug-report candidates:** if host delivers held PrimaryAction as repeated presses without edge detection, request Press/Release phases.

**Art needs (Claude):** Quacky idle/flap/hit; reed top/bottom caps; parallax water/sky; +1 popup optional.
