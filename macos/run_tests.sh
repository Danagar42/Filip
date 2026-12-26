#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
MACOS_DIR="$ROOT_DIR/macos"
TEST_BIN="$(mktemp -t minifilip_tests.XXXXXX)"

trap 'rm -f "$TEST_BIN"' EXIT

SOURCES=()
for f in "$MACOS_DIR/Sources/"*.swift; do
  if [ "$(basename "$f")" != "main.swift" ]; then
    SOURCES+=("$f")
  fi
done
SOURCES+=("$MACOS_DIR/Tests/PetEngineTests.swift")

echo "Compiling macOS headless tests..."
swiftc -O -framework Cocoa -framework CoreGraphics -framework CoreAudio \
  -o "$TEST_BIN" "${SOURCES[@]}"

echo "Running macOS headless tests..."
"$TEST_BIN"
