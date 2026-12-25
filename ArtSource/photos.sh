#!/bin/bash
# Renders product photos in parallel. Usage: photos.sh OUT SIZE SAMPLES ids|all [processes]
cd "$(dirname "$0")/.."; n="${5:-4}"; t="$(mktemp -d)"; pids=()
for ((i = 0; i < n; i++)); do Tools/blender-dl/blender-5.3.1-windows-x64/blender.exe -b --factory-startup --python-exit-code 1 -P ArtSource/scripts/photo.py -- "$1" $i $n "$2" "$3" "$4" > "$t/$i.txt" 2>&1 & pids+=($!); done
bad=0; for p in "${pids[@]}"; do wait $p || bad=1; done
grep -h "^TRIS" "$t"/*.txt | sort; [ $bad = 1 ] && grep -hE "Error|FAILED|line [0-9]+, in" "$t"/*.txt | sort | uniq -c | tail -20; exit $bad
