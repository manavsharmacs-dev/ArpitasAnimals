# Game 2 — Banana Drop

**Game id:** `banana-drop` (catalog)  
**Class:** `BananaDropGame : IArcadeGame`  
**Character:** Olly (orangutan)  
**Fantasy:** Catch falling bananas; dodge coconuts. Fast lateral movement, clear feedback.

Logical playfield (Codex): **640 × 400**.

---

## 1. Core gameplay loop

```
Ready: Olly centered on ground lane; no falling objects.
  └─ MoveLeft/MoveRight or PrimaryAction → Playing; start spawn clock.

Playing each tick:
  1. Apply horizontal movement from held MoveLeft/MoveRight (or opposite cancel).
  2. Clamp Olly to playfield margins.
  3. Advance spawn timer; spawn banana or coconut per probabilities + fairness rules.
  4. Integrate falling objects with gravity/speed by type.
  5. Resolve collisions vs Olly catch/hurt boxes.
     - Banana → +score, despawn, catch VFX.
     - Coconut → damage / life loss, despawn, ouch VFX.
  6. Despawn objects that fall past floor (banana miss = no damage; optional tiny score pity = 0).
  7. Scale spawn rate & fall speed with difficulty.
  8. Lives ≤ 0 → GameOver.

GameOver → Restart/Confirm → Ready.
```

**Feel target:** readable telegraphs, no “carpet bomb” of coconuts across whole width.

---

## 2. Input actions

| `ArcadeAction` | Phase | Effect |
|----------------|-------|--------|
| `Left` | `Held` | Move Olly left at `MoveSpeed`. |
| `Right` | `Held` | Move Olly right at `MoveSpeed`. |
| Both held | `Held` | Net zero (cancel). |
| `Primary` | `Pressed` | Ready → Playing. (No in-run attack.) |

Pause / restart-new-instance / Escape: **host**. On lives out → `Finished` + `ArcadeResult("banana-drop", score)`.

---

## 3. State model

```
enum BdState { Ready, Playing, Finished }

Fields (logical 640×400):
  double ollyX;              // center feet / body
  double ollyY;              // fixed ground Y
  int score;
  int lives;                 // default 3
  double spawnTimer;
  double difficultyT;        // 0…1 over time/score
  List/Pool<Falling> objects;
  Random rng;
  BdState state;
```

Movement uses `input.Held` Left/Right each Update (no stored bools required).

`Falling`: `Kind { Banana, Coconut }`, `x`, `y`, `vy`, `radius`/`aabb`, `alive`.

Olly collision:

- **Catch box** (upper torso/hands): wider, used for bananas.
- **Hurt box** (body): used for coconuts — slightly smaller than sprite for fairness.

---

## 4. Scoring system

| Event | Score / Lives |
|-------|----------------|
| Catch banana | **+1** |
| Catch banana during streak (≥3 without coconut hit) | still +1 (no multiplier v1) |
| Coconut hits Olly | **−1 life**; brief i-frames **0.6 s** |
| Banana hits ground | Miss; no life loss |
| Coconut hits ground | Harmless despawn |
| Lives reach 0 | GameOver |

Score ≥ 0 always. Submit on GameOver.

**Clear feedback:** floating `+1` at catch; red flash + life icon on coconut; distinct SFX.

---

## 5. Difficulty progression

`difficultyT = Clamp(score / 40.0, 0, 1)` primarily score-based (also `+= dt * 0.01` soft time push, capped).

| Param | t=0 (start) | t=1 (peak) |
|-------|-------------|------------|
| Spawn interval | 1.10 s | 0.55 s |
| Banana fall speed | 90 px/s | 160 px/s |
| Coconut fall speed | 110 px/s | 190 px/s |
| Coconut probability | 0.18 | 0.38 |
| Max concurrent objects | 4 | 7 |

Lerp all with `Smoothstep(difficultyT)`.

### Spawn probabilities (at current t)

```
pCoconut = Lerp(0.18, 0.38, t)
pBanana  = 1 - pCoconut
```

Then apply **fairness filters** (section 6) which may force banana.

### Movement speed

| Constant | Default |
|----------|---------|
| `MoveSpeed` | 290 px/s |
| Olly half-width (clamp) | 36 px from edges |

Olly must cross full width in ≤ ~2.0 s so he can react to telegraphs.

---

## 6. Collision logic & fairness

### Hit detection

- Banana ↔ **catch box**: AABB or circle-vs-AABB. On hit: score, despawn.
- Coconut ↔ **hurt box**: On hit (and no i-frames): lose life, i-frames, despawn.
- Prefer **circle** for falling objects (radius Banana 12, Coconut 14) vs Olly AABBs for stable feel.

