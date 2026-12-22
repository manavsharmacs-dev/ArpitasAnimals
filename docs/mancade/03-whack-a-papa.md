# Game 3 — Whack-a-Papa

**Game id:** `whack-a-papa` (catalog)  
**Class:** `WhackAPapaGame : IArcadeGame`  
**Characters:** Papa Soni (prankster target), Mama Soni (do-not-bonk)  
**Fantasy:** Papa pops up to prank you; bonk Papa for points. Hit Mama and you lose points — playful, affectionate, never mean.

Logical playfield (Codex): **640 × 400**.  
**Layout:** **3 lanes** (Left / Center / Right) — DualSense- and keyboard-friendly.

---

## 1. Core gameplay loop

```
Ready: three empty holes/bushes; prompt “Bonk Papa — not Mama!”
  └─ PrimaryAction / Confirm → Playing; start spawn scheduler.

Playing:
  1. Scheduler picks a free lane + character + duration from difficulty tables.
  2. Target enters: Hidden → Rising → Active → Falling → Hidden (or Bonked interrupt).
  3. Player bonks a lane (keyboard focus + PrimaryAction, or pointer/lane action).
     - Papa Active/Rising(≥50%) → score+, bonk anim, despawn early.
     - Mama Active/Rising(≥50%) → score penalty, oops anim, Mama stays briefly offended.
     - Empty / Falling / Hidden → miss (optional tiny SFX); no score change.
  4. Papa expires Active without bonk → miss (no penalty v1; optional −0).
  5. After `RoundDuration` (default 60 s) OR `MissLimit` Papa misses → GameOver.
  6. Speed of pop cadence increases with time/score.

GameOver → show score → Restart.
```

**Tone:** Papa grins when he pops; looks dizzy when bonked. Mama is instantly recognizable (sari/velna silhouette, distinct color). Wrong-hit feedback is gentle (“Oops! That’s Mama!”).

---

## 2. Input actions

### Lane selection + bonk (keyboard / DualSense)

| `ArcadeAction` | Effect |
|----------------|--------|
| `Left` Pressed | Focus lane = max(0, focus−1) |
| `Right` Pressed | Focus lane = min(2, focus+1) |
| `Primary` Pressed | Bonk focused lane; Ready → Playing |
| `Up` / `Down` Pressed | Optional: also cycle lanes |

Default focus: Center (1).

### Pointer / mouse

Published `ArcadeInput` has no pointer yet. **v1 = keyboard/actions only.**  
Interface request for Codex: host click → focus lane + synthesize `Primary` Pressed, **or** extend input. Until then, internal `BonkLane(int)` stays private/testable.

Pause / Escape / restart-new-instance: **host**.

**Accessibility:** keyboard-only fully playable; focus highlight visible (Claude).

---

## 3. State model

```
enum WpState { Ready, Playing, Finished }
enum LanePhase { Hidden, Rising, Active, Falling, Bonked }
enum Who { None, Papa, Mama }

Lane[3]:
  Who who;
  LanePhase phase;
  double phaseT;          // time in phase
  double activeDuration;  // how long Active lasts this pop
  bool scored;            // prevented double bonk

Session:
  int score;              // floored at 0
  int papaHits;
  int mamaHits;
  int papaMisses;         // expired Papas
  double elapsed;
  int focusLane;
  double spawnCooldown;
  Random rng;
```

Pop timeline (per pop):

| Phase | Duration |
|-------|----------|
| Rising | 0.12 s |
| Active | difficulty-scaled (see §5) |
| Falling | 0.12 s |
| Bonked | 0.25 s then Hidden |

Bonk during Rising only counts if `phaseT / RisingDuration ≥ 0.5` (half out). Falling = too late (miss).

---

## 4. Scoring system

| Event | Score |
|-------|-------|
| Bonk Papa | **+2** |
| Bonk Papa with <30% Active time left (“last-second”) | **+3** (small skill bonus) |
| Bonk Mama | **−3** (floor score at 0) |
| Papa expires unbonked | **0** (counts as miss toward MissLimit) |
| Bonk empty lane | **0** |

No negative score display below 0.

**Game-over score** submitted as-is.

HUD should show distinct Papa vs Mama icons so penalties never feel cryptic.

---

## 5. Difficulty progression

`t = Clamp(elapsed / 60.0, 0, 1)` with a light score assist `t = Max(t, Clamp(papaHits/30,0,1)*0.5)`.

| Param | Start (t=0) | Peak (t=1) |
|-------|-------------|------------|
| Spawn cooldown | 0.85 s | 0.35 s |
| Active duration | 0.90 s | 0.45 s |
| Mama probability | 0.18 | 0.30 |
| Max simultaneous pops | 1 | 2 |
| Round duration | 60 s | 60 s (fixed) |
| Papa miss limit | 8 | 8 (fixed) |

### Spawn probabilities

