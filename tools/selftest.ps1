# Runs the self-test build in a hidden copy of the game (no window, no input) and collects pictures and probe files.
# The lab has its own Lucius3_Data folder that links to the game's files, except globalgamemanagers, where the company
# name is changed. That moves saves and settings to "Serofix Labs\Lucius III", so the real ones are never touched.
# Never delete work\lab with a recursive delete before removing the junctions in it: use tools\clean-lab.ps1.
param([string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Lucius III', [string]$Tag = 'a', [string]$Config = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$lab = "$root\work\lab"; $shots = "$root\work\img"
New-Item -ItemType Directory -Force $shots, "$lab\BepInEx\plugins", "$lab\BepInEx\config", "$lab\Lucius3_Data" | Out-Null
$realSaves = "$env:USERPROFILE\AppData\LocalLow\Shiver Games\Lucius III"

# data folder: links to everything but globalgamemanagers
foreach ($e in Get-ChildItem "$Game\Lucius3_Data") {
    $to = "$lab\Lucius3_Data\$($e.Name)"
    if ($e.Name -eq 'globalgamemanagers' -or (Test-Path $to)) { continue }
    if ($e.PSIsContainer) { New-Item -ItemType Junction -Path $to -Target $e.FullName | Out-Null }
    else { New-Item -ItemType HardLink -Path $to -Target $e.FullName | Out-Null }
}
$ggm = [IO.File]::ReadAllBytes("$Game\Lucius3_Data\globalgamemanagers")
$at = 4136; $old = [Text.Encoding]::ASCII.GetString($ggm, $at, 12)
if ($old -ne 'Shiver Games') { throw "company name not at $at (found '$old'), find it again before testing" }
[Text.Encoding]::ASCII.GetBytes('Serofix Labs').CopyTo($ggm, $at)
[IO.File]::WriteAllBytes("$lab\Lucius3_Data\globalgamemanagers", $ggm)

Copy-Item "$Game\Lucius3.exe", "$Game\winhttp.dll", "$Game\doorstop_config.ini" $lab -Force
Get-ChildItem "$Game\*.dll" | Copy-Item -Destination $lab -Force
Copy-Item "$Game\BepInEx\core" "$lab\BepInEx" -Recurse -Force
Copy-Item "$root\bin\Debug\net35\Lucius3Graphics.dll" "$lab\BepInEx\plugins" -Force
Remove-Item "$lab\BepInEx\LogOutput.log" -ErrorAction SilentlyContinue
if ($env:GFX_KEEP -ne '1') { Remove-Item "$shots\shot_*.png" -ErrorAction SilentlyContinue }
if ($Config) { Set-Content "$lab\BepInEx\config\serofix.lucius3graphics.cfg" $Config -Encoding ASCII }
else { Remove-Item "$lab\BepInEx\config\serofix.lucius3graphics.cfg" -ErrorAction SilentlyContinue }

function Get-SaveState { Get-ChildItem $realSaves -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '\\Unity\\|console\.log|output_log' } | ForEach-Object { "$($_.FullName)|$($_.Length)|$($_.LastWriteTimeUtc.Ticks)" } }
function Get-PrefState { (reg query 'HKCU\Software\Shiver Games\Lucius III' 2>$null) | Where-Object { $_ } }
$before = @(Get-SaveState); $prefs = @(Get-PrefState)

$env:SteamAppId = '513290'; $env:SteamGameId = '513290'
$env:GFX_SHOTS = $shots; $env:GFX_SAVE_FROM = $realSaves; $env:GFX_TAG = $Tag
$p = Start-Process "$lab\Lucius3.exe" -ArgumentList '-batchmode', '-screen-width', '1600', '-screen-height', '900', '-logFile', "`"$lab\unity.log`"" -WorkingDirectory $lab -WindowStyle Hidden -PassThru
if (-not $p.WaitForExit(600000)) { Stop-Process -Id $p.Id -Force; 'timed out, stopped' }
"real save files changed: $(@(Compare-Object $before @(Get-SaveState)).Count)"
"real settings changed: $(@(Compare-Object $prefs @(Get-PrefState)).Count)"
if (Test-Path "$lab\BepInEx\LogOutput.log") { Get-Content "$lab\BepInEx\LogOutput.log" -Encoding UTF8 | Select-String -NotMatch 'Preloader|Chainloader|Doorstop' | Select-Object -Last 40 } else { 'no BepInEx log'; Get-Content "$lab\unity.log" -Tail 30 }
Get-ChildItem "$shots\shot_*.png" | ForEach-Object { "$($_.Name) $($_.Length)" }
