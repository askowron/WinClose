<#
.SYNOPSIS
    Builds docs\WinClose.chm from the sources in docs\help.

.DESCRIPTION
    Requires Microsoft HTML Help Workshop (hhc.exe).
    -Screenshots first regenerates docs\help\images using a Debug build of WinClose
    (WinClose.exe --doc-screenshots; preview mode, nothing is scheduled).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File docs\help\build.ps1
    powershell -ExecutionPolicy Bypass -File docs\help\build.ps1 -Screenshots
#>
param([switch]$Screenshots)

$ErrorActionPreference = 'Stop'
$help = $PSScriptRoot
$repo = Resolve-Path (Join-Path $help '..\..')

if ($Screenshots) {
    dotnet build (Join-Path $repo 'src\WinClose\WinClose.csproj') -c Debug -v q -nologo
    if ($LASTEXITCODE -ne 0) { throw 'Debug build failed.' }
    $exe = Join-Path $repo 'src\WinClose\bin\Debug\net10.0-windows\WinClose.exe'
    Start-Process $exe -ArgumentList '--doc-screenshots', "`"$(Join-Path $help 'images')`"" -Wait
}

$hhc = @(
    $env:HHC,
    (Get-Command hhc.exe -ErrorAction SilentlyContinue).Source,
    "$env:LOCALAPPDATA\HTML Help Workshop\hhc.exe",
    "${env:ProgramFiles(x86)}\HTML Help Workshop\hhc.exe",
    "$env:ProgramFiles\HTML Help Workshop\hhc.exe"
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1

if (-not $hhc) {
    throw 'hhc.exe not found. Install Microsoft HTML Help Workshop (htmlhelp.exe).'
}

& $hhc (Join-Path $help 'WinClose.hhp')
# hhc.exe returns 1 on success and 0 on failure
if ($LASTEXITCODE -ne 1) { throw "hhc.exe failed (exit code $LASTEXITCODE)." }

Write-Host "Built: $(Join-Path $repo 'docs\WinClose.chm')"
