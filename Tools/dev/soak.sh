#!/bin/bash
# Lets the automated shopkeeper play: soak.sh DAYS SEEDS [flags]. See Tests/Soak/Program.cs. NOBUILD=1 skips compiling.
cd "$(dirname "$0")/../.."
if [ -z "$NOBUILD" ]; then
  out=$(dotnet build Tests/Soak/Soak.csproj -c Release -v q -nologo 2>&1 | grep -E "error|warning" | sed -E 's/ \[[^]]*\]$//; s#.*PC SHOP SIMULATOR.##' | sort -u | head -30)
  echo "$out"; [[ "$out" == *error* ]] && exit 1
fi
timeout ${LIMIT:-60} dotnet Tests/Soak/bin/Release/net10.0/Soak.dll "$@"
