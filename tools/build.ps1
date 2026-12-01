<#
.SYNOPSIS
    Builds CP Solution Saver and runs its tests. Installs a private .NET 10 SDK the first time if
    this PC does not have one (no admin rights needed; it goes to %LOCALAPPDATA%\Microsoft\dotnet).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\build.ps1            # build everything + run the tests
    powershell -ExecutionPolicy Bypass -File tools\build.ps1 -Online    # also test the online lookups
    powershell -ExecutionPolicy Bypass -File tools\build.ps1 -Run       # build and start the app
#>
param([switch]$Online, [switch]$Run, [switch]$NoTests, [string]$Configuration = 'Debug')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

. (Join-Path $PSScriptRoot 'common.ps1')

$dotnet = Get-Dotnet10
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
Write-Host "Using $dotnet ($(& $dotnet --version))" -ForegroundColor Cyan
Push-Location $root
try {
    & $dotnet build CPSaver.sln -c $Configuration -nologo
    if ($LASTEXITCODE -ne 0) { throw "Build failed." }
    if (-not $NoTests) {
        $a = @('run', '--project', 'tests\CPSaver.Tests', '-c', $Configuration, '--no-build')
        if ($Online) { $a += @('--', 'online') }
        & $dotnet @a
        if ($LASTEXITCODE -ne 0) { throw "Tests failed." }
    }
    if ($Run) {
        $exe = Join-Path $root "src\CPSaver.App\bin\$Configuration\net10.0-windows\CPSolutionSaver.exe"
        if (Test-Path $exe) { Start-Process $exe } else { Write-Host "App not built yet: $exe" -ForegroundColor Yellow }
    }
} finally { Pop-Location }
