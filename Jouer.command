#!/bin/bash
# Lance Sporlike depuis les sources sur macOS.
cd "$(dirname "$0")" || exit 1
ENGINE=""
for app in "/Applications/Godot_mono.app" "$HOME/Applications/Godot_mono.app" "$HOME/Downloads/Godot_mono.app"; do
  [ -x "$app/Contents/MacOS/Godot" ] && ENGINE="$app/Contents/MacOS/Godot" && break
done
if [ -z "$ENGINE" ]; then echo "Godot .NET 4.7.2 introuvable. Place Godot_mono.app dans Applications."; read -r -p "Entrée pour fermer"; exit 1; fi
if ! command -v dotnet >/dev/null; then echo "Installe d'abord le SDK .NET 8."; read -r -p "Entrée pour fermer"; exit 1; fi
dotnet build Sporlike.csproj || { read -r -p "Entrée pour fermer"; exit 1; }
"$ENGINE" --headless --path "$PWD" --import >/dev/null 2>&1
"$ENGINE" --path "$PWD" "$@"
