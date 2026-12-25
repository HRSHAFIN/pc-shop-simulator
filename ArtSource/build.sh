#!/usr/bin/env bash
# Rebuilds models. Usage: build.sh group [group...]   Groups: furniture trim parts gear packaging street
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"; cd "$root"
blender="${BLENDER:-$root/Tools/blender-dl/blender-5.3.1-windows-x64/blender.exe}"
parts="${PARTS:-6}"; tmp="$(mktemp -d)"; pids=()
for ((i = 0; i < parts; i++)); do
  "$blender" -b --factory-startup --python-exit-code 1 -P ArtSource/scripts/export.py -- Game/Assets/Models "$i" "$parts" "$@" > "$tmp/$i.txt" 2>&1 & pids+=($!)
done
bad=0; for p in "${pids[@]}"; do wait "$p" || bad=1; done
if [ $bad = 1 ]; then grep -hE "Error|line [0-9]+, in|^\w*Error" "$tmp"/*.txt | tail -20; exit 1; fi
~/AppData/Local/Python/bin/python.exe - "$tmp" <<'PY'
import glob, json, os, sys
path = "Game/Assets/Models/manifest.json"
old = {r["File"]: r for r in (json.load(open(path)) if os.path.exists(path) else []) if "File" in r and os.path.exists("Game/Assets/Models/" + r["File"] + ".glb")}
new = [r for f in glob.glob(sys.argv[1] + "/*.txt") for l in open(f, encoding="utf8", errors="replace") if l.startswith("MANIFEST ") for r in json.loads(l[9:])]
old.update({r["File"]: r for r in new})
json.dump(sorted(old.values(), key=lambda r: r["File"]), open(path, "w", newline="\n"), indent=0)
print(len(new), "models:", ", ".join(f'{r["Name"]} {r["Triangles"] / 1000:.1f}k' for r in sorted(new, key=lambda r: -r["Triangles"])[:40]))
PY
rm -r "$tmp"
