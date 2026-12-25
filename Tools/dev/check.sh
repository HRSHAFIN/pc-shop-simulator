#!/bin/bash
# Everything that can be checked without pictures: builds once, then runs all tests and the automated shopkeeper side by side.
# Usage: check.sh [DAYS] [SEEDS] [soak flags]
cd "$(dirname "$0")/../.."
days=${1:-14}; seeds=${2:-1,2,3,4}; shift; shift
if ! out=$(dotnet build Tests/All.slnx -c Release -m -v q -nologo 2>&1); then
  echo "$out" | grep -E "error" | sed -E 's/ \[[^]]*\]$//; s#.*PC SHOP SIMULATOR.##' | sort -u | head -20; exit 1
fi
T="${TEMP:-/tmp}"
( timeout 110 dotnet test Tests/Shop.Tests/Shop.Tests.csproj -c Release --no-build --nologo --logger "console;verbosity=normal" 2>&1 \
  | grep -vE "^\s*$|VSTest|Copyright|Starting test|A total of|^Test Run|^\s+Passed |xUnit.net|^Test run|Test files matched|Stack Trace|End of stack" | grep -vE "^\s+at (System|Xunit|Internal|InvokeStub)" | cut -c1-420 | head -70 > "$T/check-tests.txt" ) &
( timeout 100 dotnet Tests/Soak/bin/Release/net10.0/Soak.dll "$days" "$seeds" "$@" > "$T/check-soak.txt" 2>&1; echo "soak ended with $?" >> "$T/check-soak.txt" ) &
wait
cat "$T/check-tests.txt"
grep -E "CRASH|BANKRUPT|STUCK|refused|AUDIT|checksum|slowest|Exception|ended with" "$T/check-soak.txt" | cut -c1-260 | head -40
