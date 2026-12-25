#!/bin/bash
# Builds the shop behind the main menu (Game/Data/showcase.json) from Tools/dev/showcase.txt.
cd "$(dirname "$0")/../.."
dotnet build Tests/Soak/Soak.csproj -c Release -v q -nologo 2>&1 | grep -E "error" | sort -u | head
timeout 60 dotnet Tests/Soak/bin/Release/net10.0/Soak.dll showcase Tools/dev/showcase.txt Game/Data/showcase.json
