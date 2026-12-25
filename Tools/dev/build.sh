#!/bin/bash
# Builds the game. Prints problems only. Exit code 1 when the build failed.
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
out=$(dotnet build "$ROOT/Game/PCShop.csproj" -v q -nologo 2>&1); code=$?
echo "$out" | grep -E "error|warning" | sed -E 's/ \[[^]]*\]$//; s#.*PC SHOP SIMULATOR.##' | sort -u | head -${1:-25}
[ $code -eq 0 ] && echo "build ok"; exit $code
