#!/bin/bash
# Builds the Mac game, signs it (ad hoc), checks the signature and packs it. Runs on Windows in Git Bash.
# Needs: Unity 6000.7.1f1 with Mac Build Support (Mono), Unity Hub open, Python 3, the player models in Assets/Models.
# Usage: Tools/mac/build.sh [output folder]      other places: UNITY=<Unity.exe> PYTHON=<python> Tools/mac/build.sh
set -e
P="$(cd "$(dirname "$0")/../.." && pwd -W 2>/dev/null || pwd)"; OUT="${1:-$P/Build-Mac}"; mkdir -p "$OUT"
UNITY="${UNITY:-/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe}"
export PADEL_BUILD_MAC="$OUT" PYTHONUTF8=1
"$UNITY" -batchmode -projectPath "$P" -executeMethod Padel.EditorTools.ProjectSetup.BuildMac -logFile "$OUT/unity.log" -quit || { grep -E "^PADEL|error CS|Shader error" "$OUT/unity.log"; exit 1; }
grep "^PADEL BUILD MAC" "$OUT/unity.log"
"${PYTHON:-python}" "$P/Tools/mac/macpack.py" "$OUT/Padel Pro.app" "$OUT/PadelPro-Mac.zip" "$P/Tools/mac/READ ME FIRST.txt"
