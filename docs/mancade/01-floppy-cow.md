# Game 1 — Floppy Cow

**Game id:** `flappy-quacky` (catalog; kept so existing local best scores still load)
**Display title:** Floppy Cow
**Class:** `FloppyCowGame : IArcadeGame`
**Character:** Arpa (cow)

Codex: please confirm whether to keep `flappy-quacky` or migrate saved scores to `floppy-cow`. Until then the id stays `flappy-quacky`.
**Fantasy:** Guide Arpa through gaps in reeds by flapping. Short, bouncy, fair.

Logical playfield (Codex): **640 × 400**. Tuning tables below are in those units.

---

## 1. Core gameplay loop

```
Ready: Arpa bobbing mid-left; reeds frozen off-screen or first pair staged.
  └─ PrimaryAction (press) → Playing; apply first flap; start scroll.

Playing each tick:
  1. Integrate gravity into vertical velocity; clamp max fall speed.
  2. On PrimaryAction press → set flap velocity (edge-triggered; no hold boost).
  3. Move Arpa vertically; keep X fixed in world (camera/world scrolls).
  4. Scroll reeds left at current scroll speed.
  5. Spawn next reed pair when spacing elapsed (fair gap rules).
  6. Score +1 when Arpa’s X crosses a reed pair’s X (once per pair).
  7. Collide Arpa’s hitbox vs reed AABBs and ceiling/floor; → GameOver.
  8. Advance difficulty from score / elapsed time.

GameOver: freeze scroll; play hit reaction; await Restart/Confirm.
Restart: full reset → Ready (or immediate Playing if Codex prefers).
```

**Feel target:** first death teaches timing; skilled runs last ~60–90 s.

---

## 2. Input actions

| `ArcadeAction` | Phase | Effect |
|----------------|-------|--------|
| `Primary` | `Pressed` | Flap (set `vy = FlapVelocity`). In Ready, also starts run. |
| `Primary` | `Held` | Ignored for physics (no continuous thrust). |

Unused: `Up`/`Down`/`Left`/`Right`/`Secondary`.

Pause, Escape, restart-via-new-instance: **host**. When `Finished`, expose `Result`; host shows results and may `Create()` again.

---

## 3. State model

