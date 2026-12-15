# Arpita's Animals — Mac version: handoff

This is the brief for the next AI (ChatGPT/Codex) picking up the **Mac version** of Arpita's Animals.
Read it fully before changing anything.

## Ground rules (from Manny)
- **Manny makes all git commits himself.** Never commit or push. After each small change, give him the exact
  command, e.g. `cd ~/Projects/ArpitasAnimals && git add -A && git commit -m "..." && git push`.
- Before replacing any file, check `git status` / `git diff` — Manny sometimes has uncommitted work. Merge
  around it; never overwrite it.
- Append a short entry to `WORKLOG.md` (repo root) for every piece of work.
- The Windows app is the reference. Match its look and behaviour, and reuse its data files. Never fork the art.

## What the app is
A desktop-pet gift for Manny's girlfriend Arpita: 16 pixel-art animals she can bring out (up to 5 at once). They
walk along the bottom of the screen and interact. The Windows app (C# WinForms, .NET Framework 4.8) is complete
and lives in `src/`. The Mac app is a native **Swift/AppKit + SwiftUI** app in `mac/`. It is built with `swiftc` from
the Command Line Tools; no Xcode project is needed. This is the same approach as Manny's earlier `~/Projects/ZorroBruno` Mac app.

## Build and run
```
cd ~/Projects/ArpitasAnimals/mac
./build.sh            # builds mac/build/Arpita's Animals.app and opens it
./build.sh nolaunch   # build only
./build.sh install    # copy to ~/Applications and open
"build/Arpita's Animals.app/Contents/MacOS/ArpitasAnimals" --selftest   # loads every animal, simulates 1 minute each
```
- The Mac has Swift 6.3 and Command Line Tools (no Xcode). Build with `-swift-version 5`, target macOS 13.
- `build.sh` copies resources from the Windows tree at build time:
  - `src/App/Art/**` (PNG strips + json per animal, incl. `homes/`)
  - `src/Registry/characters.json` (behaviour graphs)
  - `mac/art/` (Olly and Quacky exported to PNG, plus `roster.json` with names, bios, stats, scales, speeds, tags and chase lists)
- `mac/build/` is git-ignored.
- `mac/tools/ExportArt.cs` regenerates `mac/art/` from the C# sources. It was compiled with Roslyn csc against
  Mono 4.8 refs, plus `src/OllyCore`, `src/QuackyArt`, `src/Core` and the registry json as a resource. Rerun it if
  Olly or Quacky's art or the roster changes.

## What's done (Mac, v0.1)
`mac/Sources/`:
- `Data.swift`: loads the roster, behaviour graphs and art. Supports skins with exact colour swaps from each
  art json's `palettes` (same as Windows `SpriteSet.Recolored`). PNGs are read as raw RGBA so colours stay exact.
- `Pet.swift`: the behaviour engine, ported from `src/Core/GraphPet.cs` and `StandInPet` in `src/Core/Pets.cs`.
  - **Graph animals** (sheldon, bubbles=Manav, bandit, noodle, mochi=Twix, gilly, sprout, pebble, pudding,
    tater, clover=Arpa) run their `characters.json` graph. Supported moves: wander, swim, leap/flip, dive/surface,
    hop, slide, climb. Events supported: click, startled, friend_leap (Arpa and Manav leap together). It also handles `follow` and blinking.
  - **Simple animals** (olly, quacky, zorro, bruno, atlas) wander, sit, sleep and come when called. Dogs chase:
    Zorro chases almost everyone, with a 14–30 s rest between chases. Others flee.
  - Units: points, y up, origin at the bottom-left of the main screen. `floorY` = top of the Dock (`visibleFrame.minY`).
    Swimmers sit at `floorY + 34`, same as Windows.
- `Windows.swift`: one borderless, transparent, non-activating `NSPanel` per animal, drawn with
  nearest-neighbour pixels and flipped when facing left.
  - Clicks only hit opaque pixels.
  - Click = hop / graph "click" event. Double-click = open the picker.
  - Right-click menu: Come here!, Look ▸ (skins), Put away, Open.
  - "On top" uses the `.floating` level; off puts them just above the desktop icons.
- `Picker.swift`: SwiftUI character select.
  - Grid of all 16 animals, with a detail pane showing portrait, bio, stats and the Look picker.
  - Bring out / Put away, with a cap of 5.
  - "Put everyone away" button and an "on top" toggle.
- `main.swift`: `AppModel` holds state in `UserDefaults` (out, skins, onTop). It runs a 30 fps tick, owns the
  menu-bar item 🐾 (Choose animals…, Keep on top, Put everyone away, Quit) and handles the first-launch welcome.
  It also contains the `--selftest` mode.

Verified on Manny's Mac: builds clean, `--selftest` passes for all 16 animals, and the app launches and keeps running.
Not visually verified by the previous AI, because screen capture was blocked. **First job: look at it on screen**
and fix anything off: positions above the Dock, sizes, facing direction, the picker layout.

## What's left (port from Windows, roughly in this order)
Each item names the Windows source to port. The Core logic is pure C# and ports almost line for line.

1. **Visual check and polish** of v0.1 (see above). Handle Retina: pixel art should stay crisp, which
   `interpolationQuality = .none` should already give. Handle multiple screens: use the main screen only, like Windows.
2. **Errands system**: shared jobs that take over any animal. Port `src/Core/Errands.cs` (Visit, Eat, React,
   Flee, Spray, Scare, Ride, SnowPlay, Parade) plus `DesktopPet.Tick/Give/EndErrand/Show/MoveTo/MoveClip/BackHeightPt`
   in `src/Core/Pets.cs`. Clicking an animal on an errand ends it if `EndsOnClick`.
3. **World + Director**: port `src/Core/World.cs` and `src/Core/Director.cs`.
   - Day/night: 20 min each, following the real clock (`World.ClockAt`). Animals go home at night; Atlas is awake at night.
   - Christmas in December: Santa hats (`Hats.On` in `src/App/WorldViews.cs`), snow showers about 5 of every
     9 minutes, snow settling on the floor and roofs, and animals sheltering under windows / their home. Pebble
     plays in the snow, Twix hisses, Tater soaks.
   - Homes: art in `src/App/Art/homes/*.png`, sizes and slots in `HomeKinds` in World.cs. Doggie bed shared by
     the dogs, cat tree for Twix, Club Arpita for the swimmers, and so on.
   - Treats: six foods, each animal has a favourite (`TreatBook`).
   - Best friends: dogs nap together; Gilly rides Sheldon; Quacky rides Arpa while she floats.
   - Mischief: Manav sprays water hearts; Twix swipes at the dogs; Zorro's chases make others escape in their
     own style (`Reactions.Chased`).
   - Party parade.
   - Behaviour tests worth porting: `tests/WorldTests.cs`.
4. **Drawing the world on Mac**: port `src/App/WorldViews.cs`.
   - Sun/moon: small window crossing the sky behind apps. On Mac, use a window level just above the desktop.
   - Homes: one window each, at the floor.
   - FX overlay: a click-through full-width band for snow, hearts, confetti and treats.
   - Window shelters: on Mac, use `CGWindowListCopyWindowInfo` for on-screen app windows (ignore Dock/menu bar).
     "Taskbar icons" become the Dock: approximate from the Dock's frame, or skip.
5. **Dock-style buttons** (Windows `src/App/Dock.cs` + `TreatTray.cs`): on Mac, put Treats / Party! / Postcard in the
   🐾 menu and/or a small floating bar. The treat tray drags a treat onto the desktop.
6. **Postcard**: `src/App/Postcard.cs`. It renders a fresh picture (not a screenshot) and saves it to
   `~/Pictures/Arpita's Animals/`, then opens it.
7. **Settings**: Sun and moon / Christmas / Homes toggles, as in the Windows settings overlay in `src/App/MainUi.cs`.
8. **Per-animal control panels**: `src/Core/Panels.cs` + the panel drawing in `MainUi.cs`.
   - Size slider (0.6–1.8).
   - Actions from the registry `actions` (e.g. Arpa's "Leap!", "Moo", "Beam me up").
   - Toggles from `toggles` (Arpa's UFO mode: the Mac currently treats `requires` toggles as **off**).
9. **Arpa's UFO mode**: `GraphPet` moves `ufo`/`drop` + `src/App/Ufo.cs` (saucer + beam window).
10. **Atlas's fun facts and window perching**: `src/Core/Atlas.cs`, `FunFacts.cs`, `FactLibrary.cs`, `src/App/Bubble.cs`.
    On Mac he currently uses the simple behaviour.
11. **Ocean World**: `src/Core/Ocean.cs` (pure logic, port directly; tests in `tests/OceanTests.cs`) and the
    drawing in `MainUi.DrawOceanWorld`.
    - Water at the bottom, land raised behind it, and a ▼/▲ button that sinks the view underwater.
    - Swimmers / divers / paddlers / land-only behaviour.
    - Homes on the land, Club Arpita on the seabed.
    - The ripple marks under the swimmers are stripped (`Dry`).
    - Decorations are on hold.
12. **Distribution**: the gift site (`site/`, GitHub Pages) currently offers the Windows exe. Add a Mac download:
    build in GitHub Actions on `macos-latest` with `mac/build.sh nolaunch`, zip the .app, and attach it to Pages.
    Note: unsigned apps need right-click → Open the first time.

On hold, don't build: **love notes** (Manny will write them later). Ocean World **decorations** are also on hold.

## Gotchas
- Names: ids never change; display names are Twix (`mochi`), Manav (`bubbles`), Arpa (`clover`).
- `roster.json` comes from the C# roster. When adding animals, update the registry (`tools/registry/characters.py`),
  then rerun ExportArt.
- Swimmers' art includes little water marks under them. They're fine on the desktop; strip them in Ocean World.
- Keep it light: the tick is 30 fps. Consider dropping to ~8 fps when every animal is idle, as the Windows
  `Scheduler` does (`wantsFast`).
- The menu-bar-only app (`LSUIElement`) has no Dock icon. The picker opens from 🐾 or by double-clicking an animal.
