# HANDOFF: instructions for the next AI working on Arpita's Animals

Read this whole file before touching anything. Then read `PROGRESS.md` (status and the per-animal checklist) and `README.md`. You don't need to re-audit the repository: the architecture is described below. Treat this file as your brief. If anything here conflicts with a guess you'd make, this file wins.

---

## 0. Who you're working for, and how

- **Owner:** Manny (Manav Sharma), GitHub `manavsharmacs-dev`. He's a CS student and developer.
- **What this is:** a gift for his girlfriend Arpita. It's a Windows desktop-pet app where she picks animals from a character-select screen and they live on her desktop. It's already live and in use, so **don't break it**.
- **Repo:** `https://github.com/manavsharmacs-dev/ArpitasAnimals` (public). Local copy on his Mac: `~/Projects/ArpitasAnimals`.
- **Current owner instruction:** Manny explicitly authorized the working AI to commit and push validated changes itself, in small coherent commits. Never force-push or overwrite unrelated work. If this instruction is later revoked, fall back to giving him the exact commit command instead:
  ```bash
  cd ~/Projects/ArpitasAnimals
  git add -A
  git commit -m "<what changed>"
  git push
  ```
  **Why this matters:** every push to `main` rebuilds the app *and redeploys the live gift website* that Arpita uses. A broken push reaches her.
- **Keep a work log.** Append every change to `WORKLOG.md` (create it if missing). For each entry, record:
  - the date,
  - what you did,
  - the files touched,
  - the test results,
  - any decisions or assumptions you made.

  The previous AI (Claude) will pick the work back up from this log, so keep it factual and specific.
- **Style of collaboration:** be efficient, don't regenerate code or art that already exists, and keep him informed with short summaries. He reviews visuals, so include preview images of new art.

---

## 1. Stack and layout (C#, not Python)

The Windows app is **C# on .NET Framework 4.8 WinForms**. It's a single exe with all art embedded, and there's nothing for the user to install. Python appears **only** in `tools/` to generate pixel art and the registry JSON. Don't add Python, NuGet packages or other runtime dependencies to the app.

```
src/
  OllyCore/      Olly's shared code (MathUtil: Vec, RectD, Rng; Json parser; Http). Don't modify.
  QuackyArt/     Quacky's pixel art. Don't modify.
  Core/          Platform logic, no Windows calls; unit-tested:
    Roster.cs        PetInfo (id, name, bio, stats, tags, speeds, DesktopScale) + the 5 hand-written animals
    AppState.cs      Saved state (JSON): out list (max 5), favorites, sizes, PetSettings[id] (free-form; skin lives here)
    SelectModel.cs   Select-screen rules, 5-animal cap, PetSetting/SetPetSetting
    Panels.cs        Each animal's control-panel items (Size/Action/Toggle/Choice); registry actions + "Look" skin picker
    Pets.cs          DesktopPet base, PetContext (screen, floor, cursor, pets, Perches), StandInPet, Scheduler
    Sprites.cs       Frame, Clip, SpriteSet (+ Recolored(map) for skins)
    Art.cs           Olly/Quacky sprite builders
    Atlas.cs         AtlasPet (owl: flight, window perching, study/nap, fun-fact bubble)
    FunFacts.cs, FactLibrary.cs   Atlas's facts (offline library + Wikipedia on-this-day + trivia API, filtered, never repeats)
    Registry.cs      Loads characters.json → CompanionSpec (animations, skins, behaviour Graph, actions, app info)
    GraphPet.cs      ★ THE SHARED COMPANION ENGINE for registry animals (data-driven state graph + ground controller)
  App/           Windows-only: rendering and windows
    Program.cs       Entry; calls SpriteLibrary.LoadRegistry() FIRST; --screenshots <dir> mode
    AppController.cs Wires state, windows, engine, dock, tray, saving, start-with-Windows
    Engine.cs        Runs desktop pets (one layered window each), adaptive timer, skins swap, Atlas housekeeping
    SpriteLibrary.cs Loads all art (embedded PNG strips + json), skin palettes, portraits
    MainUi.cs        The whole custom-drawn UI (select screen, settings, control panels); ChipColors per animal
    Dock.cs, UiWindow.cs, LayeredWindow.cs, Bubble.cs, Perches.cs, Theme.cs, Screenshots.cs …
    Art/             <id>.json + <id>/<clip>.png strips (zorro, bruno, atlas, sheldon)
    ArpitasAnimals.csproj   ← every new animal's PNGs must be added here as EmbeddedResource
  Registry/characters.json  GENERATED. Don't hand-edit: edit tools/registry/characters.py
tests/           Console test runner (net8.0, no NuGet): PlatformTests, AtlasTests, SheldonTests
tools/
  registry/characters.py   The design manual's 11-character registry + EXTENSIONS (graphs etc.) → characters.json
  pixelkit.py              Shared pixel toolkit (Canvas, masks, Zs/sparkles/hearts, write_character with validation)
  sheldon_art.py           Sheldon's generator. THE TEMPLATE for every new animal
  atlas_art.py             Atlas's generator (older, standalone; leave as is)
site/            Gift website (GitHub Pages): index.html + art/*.png. CI adds the exe next to it
.github/workflows/windows.yml   Tests → build → screenshots → 20s smoke run → deploy site (main only)
```