```
enum FqState { Ready, Playing, Finished }

Fields (logical 640×400):
  double quackyX = 160;          // fixed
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

Host pause: `Update` not called; no game-side Pause state required.

---

## 4. Scoring system

| Event | Score |
|-------|-------|
| Pass a reed pair (Arpa X ≥ pair X, once) | **+1** |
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
| Learn | 0–2 | 120 | 138 | 50 |
| Ease | 3–6 | 140 | 125 | 70 |
| Mid | 7–12 | 160 | 112 | 88 |
| Firm | 13–20 | 180 | 102 | 100 |
| Peak | 21+ | 200 | 95 | 112 |

Interpolation: when crossing tier boundaries, lerp over **1.5 s** or next 2 spawns (whichever longer) so speed/gap don’t jump mid-pipe.

**Hard caps (fairness):**

- `GapHeight >= 95` always (Arpa hitbox height 28 + margin at 640×400).
- Consecutive gap centers differ by at most `MaxGapCenterDelta = 88` px (player can reach with ≤2 flaps).
- First pair spawns at `x = Width + 40` with `gapCenterY = playfieldCenterY` (dead center).
- Second pair: gap center within ±38 of first.
- No overlapping pairs; min horizontal spacing `PairSpacing = 240` px, slightly decreasing to **214** at Peak only.

Scroll speed increases with tier; gap shrinks slowly; never below floor.

---

## 6. Collision logic

**Arpa hitbox:** AABB centered on body, **inset** from sprite:

- Design size: sprite ~48×40 → hitbox **36 × 28** (generous; beak/tail fluff ignored).

**Reeds:** each pair = top column + bottom column.

- Gap is empty band `[gapCenterY - gapHeight/2, gapCenterY + gapHeight/2]`.
- Top reed: `y=0 … gapTop`; bottom: `gapBottom … Height`.
- Reed width: **64** px; slight visual overhang OK; collision width **60**.

**World bounds:**

- Ceiling: `quackyTop < 0` → GameOver.
- Floor: `quackyBottom > Height` → GameOver.
- Optional soft ceiling pad of 2 px.

**Test:** AABB intersection only (no pixel-perfect). On overlap → GameOver immediately; stop velocity.

**Edge fairness:** if Arpa is fully inside the gap band and only overlaps reed by ≤1 px due to float error, treat as miss (epsilon `0.5` px inflate gap or deflate hitbox). Prefer deflating hitbox.

---

## 7. Failure and restart

**Failure:** any reed/bounds collision → `GameOver`.

**Finished behavior:**

1. Set `Finished`; zero scroll; draw hit pose.
2. Arpa brief tumble/fall (optional 0.4 s settle) then freeze rendering pose.
3. `Result = new ArcadeResult("flappy-quacky", score)`.
4. Host shows results and may construct a new instance for restart (factory).

---

## 8. Configurable parameters

All in `FloppyCowConfig` (defaults at **640 × 400**):

| Constant | Default | Notes |
|----------|---------|-------|
| `LogicWidth` / `LogicHeight` | 640 / 400 | Codex logical size |
| `CowSpawnX` | 160 | |
| `CowSpawnY` | 200 | center |
| `HitboxW` / `HitboxH` | 36 / 28 | |
| `Gravity` | 1200 px/s² | strong arcade gravity |
| `FlapVelocity` | −340 px/s | y-down: negative = up |
| `MaxFallSpeed` | 520 px/s | |
| `ReedWidth` | 60 | collision |
| `PairSpacingMin` | 214 | |
| `PairSpacingDefault` | 240 | |
| `GapHeightLearn…Peak` | 138…95 | see table |
| `ScrollLearn…Peak` | 120…200 | |
| `MaxGapCenterDelta` | 88 | consecutive pairs |
| `FirstGapCenterJitter` | 0 | forced center |
| `MaxDt` | 0.05 | |
| `ReadyBobAmplitude` | 8 | cosmetic |
| `ReadyBobHz` | 1.2 | |

**Flap physics note:** edge-triggered velocity set (not impulse-add) so spam flaps have predictable apex — classic Flappy feel, easy to learn.

Vertical displacement per flap ≈ `FlapVelocity² / (2*Gravity)` ≈ 40 px — documented for designers.

---

## 9. Test scenarios

### Automated

| Id | Scenario | Expect |
|----|----------|--------|
| FQ-A1 | Start → Primary Pressed | Enter Playing; vy = FlapVelocity |
| FQ-A2 | New instance after Finished | Score 0; Ready; no leftover pairs |
| FQ-A3 | Host skips Update (pause) | Position unchanged when Updates resume |
| FQ-A4 | Seeded spawn | Same seed → identical gap centers / spacings |
| FQ-A5 | Pass pair | Score +1 once; second Update no double count |
| FQ-A6 | Hitbox vs reed | Known overlapping AABBs → GameOver |
| FQ-A7 | Gap clearance | Arpa fully in gap, reeds beside → no GameOver |
| FQ-A8 | Consecutive gap delta | Generator never exceeds MaxGapCenterDelta |
| FQ-A9 | Gap floor | GapHeight never < 95 |
| FQ-A10 | dt spike | dt=0.2 clamped; no tunneling through reed (optional sweep or smaller MaxDt) |
| FQ-A11 | Gravity integrate | vy increases by Gravity*safeDt; y updates |
| FQ-A12 | Tier lerp | At score 3, speed between Learn and Ease during transition |

### Manual (30–60 s each)

1. Flap rhythm feels responsive; no input lag.
2. First 3 gaps are teachable without memorization.
3. Death feels fair (visible overlap).
4. Restart is one press; second run starts immediately.
5. Pause/resume does not teleport Arpa.
6. High score appears via host HUD after beat previous.

---

## 10. Technical dependencies on Codex

| Dependency | Use |
|------------|-----|
| `IArcadeGame` + host Update/Render | Lifecycle |
| `ArcadeInput.Pressed` contains `Primary` | Flap edge |
| Logical 640×400 `Graphics` | Layout / draw |
| `ArcadeResult("flappy-quacky", score)` | Host local high score |
| Catalog `Create` factory registration | Ask Codex to wire |
| Claude art under `src/App/Art/mancade/` | Sprites |

**Art needs (Claude):** Arpa idle/flap/hit; reed top/bottom caps; parallax water/sky; +1 popup optional.
