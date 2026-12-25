#!/bin/bash
# Time of every render pass for each variation of a pilot. Usage: gpu.sh PILOT [WIDTHxHEIGHT] [SECONDS]
# In the pilot: "say NAME" starts a variation, then "wait 3".
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
G="$ROOT/Tools/godot/Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64_console.exe"
S="${SCRATCH:-$(cygpath -m "${TEMP:-/tmp}")/pcshop}"; mkdir -p "$S/shots/$1"; OUT="$S/shots/$1"; LOG="$OUT/gpu.log"
timeout -k 3 "${3:-100}" "$G" --gpu-profile --path "$ROOT/Game" --position 6000,6000 --resolution "${2:-1920x1080}" --audio-driver Dummy -- --shots="$OUT" --pilot="$(cygpath -m "$ROOT/Tools/dev/pilots/$1.txt")" > "$LOG" 2>&1
grep -E "ERROR|ArgumentException|PILOT.*->" "$LOG" | grep -vE "RID|leaked|timestamps" | head -5
"$ROOT/Tools/pyenv/Scripts/python" "$ROOT/Tools/dev/gpu.py" "$(cygpath -m "$LOG")"