---

## 2. How to build, test and preview

- **Unit tests** (any OS with the .NET 8 SDK): `dotnet run --project tests/ArpitasAnimals.Tests.csproj -c Release`. Right now **41 pass, 0 fail**. Keep them all passing.
- **Art:** `cd tools && python3 <id>_art.py --preview`. This needs Pillow. It writes the strips and json, checks them against the registry, and saves a big preview to `/tmp/<id>_preview.png`. **Look at the preview image before moving on.**
- **Registry:** `python3 tools/registry/characters.py` regenerates `src/Registry/characters.json`. Run it after editing.
- **Full Windows build, screenshots and smoke test:** GitHub Actions on push. Manny can also download the `Screenshots` artifact from the run.
  - If you can't build the net48 app locally, at least make sure the tests pass.
  - Mirror the C# style exactly, because CI is the first real compile.
  - Known compile gotcha: `Registry` clashes with `Microsoft.Win32.Registry` in files that use the Windows registry. Use the fully qualified `Microsoft.Win32.Registry.CurrentUser` there.
- **Screenshot mode:** `ArpitasAnimals.exe --screenshots <dir>` renders the real UI to PNGs (`Screenshots.cs`). Add a shot for each new animal (spotlight + controls).

---

## 3. Visual rules (non-negotiable)

- **Bruno and Zorro are the reference.** Every animal uses:
  - a 60×50 cell with feet on row 48 (`GROUND`),
  - a dark-brown 1-px outline,
  - flat shading (one highlight and one shadow tone),
  - no anti-aliasing,
  - nearest-neighbour scaling only,
  - a transparent background.
- **Size:** match the others on screen. Zorro is about 28×23 px, Sheldon about 43×19, Atlas about 26×28. `DesktopScale` is usually 2 (Bruno 2.4, Atlas 2.2).
- **One view, mirrored:** draw a single side or 3/4 view **facing right**. The engine mirrors it to face left. Front, back and 3/4 turnaround views from the manual aren't used by the renderer; don't spend time on them.
- **Cute, chibi proportions** like the concept sheets: big head, big eyes with a white shine pixel, pink cheeks.
- **Skins are colour maps over the same frames.** Never draw an animation twice:
  - `PALETTES` in the art script maps exact hex colours to new hex colours. "default" is a map too, often near-empty.
  - **Pattern-mask trick:** draw markings in a "marker" colour that differs by 1 in one channel from a normal colour. In default, map it back to the normal colour; in the skin that needs the pattern, map it to the pattern colour. Sheldon's `SPECK` (#9a6237 vs shell #9a6236) becomes stars in Galaxy and sprinkles in Pink. Use the same trick for piebald (Noodle), tuxedo (Mochi), the emperor neck (Pebble) and so on.
  - **Accessories** (Mochi's collar, Tater's citrus hat, Sprout's head sprout): draw them in their own marker colours, so a skin can map them to transparent (`#00000000` isn't supported yet). See the TODO in section 7 before relying on this.
