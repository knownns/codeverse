#!/usr/bin/env bash
# Nüvə simulyasiyasının testlərini Unity olmadan Mono ilə işə salır.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="${TMPDIR:-/tmp}/wd-coretests"
mkdir -p "$OUT"
mcs -nologo -debug -out:"$OUT/CoreTests.exe" -r:System.Core.dll \
  -recurse:"$ROOT/Assets/WorldDominion/Core/*.cs" \
  "$ROOT/Assets/WorldDominion/Tests/EditMode/CoreSimulationTests.cs" \
  "$ROOT/tools/coretests/NUnitLite.cs"
mono --debug "$OUT/CoreTests.exe"
