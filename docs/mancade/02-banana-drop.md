# Game 2 — Banana Drop

**Game id:** `mancade.banana_drop`  
**Character:** Olly (orangutan)  
**Fantasy:** Catch falling bananas; dodge coconuts. Fast lateral movement, clear feedback.

Design resolution: **480 × 320**.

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

| Action | Phase | Effect |
|--------|-------|--------|
| `MoveLeft` | Hold | Move Olly left at `MoveSpeed`. |
| `MoveRight` | Hold | Move Olly right at `MoveSpeed`. |
| Both held | Hold | Net zero (cancel). |
| `PrimaryAction` | Press | Ready → start; GameOver → Restart. (No in-run attack.) |
| `Pause` | Press | Toggle pause. |
| `Confirm` | Press | Restart from GameOver. |
| `Back` | Press | Exit to menu (host). |

Optional future: `SecondaryAction` unused.

Keyboard: A/D or arrows; Space start/restart.

---

## 3. State model

```
enum BdState { Ready, Playing, Paused, GameOver }

Fields:
  double ollyX;              // center feet / body
  double ollyY;              // fixed ground Y
  int score;
  int lives;                 // default 3
  double spawnTimer;
  double difficultyT;        // 0…1 over time/score
  List/Pool<Falling> objects;
  Random rng;
  BdState state;
  bool leftHeld, rightHeld;
```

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
| `MoveSpeed` | 220 px/s |
| Olly half-width (clamp) | 28 px from edges |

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

1. **Lane model:** discretize into **5 columns** at x = {80, 160, 240, 320, 400} (± jitter 12 px). Prefer columns for readability; DualSense later can snap.
2. **Coconut telegraph:** never spawn coconut in the same column as another coconut already in the top 40% of the screen if Olly cannot vacate in time.
3. **Escape rule:** at least **2 of 5** columns must remain “safe” for the next `ReactionWindow` seconds, where safe means no coconut whose ETA to hurt-box Y is < `ReactionWindow`.
   - `ReactionWindow = (playfieldWidth / MoveSpeed) * 0.45` ≈ **0.9 s** at defaults — time to move ~half width.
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

**GameOver:** freeze spawns/motion (or let objects finish falling cosmetically for 0.3 s); show score; await Confirm/PrimaryAction.

**Restart:** clear pool; score 0; lives = 3; difficultyT = 0; ollyX = center; i-frames 0; Ready.

---

## 8. Configurable parameters

`BananaDropConfig`:

| Constant | Default | Notes |
|----------|---------|-------|
| `LivesStart` | 3 | |
| `MoveSpeed` | 220 | px/s |
| `OllyCatchW/H` | 56 / 28 | |
| `OllyHurtW/H` | 40 / 48 | |
| `BananaRadius` | 12 | |
| `CoconutRadius` | 14 | |
| `SpawnIntervalStart/End` | 1.10 / 0.55 | s |
| `BananaSpeedStart/End` | 90 / 160 | |
| `CoconutSpeedStart/End` | 110 / 190 | |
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
| BD-A2 | Hold MoveLeft | ollyX decreases at MoveSpeed * dt; clamps at margin |
| BD-A3 | Opposite holds | No drift |
| BD-A4 | Banana overlap catch box | +1; object removed |
| BD-A5 | Coconut overlap hurt | lives−1; i-frames on |
| BD-A6 | Coconut during i-frames | No second life loss |
| BD-A7 | First 4 spawns | All bananas (seeded) |
| BD-A8 | Fairness escape rule | Generator never leaves <2 safe columns |
| BD-A9 | Pity banana | After 2 coconuts, next banana |
| BD-A10 | Pause/resume | Positions & timers frozen/restored |
| BD-A11 | dt variability | Same seed + fixed dt steps vs halved steps ≈ equal positions within epsilon |
| BD-A12 | Lives 0 | GameOver; further hits ignored |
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
| Hold-capable MoveLeft/MoveRight | Continuous strafe |
| Press/Release phases | Held flags |
| Score + optional lives HUD binding | Presentation |
| SFX: `banana_catch`, `coconut_hit`, `miss_thud`, `game_over` | Feedback |
| Sprites: Olly walk/idle/catch/ouch; banana; coconut | Claude |
| Game id submit | High scores |

**Interface request if missing:** held-action state must be edge-stable across focus loss (clear holds on Pause/Back).
