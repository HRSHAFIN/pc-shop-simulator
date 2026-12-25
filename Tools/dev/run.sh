#!/bin/bash
# Runs the game off screen without sound for automated checks. Usage: run.sh WIDTHxHEIGHT SECONDS -- game args
# Always ends after SECONDS, even if the game hangs. EXE=1 runs the exported game in Build/ instead of the project. BLIND=1 draws nothing, for checks that need no picture.
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
G="$ROOT/Tools/godot/Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64_console.exe"
RES="$1"; LIMIT="$2"; shift 3
if [ -n "$EXE" ]; then run=("$ROOT/Build/PC Shop Simulator/PC Shop Simulator.exe"); else run=("$G" --path "$ROOT/Game"); fi
timeout -k 3 "$LIMIT" "${run[@]}" ${BLIND:+--headless} --position 6000,6000 --resolution "$RES" --audio-driver Dummy -- "$@" 2>&1 \
  | grep -vE "^Godot Engine|^Vulkan |^\s*$|^OpenGL|^D3D12"
exit "${PIPESTATUS[0]}"
