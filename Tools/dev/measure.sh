#!/bin/bash
# Loading times, memory and processor load of the finished game. Run it alone. Usage: measure.sh [PILOT]
# In the pilot: "say NAME" marks a moment; load is measured between menu/new, new_ready/big and big_ready/end.
ROOT="$(cd "$(dirname "$0")/../.." && pwd -W)"; n="${1:-load1}"
P="${SCRATCH:-$(cygpath -m "${TEMP:-/tmp}")/pcshop}"; mkdir -p "$P/pilots" "$P/saves" "$P/shots/$n"; cp "$ROOT/Game/Data/showcase.json" "$P/saves/"
sed "s#res://Data/showcase#$P/saves/showcase#" "$ROOT/Tools/dev/pilots/$n.txt" > "$P/pilots/$n.txt"
timeout 100 ~/AppData/Local/Python/bin/python.exe "$ROOT/Tools/dev/measure.py" "$ROOT/Build/PC Shop Simulator/PC Shop Simulator.exe" "$P/pilots/$n.txt" "$P/shots/$n"