```
If freeLanes == 0: skip
pMama = Lerp(0.18, 0.30, t)
who = Chance(pMama) ? Mama : Papa
lane = PickFreeLane(rng)   // uniform among Hidden lanes
```

### Fairness / humor rules

1. **Never two Mamas at once.**
2. **Never Mama in all-three pattern:** if 2 lanes already active, third spawn must be Papa (or skip).
3. **Opening:** first **3** pops are Papa, single-lane only.
4. **Mama telegraph:** Mama uses distinct rise SFX + longer Rising flash color (Claude); Active duration for Mama is **+15%** vs current Papa Active so players have a beat to withhold.
5. **No Mama immediately after Mama** in same lane within 1.0 s.
6. Simultaneous pops (late game): prefer adjacent lanes, never require bonking two opposite lanes within <200 ms (if second spawn would be opposite while first still Rising, delay).

---

## 6. Collision / hit logic

Not physics — **discrete lane hit tests**.

```
BonkLane(i):
  if state != Playing: ignore (except Ready start)
  lane = lanes[i]
  if lane.phase in {Active} OR (Rising && risenEnough):
     if who == Papa: success
     if who == Mama: penalty
  else: miss sfx
```

Future mouse lane rects (640×400), for when Codex adds pointer routing:

| Lane | X range |
|------|---------|
| 0 | 40–200 |
| 1 | 220–420 |
| 2 | 440–600 |

Hole Y band ~ 140–340. Clicks outside → ignore.

---

## 7. Failure and restart

**Game over when:**

- `elapsed >= RoundDuration` (60 s), **or**
- `papaMisses >= MissLimit` (8)

Whichever first. Reaching time with high score is the “good” ending; miss limit is the “Papa got away” ending — both show playful copy (Claude).

**Finished:** `Result = new ArcadeResult("whack-a-papa", score)`.

**Restart:** host constructs a new instance via catalog factory.

---

## 8. Configurable parameters

`WhackAPapaConfig`:

| Constant | Default |
|----------|---------|
| `LaneCount` | 3 |
| `RoundDuration` | 60 |
| `MissLimit` | 8 |
| `RisingDuration` | 0.12 |
| `FallingDuration` | 0.12 |
| `BonkedDuration` | 0.25 |
| `ActiveStart/End` | 0.90 / 0.45 |
| `SpawnCooldownStart/End` | 0.85 / 0.35 |
| `MamaProbStart/End` | 0.18 / 0.30 |
| `MamaActiveMul` | 1.15 |
| `PapaScore` | 2 |
| `PapaLateScore` | 3 |
| `MamaPenalty` | 3 |
| `LateBonusThreshold` | 0.30 |
| `MaxSimultaneousStart/End` | 1 / 2 |
| `ForcedPapaCount` | 3 |
| `RiseBonkThreshold` | 0.50 |
| `MaxDt` | 0.05 |

---

## 9. Test scenarios

### Automated

| Id | Scenario | Expect |
|----|----------|--------|
| WP-A1 | New instance | Clean lanes; score 0; focus 1 |
| WP-A2 | Bonk Papa Active | +2; phase Bonked |
| WP-A3 | Bonk Mama Active | score decreases by 3, floor 0 |
| WP-A4 | Bonk empty | score unchanged |
| WP-A5 | Double bonk same pop | only first counts |
| WP-A6 | Papa expire | papaMisses+1; no score change |
| WP-A7 | MissLimit | Finished + Result |
| WP-A8 | Round timer | elapsed≥60 → Finished |
| WP-A9 | First 3 spawns | Papa only; max 1 active |
| WP-A10 | Never two Mamas | invariant under 1000 seeded spawns |
| WP-A11 | Left/Right Pressed focus | clamps 0..2 |
| WP-A12 | Host skips Update | phaseT frozen |
| WP-A13 | Late Papa bonus | Active time left <30% → +3 |
| WP-A14 | Rising early bonk | phaseT ratio <0.5 → miss |

### Manual

1. Mama instantly distinguishable from Papa (silhouette + color).
2. Focus rectangle clear for keyboard play.
3. Mouse lane hits match visual holes.
4. Humor lands: Papa dizzy, Mama scolding, no mean-spirited copy.
5. 60 s run feels brisk; difficulty ramps without chaos.
6. Controller thought experiment: 3 lanes map cleanly to left/up/right or L1/R1 + face button.

---

## 10. Technical dependencies on Codex

| Dependency | Use |
|------------|-----|
| `ArcadeInput` Left/Right/Primary | Focus + bonk |
| `ArcadeResult("whack-a-papa", score)` | Host high score |
| Catalog factory registration | Ask Codex |
| Claude art under `src/App/Art/mancade/` | Presentation |
| Optional pointer→lane (not in v1 contract) | Mouse accessibility |

**Interface change request (recommended):** host maps clicks to focused lane + `Primary` Pressed, or extend `ArcadeInput` — do not fork input inside the game.
