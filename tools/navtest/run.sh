#!/bin/bash
# usage: run.sh levels.txt [feet width] [feet height] [level] [verbose]
set -e
cd "$(dirname "$0")"
M=${GAME_MANAGED:?set GAME_MANAGED to AsterixSlapThemAll_Data/Managed}; PW=${PWSH:-pwsh}
T=$(mktemp -d); cp NavTest.cs ../../src/Nav/*.cs $T/
$PW -NoProfile -File ../../scripts/csc.ps1 -out $T/navtest.dll -kind dll -platform anycpu -srcDir $T -refs "$M/mscorlib.dll,$M/System.dll,$M/System.Core.dll,$M/UnityEngine.CoreModule.dll,$M/UnityEngine.SharedInternalsModule.dll" | grep -v "^OK" || true
$PW -NoProfile -Command "Add-Type -Path $M/UnityEngine.SharedInternalsModule.dll; Add-Type -Path $M/UnityEngine.CoreModule.dll; Add-Type -Path $T/navtest.dll; [NavTest]::Run('$1',${2:-200},${3:-8},'${4:-}',\$${5:-false})"
rm -rf $T
