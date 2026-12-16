$ErrorActionPreference = 'Stop'
Write-Host '=== 回退到 v4.23.95 稳定版 ===' -ForegroundColor Cyan
$steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
$game = $null
if ($steam) {
    $p = Join-Path $steam 'steamapps\common\LegendOfMortal'
    if (Test-Path (Join-Path $p 'Mortal.exe')) { $game = $p }
}
if (-not $game -and (Test-Path 'D:\SteamLibrary\steamapps\common\LegendOfMortal\Mortal.exe')) {
    $game = 'D:\SteamLibrary\steamapps\common\LegendOfMortal'
}
if (-not $game) { $game = Read-Host '请粘贴包含 Mortal.exe 的游戏目录' }
$game = $game.Trim('"').Trim()
$plugins = Join-Path $game 'BepInEx\plugins'
$dest = Join-Path $plugins 'CricketArena'
$src = Join-Path $PSScriptRoot 'rollback\CricketArena.dll'
if (-not (Test-Path $src)) { Write-Host '回退包缺少 rollback\CricketArena.dll' -ForegroundColor Red; exit 1 }
Get-Process Mortal -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
New-Item -ItemType Directory -Force -Path $dest | Out-Null
if (Test-Path (Join-Path $dest 'CricketArena.dll')) {
    Copy-Item (Join-Path $dest 'CricketArena.dll') (Join-Path $dest 'CricketArena.before_rollback.dll') -Force
}
Copy-Item $src (Join-Path $dest 'CricketArena.dll') -Force
Write-Host "已回退：$dest" -ForegroundColor Green