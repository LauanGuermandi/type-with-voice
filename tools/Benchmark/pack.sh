#!/usr/bin/env bash
# Makes a folder that measures the speed on another computer, with nothing to install there.
# Usage: pack.sh <output folder> [model folder]
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
out="$1"
model="${2:-$LOCALAPPDATA/TypeWithVoice/models/pt-BR}"
dotnet publish "$here" -c Release -r win-x64 --self-contained -o "$out" -v quiet
mkdir -p "$out/model"
cp "$model"/* "$out/model/"
printf '@"%%~dp0Benchmark.exe"\r\n' > "$out/Medir velocidade.cmd"
du -sh "$out"
