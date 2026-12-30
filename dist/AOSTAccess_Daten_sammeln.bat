@echo off
rem AOSTAccess: packs logs and settings into a ZIP on the desktop (date and time in the name).
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
 "$ts = Get-Date -Format 'yyyy-MM-dd_HH-mm';" ^
 "$desk = [Environment]::GetFolderPath('Desktop');" ^
 "$tmp = Join-Path $env:TEMP ('AOSTAccess_Daten_' + $ts);" ^
 "New-Item -ItemType Directory -Force $tmp | Out-Null;" ^
 "foreach ($d in @('AOSTAccess', (Join-Path $env:LOCALAPPDATA 'AOSTAccess'))) { if (Test-Path $d) { Copy-Item (Join-Path $d '*.log'),(Join-Path $d '*.ini'),(Join-Path $d '*.txt') $tmp -ErrorAction SilentlyContinue; if (Test-Path (Join-Path $d 'Protokolle')) { Copy-Item (Join-Path $d 'Protokolle') $tmp -Recurse -Force -ErrorAction SilentlyContinue } } };" ^
 "if (Test-Path 'BepInEx\LogOutput.log') { Copy-Item 'BepInEx\LogOutput.log' $tmp };" ^
 "$ll = Join-Path $env:USERPROFILE 'AppData\LocalLow';" ^
 "if (Test-Path $ll) { Get-ChildItem $ll -Recurse -Depth 2 -Filter 'Player*.log' -ErrorAction SilentlyContinue | Where-Object { $_.FullName -match 'Asterix|Nutz|Microids' } | ForEach-Object { Copy-Item $_.FullName (Join-Path $tmp ('Unity_' + $_.Name)) -ErrorAction SilentlyContinue } };" ^
 "Get-ChildItem (Join-Path $env:TEMP '*') -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match 'Crash' -and $_.LastWriteTime -gt (Get-Date).AddDays(-2) } | ForEach-Object { Copy-Item $_.FullName (Join-Path $tmp ('Absturz_' + $_.Name)) -Recurse -ErrorAction SilentlyContinue };" ^
 "$zip = Join-Path $desk ('AOSTAccess_Daten_' + $ts + '.zip');" ^
 "if (Test-Path $zip) { Remove-Item $zip };" ^
 "Compress-Archive -Path (Join-Path $tmp '*') -DestinationPath $zip;" ^
 "Remove-Item $tmp -Recurse -Force;" ^
 "$last = Get-Item 'AOSTAccess\AOSTAccess.log' -ErrorAction SilentlyContinue;" ^
 "if (-not $last) { $last = Get-Item (Join-Path $env:LOCALAPPDATA 'AOSTAccess\AOSTAccess.log') -ErrorAction SilentlyContinue };" ^
 "Write-Host ('Fertig: ' + $zip);" ^
 "if ($last) { Write-Host ('Letztes Mod-Protokoll vom ' + $last.LastWriteTime.ToString('dd.MM.yyyy HH:mm')) }"
pause
