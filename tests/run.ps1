param(
    [Parameter(Mandatory=$true)][string]$OriginalDll,
    [Parameter(Mandatory=$true)][string]$TestDirectory
)
$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath $TestDirectory) { throw 'Choose a new, empty test directory path.' }
$repo = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$destination = Join-Path $repo 'dist'
New-Item -ItemType Directory -Force -Path $destination | Out-Null
& $compiler /nologo /target:exe /codepage:65001 `
    "/out:$destination\CoreTests.exe" `
    "/resource:$repo\patch\spike-greek.delta.gz,spike-greek.delta.gz" `
    "$repo\src\PatchCore.cs" "$PSScriptRoot\CoreTests.cs"
if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
& "$destination\CoreTests.exe" $OriginalDll $TestDirectory
if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
