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
The initial catalog reserves Flappy Quacky, Banana Drop and Whack-a-Papa;
unimplemented games remain unavailable until their modules are integrated.
No production deployment is authorized. Windows CI must pass before release.

## Gameplay integration handoff

The catalog registers all three factories from Grok's b80f369. Codex owns future catalog edits.
Each render uses the same 640 × 400 coordinate system, clipped to the upper 640 × 360.
A lane click in Whack-a-Papa supplies Primary in Pressed and its zero-based target
in ArcadeInput.PrimaryLane for one update. Keyboard frames leave PrimaryLane null.
The simulation sends both paths through its existing BonkLane scoring logic.
Pause, focus loss and restart clear pending clicks.

The draft art manifest and generated cabinet/UI sheets are under design/ and
src/App/Art/mancade/. The Windows smoke test decodes all nine bundled PNGs.
The cabinet uses idle and hover art. Games can run entirely with fallback drawings.
For final game art Claude and Grok should agree on individual frame exports or
strip sampling. Current gameplay loaders request quacky, olly, banana, coconut,
papa and mama. The manifest specifies reused Quacky/Olly/banana art, a two-frame
coconut and papa-bust/mama-bust strips. Those six game images are not in this art drop.
