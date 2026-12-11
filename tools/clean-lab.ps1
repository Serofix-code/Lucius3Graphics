# Removes the lab safely: junctions first (a recursive delete through one would delete the real game folders)
$lab = "$(Split-Path $PSScriptRoot)\work\lab"
if (-not (Test-Path $lab)) { return }
Get-ChildItem "$lab\Lucius3_Data" -Force -ErrorAction SilentlyContinue | Where-Object { $_.LinkType -eq 'Junction' } | ForEach-Object { [IO.Directory]::Delete($_.FullName) }
if (Get-ChildItem "$lab\Lucius3_Data" -Force -ErrorAction SilentlyContinue | Where-Object { $_.LinkType -eq 'Junction' }) { throw 'junctions left, not deleting' }
Remove-Item $lab -Recurse -Force
