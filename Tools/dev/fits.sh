#!/bin/bash
# Finds texts that are cut off or stand outside of their window: plays scripts in two languages (English and the longer made-up one of pseudo.py).
# At every "shot" of a script the window takes three shapes, 16:9, 4:3 and 21:9, and then the largest letters, and all texts are measured. Nothing is drawn, so ten games run at a time; clocks and waits run three times as fast.
# Usage: fits.sh [pilot…]. Without names a selection that opens every window. Options: NOBUILD=1, LANGS="en zz"
cd "$(dirname "$0")/../.."
P="$(cygpath -m "${TEMP:-/tmp}")/pcshop"; W="$P/fits"; rm -rf "$W"; mkdir -p "$W" "$P/pilots" "$P/saves"; cp Tests/Shop.Tests/Saves/*.shop Game/Data/showcase.json "$P/saves"
[ -n "$NOBUILD" ] || Tools/dev/build.sh 15 || exit 1
"$HOME/AppData/Local/Python/bin/python.exe" Tools/dev/pseudo.py > /dev/null || exit 1
[ $# -gt 0 ] || set -- pages pages2 pages3 menus till till6 people talks talks2 service bench pack build office1 team lap1 claims1 launch1 notes1 used
one() {
  n="$1-$3"
  sed "s#res://../Tests/Shop.Tests/Saves#$2/saves#; s#res://Data/showcase#$2/saves/showcase#" "Tools/dev/pilots/$1.txt" > "$2/pilots/f-$n.txt" || return
  BLIND=1 Tools/dev/run.sh 1600x900 "${LIMIT:-80}" -- --language=$3 --fast=3 --fits="$2/fits/$n.txt" --pilot="$2/pilots/f-$n.txt" $ARGS > "$2/fits/$n.log" 2>&1
  [ -f "$2/fits/$n.txt" ] || { echo "$n did not finish: $(grep -E 'ERROR|PILOT' "$2/fits/$n.log" | head -2 | cut -c1-200)"; return; }
  sed "s/$/\t$1/" "$2/fits/$n.txt" > "$2/fits/$n.tsv"
}
export -f one
for n in "$@"; do for l in ${LANGS:-en zz}; do echo "$n $P $l"; done; done | xargs -P 10 -L 1 bash -c 'one "$0" "$1" "$2"'
# English first: what does not fit there is a mistake. In the made-up language, which is a quarter longer, "…" is acceptable where nothing gets lost.
for l in ${LANGS:-en zz}; do echo "== $l"; cat "$W"/*-$l.tsv 2>/dev/null | sort -t$'\t' -k1,1 -u | sort -t$'\t' -k3,3 -k2,2 | cut -c1-${WIDE:-230} | head -${MOST:-70}; done
