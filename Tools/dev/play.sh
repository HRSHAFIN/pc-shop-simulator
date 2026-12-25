#!/bin/bash
# Plays one or more pilot scripts at the same time and joins all their screenshots into one picture.
# Pictures go to %TEMP%/pcshop/shots, because the game's options must not contain spaces.
# Usage: play.sh NAME COLS WIDTH pilot…   (pilots are files in Tools/dev/pilots without .txt). Options: NOBUILD=1, IMPORT=1, ARGS="--more", LIMIT=80, RES=1600x900
cd "$(dirname "$0")/../.."
P="${SCRATCH:-$(cygpath -m "${TEMP:-/tmp}")/pcshop}"; S="$P/shots"; name=$1; cols=$2; width=$3; shift 3
[ -n "$NOBUILD" ] || Tools/dev/build.sh 15 || exit 1
[ -z "$IMPORT" ] || Tools/dev/import.sh | cut -c1-300
mkdir -p "$P/pilots" "$P/saves"; cp Tests/Shop.Tests/Saves/*.shop Game/Data/showcase.json "$P/saves"; list="" # the finished game cannot open these where they are
for n in "$@"; do
  sed "s#res://../Tests/Shop.Tests/Saves#$P/saves#; s#res://Data/showcase#$P/saves/showcase#" "Tools/dev/pilots/$n.txt" > "$P/pilots/$n.txt" || exit 1
  rm -rf "$S/$n"; mkdir -p "$S/$n"
  Tools/dev/run.sh "${RES:-1600x900}" "${LIMIT:-80}" -- --shots="$S/$n" --pilot="$P/pilots/$n.txt" $ARGS 2>&1 \
    | grep -vE "^ +\[[0-9]+\] |backtrace|^   at |leaked|still in use|^SHOT" | cut -c1-260 | awk '!seen[$0]++' | head -${LINES_MAX:-25} | sed "s/^/$n: /" &
done; wait
for n in "$@"; do for k in $(sed 's/#.*//; s/;/\n/g' "Tools/dev/pilots/$n.txt" | awk '$1=="shot"{print $2}'); do if [ -f "$S/$n/$k.png" ]; then list="$list $n/$k"; else echo "missing picture: $n/$k"; fi; done; done
Tools/pyenv/Scripts/python Tools/dev/sheet.py "$S" "$S/$name.jpg" "$cols" "$width" $list && echo "$S/$name.jpg"
