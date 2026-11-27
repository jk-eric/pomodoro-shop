param([string]$OutputFile)
$ErrorActionPreference = 'Stop'
$compiler = @('Framework64','Framework') | ForEach-Object {
    Join-Path $env:WINDIR "Microsoft.NET\$_\v4.0.30319\csc.exe"
} | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) { throw 'A .NET Framework 4.x C# compiler is required.' }
Push-Location -LiteralPath $PSScriptRoot
try {
    if (!$OutputFile) { $OutputFile = '番茄小卖部.exe' }
    & $compiler /nologo /optimize+ /codepage:65001 /target:winexe "/out:$OutputFile" /win32manifest:src\app.manifest /r:System.Drawing.dll /r:System.Windows.Forms.dll /resource:src\art\seed.png,badge.seed.png /resource:src\art\flower.png,badge.flower.png /resource:src\art\harvest.png,badge.harvest.png src\Locale.cs src\BadgeArt.cs src\Book.cs src\Shop.cs src\Windows.cs
    if ($LASTEXITCODE) { throw 'Build failed.' }
} finally { Pop-Location }
