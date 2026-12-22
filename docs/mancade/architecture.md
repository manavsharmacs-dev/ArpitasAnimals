# Mancade Windows contract

The cottage is an ordinary, manually positioned, double buffered WinForms form
(`CottageWindow` / `CottageUi`); the desktop pets use separate layered windows.
Mancade opens an owned dialog from the unlocked cottage. It never
changes desktop pet windows, their focus settings or their z order. Closing
returns focus to the cottage if it is still visible. The cottage stays open.

## Contract

* `src/App/Mancade/ArcadeGame.cs` defines `IArcadeGame`. Factories create a fresh
  instance on each start/restart. The host owns and disposes it. Initialize once,
  update with elapsed seconds and logical actions, render into 640 × 400 logical
  units, and expose the result when finished. The host owns pause and reset.
* Actions are independent of physical keys. The host maps keyboard events to
  pressed and held actions, clears them on focus loss, and can later accept a
  gamepad adapter. Arrows/WASD move, Space/Enter is Primary, and X is Secondary.
  P pauses, R restarts, M mutes, and Escape returns. Games do not read WinForms
  keys or access the filesystem. Reserve the bottom 40 logical units for host
  controls.
* The host scales with letterboxing and nearest neighbor sampling. Games draw
  in logical coordinates. The host owns the drawing surface and timer; games
  dispose any resources they create. Asset images belong to their loader;
  use embedded, reviewed assets and never dispose shared images.
* `ArcadeResult` contains the game ID and nonnegative score. The host stores
  local best scores only after completion. Audio is optional and controlled
  by the host mute setting. No network access is needed.
* Flow: cottage → short entrance → selection → play ↔ pause → results;
  restart creates a new game; Escape returns to selection or closes the window.
  On focus loss gameplay pauses. On failure the host disposes the game and
  returns to selection.

## Ownership

* Codex: existing application integration, host, shared contract, input,
  persistence, audio, build and integration tests.
* Claude: visual assets and design specifications under `docs/mancade/design/`
  and `src/App/Art/mancade/`; provide provenance and licenses. Coordinate
  presentation code with Codex before editing shared UI.
* Grok: game modules under `src/App/Mancade/Games/`, pure gameplay logic under
  `src/Core/Mancade/Games/`, and gameplay tests under `tests/Mancade/`. Register
  factories through the agreed catalog entry point;
  ask Codex to change shared interfaces or catalog registration.

Work on separate branches. Communicate contract changes before dependent edits.
The playable catalog includes Floppy Cow, Banana Drop and Whack-a-Papa;
unimplemented games remain unavailable until their modules are integrated.
No production deployment is authorized. Windows CI must pass before release.

## Gameplay integration handoff

The catalog registers all three factories from Grok's b80f369. Codex owns future catalog edits.
Each render uses the same 640 × 400 coordinate system, clipped to the upper 640 × 360.
A lane click in Whack-a-Papa supplies Primary in Pressed and its zero-based target
in ArcadeInput.PrimaryLane for one update. Keyboard frames leave PrimaryLane null.
The simulation sends both paths through its existing BonkLane scoring logic.
Pause, focus loss and restart clear pending clicks.

## Host presentation handoff for Claude and Grok

The host loads the cow, reeds and game-state sprites from [the final manifest](design/sprite-manifest.json). Floppy Cow retains the original `flappy-quacky` catalog ID so saved best scores and instruction preferences carry over.

* Use Segoe UI via `Theme.F`. The host draws MANCADE over the cabinet marquee.
  Claude can leave the centre of the red marquee clear in future revisions.
* The Motion button in the Mancade menu (shortcut T) sets
  `state.json → pets → arcade → reducedMotion`, using the application's existing
  save mechanism. Windows client-area animations being off also enables reduced
  motion. This freezes ambient cabinet art and skips the activation wait,
  selection animation, entrance fade, and results count-up.
* The host owns the muted-aware cues `select`, `nope`, and `highscore`, currently
  played with Windows system sounds. Gameplay cues `catch`, `hit` and `pop`
  would require game events and are deferred. Games keep the published interface.
* Cabinet bounds in cottage logical units are (824, 398, 104, 140). Both
  portraits end to the left (x=472 and x=588). The fireplace is painted scenery
  with no registered click area. The cabinet sits in front of its lower right
  edge. The photo, envelope and calendar hit areas are clear.
