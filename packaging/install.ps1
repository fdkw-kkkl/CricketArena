param([string]$GameDir, [ValidateSet('install','uninstall','rollback')][string]$Action='install')
$ErrorActionPreference = 'Stop'
Write-Host '=== 电子斗蛐蛐 一键安装 ===' -ForegroundColor Cyan

if (!$GameDir) {
$steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
$libs = @()
if ($steam) {
    $libs += $steam
    $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
    if (Test-Path $vdf) {
        $text = Get-Content $vdf -Raw -Encoding UTF8
        foreach ($m in [regex]::Matches($text, '"path"\s*"([^"]+)"')) {
            $libs += $m.Groups[1].Value.Replace('\\', '\')
        }
    }
}
$libs = $libs | Where-Object { $_ } | Select-Object -Unique

$game = $null
foreach ($lib in $libs) {
    $p = Join-Path $lib 'steamapps\common\LegendOfMortal'
    if (Test-Path (Join-Path $p 'Mortal.exe')) { $game = $p; break }
}
if (-not $game) {
    $game = Read-Host '未自动找到游戏目录，请粘贴包含 Mortal.exe 的目录'
}
} else { $game = $GameDir }
$game = $game.Trim('"').Trim()
if (-not (Test-Path (Join-Path $game 'Mortal.exe'))) {
    Write-Host "目录不正确：$game 下没有 Mortal.exe" -ForegroundColor Red
    exit 1
}
$plugins = Join-Path $game 'BepInEx\plugins'
if ($Action -ne 'uninstall' -and !(Test-Path -LiteralPath (Join-Path $game 'BepInEx\core\BepInEx.Unity.Mono.dll'))) {
    Write-Host '需要 BepInEx 6 Unity Mono x64，请看包内 BepInEx安装说明.txt。' -ForegroundColor Red
    exit 1
}

if (Get-Process -Name Mortal -ErrorAction SilentlyContinue) {
    throw '请先退出游戏，再安装电子斗蛐蛐。'
}
$src = Join-Path $PSScriptRoot 'CricketArena'
if ($Action -eq 'rollback') { $src = Join-Path $PSScriptRoot 'rollback' }
if (-not (Test-Path (Join-Path $src 'CricketArena.dll'))) {
    Write-Host '安装包不完整：缺少 CricketArena\CricketArena.dll' -ForegroundColor Red
    exit 1
}
$dest = Join-Path $plugins 'CricketArena'
$dll = Join-Path $dest 'CricketArena.dll'
if ($Action -eq 'uninstall') {
    if (Test-Path -LiteralPath $dll -PathType Leaf) {
        $suffix = Get-Date -Format 'yyyyMMdd_HHmmss_fff'
        Rename-Item -LiteralPath $dll -NewName "CricketArena.$suffix.disabled"
    }
    Write-Host '电子斗蛐蛐已停用，个人配置和战报保留。'
    return
}
if ((Resolve-Path -LiteralPath $src).ProviderPath -eq $dest) { throw '请先解压到游戏目录以外的文件夹。' }
New-Item -ItemType Directory -Force -Path $dest | Out-Null
if (Test-Path (Join-Path $dest 'CricketArena.dll')) {
    $backupRoot = Join-Path $game 'BepInEx\CricketArena_backups'
    New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null
    $bak = Join-Path $backupRoot ('CricketArena_' + (Get-Date -Format 'yyyyMMdd_HHmmss_fff'))
    Copy-Item -LiteralPath $dest -Destination $bak -Recurse -Force
    Write-Host "已备份旧版本：$bak" -ForegroundColor Yellow
}
Copy-Item -LiteralPath (Join-Path $src 'CricketArena.dll') -Destination $dest -Force
if ((Get-FileHash -LiteralPath $dll).Hash -ne (Get-FileHash -LiteralPath (Join-Path $src 'CricketArena.dll')).Hash) { throw '安装校验失败。' }
if ($Action -eq 'rollback') { Write-Host '已回退到旧版 4.23.95，无联机、自制功能。'; return }
Get-ChildItem -LiteralPath $src -Filter '*.txt' -File | Copy-Item -Destination $dest -Force

Write-Host ''
Write-Host "安装完成：$dest" -ForegroundColor Green
Write-Host '启动游戏，在标题画面按 P（或点“归隐山林”上方的“电子斗蛐蛐”）进入。'
Write-Host '也可以运行包内“安装程序.bat”，用图形界面更新或卸载。'

Write-Host '异地联机请看包内樱花映射联机教程.txt，或打开游戏内的「联机 → 教程」。'
Write-Host '选人 → 自制 → 教程 → 第一次做。升级保留原有作品，可在自制窗口备份并清空。' -ForegroundColor Cyan
