#!/bin/bash
# Builds and runs all tests; test classes run in parallel. Prints failures with their messages and the total. Optional: a name filter.
cd "$(dirname "$0")/../.."
if ! out=$(dotnet build Tests/Shop.Tests/Shop.Tests.csproj -c Release -v q -nologo 2>&1); then
  echo "$out" | grep -E "error" | sed -E 's/ \[[^]]*\]$//; s#.*PC SHOP SIMULATOR.##' | sort -u | head -20; exit 1
fi
timeout ${LIMIT:-110} dotnet test Tests/Shop.Tests/Shop.Tests.csproj -c Release --no-build --nologo --logger "console;verbosity=normal" ${1:+--filter "$1"} 2>&1 \
  | grep -vE "^\s*$|VSTest|Copyright|Starting test|A total of|^Test Run|^\s+Passed |xUnit.net|^Test run|Test files matched|Stack Trace|End of stack" | grep -vE "^\s+at (System|Xunit|Internal|InvokeStub)" | cut -c1-${WIDTH:-420} | head -${LINES_MAX:-70}
