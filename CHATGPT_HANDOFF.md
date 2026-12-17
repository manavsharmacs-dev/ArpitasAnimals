# Handoff for ChatGPT (or whoever works on this next)

State on 2026-12-15. Newer than `HANDOFF.md`, `mac/MAC_HANDOFF.md` and `mac/ARPITA_HANDOFF.md`; where they disagree, this file wins.

## Rules
- Manny said on 2026-12-15 that Claude may commit and push by itself. Ask him whether that covers you. Every push to `main` rebuilds the exe **and republishes the gift site Arpita uses**, so run the checks below first, and add each push to `PUSH_LOG.md`.
- Append what you did to `WORKLOG.md`. Keep both apps the same: if you change one, change the other.
- Pull before you start. Two AIs editing `mac/Sources` at once nearly overwrote each other.

## Where things are
| What | Windows (C#) | Mac (Swift) | Shared data |
|---|---|---|---|
| Land, sea, flooding, swimming | `src/Core/Shore.cs`, `src/App/ShoreView.cs`, `Scenery.cs` | `OceanWorld.swift`, `Scenery.swift` | |
| Homes, visits, mouse, toys on screen | `World.cs`, `Director.cs`, `Errands.cs` | `Homes.swift`, `WorldLife.swift` | `src/App/Art/homes` (`tools/homes_art.py`) |
| Zorro and Bruno | `Dogs.cs` | `Dogs.swift` | `Art/dogprops` |
| Arpita | `Arpita.cs` | `ArpitaLife.swift`, `ArpitaArt.swift` | `Art/arpita` (`tools/arpita_art.py`) |
| What they say, conversations, tricks | `Personality.cs` | `Voice.swift` | `Art/personality.json` |
| Online services | `Personality.cs` (`Feeds`) | `Voice.swift` (`Feeds`) | `Art/feeds.json` |
| Looks | `SpriteLibrary.cs` | `Data.swift` | `Art/skins.json` (`tools/skins.py`) |
| Club lights | `ClubLights.cs` | `Homes.swift` (`ClubLights`) | |

## Easy changes that need no code
- A new line, conversation or button for an animal: `personality.json`.
- A new API: one entry in `feeds.json` (which animal, address, which field to say). Weather, NASA and dog facts are in there, switched off; each has a note.
- A new look: `tools/skins.py`. A new outfit for Arpita: `tools/arpita_art.py` (read its first lines). Never draw her separately or load the drawings in `mac/tools/arpita-art/` directly: that is how she turned into a different person.

## Checks
- Windows: `dotnet run --project tests/ArpitasAnimals.Tests.csproj -c Release` (105 tests). GitHub Actions runs it on every push, builds the exe, takes screenshots and runs it for 20 seconds.
- Mac: `cd mac && ./build.sh nolaunch`, then run the binary in `build/Arpita's Animals.app/Contents/MacOS/` with `--selftest`, `--worldtest [folder]` (saves pictures) and `--pickershots <folder>`. `./build.sh install` puts it in `~/Applications`.

## Left to do
1. **Spotify for Club Arpita:** implement `IMusic` (Windows) / `ClubMusic` (Mac) from Spotify's "currently playing" and set `ClubLights.Music`. Needs a Spotify developer app (client ID) from Manny.
2. (Done 2026-12-15) Weather: she types her town in the app; see `Weather.cs` / `Weather.swift`. The `weather` entry in `feeds.json` is no longer needed.
3. (Done 2026-12-15) The Mac has treats, the party, sun and moon and snow (`mac/Sources/Season.swift`); Arpita goes inside her cottage on Windows (`Arpita.GoInside`). Still Windows only: the postcard, and dragging a treat to a spot (on the Mac it drops near whoever loves it).
4. **A look on real screens:** Windows on a real PC with more than one monitor or 125-150% scaling.
5. Four free places in the picker for new animals.
6. (Done 2026-12-16) Manav is on Windows too: `Manav.cs`.

**Chat (2026-12-15):** see the last WORKLOG entry. To change how someone talks, edit `src/App/Art/chat.json`. Arpita types in her own DeepSeek key; never put one in the code.

**Seasons and holidays (2026-12-16):** everything is in `tools/seasons.py`; see the last WORKLOG entry. Don't add date checks in the code.
