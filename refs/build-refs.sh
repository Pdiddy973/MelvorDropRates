#!/usr/bin/env bash
# Builds the stand-in assemblies and lays them out like a game folder in refs/game, for building without the game:
#   bash refs/build-refs.sh && dotnet build -c Release -p:GameDir="$PWD/refs/game" -p:OutputPath="$PWD/build/"
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
game="$here/game"
out="$here/bin/out"
rm -rf "$game" "$out"
dotnet build "$here/MelvorModLoader/MelvorModLoader.csproj" -c Release -o "$out"
packages="$(dotnet nuget locals global-packages --list | sed 's/^global-packages: //')"
mkdir -p "$game/data_GamesByMalcs.Melvor2_windows_x86_64" "$game/data_MelvorModLoader_windows_x86_64"
cp "$out/GamesByMalcs.Melvor2.dll" "$packages/godotsharp/4.7.2/lib/net8.0/GodotSharp.dll" "$game/data_GamesByMalcs.Melvor2_windows_x86_64/"
cp "$out/MelvorModLoader.dll" "$game/data_MelvorModLoader_windows_x86_64/"
echo "Stand-in game folder: $game"
