#!/bin/bash
# Build AOSTAccess (BepInEx plugin + speech servers) with Roslyn (csc) from PowerShell 7.
# Paths can be overridden:
#   GAME_MANAGED  AsterixSlapThemAll_Data/Managed of the game (Assembly-CSharp.dll and Unity DLLs)
#   BEPINEX_CORE  BepInEx/core of BepInEx 5.4.23.x win x86 (BepInEx.dll, 0Harmony.dll)
#   PWSH          PowerShell 7 executable
set -e
cd "$(dirname "$0")"
M=${GAME_MANAGED:?set GAME_MANAGED to AsterixSlapThemAll_Data/Managed}
B=${BEPINEX_CORE:?set BEPINEX_CORE to BepInEx/core}
PW=${PWSH:-pwsh}
CSC=scripts/csc.ps1
mkdir -p build
REFS=$(ls $M/*.dll | grep -v -E "Sony|XboxOne|DataPlatform|ConsoleUtils|Storage|TextSystems|UsersImport|Google|GalaxyCSharp|EOS" | tr '\n' ',')
REFS="$REFS$B/BepInEx.dll,$B/0Harmony.dll"
$PW -NoProfile -File $CSC -out build/AOSTAccess.dll -kind dll -platform anycpu -srcDir src -refs "$REFS"
$PW -NoProfile -File $CSC -out build/AOSTAccessSpeech.exe -kind exe -platform x86 -srcDir speech -refs "$M/mscorlib.dll,$M/System.dll" | grep -v CS0649 || true
$PW -NoProfile -File $CSC -out build/AOSTAccessSpeech64.exe -kind exe -platform x64 -srcDir speech -refs "$M/mscorlib.dll,$M/System.dll" | grep -v CS0649 || true
# The release also needs prism.dll (Windows x64, https://github.com/ethindp/prism/releases) next to AOSTAccessSpeech64.exe.