**Catch box** (design): width 56, height 28, anchored near hands (above center).  
**Hurt box:** width 40, height 48, body-centered — **narrower** than catch box so bananas are easier than coconut dodges are hard.

### Fair spawn rules (minimize unavoidable configs)

Before accepting a spawn at column `x`:

1. **Lane model:** discretize into **5 columns** at x = {96, 208, 320, 432, 544} (± jitter 16 px). Prefer columns for readability; DualSense later can snap.
2. **Coconut telegraph:** never spawn coconut in the same column as another coconut already in the top 40% of the screen if Olly cannot vacate in time.
3. **Escape rule:** at least **2 of 5** columns must remain “safe” for the next `ReactionWindow` seconds, where safe means no coconut whose ETA to hurt-box Y is < `ReactionWindow`.
   - `ReactionWindow = (playfieldWidth / MoveSpeed) * 0.45` ≈ **1.0 s** at defaults — time to move ~half width.
4. **No triple coconut:** never have 3+ live coconuts simultaneously until score ≥ 25; until then max **2**.
5. **Opening gift:** first **4** spawns are bananas (forced).
6. **Pity banana:** after 2 consecutive coconut spawns, next must be banana.
7. **Same-column spam:** max 2 consecutive spawns in same column.

If a rolled coconut fails filters → spawn banana instead (don’t reroll forever).

### Failure conditions

- Lives ≤ 0 after coconut resolution → GameOver.
- No time limit.

---

## 7. Failure and restart

**Finished:** freeze spawns/motion (optional 0.3 s cosmetic settle); set `Result = new ArcadeResult("banana-drop", score)`.

**Restart:** host constructs a new `BananaDropGame` via catalog factory.

---

## 8. Configurable parameters

`BananaDropConfig`:

| Constant | Default | Notes |
|----------|---------|-------|
| `LivesStart` | 3 | |
| `MoveSpeed` | 290 | px/s |
| `OllyCatchW/H` | 72 / 36 | |
| `OllyHurtW/H` | 52 / 60 | |
| `BananaRadius` | 16 | |
| `CoconutRadius` | 18 | |
| `SpawnIntervalStart/End` | 1.10 / 0.55 | s |
| `BananaSpeedStart/End` | 120 / 210 | |
| `CoconutSpeedStart/End` | 145 / 250 | |
| `CoconutProbStart/End` | 0.18 / 0.38 | |
| `MaxConcurrentStart/End` | 4 / 7 | |
| `MaxCoconutsEarly` | 2 | until score 25 |
| `IFrameDuration` | 0.60 | s |
| `ForcedBananaCount` | 4 | opening |
| `ColumnCount` | 5 | |
| `ColumnJitter` | 12 | px |
| `ScoreDifficultyRef` | 40 | score at t≈1 |
| `MaxDt` | 0.05 | |

---

## 9. Test scenarios

### Automated

| Id | Scenario | Expect |
|----|----------|--------|
| BD-A1 | Start / Restart | Clean state; 3 lives; empty pool |
| BD-A2 | Held Left | ollyX decreases at MoveSpeed * dt; clamps at margin |
| BD-A3 | Left+Right Held | No drift |
| BD-A4 | Banana overlap catch box | +1; object removed |
| BD-A5 | Coconut overlap hurt | lives−1; i-frames on |
| BD-A6 | Coconut during i-frames | No second life loss |
| BD-A7 | First 4 spawns | All bananas (seeded) |
| BD-A8 | Fairness escape rule | Generator never leaves <2 safe columns |
| BD-A9 | Pity banana | After 2 coconuts, next banana |
| BD-A10 | Host skips Update | Positions & timers unchanged |
| BD-A11 | dt variability | Same seed + fixed dt steps vs halved steps ≈ equal positions within epsilon |
| BD-A12 | Lives 0 | Finished; Result.Score set; further hits ignored |
| BD-A13 | Banana ground miss | Despawn; lives unchanged |

### Manual

1. Can catch early bananas without moving (spawn near center occasionally).
2. Coconut readable vs banana at a glance (Claude palette / shape).
3. Cannot be trapped by three simultaneous coconut columns early.
4. Movement feels snappy; catch box forgiving.
5. Restart instant; no stuck objects.

---

## 10. Technical dependencies on Codex

| Dependency | Use |
|------------|-----|
| `ArcadeInput.Held` Left/Right | Continuous strafe |
| `ArcadeInput.Pressed` Primary | Start from Ready |
| `ArcadeResult("banana-drop", score)` | Host high score |
| Catalog factory registration | Ask Codex |
| Claude art / optional host mute audio | Presentation |

**Confirmed by Codex architecture:** host clears held actions on focus loss.
