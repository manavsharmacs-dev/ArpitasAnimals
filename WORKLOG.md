# Work log

Newest at the bottom. Every AI working on this repo appends an entry. Commit and push validated changes in small coherent commits when the owner has authorized it.

## 2026-12-13 (Claude)
- Built the app, the gift website, and GitHub Actions CI with Pages. Live at https://manavsharmacs-dev.github.io/ArpitasAnimals/
- Added Atlas the owl: art (`tools/atlas_art.py`), `AtlasPet`, window perching (`Perches.cs`), and fun facts (`FunFacts.cs`, `FactLibrary.cs`).
- Tests: 30 passed.

## 2026-12-14 (Claude)
- Audited the repo against the design manual and starter package. Ported the registry to `tools/registry/characters.py`, which generates `src/Registry/characters.json`.
- Added the shared engine: `Registry.cs`, `GraphPet.cs` (data-driven behaviour graph + ground controller), `SpriteSet.Recolored` (palette skins), the skin picker ("Look") in control panels, and per-animal skin persistence in `PetSettings[id]["skin"]`.
- Sheldon proof of concept:
  - `tools/pixelkit.py` and `tools/sheldon_art.py`
  - all 13 registry clips
  - skins: default, moss, desert, galaxy, and pink (added at Manny's request)
  - tests in `tests/SheldonTests.cs`
- Tests: 41 passed, 0 failed.
- Waiting on: Manny's approval of Sheldon before Phase 3 (Bubbles, Bandit). See HANDOFF.md section 5.

## Open questions for Claude
- (none yet)

## 2026-12-14 (Codex)
- Completed Atlas's registry skin support without replacing the hand-written `AtlasPet` controller.
- Added snowy, midnight and sakura exact-colour palettes to `tools/atlas_art.py` and `src/App/Art/atlas.json`; marked Atlas implemented in the generated registry so the existing Look picker appears while the roster remains unchanged.
- Added regression tests for Atlas's controller/roster invariants, registry clips, native PNG dimensions and palette coverage.
- Files touched: `tools/atlas_art.py`, `tools/registry/characters.py`, `src/Registry/characters.json`, `src/App/Art/atlas.json`, `tests/SheldonTests.cs`, `tests/AtlasTests.cs`, `PROGRESS.md`.
- Validation: Python AST parsing, registry/art JSON checks, all 13 Atlas PNG strip dimensions, and `git diff --check` passed. The .NET test suite could not run because this environment has no `dotnet` executable. The art preview generator could not run because Pillow is not installed; the existing Atlas idle strip was inspected directly and remains valid.
- Decision: regenerated the registry after editing its source and kept all unrelated companion flags unchanged.

## Open questions for Claude
- Bubbles was the next unfinished companion after Atlas; its completion is recorded in the following entry. The repository handoff previously requested Sheldon approval before proceeding beyond Atlas, but the current owner session explicitly authorized autonomous continuation.

## 2026-12-14 (Codex)
- Completed Bubbles, the first aquatic registry companion: data-driven swim, leap, flip, dive, surface and splash states with safe waterline positioning above the taskbar.
- Added original pixel art for all 13 registry clips, with default, sunset pink, arctic white and lavender palette skins, plus the generated art metadata and embedded-resource wiring.
- Added Bubbles panel actions, lavender spotlight/control screenshots, shared aquatic movement tests, and README/progress updates.
- Files touched: `tools/registry/characters.py`, `src/Registry/characters.json`, `tools/bubbles_art.py`, `src/App/Art/bubbles.json`, `src/App/Art/bubbles/*.png`, `src/Core/GraphPet.cs`, `src/App/ArpitasAnimals.csproj`, `src/App/MainUi.cs`, `src/App/Screenshots.cs`, `tests/BubblesTests.cs`, `README.md`, `PROGRESS.md`.
- Validation: Bubbles art generator wrote 13 clips and `/tmp/bubbles_preview.png`; preview inspected. Standard-library registry/art checks passed for all 13 PNG dimensions and four palettes. `git diff --check` passed. The .NET test suite remains unrun because `dotnet` is not installed locally; CI must confirm the C# compile and tests.
- Remote validation: GitHub Actions run `49228066846` passed with 45 tests, 0 failures, the .NET Framework build, UI screenshots, 20-second four-animal smoke test, and GitHub Pages deployment.
- The existing dev-only Pillow dependency was installed into `/tmp/arpitasanimals-pydeps`; no runtime dependency was added to the application.

## Open questions for Claude
- The next unfinished companion is Bandit, which needs the shared climb controller and simulated rummage props. Review the existing handoff's Sheldon-approval note if that gate is still desired.

## 2026-12-14 (Codex)
- Completed Bandit: added a shared screen-edge climb movement to `GraphPet`, with bounded vertical movement that stays above the taskbar and below the top edge; his regular scurry uses the existing ground wander controller.
- Added original pixel art for all 13 registry clips, default/cinnamon/albino/midnight skins, drawn-only rummage box and snack props, panel actions, screenshot coverage and regression tests.
- Files touched: `tools/registry/characters.py`, `src/Registry/characters.json`, `tools/bandit_art.py`, `src/App/Art/bandit.json`, `src/App/Art/bandit/*.png`, `src/Core/GraphPet.cs`, `src/App/ArpitasAnimals.csproj`, `src/App/MainUi.cs`, `src/App/Screenshots.cs`, `tests/BanditTests.cs`, `tests/PlatformTests.cs`, `tests/SheldonTests.cs`, `README.md`, `PROGRESS.md`.
- Validation: Bandit art preview generated at `/tmp/bandit_preview.png` and inspected; registry, graph targets, palette coverage and all 13 PNG dimensions passed; `git diff --check` passed. The local .NET suite is unavailable because `dotnet` is not installed; CI validation will follow the push.
- Remote validation: GitHub Actions run `49229871420` passed 47 tests, 0 failures, built the Windows app, rendered screenshots, passed the 20-second smoke test and deployed GitHub Pages.
- Decision: implemented climbing on the screen edge rather than reading window contents or adding window-side geometry, preserving the safety rules and avoiding platform-specific APIs.

## Open questions for Claude
- The next unfinished companions are Noodle, Mochi, Gilly, Sprout, Pebble, Pudding and Tater. Continue in the order in `PROGRESS.md`; the aquatic controller can be reused by Gilly and Pudding.

## 2026-12-14 (Codex)
- Completed Noodle: added a ground-controlled slither graph, no-blink registry behavior, constant-length wavy body art, banana/piebald/lavender skins, tongue/raise-head/coil actions, screenshots and tests.
- Files touched: `tools/registry/characters.py`, `src/Registry/characters.json`, `tools/noodle_art.py`, `src/App/Art/noodle.json`, `src/App/Art/noodle/*.png`, `src/App/ArpitasAnimals.csproj`, `src/App/MainUi.cs`, `src/App/Screenshots.cs`, `tests/NoodleTests.cs`, `tests/PlatformTests.cs`, `tests/SheldonTests.cs`, `README.md`, `PROGRESS.md`.
- Validation: Noodle preview generated at `/tmp/noodle_preview.png` and inspected; registry, graph targets, no-blink rule, palette coverage and all 12 PNG dimensions passed; `git diff --check` passed. CI validation will follow the push.
- Remote validation: GitHub Actions run `49230564867` passed 49 tests, 0 failures, built the Windows app, rendered screenshots, passed the 20-second smoke test and deployed GitHub Pages.
- Decision: reused the existing ground `wander` movement for slithering, keeping body length and animation timing data-driven without adding a new controller.

## Open questions for Claude
- Mochi's pounce uses the shared bounded hop arc and a drawn-only imaginary yarn ball is represented in the art; it does not capture or move the real cursor.

## 2026-12-14 (Codex)
- Completed Mochi: added the data-driven ground graph with pounce hop arc, loaf/sleep/stretch/swipe actions, click/startled reactions, and four skins (default, tuxedo, orange tabby, void).
- Added original pixel art for all 14 registry clips, art metadata, embedded-resource wiring, chip colour, panel actions, Tuxedo spotlight/control screenshots and regression tests.
- Validation: generated `/tmp/mochi_preview.png`; registry, graph targets, palette coverage and all 14 PNG dimensions passed; `git diff --check` passed. The local .NET suite remains unavailable because `dotnet` is not installed.
- Remote validation: GitHub Actions run `49233362127` passed 51 tests, 0 failures, built the Windows app, rendered screenshots, passed the 20-second smoke test and deployed GitHub Pages.

## Open questions for Claude
- The next unfinished companions are Gilly, Sprout, Pebble, Pudding and Tater. Continue in the order in `PROGRESS.md`.

## 2026-12-14 (Codex)
- Completed Gilly: reused the aquatic controller with slow swimming and a gentle float state, plus gill-wiggle, bubble and happy actions, four skins and a click/startled graph.
- Added original pixel art for all 12 registry clips, art metadata, embedded-resource wiring, chip colour, Wild Type spotlight/control screenshots and regression tests.
- Validation: generated `/tmp/gilly_preview.png`; registry, graph targets, palette coverage and all 12 PNG dimensions passed; `git diff --check` passed. The local .NET suite remains unavailable because `dotnet` is not installed; CI validation follows the push.
- First CI attempt exposed an overstrict test bound during Gilly's intentional surface float (72.88 points is still above the taskbar); the test now uses the same safe lower bound as Bubbles.
- Remote validation: corrected GitHub Actions run `49234430631` passed 53 tests, 0 failures, built the Windows app, rendered screenshots, passed the 20-second smoke test and deployed GitHub Pages.

## Open questions for Claude
- Gilly's float state uses the existing aquatic surface easing and stays above the taskbar. The next unfinished companions are Sprout, Pebble, Pudding and Tater.

## 2026-12-14 (Codex)
- Completed Sprout: added the shared bounded hop arc with crouch → hop → land sequence, croak/tongue-catch actions, click/startled reactions and four skins.
- Added original pixel art for all 13 registry clips, art metadata, embedded-resource wiring, chip colour, Strawberry spotlight/control screenshots and regression tests.
- Validation: generated `/tmp/sprout_preview.png`; registry, graph targets, palette coverage and all 13 PNG dimensions passed; `git diff --check` passed. The local .NET suite remains unavailable because `dotnet` is not installed; CI validation follows the push.
- Remote validation: GitHub Actions run `49235277360` passed 55 tests, 0 failures, built the Windows app, rendered screenshots, passed the 20-second smoke test and deployed GitHub Pages.

## Open questions for Claude
- Sprout's hop uses the shared safe bounded arc. The next unfinished companions are Pebble, Pudding and Tater.

## 2026-12-14 (Codex)
- Took over the remaining companion work sequentially after stopping the parallel agents.
- Completed Pebble with a shared friction-based belly-slide controller, waddle/spin/flap/snow behavior, four skins and screenshot coverage.
- Completed Pudding with amphibious ground scoot and aquatic float/surface movement, balance-ball/clap actions, four skins and screenshot coverage.
- Completed Tater with calm ground wandering, lounge/social-perch states, nibble/wake actions, four skins and screenshot coverage.
- Added original pixel art for all 38 final-companion clips, embedded-resource wiring, roster chip colors, final roster slots and regression coverage.
- Validation: generated `/tmp/pebble_preview.png`, `/tmp/pudding_preview.png`, and `/tmp/tater_preview.png`; registry/art parity and `git diff --check` passed. Local .NET validation passed 59 tests with 0 failures using the repository-compatible .NET 8 SDK. GitHub Actions validation is still required for the Windows build, screenshots, smoke test, and Pages deployment.
- Remote validation: GitHub Actions run `49241277342` passed 59 tests, 0 failures, built the Windows application, rendered all screenshots, passed the 20-second smoke test and deployed GitHub Pages.

## Open questions for Claude
- Pebble, Pudding and Tater are ready for the Windows CI gate. Tater's future companion back anchor remains metadata work for a later riding feature.

## 2026-12-14 (Claude): art review and redraws
- Reviewed the overnight companion work. Engine, registry, tests and CI were solid (59 passed). Art quality was the gap: several animals didn't read as their species, and many signature clips were nearly static.
- Redrew five companions from scratch with the shared toolkit. Same clips, frame counts and palette colours, so the engine, tests and skins are untouched:
  - **Gilly:** axolotl body, six feathery gill fronds (outlined crown), wide smile, undulating finned tail, tiny legs.
  - **Mochi:** side-view tabby cat. Pointed ears, stripes, cream muzzle and chest, red bell collar, upright tail, four legs. Sit, loaf, stretch, swipe and an airborne pounce at the yarn are real poses.
  - **Bandit:** chubby raccoon. Black eye mask on a light face, round ears, ringed bushy tail, dark glove paws. Climbs upright with alternating reaching arms. Rummages head-first into a box and pulls out a sock (drawn prop).
  - **Pudding:** seal. Earless round head, whiskers, front flipper, split tail. Real scoot, clap and ball balance. Was oversized; now matches the others. Script moved from raw PIL drawing to `pixelkit`.
  - **Noodle:** thick ball python on a constant-length spine. Golden, dark-rimmed blotches (now visible in default; before, the marker mapped to the body colour), cream jaw. Slither is a travelling S-wave; coil winds the same spine into a pile with his head on top.
- Real motion for flat signature moves: Bubbles' leap (nose-up/nose-down arc), full backflip and dive; Pebble's belly slide (tips forward, snow spray) and spin. Added `pixelkit.turned()`, a nearest-neighbour rotation that keeps colours exact so skins still apply.
- **Live gift-site bug fixed:** `site/art/{pebble,pudding,tater}-idle.png` were single 60×50 frames, but the page treats them as 4-frame strips, so they rendered as stretched slivers. They're now the real strips at a matching size (scale 1.9). The phone layout also now fits 4 animals per side (the fit formula assumed 2).
- Tests: 59 passed, 0 failed. Site checked in Chromium at laptop and phone sizes with no console errors.

## Open questions for Claude
- Still simple, but fine for now: Sprout, Pebble's body (no flippers), Tater. Mochi's legs could be a touch shorter.

## 2026-12-14 (Claude): realistic redesign of six companions
- Manny asked for Tater, Pudding, Pebble, Sprout, Bandit and Bubbles to look more realistic but still cute, matching Zorro and Bruno (Olly and Quacky are fine).
- Added `tools/realkit.py`, the Zorro/Bruno recipe: real silhouettes built from parts; a 3–4 tone ramp per part (light band on top, darker underside); subtle deterministic fur texture; one dark outline around the whole silhouette; small eyes with a single shine pixel. Every colour sits in a ramp, so skins stay exact colour maps.
- Redrew all six on it, with the same clips and frame counts as the registry, and every skin re-authored:
  - **Tater:** capybara. Barrel body, blocky head, blunt square snout, tiny ears, stocky legs; citrus hat accessory (berry in Strawberry); a little bird on his back for `social_perch`.
  - **Pudding:** harbor seal. Torpedo body, dog-like muzzle, big eyes, ear hole (no flap), whisker pads, spots, clawed fore-flipper, hind flippers.
  - **Pebble:** penguin. Upright, dark back and head, white front, flipper, beak, webbed feet; gold neck patch in Emperor (marker colour); belly slide tips onto his tummy.
  - **Sprout:** frog. Bulging golden eyes on top of the head, eardrum, long mouth line, folded back leg, webbed feet, throat pouch that balloons on croak, back blotches, sprout accessory.
  - **Bandit:** raccoon. Hunched back, grizzled fur, pointed snout, black mask with white brows and muzzle, white-rimmed ears, dark paws, banded tail.
  - **Bubbles:** bottlenose dolphin. Melon and short beak, smile line, swept-back dorsal fin, flipper, flukes, countershading, smooth skin.
- Site idle strips for Pebble, Pudding and Tater refreshed from the new art.
- Tests: 59 passed, 0 failed. Gift site renders in Chromium at laptop and phone sizes with no errors.

## Requested next (from Manny)
- **A cow that swims around and jumps out of the water with the dolphin.** Needs:
  - a registry entry (`tools/registry/characters.py`), using the aquatic controller like Bubbles and Gilly
  - a joint-jump social behaviour (when Bubbles leaps, the cow sometimes leaps alongside)
  - a 16th roster slot, because the select screen's 5×3 grid is full: grow the grid, or add paging/scrolling

## 2026-12-14 (Claude): Clover the swimming cow
- Added **Clover**, Manny's own addition and the 16th animal: a Holstein cow who swims and leaps out of the water with Bubbles.
  - Registry entry in `tools/registry/characters.py`: aquatic controller, 14 clips (common + swim, surface, leap, dive, splash, float, moo), skins default/highland/strawberry/chocolate, panel actions Leap, Moo, Float.
  - Art: `tools/clover_art.py` in the realistic style. Patches, pink muzzle, horns, sideways ears, tufted tail, legs paddling below a slim wavy waterline; the leap lifts the whole cow out of the water.
- Shared engine additions (data-driven, reusable by any animal):
  - `friend_leap` graph event: a swimmer joins a nearby (<320 pt) aquatic friend's fresh leap or flip, with a 3 s cooldown. Bubbles and Clover both have it, so either can start a jump together.
  - `follow` node hint: while swimming, usually head toward an animal with that tag (Clover follows "dolphin").
  - `GraphPet.StateTime`.
- The roster grows by a row as needed (`Roster.Slots` = 15, or the next multiple of 5). The select grid shrinks the cards to fit 4 rows, and card/placeholder layout is now relative to card height.
- Tests: 64 passed, 0 failed (new: `tests/CloverTests.cs`, covering joint leaps both ways, ignoring far friends, drifting toward Bubbles, staying on screen, art vs registry). Select screen and panel checked in the rendered screenshots.

## 2026-12-14 (Claude): renames
- Display names changed at Manny's request: Mochi → **Twix**, Clover → **Arpa**, Bubbles → **Manav** (Arpa's bio updated to mention Manav). Ids (`mochi`, `clover`, `bubbles`) are unchanged, so saved settings, art and code paths keep working. Tests: 65 passed.

