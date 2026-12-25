#!/bin/bash
# Finds texts that do not come from the language table: plays scripts in the made-up language of pseudo.py and lists every word on the screen that is outside of its brackets.
# Usage: words.sh [pilot…]. Without names a selection that opens every window. Nothing is drawn, so ten games run at a time.
cd "$(dirname "$0")/../.."
P="$(cygpath -m "${TEMP:-/tmp}")/pcshop"; W="$P/words"; rm -rf "$W"; mkdir -p "$W" "$P/pilots" "$P/saves"; cp Tests/Shop.Tests/Saves/*.shop Game/Data/showcase.json "$P/saves"
[ -n "$NOBUILD" ] || Tools/dev/build.sh 15 || exit 1
"$HOME/AppData/Local/Python/bin/python.exe" Tools/dev/pseudo.py > /dev/null || exit 1
[ $# -gt 0 ] || set -- pages pages2 pages3 menus till till6 talks talks2 bench bench2 pack build service people invoice invoice2 used lap1 lap3 claims1 launch1 launch2 office1 team team2 notes1 tools1 tools2 thief1 evening1 carton pad5 pad6 driver firststart chairs1 book1 power preorder shape
one() {
  sed "s#res://../Tests/Shop.Tests/Saves#$2/saves#; s#res://Data/showcase#$2/saves/showcase#" "Tools/dev/pilots/$1.txt" > "$2/pilots/w-$1.txt" || return
  mkdir -p "$2/words/shots-$1"
  BLIND=1 Tools/dev/run.sh 1600x900 "${LIMIT:-80}" -- --shots="$2/words/shots-$1" --language=zz --fast=3 --words="$2/words/$1.txt" --pilot="$2/pilots/w-$1.txt" $ARGS > "$2/words/$1.log" 2>&1
  [ -f "$2/words/$1.txt" ] || echo "$1 did not finish: $(grep -E 'ERROR|PILOT' "$2/words/$1.log" | head -2 | cut -c1-200)"
  grep -E "PILOT no|PILOT .*Exception" "$2/words/$1.log" | sort -u | head -4 | cut -c1-160 | sed "s/^/$1: /"
}
export -f one
printf '%s\n' "$@" | xargs -P 10 -I{} bash -c 'one {} "'"$P"'"'
cat "$W"/*.txt | sort -u -t$'\t' -k1,1 | cut -c1-${WIDE:-260} | head -${MOST:-200}
