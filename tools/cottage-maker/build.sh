#!/bin/zsh
# Builds "Cottage Maker.app" into the folder given (or ~/Applications).
set -e
cd "$(dirname "$0")"
APP="${1:-$HOME/Applications}/Cottage Maker.app"
mkdir -p "$APP/Contents/MacOS"
cat > "$APP/Contents/Info.plist" <<P
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleExecutable</key><string>CottageMaker</string><key>CFBundleIdentifier</key><string>com.manny.cottagemaker</string>
<key>CFBundleName</key><string>Cottage Maker</string><key>CFBundlePackageType</key><string>APPL</string><key>CFBundleShortVersionString</key><string>1.0</string>
<key>LSMinimumSystemVersion</key><string>13.0</string><key>NSHighResolutionCapable</key><true/>
</dict></plist>
P
swiftc -O -swift-version 5 -target "$(uname -m)-apple-macos13.0" main.swift ../../mac/Sources/Cottage.swift -o "$APP/Contents/MacOS/CottageMaker"
codesign --force --sign - "$APP" >/dev/null