## Arpa's UFO mode
- Every so often (when the panel's **UFO mode** switch is on — default on) a pixel saucer with a little green alien glides in, switches on a see-through tractor beam, lifts Arpa ~120 pt out of the water and drifts her around for 8–12 s; the beam flickers, she tumbles back down into the water with a splash, and the saucer zooms off.
- **Beam me up** button calls it any time (even with the switch off). Clicks don't interrupt an abduction.
- Engine: registry `toggles` (panel switches) and node `requires` (state only happens on its own while that switch is on); GraphPet moves `ufo`/`drop` + `GraphPet.Ufo` info; `src/App/Ufo.cs` draws the saucer/beam in its own click-through window.
- Art: new `abducted` (legs dangling, swaying) and `drop` (upside-down tumble) clips.
- Tests: 68 passed (beam-up → drop → splash, clicks mid-abduction, switch off = never).

## 2026-12-14 (Manny): future feature ideas
- API integration direction: make real-world info optional, fetch it asynchronously and infrequently, cache a small result set locally, and let an animal speak a grounded line from the cache. Keep a source link/attribution; use offline fallback. Potential sources: GNews for a daily topical headline (free tier is non-commercial and delayed), Open-Meteo for weather reactions (no key for non-commercial use), NASA APOD for Atlas's daily space postcard, and iNaturalist for occasional wildlife observations near a user-chosen area.
- Sprout news idea: fetch a handful of animal/nature/science stories about once a day, then pick an unused headline for an occasional short line. Don't make a network request for every speech event.
- Manny likes **Inky the octopus** as a potential aquatic companion. The red-panda, hedgehog and sea-turtle concepts were rejected as too close to existing animals.
- New functionality-first candidates for the other three optional slots (two land, two aquatic total; proposals only):
  - **Inky (aquatic):** a reef scout that can reveal a recent real-world marine/coastal wildlife observation from iNaturalist and save a small discovery journal with source links, distinct from Atlas's general fact delivery.
  - **Mica, a firefly (land):** a day/night companion using sunrise and sunset data to glow at dusk and optionally begin a quiet wind-down mode.
  - **Timber, a beaver (land):** an opt-in read-only calendar companion that builds a tiny dam as the next event approaches and gives a quiet time-to-event reminder; calendar sign-in makes this the higher-effort/privacy-sensitive idea.
  - **Luna, a moon jelly (aquatic):** a tide clock using a chosen NOAA coastal station; glow and vertical drift follow the tide, with a small next-high/low-tide readout. NOAA station coverage makes this most suitable for a coastal location.
- Preserve the earlier lightweight API approach: fetch asynchronously and infrequently, cache results, show source links, and fall back offline. Avoid requests on every idle/animation tick.

## The living world (day/night, Christmas, homes, treats, friends, mischief)
- **Sun & moon:** 20 minutes of day, 20 of night (follows the real clock). A pixel sun with a little face, then a crescent moon with twinkling stars, arc across the sky *behind her apps* (on the desktop). At night the animals go home to sleep; Atlas the owl does the opposite (awake at night, dozy by day).
- **Christmas (every December, switchable):** Santa hats on everyone, Christmas lights on the homes, snow showers (~5 min of every 9). Snow settles on the taskbar (not under windows or taskbar icons) and on the homes' roofs. When it snows they run for shelter — their own home, under an open window, or by a taskbar app icon. Pebble plays in it; Twix hisses at the sky first; Tater soaks in his hot spring.
- **Homes on the taskbar:** doggie bed (Zorro & Bruno share), cat tree (Twix sleeps on top), **Club Arpita** (Manav, Arpa, Gilly, Pudding), hot spring (Tater), igloo (Pebble), sunny rock (Sheldon & Noodle), lily pond (Sprout), trash can (Bandit), hammock (Olly), nest (Quacky). Art: `tools/homes_art.py`.
- **Treats:** dock → Treats → drag one onto the desktop. It falls to the taskbar; the animal who loves it most comes running (hearts!). Bone, fish, banana, strawberry, lettuce, cookie.
- **Best friends:** the dogs nap together in their bed; Gilly rides on Sheldon's shell; Quacky rides on Arpa while she floats.
- **Mischief:** Manav swims up to someone and sprays them with water hearts (each reacts their own way); Twix stalks a dog, hisses and swipes — the dog yelps and runs (sometimes Zorro chases her instead); Zorro chases everyone who walks or swims, and each escapes in style (Sheldon hides in his shell, Sprout hops, Pebble belly-slides, swimmers dive, Tater doesn't care).
- **Tater is semiaquatic:** new `soak` clip — up to his chin in his hot spring.
- **Party!** (dock): everyone lines up and marches across the screen, swimmers leaping, confetti.
- **Postcard** (dock): saves a picture of the animals right now (drawn fresh, not a screenshot) to Pictures\Arpita's Animals and opens it.
- Settings: Sun and moon / Christmas / Homes switches.
- Engine: shared **errands** (`src/Core/Errands.cs`) that can take over any animal; `World` + `Director` (`src/Core/World.cs`, `Director.cs`); Windows drawing in `src/App/WorldViews.cs`, `Postcard.cs`, `TreatTray.cs`.
- Tests: 87 passed (19 new in `tests/WorldTests.cs`).
- Not yet: love notes (on hold). Merged on top of the Ocean World prototype (58d942d) without touching it.

## Ocean World: water in front, land raised behind, and a dive button
- Water fills the bottom of the screen (where the buttons sit); the land is raised up behind it, with every land home standing on it. Club Arpita is down on the seabed.
- **The ▼ button sinks the view underwater** (the whole screen becomes sea: swimmers, divers, kelp, Club Arpita on the seabed); **▲ brings it back up** to the land. ~1 second ease, with a rush of bubbles.
- Everyone knows what water is (`src/Core/Ocean.cs`):
  - **Swimmers** (Manav, Arpa, Gilly) never leave the sea: surface, dive, leap out (Manav, Arpa), hang out at Club Arpita.
  - **Divers** (Pebble, Sheldon, Sprout, Pudding) jump in off the land, swim underwater, then swim up and hop back out.
  - **Paddlers** (Zorro, Bruno, Quacky, Tater) jump in and float with their heads up (Tater in his soak pose), then hop back out.
  - **Land-only** (Olly, Twix, Bandit, Noodle) stay on the land and peer down at the water: Twix hisses at it, Bandit washes his snack. Atlas flies out low over the water and back.
- The sea is drawn over whatever is in it (deeper = darker), splashes when they go in and out, bubbles from divers. Animates only while the screen is open. Decorations untouched (next).
- Tests: 96 passed (9 in `tests/OceanTests.cs`).

## Mac version v0.1 (`mac/`)
- Native Swift/AppKit + SwiftUI app, built with `mac/build.sh` (Command Line Tools only, no Xcode). Runs from the menu bar (🐾).
- All 16 animals, same art and behaviour data as Windows (copied from `src/` at build time; Olly/Quacky + roster exported to `mac/art/` by `mac/tools/ExportArt.cs`).
- Behaviour engine ported from GraphPet/StandInPet: the 11 graph animals run their characters.json graphs (wander, swim, leap/flip, dive, hop, slide, climb; click/startled/friend_leap). The rest wander, sit, nap; Zorro chases.
- Transparent window per animal (crisp pixels, click-through except the animal); click = hop, double-click = picker, right-click = Come here / Look / Put away.
- Picker: grid, detail pane, skins, bring out / put away (max 5), keep-on-top toggle. State in UserDefaults.
- Verified: builds, `--selftest` passes for all 16, launches and runs. Next steps and the port plan: `mac/MAC_HANDOFF.md`.

## Mac Ocean World first pass
- The world is one taller desktop scene, rendered at the desktop window level above wallpaper and behind icons, app windows, Dock, and menu bar. The viewport pans smoothly down to the underwater region and back to the land shelf above the Dock.
- Added a visible arrow control and a red Stop button, plus a menu-bar kill switch and Quit item. Stop hides the scene and terminates the app. Normal background clicks pass through; decoration placement only catches a click on the exposed desktop.
- Ocean World opens on app launch; the menu bar and picker manage animals, size, and placing coral, sea grass, and seaweed. Decorations and coordinates are saved in UserDefaults. Needs on-screen review against the Windows reference.

## Mac idle animation load
- Keep 30 Hz updates while any animal is moving or transitioning; lower to 8 Hz when all are idle, using each pet's existing `wantsFast` signal. This preserves elapsed-time animation updates while reducing idle redraw/tick work.
- Tried to launch the Mac picker for visual review, but this environment's Launch Services reports the app executable missing and direct launch aborts inside AppKit before app code. No screenshots were saved. Revisit visual review on Manny's Mac.

## Mac Terminal launcher
- Added a `arpitasanimals` Zsh command in `~/.zshrc` that runs the installed app executable directly, avoiding Launch Services from the project folder. The command avoids duplicate instances; Terminal remains attached so Ctrl+C is an additional stop path. The app also has its red Stop button and menu-bar kill switch.
- `zsh -n` passes for the runner and shell config. Launch Services reports `kLSNoExecutableErr` despite the valid bundle and existing Mach-O; direct launch from the Codex process aborts in AppKit before app code. The alias is intended to be run from the user's interactive Terminal.

## Mac world rebuilt: land behind, water in front, flood to go under (2026-12-15, Claude)
- What Manny wants (this replaces the "Mac Ocean World first pass" scene above): a strip of **land** where the animals do whatever they like, a parallel strip of **water in front of it, where the Dock is**, and a ↓ button that **floods the whole screen** so we're underwater.
- `mac/Sources/OceanWorld.swift` rewritten; `Scenery.swift` is new (pixel-art land, sea, waves, seabed). The rest of the desktop stays see-through. The scene used to be an opaque full-screen picture with the sea behind and the land in front.
- Habitat rules (`Habitat.of`):
  - Land only: Olly, Zorro, Bruno, Twix, Bandit, Noodle, Sheldon, Atlas.
  - Land, with floats on the surface: Quacky, Tater.
  - Land, with swims on and under the water: Pebble, Sprout, Pudding. They jump in and follow the view down.
  - Always in the water: Manav, Arpa, Gilly.
- Fixed:
  - Land animals walked in the sea (their walking engine was run at a water height). The walking engine now only runs on land (`Pet.landOnly`); `OceanWorldModel` does all swimming.
  - The layout broke with an auto-hiding Dock (height 0).
  - Adding or removing one animal re-placed all of them.
  - Changing a Look didn't show in the world.
  - Animals couldn't be clicked in the world.
  - Every animal was simulated twice, and the whole screen was repainted each frame. It's now Core Animation layers.
- Flooding brings the world in front of the apps until you come back up. Otherwise it sits on the desktop behind them.
- Coral, sea grass and seaweed now always stand on the seabed. Choosing one takes you underwater first.
- Check it with `ArpitasAnimals --worldtest [folder]`: plays all 16 animals through land, flood, underwater and back, checks the habitat rules on every step and saves pictures.
- Windows still has its own Ocean World inside the app window (`src/Core/Ocean.cs`). It has not been changed to match; there the dogs still swim.

## Arpita character, Mac
- Added selectable outfits, land petting, dolphin rides and automatic scuba gear in water. Outfit concepts await review. Swift sources typechecked.

## The island on Windows, homes, looks, personalities, the dogs and Arpita (2026-12-15, Claude)
Both apps now have the same world. **Windows no longer has its own Ocean World in the app window**: `src/Core/Ocean.cs` is gone, replaced by the desktop island (`Shore.cs`, `Scenery.cs`, `ShoreView.cs`), so the note above about dogs swimming on Windows no longer applies.
- **Homes:** Arpita's cottage (new, drawn at her scale), a birdhouse on either side wall (setting: left / right / none), and a home for every animal on the Mac too. Club Arpita is on the seabed with moving lights; `IMusic` / `ClubMusic` is the plug for Spotify.
- **Scale:** Arpita is 92 points tall and fits through her door. Land animals are 1.5 points a pixel (Quacky 2.5), Manav and Arpa 2. Picker cards on the Mac use one common scale.
- **Looks:** original + 4 for every animal (`tools/skins.py` -> `src/App/Art/skins.json`).
- **Personality:** `src/App/Art/personality.json` holds every line, conversation and trick for both apps. **APIs:** `src/App/Art/feeds.json`, one entry per service, no code needed.
- **Dogs:** everything from ZorroBruno (`Dogs.cs`, `mac/Sources/Dogs.swift`), with the 11 personality sliders.
- **Arpita:** on both apps. All her pictures come from one master drawing (`tools/arpita_art.py`), so her face, hair, hoops, necklace, height and build are identical in every outfit and pose; the tool stops if they aren't. Cuteness attacks, petting, carrying, dancing, treats, racing, fetch, riding Manav (`Arpita.cs`, `ArpitaLife.swift`).
- **Mac picker:** text no longer washes out in dark mode; tabs for things to do, personality and looks; always at least four free places.
- Checked: Windows 105 tests passed (3 runs), the real exe run under Wine (flooding, draining, window order); Mac `--selftest` and `--worldtest` passed (the world test presses every button for every animal). Not checked by eye on a real Windows PC or on Manny's screen.

## Seasons on the Mac, and Arpita's cottage on Windows (2026-12-15, Claude)
- **Mac** (`mac/Sources/Season.swift`) now has what Windows had: the sun and moon (20 minutes each, same clock as Windows), snow showers in December with snow settling on the land and roofs, Christmas lights, Santa hats, everyone sheltering (Pebble plays, the dogs go to bed, Arpita goes in), treats, and the party. Treats and Party! are in the little bar by the Dock and in the 🐾 menu, along with the switches for the sky and Christmas.
- Treat and hat pictures come from the Windows code: run `python3 tools/things_art.py` after changing them in `WorldViews.cs`.
- Opening the Mac app again while it's running now shows the picker.
- **Windows:** Arpita goes inside her cottage by herself (longer at night), when it snows, and with the "Go inside" button; press it again to bring her out (`Arpita.GoInside`, `Visit.Inside`).
- Checked: 106 Windows tests; Mac `--worldtest` now also plays treats, a party, a snow shower and floods in the middle of them, for every animal.
- **People have their own page in the picker** (Animals / People; Windows also has Favorites). Anyone with the tag `human` is on it: `mac/art/roster.json` on the Mac, `Tags` of the `PetInfo` on Windows (see `Arpita.AddToRoster`).

## Time, weather and the big Club Arpita (2026-12-15, Claude)
- **Club Arpita** is now 540 x 316 points with an open front: dance floor, DJ desk, disco ball, speakers, bar. The ones who can swim underwater (Manav, Arpa, Gilly, Pebble, Sprout, Pudding, Arpita) go inside and dance to the beat in five spots, one of them behind the DJ desk; by themselves, with "Go to the club", or all at once with Party! while underwater. Two pictures (`club_big.png` behind them, `club_front.png` in front) from `tools/homes_art.py`; numbers in `ClubRoom.cs` / `Club.swift` must match. The old small `club.png` is only used when the island is off.
- **Time and weather:** a signpost on the land (`SignArt.cs` / `Weather.swift`; letters, icons and Sprout's lines in `src/App/Art/weather.json`). She types her town (Windows: Settings; Mac: click the sign or the paw menu); the app never looks up where she is, and nothing is sent until she does. Without a town it shows the date. From open-meteo.com, every half hour, no key.
- It also happens on the island: rain, real snow, clouds over the sun, Sprout's forecast. The sky now follows the real time (sunrise and sunset from the weather); "20 minutes" each is still a setting. Animals get sleepy 10 pm to 6 am.
- Fixed: Pudding sometimes went "home" to the club while on land; a Mac update could leave the old version running.
- Checked: 108 Windows tests, the real exe under Wine, Mac `--worldtest` (now includes the club and the weather).

## Chat with everyone, through DeepSeek (2026-12-15, Claude)
- **A chat window** in both apps (Windows: the speech bubble in the bar, "Chat" in the title bar and panels, right-click, tray; Mac: purple bubble in the bar, the paw menu, right-click, the picker). She picks anyone down the side and asks anything. Stage on top: they idle, think, talk; hearts when she says something sweet.
- **The key is hers to add.** She pastes it in the chat, it's checked with DeepSeek (`/user/balance`, free) and kept encrypted: Windows DPAPI (`KeyVault.cs`, `chat.key`), Mac Keychain (`Chat.swift`). It's never in state.json, the log or this repo. **Never commit a key.**
- Personalities, first lines, starter questions, the instructions, and the model name are in `src/App/Art/chat.json` (both apps). Model `deepseek-flash` with thinking off; `deepseek-chat` stopped working in July 2026 (OllyCore's old `ChatEngine` still names it, but nothing uses it).
- Engine: `src/Core/PetChat.cs` / `mac/Sources/Chat.swift` (streaming, stop, lookups: Windows has Olly's six tools, Mac has weather and Wikipedia). Screens: `ChatUi.cs` + `ChatWindow.cs` / `ChatView.swift`. Chats aren't saved.
- Checked: 112 Windows tests; the real exe under Wine and the Mac app (`--chattest <server> <folder>`) against a stand-in server. Not yet tried with a real key.
- The chat already has a voice for `manny` (see below).

## Manav, first called Manny (2026-12-15, ChatGPT and Claude, Mac only)
- **Manav** (id `manny`) is on the People page with four looks (Original, Casual, Blue Zip, Black Zip). The dolphin, `bubbles`, is now called **Manny** (he was Manav); the cow is still Arpa. Ids never change.
- His pictures are the drawings in `mac/tools/manny-art/`, at their own proportions: run `python3 tools/manav_art.py` after changing them. It also lifts his arm, moves his legs and draws the diving gear. (The old Swift tool squeezed every drawing to one width, which made him 40% too wide.) Loaded by `MannyArt.swift`.
- **Voice lines:** `manny` in `personality.json`. `sweet` is what he tells Arpita every minute or so, or with "Say something sweet"; she answers from her `sweet_reply`.
- **Time together** with Arpita: hug, dance, walk (`CoupleLife.swift`), by themselves now and then or from the right-click menu. Both must be out and on land; diving, a party, calling one over or putting one away ends it.
- The picker's animals page has a "Looking for Arpita?" link to the People page.
- Checked: `--selftest`, `--worldtest`, and every scene interrupted in a test copy. Not on Windows yet.

## Arpita redrawn in Manav's style (2026-12-16, Claude)
- Her pictures now come from the full-size drawings in `mac/tools/arpita-art/` (ChatGPT's originals): `python3 tools/arpita_art.py` (needs Pillow, numpy, scipy). Same head from one drawing in every outfit, necklace and hoops always on, a slimmer body, smooth fine lines. Red Heart and Slate Hoodie are recolored from Gray Sweats and Lavender Hoodie.
- The Mac uses `mac/art/arpita-fine/` (as fine as Manav); Windows gets the same pictures at half that, `src/App/Art/arpita/`. The small `mac/art/arpita-*.png` drawings aren't used any more.

## Manav on Windows (2026-12-16, Claude)
- `src/Core/Manav.cs`: he's on the People page with his four outfits, tells Arpita he loves her every minute or so (she answers), and they hug, dance and walk together, by themselves or from his controls and her right-click menu ("With Manav"). Diving, a party, calling one over or putting one away ends it. He also uses the cottage, the sea and Club Arpita. Same rules as `mac/Sources/CoupleLife.swift`: change both together.
- `tools/manav_art.py` now also writes `src/App/Art/manny/` (half size) and `manny.json`. The Mac build copies that folder first and its own finer `mac/art/manny/` over it, so the file names must stay the same.
- People wear full-size Santa hats on Windows too, and take them off for the scuba mask (`Hats.Wear`).
- Checked: 113 Windows tests (the new one interrupts every scene in every way), screenshots, and the real exe under Wine.

## Arpa's UFO on the Mac, and on the island (2026-12-16, Claude)
- **Mac:** `mac/Sources/Ufo.swift`: the same saucer, beam, float and drop as on Windows. By itself every few minutes, or "Beam me up"; "UFO visits: on/off" is with Arpa's buttons (`ufo_mode` in the Mac's settings).
- **Both:** pressed while underwater, we go up first. Diving halfway drops her early. Someone who sees it says so (`ufo` lines in `personality.json`, people first) and Arpa has a word when she's back (`ufo_back`).
- Checked: 114 Windows tests, the real exe under Wine, Mac `--worldtest` (called from the land and from underwater, with and without a dive in the middle).

## 2026-12-16 (Claude, cottage memories; branch `cottage-memories`)
- Clicking the cottage opens the inside (Windows `CottageUi.cs`/`CottageWindow.cs`, Mac `CottageView.swift`): photos in a gold frame with the date each was taken, one letter, and a calendar that counts down to four special days. On the day there's a party and Manav says so. Room art: `tools/cottage_room.py`.
- Everything personal is in one encrypted file, `src/App/Art/cottage.bin` (format in `src/Core/Cottage.cs`, same code in `mac/Sources/Cottage.swift`). Without that file the cottage isn't clickable and nothing changes.
- `tools/cottage-maker` is the Mac app Manny uses to make that file; he types the phrase himself. The photos, letter and dates stay in `~/Documents/Arpita Cottage`. NEVER commit those, and never put the phrase in code, notes or chat. `cottage.bin` itself may be committed.
- Checks: 116 tests; the real exe under Wine (wrong phrase, right phrase, party on the day); Mac `--selftest` and `--cottageshots <folder>`.
- People page: 12 places (ten open) on both apps: `Roster.OpenPeople` on Windows, `openSlots` in `mac/Sources/Picker.swift`. A new person is on it as soon as they have the tag "human".

## 2026-12-16 (Claude, seasons and holidays)
- The island and the inside of the cottage change by themselves with the date: 4 seasons and 17 holidays (New Year, Lohri and Makar Sankranti, Maha Shivaratri, Valentine's, Holi, St. Patrick's, Easter, July 4, Raksha Bandhan, Janmashtami, Ganesh Chaturthi, Navratri and Dussehra, Karva Chauth, Diwali, Halloween, Thanksgiving, Christmas). Each has its own things on the grass, garlands, room, and something in the air for three minutes in ten. Somebody says the greeting on the day, once.
- `tools/seasons.py` draws all of it and writes `src/App/Art/seasons.json` (dates to 2060; `tools/festivals.py` works out the Hindu festivals from the moon). Code: `src/Core/Seasons.cs`, `mac/Sources/Seasons.swift`. `World.Look` / `Season.look` replaces the old Christmas switch; the saved setting is still called `christmas` ("auto", "off", "on", or a look's name, which keeps that one on).
- A new holiday needs only `tools/seasons.py`.

## 2026-12-16 (Claude, Quacky's first lines)
- The lines that shipped in the first Quacky app are in `personality.json`. The ones Manny wrote himself (from his secret gist) are private: they're in the locked `cottage.bin` (`CottagePack.Lines`, `Personality.SetOwn`), edited in Cottage Maker, and kept in `~/Documents/Arpita Cottage/quacky.txt`. Never copy them into the repo. Once the cottage is unlocked he says them for most idle remarks and for "Say something nice", every one before any repeats.

## 2026-12-16 (Claude, Inky, Boop and Teddy: new drawings, and Arpita rides Teddy)
- Started from the other session's uncommitted work (behaviour in `src/Core/AnimalPlay.cs` / `mac/Sources/AnimalPlay.swift`) and redrew all three at the right size next to Arpita, with real movement. Everything comes from `tools/new_animals.py` (animals, looks, Boop's and Teddy's beds, Inky's cave, the firefly); it replaces `tools/new_animals_art/`. Then `tools/skins.py` and `tools/registry/characters.py`.
- Arpita rides Teddy: "Ride Teddy" on her, "Give Arpita a ride" on him, and now and then by herself. He bows, she gets on, they bound about for 20 seconds (every fourth leap is a big one), she hops off. Windows: `DeerRide` and `Carrying` in `src/Core/Arpita.cs`; Mac: `rideDeer` in `ArpitaLife.swift`. Her picture is the `saddle` clip (`sit()` in `tools/arpita_art.py`), in all seven outfits.
- Looks: Teddy has five (spotted, Rudolph, heart, white tail, snowy). Boop and Inky have their own plus four colours each; Boop keeps her colour while her wool grows back.
- Fixed: Inky's cave was never drawn in the Windows app and sat behind the club; fireflies and ink showed up underwater; Inky sank while hiding; a Windows trim was refused while Arpita was busy cuddling; hats went on Boop's back and Teddy's antlers (a picture can now say where its hat goes: "crowns" in its json).
- Added for the three: homes, favourite treats, chat, a trick each, morning and snow lines, four conversations.
- Checks: 121 tests, the real exe under Wine (ride, trim, regrowth, ink, cave, latch, hiding, looks, Christmas hats, picker); Mac `--selftest` and `--worldtest`. Not tried on a real Windows PC.

## 2026-12-17 (Claude): the family, and the bus for Arpit. FOR REVIEW, NOT PUSHED
- New people in both apps: Arpit, Antra, Mama Soni, Papa Soni. Pictures are made by `tools/family_art.py` from the approved concepts in `mac/tools/family-art/`; three outfits each, scuba gear under water. Heights follow Manny's notes (Arpit and Papa a bit shorter than Manav, Mama about 6 inches shorter, Antra an inch taller than Mama).
- What they do together is shared data, `src/App/Art/family.json` (photo, group hug, bhangra, chai, selfie, dad joke, twin moment, argument then coin flip, sibling tussle). Their words are in `personality.json` and `chat.json`.
- Mama's velna (everyone runs, nobody is ever caught, the dogs are safe), Papa's pranks and outfits, both of them with the dogs: `src/Core/Family.cs`, `mac/Sources/Family.swift`.
- The flying school bus comes only when Arpit is put away (also with Put everyone away), from the land or the water: `src/Core/BusRide.cs` + `src/App/BusView.cs`, `mac/Sources/BusReturn.swift`. It replaces the earlier bus in the uncommitted working copy. "Hi Arpita!" is a bubble and the system voice.
- Limits are now 5 animals plus 6 people; six open places are left on the People page.
- Windows: 126 tests passed; watched running under Wine (no voice there, so the spoken greeting is untested; a real Windows PC is too).
- Mac: built on Manny's Mac; `--selftest` and `--worldtest` pass (the world test now plays everything the family does, with dives in the middle, and the bus from land and water). The spoken greeting has not been listened to.
- Later the same day: Mama's hat jumped onto her velna in one angry frame (the velna was level with her head). Her arm is lower there now, and tools/family_art.py refuses any picture where something held comes up to hat height. Four open places on the People page (Manny asked). On Windows, Arpit now hangs behind the hook, as on the Mac.
- 2026-12-18: Mama's and Papa's Santa hats fit now: their heads are slimmer, with shorter hair on top, so their hat is a little smaller and sits higher ("hats" in family.json; both apps read it). People no longer run inside for the snow showers (five minutes in nine at Christmas), don't go in during their first three minutes out, and go in a quarter as often as the animals go home. Papa hurries over before tiptoeing the last bit, so his pranks land now that people stay out.
- 2026-12-18: Two new worlds beside the beach, on both apps: the Amazon rainforest to the left and a cherry blossom garden to the right (Manny chose the garden). Arrows beside the dive button (Mac control bar, Windows dock); everyone walks or swims along while the scenery slides past. Each world has its own land, shore, water, riverbed or pond bottom, fish (piranhas and tetras; koi) and lily pads; petals always drift in the garden, fireflies come out at night in the rainforest, and it never snows there. The cottage, the homes, Club Arpita, Inky's cave and her seabed decorations stay at the beach; the signpost comes along. The world she was last in is remembered. Code: mac/Sources/Places.swift, src/Core/Places.cs, src/App/Places.cs. Mac --worldtest travels to each and under its water; Windows has EveryoneGoesToTheOtherWorldsAndBack and screenshots 80-82.
- Same day: the rainforest's and garden's land is now painted by tools/place_art.py into src/App/Art/places/<world>-land.png (both apps draw it, repeated across wide screens, snow settling on it). Garden: hazy mountains with a snow-capped peak, far blossom trees, a pagoda, a temple hall, a torii gate, wide cherry trees, clipped azaleas, stone lanterns, gravel paths and a stone pond edge.
- Same day, later: Manny didn't like the jungle, so the world on the left is now the Arctic under the northern lights (he chose it): aurora curtains, uneven snowy peaks, snowy pines, an igloo, a snowfield with drifts and rocks, an ice shelf with cracks and icicles; a dark icy sea with ice floes, boulders, sunken ice, kelp and Arctic fish; light snow always falling (only for looking at: on Windows that's World.Flurries, so nobody stops swimming). The garden's background is now an old Japanese town (Manny meant old, not modern): rows of tiled hip roofs stepping back up the hills in the haze, thirteen pagodas (seven near, six faded far back in the haze), three temple halls and a castle, a front row of old two-storey houses with lanterns, and the snowy peak behind. No modern buildings.
- The Arctic's northern lights were too faint (Manny couldn't see them). Now there's a deep-blue night sky behind them with a few stars (it fades out at the top so it blends into the desktop), two layers of bright green curtains with pink tops and pale hems, and the peaks are lower so the lights have room.

## 21 Dec 2026: Arpita's best friends, Diya and Tierra
- New people: Diya (long dark waves, tiny bindi, brown jacket, purple plaid scarf; also cream and denim) and Tierra (see the next line). `tools/friends_paint.py` paints their drawings on the family's pixel grid, starting from the family's bodies; `tools/family_art.py` animates them like everybody else (it takes about two minutes). Nobody else's art changed. Both are an inch taller than Arpita, as Manny said ('tall' 187 in family_art.py; she is 184). The photos they were made from are not in the repo.
- They're in Family.Ids, so they join photos, hugs, bhangra, chai, pranks, the bus's goodbye and visits. New in family.json: Spill the tea (Diya), Hype up Arpita (Tierra), Besties, Dance break. Lines in personality.json, chat voices in chat.json.
- 8 people can be out at once now (was 6), and family things take up to 8. The People page still has exactly 4 open spots.
- Tierra, after Manny's notes: a comfy hoodie, sweatpants and slippers (sky, rose, sage) on Arpit's body, slightly lighter skin, and a leopard gecko on her shoulder. It sits on the shoulder of her waving arm and is laid over each pose after the arm moves. The gecko stays home when she swims. (Tried redrawing her face from a second photo: it turned into a caricature and Manny rejected it. Don't exaggerate anyone's features.)

## 21-22 Dec 2026: snapshots, the rocketship, Papa's outfits, trees, petals, koi, whales, the igloo
- Diya's camera: snap_arpita, snap_tierra, snap_both in family.json ('leadGap' stands her further off, 'call' is what she shouts); prints in dogprops/snap_*.png.
- Tierra leaves by rocketship: src/Core/RocketRide.cs, src/App/RocketView.cs, mac/Sources/RocketLaunch.swift (same numbers). IRideHome marks the bus and the rocket.
- Papa's first look is "shuffle": every outfit in one strip, changing at most three times a second (tools/family_art.py `shuffled`). It's only art, so it costs nothing. Picking Tan, Olive or Denim stops it.
- Big Christmas and winter trees (homes/tree_*.png, `BigTrees`/`bigTrees` in Scenery), koi and the shadows of humpbacks (places/koi.png, whale.png: 460 points long, see-through, six frames, `Distant`), all from tools/extras_art.py. The igloo is in tools/place_art.py, big enough for a door later.
- Mac petals: the emitter ends at the ground and lives long enough to get there.
- Ideas Manny hasn't chosen from yet: docs/ideas.md.

## 2026-12-22 (Claude): the little wonders

The 17 ideas Manny picked from docs/ideas.md (1, 2, 3, 6, 8, 9, 10, 11, 12, 14, 15, 17, 18, 19, 20, 26, 27) are in both apps.

- Where things are, their lines and what people do with them: `src/App/Art/wonders.json` (same format as family.json, plus `at`, `place`, `night`, `dogs`, `set`, `move`...). Pictures: `python3 tools/wonders_art.py`.
- Logic: `src/Core/Wonders.cs` and `mac/Sources/Wonders.swift` (same numbers in both; change them together). Drawing on Windows: `ShoreView.cs` (`Of`, layers sky / land / water / deep).
- She clicks the thing itself to start it; there is no new panel. Any two people can do them.
- No sound yet, on purpose: the record player changes the beat they dance to. The sound comes later.
- The bottle: Manny writes the notes in Cottage Maker ("Message in a bottle", kept in his private bottle.txt), then locks the cottage again. No notes, no bottle.
- Fireworks: New Year's, and with the party on the days in the locked cottage.
- Tests: `tests/WondersTests.cs`, and "The little wonders" in `WorldTest.swift` (pictures o-*.png).
- Later the same day: the shipwreck is much bigger and drawn plank by plank (`tools/ship_art.py`). The igloo is a thing in wonders.json now, not part of the painted land; `wide` keeps everybody in front of it (`Wonders.Deepest` / `deepest`). Everybody's controls have a page for the world they're in ("In the Arctic": skating, sledding...), and so does the right-click menu.

## 2026-12-23 (Claude): glitch hunt
- Nobody walks through things: `Wonders.KeepOff` / `keepOff` runs after everybody has moved. `wide` things (igloo, cocoa stand, bridge) are passed in front; everything else on the side you came from.
- "Stop on the bridge" walks up both ends of the arch and stands on the deck (`Moves`, "bridge").
- When something puts somebody somewhere else at once they glide there: `DesktopPet.Settle` / `Slip`, Mac `settle`.
- The sled turns round off the screen. Clicking another activity switches to it. On Windows the new things slide with the land on the way to another world.
- `tests/GlitchTests.cs`: long simulated days in every world (`AA_MINUTES=20` for a longer look).
- The bottle notes are locked in the cottage.

## Dec 24: the bottom of the koi pond (his ideas 1 to 8)
- In the Japanese garden, under water: feed the koi, pearl diving (a pink one now and then, never more than 15 apart), the sunken gate (ring the bell, get a fortune),
  the water dragon (two riders), the turtle taxi (two), the koi race (up to six cheer), the tea party (up to four), seven stone lanterns to light.
- She clicks the thing itself, or uses the "In the pond" buttons of any person. Left alone, one of the first six starts by itself now and then.
- `src/Core/Pond.cs` and `mac/Sources/Pond.swift` (same numbers in both); swimmers are steered by `Swim.Guide` / `OceanActor.guide`. Lines: `wonders.json`, "pond".
  Art: `tools/pond_art.py`. Pearls and lit lanterns are saved ("pond" in the world settings / UserDefaults).
- Tests: `tests/PondTests.cs`, the pond part of `WorldTest.swift`; pictures 87-* in the screenshots.
- Fixed on the way: somebody who had to get behind the garden or the record player could be stuck in front of it (a chai or a photo that never began, a treat left lying); they walk round its end now.
## 2026-12-21 (Grok, Mancade game modules)
- Merged latest `feature/mancade-foundation` (host window, scores, input hardening).
- Implemented pure sims in `src/Core/Mancade/Games/` (FlappyQuacky, BananaDrop, WhackAPapa) + App `IArcadeGame` wrappers in `src/App/Mancade/Games/` with placeholder GDI art (Claude assets optional via ArcadeAssets).
- Wired `ArcadeCatalog` Create factories for all three catalog ids.
- Added gameplay tests under `tests/Mancade/`.
- Playfield uses 640×360 (host reserves bottom 40). No Codex interface changes beyond catalog factory registration.

## Mancade Windows integration (Codex)

- Based feature/mancade-integration on 2c2d1fe and cherry-picked Grok's b80f369.
- Kept the three registered factories. Clipped rendering to 640 × 360 and routed lane clicks through the existing Whack-a-Papa scoring path.
- Integrated Claude's nine generated interface assets and tested their embedded names. Final game art remains pending.
- Expanded Windows smoke coverage for cabinet entry and exit, real catalog rounds, focus loss, restart, pointer mapping and score timing.

## Mancade art and presentation integration

- Integrated Claude’s original PNGs and generators through 08acfdb. The Windows build and all 15 embedded asset loads passed on 1ed66e2.
- Added timed cabinet activation and return, the marquee, reduced motion, keyboard and pointer card navigation, and locked slots.
- Applied the shared pause, help and results layout and recorded decisions for Claude in docs/mancade/architecture.md.

## 2026-12-21 (Grok, Floppy Cow presentation)
- Branched `feature/mancade-floppy-cow` from Claude `feature/mancade-art-final` @ 8ad2e0e. Did not edit Claude PNGs or sim hitboxes.
- Renamed Flappy Quacky modules/docs/tests to Floppy Cow / Arpa. Catalog title is Floppy Cow; game id remains `flappy-quacky` pending Codex score migration.
- Renderers load arpa/arpa-down/arpa-hit, reeds/caps, Olly catch/hurt, papa/mama bonked frames, hole-back/front. Fallbacks remain if Load returns null.
- Banana Drop ground band raised in the renderer to OllyY+8. Whack busts use bodyY = 250 - rise*105 and clip at y=245.

Codex integrated f2bf94f into the six-slot Windows host, retained the original score key, switched the menu thumbnail to Arpa and restored the two input regressions from 4474def.

## Mancade Windows release checks

Added a repeated cabinet visit test for modal focus, return focus, window bounds and GUI resources. Added entrance timing checks and captures of the live WinForms renderer at five client sizes. The release handoff covers the remaining physical desktop playthrough and rollback.

## 2026-12-30 (Claude, ArpaDrive in the Mancade)
- Merged feature/mancade-remaining-games into the family release line; added an ArpaDrive card that opens the web game. Fixed the Windows host test, which pressed Right to reach the fourth card.
