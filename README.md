# Arpita's Animals 🐾

A gift for Arpita: a little Windows app full of desktop pets. Pick animals from a character-select screen and they come out to play along the taskbar.

**The animals:** Olly the orangutan, Quacky the duck, Zorro and Bruno the dogs, and Atlas the owl. There's room for 15.

## What it does

- **The gift website** (`site/`). Arpita opens the link and clicks a pixel present. It wobbles, bursts into confetti, and the animals hop out. Then Manny's note appears with the download button. The app itself never shows the gift: it opens straight to the animals, and on its very first launch everyone comes out.
- **Character select.** A spotlight for each animal shows its bio and its stats: Energy, Cuddles, Mischief, Chatty and Sleepy. A 5×3 roster sits beside it.
- **Favorites.** Heart any animal. Favorites sort first, and an "All / Favorites" filter shows just the hearted ones.
- **Up to 5 animals out at once.** "Bring everyone out" picks favorites first.
- **Little faces near the taskbar.** Each animal that's out gets a round face button. Click it to open that animal's controls: size, come here, hop, and its own features. The 🏠 button opens the main screen, and the whole row can be dragged anywhere.
- **The animals react to each other.** The dogs chase Quacky, and Quacky flaps away. Atlas is friends with everyone and sometimes drops in next to them.
- **Atlas the owl:**
  - He perches on the tops of her windows and rides along when she drags one. He flies between windows and the taskbar.
  - He reads his little book, naps, and tilts his head at her cursor.
  - **Fun facts that never run out**, in a speech bubble (click it to close). The facts come from three places:
    1. His own library of 200+ checked facts, which also works offline.
    2. Wikipedia's "on this day", which changes every day of the year.
    3. A free trivia service.
  - Every fact is filtered so nothing is grim or political, and none is repeated. A few are kept queued so there's always one ready, even offline.
  - She can choose how often facts appear (Off / Rarely / Sometimes / Often), and "Tell me a fun fact" works any time.
- **Clicking an animal on the desktop.** Click to make it hop, double-click to open it, or right-click for a menu.
- **Easy on older laptops:**
  - The app runs about 8 updates a second when nothing is moving, and 1 a second when no animals are out.
  - It only redraws when a picture actually changes.
  - It hides the animals during full-screen videos and games.
  - It has a battery-saver option.
  - The main window stops animating when it's closed.
- **Starts with Windows** (this can be turned off), with the animals already out.

## Project layout

| Path | What |
|---|---|
| `src/Core/` | The app's logic, with no Windows code: roster, saved state, select screen rules, gift flow, control panels, animal behaviour, scheduler |
| `src/OllyCore/` | Olly's sprite and pose code, shared with the Olly app |
| `src/QuackyArt/` | Quacky's pixel art, shared with the Quacky app |
| `src/App/` | The Windows app: custom-drawn UI, desktop animal windows, dock, tray, startup |
| `src/App/Art/` | Zorro, Bruno and Atlas sprite strips (embedded in the exe) |
| `tools/atlas_art.py` | Draws Atlas pixel by pixel. Run it after changing a colour or a pose |
| `site/` | The gift website (GitHub Pages). The workflow adds the freshly built exe next to it |
| `tests/` | Unit tests. Run them with `dotnet run --project tests/ArpitasAnimals.Tests.csproj` |

## The gift website

Every push to `main` builds the app and publishes `site/` along with `ArpitasAnimals.exe` to **https://manavsharmacs-dev.github.io/ArpitasAnimals/**. Turn this on once under **Settings → Pages → Source: GitHub Actions**. A custom domain can go in the same settings page.

## Building

GitHub Actions builds `ArpitasAnimals.exe` on every push. Find it under **Actions → latest run → Artifacts**, along with screenshots of every screen. Pushing a tag like `v1.0.0` publishes a Release.

The app targets .NET Framework 4.8, which is built into Windows 10 and 11, so there's nothing for her to install. It's a single exe.

Saved state lives in `%APPDATA%\ArpitasAnimals\state.json`, with a `log.txt` beside it. No API keys or secrets are ever stored in this repo.
