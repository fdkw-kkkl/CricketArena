param()
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()

$root = if (Test-Path (Join-Path $PSScriptRoot 'CricketArena\CricketArena.dll')) { $PSScriptRoot } else { Split-Path -Parent $PSScriptRoot }
$installScript = Join-Path $PSScriptRoot 'install.ps1'
$targetVersion = '4.29.67'
$targetHash = $null
try {
    $pluginSource = Join-Path $root 'source\Plugin.cs'
    if (Test-Path $pluginSource) {
        $m = Select-String -Path $pluginSource -Pattern 'public const string Version = "([^"]+)"'
        if ($m) { $targetVersion = $m.Matches[0].Groups[1].Value }
    }
    $dll = Join-Path $root 'CricketArena\CricketArena.dll'
    if (Test-Path -LiteralPath $dll -PathType Leaf) {
        $targetHash = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
        $fileVersion = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($dll).FileVersion
        if ($fileVersion -and $fileVersion -ne '0.0.0.0') { $targetVersion = $fileVersion }
    }
} catch { }

function Find-GameDir {
    $candidates = @()
    try {
        $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
        if ($steam) {
            $candidates += (Join-Path $steam 'steamapps\common\LegendOfMortal')
            $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
            if (Test-Path $vdf) {
                foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s*"([^"]+)"')) {
                    $lib = $m.Groups[1].Value.Replace('\\','\')
                    $candidates += (Join-Path $lib 'steamapps\common\LegendOfMortal')
                }
            }
        }
    } catch { }
    $candidates += 'D:\SteamLibrary\steamapps\common\LegendOfMortal'
    foreach ($p in ($candidates | Select-Object -Unique)) {
        if (Test-Path (Join-Path $p 'Mortal.exe')) { return $p }
    }
    return ''
}

$form = New-Object Windows.Forms.Form
$form.Text = '电子斗蛐蛐安装程序'
$form.StartPosition = 'CenterScreen'
$form.ClientSize = New-Object Drawing.Size(610, 650)
$form.Font = New-Object Drawing.Font('Microsoft YaHei UI', 9)
$form.BackColor = [Drawing.Color]::FromArgb(248,245,238)

$title = New-Object Windows.Forms.Label
$title.Text = '电子斗蛐蛐安装程序'
$title.Font = New-Object Drawing.Font('Microsoft YaHei UI', 16, [Drawing.FontStyle]::Bold)
$title.Location = New-Object Drawing.Point(24, 18); $title.AutoSize = $true
$form.Controls.Add($title)
$sub = New-Object Windows.Forms.Label
$sub.Text = '安装或更新电子斗蛐蛐，并检查常用 MOD 的共存状态。'
$sub.Location = New-Object Drawing.Point(26, 52); $sub.AutoSize = $true
$form.Controls.Add($sub)

$groupPath = New-Object Windows.Forms.GroupBox
$groupPath.Text = '1. 游戏文件夹'; $groupPath.Location = New-Object Drawing.Point(18, 86); $groupPath.Size = New-Object Drawing.Size(574, 104)
$form.Controls.Add($groupPath)
$pathBox = New-Object Windows.Forms.TextBox
$pathBox.Location = New-Object Drawing.Point(14, 28); $pathBox.Size = New-Object Drawing.Size(470, 25)
$pathBox.Text = Find-GameDir
$groupPath.Controls.Add($pathBox)
$browse = New-Object Windows.Forms.Button
$browse.Text = '浏览'; $browse.Location = New-Object Drawing.Point(494, 27); $browse.Size = New-Object Drawing.Size(65, 27)
$browse.Add_Click({ $d = New-Object Windows.Forms.FolderBrowserDialog; $d.Description = '选择包含 Mortal.exe 的游戏文件夹'; if ($d.ShowDialog() -eq 'OK') { $pathBox.Text = $d.SelectedPath; Update-Status } })
$groupPath.Controls.Add($browse)
$detected = New-Object Windows.Forms.Label
$detected.Location = New-Object Drawing.Point(14, 62); $detected.AutoSize = $true
$groupPath.Controls.Add($detected)

$groupInfo = New-Object Windows.Forms.GroupBox
$groupInfo.Text = '2. 安装信息'; $groupInfo.Location = New-Object Drawing.Point(18, 200); $groupInfo.Size = New-Object Drawing.Size(574, 92)
$form.Controls.Add($groupInfo)
$info = New-Object Windows.Forms.Label
$info.Location = New-Object Drawing.Point(14, 25); $info.AutoSize = $true
$groupInfo.Controls.Add($info)

$groupMods = New-Object Windows.Forms.GroupBox
$groupMods.Text = '3. 其它 MOD（只用于识别，不会删除）'; $groupMods.Location = New-Object Drawing.Point(18, 302); $groupMods.Size = New-Object Drawing.Size(574, 105)
$form.Controls.Add($groupMods)
$checks = @()
foreach ($item in @('CricketArena','LOMAssistant（咖啡伴侣）','HaRyeongSeoEnhancedMOD')) {
    $cb = New-Object Windows.Forms.CheckBox; $cb.Text = $item; $cb.AutoSize = $true
    $cb.Location = New-Object Drawing.Point(14, (24 + $checks.Count * 24)); $cb.Enabled = $false
    $groupMods.Controls.Add($cb); $checks += $cb
}

