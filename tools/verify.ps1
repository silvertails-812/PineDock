# PineDock verify: build + self test + screenshots into shots\latest
# usage: powershell -ExecutionPolicy Bypass -File tools\verify.ps1 [-NoShots]
param([switch]$NoShots)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
# test build goes to .build so a PineDock the user is running is never touched
$exe = "$root\.build\PineDock.exe"
& powershell -NoProfile -ExecutionPolicy Bypass -File "$root\build.ps1" -Out $exe
if ($LASTEXITCODE -ne 0) { Write-Host 'BUILD FAIL'; exit 1 }
$cfg = "$root\.testcfg"; if (Test-Path $cfg) { Remove-Item $cfg -Recurse -Force }
$out = "$root\shots\latest"; New-Item -ItemType Directory -Force $out | Out-Null
Get-ChildItem $out -File | Remove-Item -Force
function Run([string[]]$a) { $p = Start-Process $exe -ArgumentList (@('/cfg', $cfg) + $a) -PassThru -Wait; return $p.ExitCode }
$code = Run @('/test', "$out\test.txt")
Get-Content "$out\test.txt" -Encoding UTF8 | Where-Object { $_ -match 'FAIL|ALL PASS' }
if ($code -ne 0) { Write-Host 'TEST FAIL'; exit 1 }
Run @('/hittest', "$out\hittest.txt") | Out-Null
$h = Get-Content "$out\hittest.txt" -Encoding UTF8; $h
if ($h -notmatch '^PASS') { Write-Host 'HITTEST FAIL'; exit 1 }
# smoothness: hover sweep for 6s at the top edge; p95 frame gap must stay under 20ms and hitches (>25ms) under 2%
Run @('/perf', "$out\perf.txt", '/edge', '1') | Out-Null
$pf = Get-Content "$out\perf.txt"; $pf
$p95 = [double](($pf | Select-String 'p95 ([0-9.]+)').Matches[0].Groups[1].Value); $hp = [double](($pf | Select-String 'hitches >25ms \d+ \(([0-9.]+)%').Matches[0].Groups[1].Value)
if ($p95 -gt 20 -or $hp -gt 2) { Write-Host "PERF FAIL p95=$p95 hitch=$hp%"; exit 1 } else { Write-Host "PERF PASS p95=$p95 hitch=$hp%" }
if ($NoShots) { exit 0 }
Run @('/packsheet', "$out\packs.png") | Out-Null
Run @('/libsheet', "$out\library.png", '/pack', '1', '/theme', '1') | Out-Null
Run @('/shot', "$out\dock-default.png") | Out-Null
Run @('/shot', "$out\dock-hover.png", '/hover', '420') | Out-Null
Run @('/shot', "$out\dock-neon-circle.png", '/theme', '3', '/pack', '4', '/shape', '2', '/hover', '520') | Out-Null
Run @('/shot', "$out\dock-light-mono.png", '/theme', '2', '/pack', '6', '/bg', 'light', '/hover', '300') | Out-Null
Run @('/shot', "$out\dock-original-glossy.png", '/theme', '5', '/pack', '0', '/hover', '600') | Out-Null
Run @('/shot', "$out\dock-top-clay.png", '/edge', '1', '/pack', '7', '/hover', '450') | Out-Null
Run @('/shot', "$out\dock-drag.png", '/drag', '500,95') | Out-Null
Run @('/shot', "$out\dock-drag-remove.png", '/drag', '500,10') | Out-Null
foreach ($u in 'settings0', 'settings1', 'settings2', 'settings3', 'settings4', 'picker', 'finder', 'stack') { Run @('/ui', $u, '/out', "$out\ui-$u.png") | Out-Null }
Get-ChildItem $out | Select-Object Name, Length | Format-Table -AutoSize
