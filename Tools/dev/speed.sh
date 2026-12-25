#!/bin/bash
# Time per picture in the full shop and in the street, on High. Run it alone. Usage: speed.sh [WIDTHxHEIGHT]. Budgets: docs/v4/3-Architecture-Proposal.md, section 12.
cd "$(dirname "$0")/../.."; P="$(cygpath -m "${TEMP:-/tmp}")/pcshop"; mkdir -p "$P/shots/speed" "$P/pilots"; cp Tools/dev/pilots/speed.txt "$P/pilots/"
Tools/dev/run.sh "${1:-1920x1080}" 80 -- --shots="$P/shots/speed" --pilot="$P/pilots/speed.txt" 2>&1 | grep -E "SHOT|PILOT no|ERROR" | cut -c1-240
