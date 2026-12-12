$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw '.NET Framework 4.x C# compiler not found.' }
$destination = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $destination | Out-Null
& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 `
    "/out:$destination\SPIKE-Greek-Setup-3.6.1.exe" `
    "/win32manifest:$PSScriptRoot\src\app.manifest" `
    "/resource:$PSScriptRoot\patch\spike-greek.delta.gz,spike-greek.delta.gz" `
    /reference:System.Windows.Forms.dll /reference:System.Drawing.dll `
    "$PSScriptRoot\src\PatchCore.cs" "$PSScriptRoot\src\Installer.cs"
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Get-FileHash -Algorithm SHA256 -LiteralPath "$destination\SPIKE-Greek-Setup-3.6.1.exe"
