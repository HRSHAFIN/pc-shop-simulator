#!/bin/bash
# Looks for things the game makes and never gives back: plays pilots without a picture and lists what is left outside the scene at the end.
# Usage: orphans.sh [pilot…]   Without names it plays all of them, twelve at a time. Every line should say "0 left".
cd "$(dirname "$0")/../.."
G="$PWD/Tools/godot/Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64_console.exe"; T="$(cygpath -m "${TEMP:-/tmp}")/pcshop"; mkdir -p "$T/orphans"
[ $# -gt 0 ] || set -- $(ls Tools/dev/pilots | sed 's/\.txt$//' | grep -vE '^(coop|join|gpu|cost|hear|menuviews|demo|firststart|edges|ceiling|eyes)')
one() {
  { sed 's/#.*//' "Tools/dev/pilots/$1.txt" | tr ';' '\n' | sed 's/^ *//' | grep -vE '^(shot|quit|textures|census|record)'; echo "memory orphans"; } > "$T/orphans/$1.txt"
  timeout -k 3 "${LIMIT:-75}" "$G" --headless --max-fps 60 --path Game --audio-driver Dummy -- --shots="$T/orphans" --pilot="$T/orphans/$1.txt" < /dev/null > "$T/orphans/$1.log" 2>&1
  left=$(grep -c "Stray Node" "$T/orphans/$1.log"); echo "$1: $left left $(grep "Stray Node" "$T/orphans/$1.log" | sed -E 's/^[0-9]+ - Stray Node: //; s/@[0-9]+//g; s/\(Source:\)//' | sort | uniq -c | sort -rn | head -4 | tr -s ' ' | tr '\n' ',')"
}
export -f one; export G T LIMIT
printf '%s\n' "$@" | xargs -P 12 -I{} bash -c 'one {}' | sort
