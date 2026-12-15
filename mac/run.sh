#!/bin/zsh
set -eu

app_executable="$HOME/Applications/Arpita's Animals.app/Contents/MacOS/ArpitasAnimals"

if [[ ! -x "$app_executable" ]]; then
    print -u2 "Arpita's Animals is not installed at: $HOME/Applications/Arpita's Animals.app"
    print -u2 "Build/install it first with: cd ~/Projects/ArpitasAnimals/mac && ./build.sh install"
    exit 127
fi

if /usr/bin/pgrep -x ArpitasAnimals >/dev/null 2>&1; then
    print "Arpita's Animals is already running. Use its red Stop button or the 🐾 menu-bar kill switch."
    exit 0
fi

exec "$app_executable" "$@"
