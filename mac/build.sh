#!/bin/bash
# Builds "Arpita's Animals.app" for Mac with the Swift compiler (no Xcode project needed).
# Needs Xcode or the Command Line Tools (xcode-select --install).
#   ./build.sh          build into build/ and launch it
#   ./build.sh install  also copy it to ~/Applications
set -euo pipefail
cd "$(dirname "$0")"

APP="build/Arpita's Animals.app"
ARCH="$(uname -m)"

echo "🐾 Building Arpita's Animals for Mac (${ARCH})…"
pkill -x ArpitasAnimals 2>/dev/null || true
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources/art"
cp Info.plist "$APP/Contents/Info.plist"

# The same art and behaviour data as the Windows app, plus Olly/Quacky/roster exported for the Mac.
cp -R ../src/App/Art/. "$APP/Contents/Resources/art/"
cp -R art/. "$APP/Contents/Resources/art/"
mv "$APP/Contents/Resources/art/roster.json" "$APP/Contents/Resources/roster.json"
cp ../src/Registry/characters.json "$APP/Contents/Resources/characters.json"

swiftc -O -swift-version 5 \
  -target "$ARCH-apple-macos13.0" \
  -framework AppKit -framework SwiftUI -framework QuartzCore \
  Sources/*.swift \
  -o "$APP/Contents/MacOS/ArpitasAnimals"

codesign --force --deep --sign - "$APP" >/dev/null

if [[ "${1:-}" == "install" ]]; then
  mkdir -p "$HOME/Applications"
  rm -rf "$HOME/Applications/Arpita's Animals.app"
  cp -R "$APP" "$HOME/Applications/"
  echo "✅ Installed to ~/Applications/Arpita's Animals.app"
  # If it was opened again while this was building, that copy is the old version: close it, or "open" would just show it.
  pkill -x ArpitasAnimals 2>/dev/null && sleep 1 || true
  open "$HOME/Applications/Arpita's Animals.app"
elif [[ "${1:-}" != "nolaunch" ]]; then
  echo "✅ Built $APP"
  open "$APP"
else
  echo "✅ Built $APP"
fi