$install = New-Object Windows.Forms.Button
$install.Text = '更新 / 安装'; $install.Font = New-Object Drawing.Font('Microsoft YaHei UI', 10, [Drawing.FontStyle]::Bold)
$install.Location = New-Object Drawing.Point(22, 423); $install.Size = New-Object Drawing.Size(370, 42)
$uninstall = New-Object Windows.Forms.Button
$uninstall.Text = '卸载'; $uninstall.Location = New-Object Drawing.Point(402, 423); $uninstall.Size = New-Object Drawing.Size(186, 42)
$form.Controls.Add($install); $form.Controls.Add($uninstall)

$offline = New-Object Windows.Forms.CheckBox; $offline.Text = '不联网检查新版本'; $offline.Location = New-Object Drawing.Point(24, 480); $offline.AutoSize = $true
$form.Controls.Add($offline)
$console = New-Object Windows.Forms.CheckBox; $console.Text = '保留 BepInEx 控制台窗口'; $console.Location = New-Object Drawing.Point(190, 480); $console.AutoSize = $true
$form.Controls.Add($console)
$log = New-Object Windows.Forms.TextBox
$log.Multiline = $true; $log.ScrollBars = 'Vertical'; $log.ReadOnly = $true; $log.Location = New-Object Drawing.Point(22, 516); $log.Size = New-Object Drawing.Size(566, 112)
$form.Controls.Add($log)

function Write-Log([string]$s) { $log.AppendText(($s + [Environment]::NewLine)) }
function Update-Status {
    $game = $pathBox.Text.Trim('"').Trim()
    if (![System.IO.Directory]::Exists($game)) {
        $detected.Text = '请选择包含 Mortal.exe 的游戏文件夹'
        $info.Text = "将要安装版本  $targetVersion"
        foreach ($check in $checks) { $check.Checked = $false }
        return
    }
    $exe = Join-Path $game 'Mortal.exe'
    $plugins = Join-Path $game 'BepInEx\plugins'
    $installed = Join-Path $plugins 'CricketArena\CricketArena.dll'
    $bep = Test-Path (Join-Path $game 'BepInEx\core\BepInEx.Unity.Mono.dll')
    $detected.Text = if (Test-Path $exe) { '✓ 已找到《活侠传》' } else { '⚠ 请选择包含 Mortal.exe 的目录' }
    $old = '未安装'
    if (Test-Path -LiteralPath $installed -PathType Leaf) {
        $old = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($installed).FileVersion
        if (!$old -or $old -eq '0.0.0.0') {
            $old = '已安装，版本未知'
            if ($targetHash -and (Get-FileHash -LiteralPath $installed -Algorithm SHA256).Hash -eq $targetHash) {
                $old = $targetVersion
            }
        }
    }
    $info.Text = "当前已安装版本  $old`n将要安装版本  $targetVersion    BepInEx  " + ($(if($bep){'已安装'}else{'未检测到'}))
    $checks[0].Checked = Test-Path $installed
    $checks[1].Checked = Test-Path (Join-Path $plugins 'LOMAssistant\LOMAssistant.dll')
    $checks[2].Checked = (Test-Path (Join-Path $plugins 'HaRyeongSeoEnhanced\HRS.DefinitionSkill.dll')) -or (Test-Path (Join-Path $plugins 'HaRyeongSeoEnhancedMOD\HaRyeongSeoEnhancedMOD.dll'))
}
$pathBox.Add_TextChanged({ Update-Status })

function Invoke-Action([string]$action) {
    try {
        $game = $pathBox.Text.Trim('"').Trim()
        if (-not (Test-Path (Join-Path $game 'Mortal.exe'))) { throw '游戏目录不正确，请选择包含 Mortal.exe 的文件夹。' }
        Write-Log ("正在执行：" + $action)
        # Start-Process 会用空格拼接参数，脚本和游戏路径均需保留引号。
        $gamePath = (Get-Item -LiteralPath $game).FullName -replace '\\$', '\\'
        $installArgs = @('-NoProfile','-ExecutionPolicy','Bypass','-File',('"{0}"' -f $installScript),'-GameDir',('"{0}"' -f $gamePath),'-Action',$action)
        $p = Start-Process powershell.exe -ArgumentList $installArgs -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -PassThru -Wait
        if ($p.ExitCode -ne 0) { throw "操作失败，退出码 $($p.ExitCode)" }
        Write-Log '操作完成。请重新启动游戏。'; Update-Status
    } catch { Write-Log ('错误：' + $_.Exception.Message); [Windows.Forms.MessageBox]::Show($_.Exception.Message, '电子斗蛐蛐', 'OK', 'Error') | Out-Null }
}
$install.Add_Click({ Invoke-Action 'install' })
$uninstall.Add_Click({ if ([Windows.Forms.MessageBox]::Show('只停用 MOD，个人配置和战报会保留。继续吗？','确认卸载','YesNo','Question') -eq 'Yes') { Invoke-Action 'uninstall' } })
$form.Add_Shown({ Update-Status; Write-Log ('目标版本：' + $targetVersion); Write-Log '请选择游戏目录后点击“更新 / 安装”。' })
[void]$form.ShowDialog()
