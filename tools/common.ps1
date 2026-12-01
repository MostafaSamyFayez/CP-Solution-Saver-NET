# Shared helpers for the tools scripts (dot-source this file).

function Get-Dotnet10 {
    <# A dotnet.exe with a .NET 10 (or newer) SDK; installs a private one for this user when there is none. #>
    foreach ($d in @("$env:ProgramFiles\dotnet\dotnet.exe", "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe")) {
        if (Test-Path $d) {
            $sdks = & $d --list-sdks 2>$null
            if (@($sdks | Where-Object { $_ -match '^1\d\.' }).Count) { return $d }
        }
    }
    Write-Host 'No .NET 10 SDK found: installing one for this user (about 300 MB, once)...' -ForegroundColor Yellow
    $dir = "$env:LOCALAPPDATA\Microsoft\dotnet"
    $script = Join-Path $env:TEMP 'dotnet-install.ps1'
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    Invoke-WebRequest -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $script -UseBasicParsing
    & $script -Channel 10.0 -InstallDir $dir -NoPath
    return "$dir\dotnet.exe"
}

function Get-AppVersion([string]$Root) {
    return ([xml](Get-Content -LiteralPath (Join-Path $Root 'Directory.Build.props') -Raw)).Project.PropertyGroup.Version
}

function Get-GitHubToken {
    <# The GitHub token Git Credential Manager has (never printed). #>
    $out = "protocol=https`nhost=github.com`n`n" | & git credential fill 2>$null
    $pw = $out | Where-Object { $_ -like 'password=*' } | Select-Object -First 1
    if ($pw) { return ($pw -replace '^password=', '') }
    return $null
}
