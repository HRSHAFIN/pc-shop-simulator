#!/bin/bash
# Imports new or changed assets, then prints only real problems.
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; G="$ROOT/Tools/godot/Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64_console.exe"
~/AppData/Local/Python/bin/python.exe "$ROOT/Tools/dev/imports.py"
timeout -k 5 "${1:-280}" "$G" --headless --path "$ROOT/Game" --import 2>&1 | grep -E "ERROR|WARNING|error" | sort | uniq -c | head -20
