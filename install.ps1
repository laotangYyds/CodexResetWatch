$ErrorActionPreference = 'Stop'
$project = $PSScriptRoot
$program = Join-Path $project 'ResetWatch.exe'
if (-not (Test-Path -LiteralPath $program)) { throw '正式程序不存在，请先构建。' }
$shell = New-Object -ComObject WScript.Shell
$desktop = [Environment]::GetFolderPath('Desktop')
$shortcut = $shell.CreateShortcut((Join-Path $desktop 'Codex 重置动态.lnk'))
$shortcut.TargetPath = $program
$shortcut.WorkingDirectory = $project
$shortcut.IconLocation = $program
$shortcut.Description = '北京时间的 Codex 重置公告与桌面提醒'
$shortcut.Save()
Start-Process -FilePath $program -WorkingDirectory $project -WindowStyle Hidden
Write-Output '已创建桌面快捷方式并启动桌面浮标。'

