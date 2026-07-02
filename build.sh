#!/bin/bash
# Build MovementTweaker.dll with Mono's compiler (macOS / Linux).
# Usage: ./build.sh [path-to-FEZ-dir]   (folder containing FEZ.exe)
# Windows users: use `dotnet build -c Release` instead (see README).
set -e

GAME_DIR="${1:-/Users/$USER/Library/Application Support/Steam/steamapps/common/FEZ/FEZ.app/Contents/MacOS}"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"

if [ ! -f "$GAME_DIR/FEZ.exe" ]; then
  echo "FEZ.exe not found in: $GAME_DIR"
  echo "Pass your FEZ directory as the first argument."
  exit 1
fi

mcs -target:library \
    -out:"$SCRIPT_DIR/MovementTweaker.dll" \
    -r:"$GAME_DIR/FNA.dll" \
    -r:"$GAME_DIR/FEZ.exe" \
    -r:"$GAME_DIR/FezEngine.dll" \
    "$SCRIPT_DIR"/src/*.cs

echo "Built $SCRIPT_DIR/MovementTweaker.dll"
echo "Install: copy MovementTweaker.dll + Metadata.xml into <FEZ>/Mods/MovementTweaker/"
