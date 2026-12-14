param([switch]$Test,[switch]$Stage)
$ErrorActionPreference = 'Stop'
$project = $PSScriptRoot
$dest = if ($Stage) { Join-Path $project ".work\stage" } else { $project }
New-Item -ItemType Directory -Path $dest -Force | Out-Null
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$work = Join-Path $project '.work'
New-Item -ItemType Directory -Path $work,(Join-Path $work 'tests') -Force | Out-Null
$references = @('/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Net.Http.dll','/r:System.Web.Extensions.dll')
if ($Test) {
    Copy-Item -LiteralPath (Join-Path $project 'tests/fixtures/forecast.json'),(Join-Path $project 'tests/fixtures/timeline.json'),(Join-Path $project 'tests/fixtures/feed.json') -Destination $work -Force
    & $compiler /nologo /target:exe /codepage:65001 /optimize+ @references ("/out:" + (Join-Path $work 'tests\Tests.exe')) (Join-Path $project 'src\Core.cs') (Join-Path $project 'src\Strings.cs') (Join-Path $project 'tests\Tests.cs')
    if ($LASTEXITCODE -ne 0) { throw '测试编译失败' }
    & (Join-Path $work 'tests\Tests.exe') (Join-Path $work 'tests')
    if ($LASTEXITCODE -ne 0) { throw '针对性测试未通过' }
}
Copy-Item -LiteralPath (Join-Path $project 'tests/fixtures/forecast.json'),(Join-Path $project 'tests/fixtures/timeline.json'),(Join-Path $project 'tests/fixtures/feed.json') -Destination $work -Force
$iconArgument = @()
if (Test-Path -LiteralPath (Join-Path $project 'assets\app.ico')) { $iconArgument = @('/win32icon:' + (Join-Path $project 'assets\app.ico')) }
& $compiler /nologo /target:winexe /codepage:65001 /optimize+ /platform:anycpu ("/win32manifest:" + (Join-Path $project 'src\app.manifest')) @iconArgument @references ("/out:" + (Join-Path $dest 'ResetWatch.exe')) (Join-Path $project 'src\AssemblyInfo.cs') (Join-Path $project 'src\Core.cs') (Join-Path $project 'src\Strings.cs') (Join-Path $project 'src\UI.cs') (Join-Path $project 'src\Visual.cs') (Join-Path $project 'src\Program.cs')
if ($LASTEXITCODE -ne 0) { throw '程序构建失败' }
Copy-Item -LiteralPath (Join-Path $project 'src\ResetWatch.exe.config') -Destination (Join-Path $dest 'ResetWatch.exe.config') -Force
Get-Item -LiteralPath (Join-Path $dest 'ResetWatch.exe') | Select-Object FullName,Length,LastWriteTime



