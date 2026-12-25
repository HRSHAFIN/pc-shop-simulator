#!/bin/bash
# Makes the finished game in Build/PC Shop Simulator/. The new version replaces the old one only when the export worked.
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; cd "$ROOT" || exit 1
G="$ROOT/Tools/godot/Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64_console.exe"
new="Build/new"; name="PC Shop Simulator"
if tasklist 2> /dev/null | grep -q "^$name.exe"; then echo "The game is running. Close it first: a running game cannot be replaced."; exit 1; fi
rm -rf "$new"; mkdir -p "$new"
timeout -k 5 "${LIMIT:-420}" "$G" --headless --path Game --export-release Windows "../$new/$name.exe" > "$new.log" 2>&1
code=$?
grep -E "ERROR|error|WARN|failed" "$new.log" | grep -vE "leaked|still in use" | sort -u | head -${1:-20}
if [ ! -f "$new/$name.exe" ] || ! ls -d "$new"/data_* > /dev/null 2>&1; then echo "export failed ($code)"; tail -15 "$new.log"; exit 1; fi
sed 's/\r*$/\r/' "docs/Read me for players.txt" > "$new/Read me.txt" && cp docs/Licences.txt "$new/Licences.txt" || exit 1
rm -rf "Build/$name" && mv "$new" "Build/$name" && du -sh "Build/$name" && ls "Build/$name"