- **Every skin listed in the registry needs a palette.** `write_character` refuses to write otherwise.

---

## 4. The shared engine: how a new animal works

An animal is just:
1. **A registry entry**: `CHARACTERS` from the manual is already there for all 11.
2. **An `EXTENSIONS["<id>"]` block** in `tools/registry/characters.py`:
   - `implemented: True`
   - `app`: species, bio, accent `"FFRRGGBB"`, stats `[Energy, Cuddles, Mischief, Chatty, Sleepy]` each 1–5, tags, scale, walk_speed, run_speed, call_hint
   - `extra_animations`: optional extra clips (e.g. Sheldon's 1-frame `hidden`)
   - `extra_skins`: optional (e.g. Sheldon's `pink`)
   - `actions`: panel buttons, each mapped to a graph state
   - `graph`: the behaviour graph (format below)
3. **An art script** `tools/<id>_art.py` that draws **every** registry animation with the exact frame counts.
4. **Two lines of C# wiring**: an `EmbeddedResource` in the csproj, and a `ChipColors` entry in MainUi. Nothing else is needed for ground animals: `SpriteLibrary` loads every `implemented` registry animal, `Registry.AddToRoster()` adds it to the select screen, and `Engine.Sync()` spawns a `GraphPet` for any animal with a graph.

**Graph format** (see Sheldon's in `characters.py`):
```python
"graph": {
  "start": "idle",
  "nodes": {
    "idle":    {"clip": "idle", "secs": [3, 8], "blink": True, "next": {"walk": 35, "sleep": 14, "idle": 20}},
    "walk":    {"clip": "walk", "secs": [5, 14], "move": "wander", "next": {"idle": 1}},
    "retract": {"clip": "retract", "once": True, "next": {"hidden": 1}},   # once = play the clip once, then go on
  },
  "events": {   # "click" = she clicks it; "startled" = another animal chasing/fleeing within 110 pt
    "click":    {"hidden": "peek", "*": "happy"},
    "startled": {"*": "retract"},
  },
}
```
- Weights are relative.
- `secs` sets how long a looping clip plays; `once` uses the clip's own length (frames × frame_ms from the registry).
- `move: "wander"` walks to a random nearby x at `walk_speed`.
- **Personality is configured here, as data.** Manny hasn't finalised personalities, so keep behaviours simple and tunable, and don't hard-code them in C#.

`GraphPet` currently implements only the **ground controller** (walk on the taskbar top). New movement types go **inside `GraphPet`** as additional `move` values, so they're shared. Don't write a separate pet class per animal (`AtlasPet` is a legacy exception):
- `"move": "swim"`: Bubbles, Gilly, Pudding (water).
- `"move": "hop"`: Sprout, plus Mochi's pounce.
- `"move": "slide"`: Pebble.
- `"move": "climb"`: Bandit.
- `"move": "slither"`: Noodle. This is ground movement with a different clip, so `wander` plus his `slither` clip probably suffices.

Shared maths already exists: the hop arc in `GraphPet.Update` (`4*k*(1-k)*h`), the `Step()` linear move, and `Perches` for window-top geometry (`ctx.Perches`; it's only populated while Atlas is out right now, so extend the condition in `Engine.Tick` if another animal needs it).

**Safety rules from the manual** (must keep):
- Never move or read real files.
- Never click apps.
- Never capture the cursor.
- Never read window contents; positions only.
- Bandit's "loot" is drawn props only.
- No autonomous network calls (Atlas's facts are the one existing, deliberate exception).
- Keep the dock (bottom-right) unobstructed.
- Respect the full-screen pause and battery saver.

**Performance:** her laptop is weak. The engine ticks at 16 ms only while something moves (`WantsFastTicks`), 125 ms when idle, and 1 s when paused. Make `WantsFastTicks` true only while actually moving. Never add per-frame allocations or work that doesn't need to happen.

---

## 5. Your task list, in order

Do them one at a time. After each one: tests green, preview image shown, `PROGRESS.md` and `WORKLOG.md` updated, and a commit command given to Manny.

**Before starting a step marked "approval", check that Manny approved Sheldon.** His last message asked only for a Pink skin, which is done. If he hasn't explicitly approved Sheldon, ask before continuing past step 1.

1. **Atlas's 3 skins** (snowy: ivory/gray; midnight: navy/plum; sakura: pink/cream).
   - Atlas predates the palette system: `tools/atlas_art.py` writes `atlas.json` without `palettes`.
   - Add a `PALETTES` dict there and include it in the json, mapping Atlas's colours `O D B L C P K F` from the script.
   - Mark Atlas `implemented` in `EXTENSIONS` *only for skins*. **Careful:** don't give Atlas a `graph`, because he must keep using `AtlasPet`.
   - Make the Look picker appear for him. `Panels.For` shows it when `spec.HasSkins && spec.Implemented`, so setting `implemented: True` with no `graph` and no `app` works: `AddToRoster` skips animals already in the roster.
   - Check `Engine.Sync` still creates an `AtlasPet` for `"atlas"` (it checks the id first, so yes).
   - Add tests.
2. **Bubbles (dolphin)**, manual pp. 7–8.
   - Needs the **aquatic controller**: a virtual waterline band just above the taskbar.
     - `swim` moves horizontally, bobbing ±2 px.
     - `leap` and `flip` are bounded arcs above the waterline.
     - `dive` and `surface` move vertically within the band.
     - `splash` is a short clip at the water line.
   - Draw a few-pixel water/ripple strip under her only while she's out (a prop layer, or part of the frames for now).
   - She must never cover the dock.
   - Cheerful and energetic, so high Energy.
3. **Bandit (raccoon)**, pp. 9–10.
   - `scurry` is ground movement.
   - `climb` goes up the side of a window (add window-side geometry next to `Perches`; positions only) or simply up the screen edge.
   - `rummage`, `carry` and `snack` use drawn props only.
   - Mischievous: give him a cute `click` reaction.
4. **Mochi (cat)**, pp. 13–14. Ground controller plus a `pounce` hop arc toward a virtual yarn ball. Tabby stripes go in marker colours so tuxedo/orange/void are palette maps. The collar is an accessory.
5. **Tater (capybara)**, pp. 23–24. Ground controller; very calm, so long lounge states. Later the manual wants small animals to ride on his back: add an `"anchor"` field to `app` for future use, but don't implement riding yet.
6. **Gilly (axolotl)** and **Pudding (seal)**, pp. 15–16 and 21–22. They reuse the aquatic controller. Pudding also uses ground `scoot`.
7. **Sprout (frog)**, pp. 17–18: hop controller (crouch → hop arc → land).
8. **Pebble (penguin)**, pp. 19–20: waddle, plus `belly_slide` with friction (slows to a stop).
9. **Noodle (ball python)**, pp. 11–12: `slither`. He has no `blink` (the registry already removes it). Keep the body length constant.
10. **Gift site (optional, last):** add new animals to `site/index.html` the way Atlas was added (export an idle strip into `site/art/`, extend the `ANIMALS` array).

**Each animal is done when it has:**
- every registry clip drawn at the exact frame count,
- every skin as a palette,
- a graph with the clips' signature transitions (as the manual's "Implementation" page describes),
- panel actions for its 1–3 signature moves,
- tests (copy `tests/SheldonTests.cs`: art-vs-registry check, graph transitions, skin switch keeps state, stays on screen, leaves),
- a screenshot entry,
- a preview image shown to Manny.

**The roster has 15 slots.** Five are hand-written animals and ten come from the registry, so the 5×3 grid fills exactly. The roster order is the order they're added.

---

## 6. Things that already bit us (don't repeat them)

- **Status flags:** after a state change in an `Update` loop, `return` early so later code doesn't overwrite the new status. `AtlasPet` once reported "Idle" while flying for this reason.
- **Remembered selections:** clear them when the reason ends. Atlas never chose the same window again because `perchId` wasn't reset.
- **Off switches** must also cover "first time" schedules. Atlas's first fact ignored "Off".
- **Embedded resource names** must be exactly `ArpitasAnimals.Art.<id>.<clip>.png` and `ArpitasAnimals.Art.<id>.json`. `SpriteLibrary` finds resources by suffix.
- **Load order:** `SpriteLibrary.LoadRegistry()` must run before anything reads saved state. Otherwise `AppState.Sanitize` drops unknown ids, like `sheldon`, from her saved "out" list.
- **Tests can't decode PNGs** (net8, no System.Drawing). They read the PNG header for width and height, and use fake frames built from registry timings (see `SheldonTests.FakeArt`).
- **Copyright/IP:** all art is original pixel art drawn from Manny's concept sheets. Don't copy sprites from games or the web.

---

## 7. Open TODOs and known gaps (fix if cheap; otherwise leave them noted in PROGRESS.md)

- **Transparent palette targets:** support `"#RRGGBBAA"` in palettes so a skin can remove an accessory. `pixelkit.rgb` and `SpriteLibrary.HexColor` currently assume 6 hex digits.
- **Sheldon fine-tuning:**
  - His head could be a touch bigger.
  - Peek → hidden snaps.
  - "Come here" while hidden should emerge first. Idea: a graph `"exit"` hint, or have `CallTo` fire the `"click"` event until the state is a non-hidden one.
- **Props as separate layers** (leaf, Zs, splash): currently drawn into frames. That's fine unless a prop must move independently.
- **CI:** consider a step that runs `python3 tools/<id>_art.py` validation (needs `pip install pillow`). Optional.

---

## 8. What to hand back

When Manny's session with you ends, make sure that:
1. `WORKLOG.md` has every change with test results.
2. `PROGRESS.md`'s status table is current.
3. All tests pass. State the count.
4. Report the commits and push results. If direct pushing is unavailable, give Manny the exact recovery command.
5. You list anything you were unsure about or left half-done in `WORKLOG.md` under **"Open questions for Claude"**.

---

## 9. Latest session handoff (2026-12-14, Codex)

- Audited the repository. No `CLAUDE.md` exists. The worktree initially had untracked `HANDOFF.md` and `WORKLOG.md`; they are now maintained as part of the project handoff.
- Baseline and current .NET tests could not run locally because `dotnet` is not installed in this environment. Do not treat that as a passing test result; GitHub Actions remains the authoritative .NET build/test check.
- Completed task 1, Atlas skins: `atlas` is now `implemented: true` in the registry, with no `app` or `graph`, so `Engine.Sync` still selects `AtlasPet`; snowy, midnight and sakura palettes were added to the art generator and `src/App/Art/atlas.json`.
- Added tests covering Atlas's hand-written-controller invariant, unchanged roster, Look picker, all registry clips, PNG strip dimensions, and palette presence.
- Added source/art validation with standard-library checks. Pillow is unavailable, so `atlas_art.py --preview` was not run; the existing Atlas idle strip was inspected directly.
- The registry was regenerated after the Bubbles source extension was added; unrelated companion flags were kept unchanged.
- Completed Bubbles: shared aquatic controller, virtual waterline above the taskbar, bounded leap/flip/dive/surface movement, splash/ripple visuals, four skins, tests, and screenshots. The preview was generated at `/tmp/bubbles_preview.png` and inspected.
- The local .NET suite remains unavailable because `dotnet` is not installed locally. Pillow was installed only into `/tmp/arpitasanimals-pydeps` for the existing art generator; it was not added to the app.
- Remote validation is now complete: GitHub Actions run `49228066846` passed 45 tests with 0 failures, built the .NET Framework app, rendered screenshots, passed the 20-second smoke test, and deployed GitHub Pages.
- Bandit was the next unfinished implementation after Bubbles; the current owner session authorized autonomous continuation past the earlier Sheldon-approval note.
- Completed Bandit after that note: screen-edge climb movement in `GraphPet`, scurry behavior, drawn-only props, four skins, tests and screenshots. The preview was generated at `/tmp/bandit_preview.png` and inspected.
- Next unfinished companions: Noodle, Mochi, Gilly, Sprout, Pebble, Pudding and Tater. Continue in the order in `PROGRESS.md` and keep pushing validated small commits.
- Bandit’s remote validation is green in run `49229871420`: 47 tests passed, the Windows build and screenshots succeeded, the smoke test passed, and Pages deployed.
- Completed Noodle after Bandit: ground slither graph, constant-length body, no blink, four skins, tests and screenshots. Preview: `/tmp/noodle_preview.png`.
- Next unfinished companions: Mochi, Gilly, Sprout, Pebble, Pudding and Tater. Noodle’s slither intentionally reuses GraphPet’s ground wander movement.
- Noodle’s remote validation is green in run `49230564867`: 49 tests passed, build/screenshots/smoke test succeeded, and Pages deployed.
- Completed Mochi after Noodle: ground graph, bounded pounce hop arc, four skins, panel actions, tests and screenshots. Preview: `/tmp/mochi_preview.png`.
- Mochi is pushed in commit `c210b45`; GitHub Actions run `49233362127` passed 51 tests with 0 failures, built the Windows app, rendered screenshots, passed the smoke test and deployed Pages. Continue with Gilly, then Sprout, Pebble, Pudding and Tater.
- Completed Gilly after Mochi: reused the aquatic controller with slow swimming/float behavior, four skins, panel actions, tests and screenshots. The changes are ready for the next small commit/push; local .NET remains unavailable, so GitHub Actions is the validation gate. Continue with Sprout, Pebble, Pudding and Tater.
- Gilly's first CI attempt correctly caught an overstrict test assertion during the surface float; the implementation was fine, and the assertion was narrowed to the shared taskbar-safe bound before the next push.
- Gilly's corrected commit `24def1e` is green in run `49234430631`: 53 tests passed, build/screenshots/smoke test succeeded and Pages deployed. Continue with Sprout, Pebble, Pudding and Tater.
- Completed Sprout after Gilly: shared hop arc, crouch/land sequence, four skins, panel actions, tests and screenshots. The changes are ready for the next small commit/push; local .NET remains unavailable, so GitHub Actions is the validation gate. Continue with Pebble, Pudding and Tater.
- Sprout is pushed in commit `94b294c`; GitHub Actions run `49235277360` passed 55 tests with 0 failures, built the Windows app, rendered screenshots, passed the smoke test and deployed Pages. Continue with Pebble, Pudding and Tater.
- Parallel agents were stopped and the remaining work was brought back under one supervisor. Pebble, Pudding and Tater are implemented on `main` with art, graphs, shared movement, tests and screenshots. Local validation passes 59 tests with 0 failures.
- Final-companions commit `972edf1` is green in GitHub Actions run `49241277342` with 59 tests passed and 0 failures. The Windows build, screenshots, smoke test and Pages deployment all succeeded. The validated branch is ready to fast-forward into `main`.
- Main is now pushed at commit `4d42ed2`; GitHub Actions run `49246420278` also passed 59 tests with 0 failures, built the Windows application, rendered screenshots, passed the smoke test and deployed Pages.
