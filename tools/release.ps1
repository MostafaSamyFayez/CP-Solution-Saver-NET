<#
.SYNOPSIS
    Builds a release of CP Solution Saver and publishes it on GitHub (for maintainers).

.DESCRIPTION
    Normally this only tags the current commit (v<version>) and pushes the tag: GitHub Actions
    (.github/workflows/release.yml) then runs this same script on a clean Windows machine, so every
    release is built from the public code, with checksums and a build-provenance attestation.

    On GitHub Actions, or with -Local on your PC:
    1. runs the tests
    2. publishes a self-contained win-x64 build (users need no .NET and no admin rights)
    3. packs it with Velopack: Setup.exe, the update packages (full + delta) and a portable zip
    4. uploads them as the GitHub release v<version> (release notes = that version's CHANGELOG section)
    Installed apps find the new release by themselves and offer to update.
    The version comes from Directory.Build.props. Uses Git's GitHub sign-in (never printed).

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File tools\release.ps1             # tag + push: GitHub builds and publishes
    powershell -ExecutionPolicy Bypass -File tools\release.ps1 -NoUpload   # only build Setup.exe into artifacts\Releases
    powershell -ExecutionPolicy Bypass -File tools\release.ps1 -Local      # build and publish from this PC
#>
param([switch]$NoUpload, [switch]$SkipTests, [switch]$Local)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'common.ps1')

$repoUrl = 'https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET'
$packId = 'CPSolutionSaver'
$vpkVersion = '1.2.161'          # keep equal to the Velopack package version in src\CPSaver.App\CPSaver.App.csproj
$ver = Get-AppVersion $root
$dotnet = Get-Dotnet10
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'; $env:DOTNET_NOLOGO = '1'
$art = Join-Path $root 'artifacts'
$publish = Join-Path $art 'publish'
$releases = Join-Path $art 'Releases'
Write-Host "CP Solution Saver $ver" -ForegroundColor Cyan
$onCi = $env:GITHUB_ACTIONS -eq 'true'

# 0. default on a PC: tag and push, GitHub Actions does the rest
if (-not $onCi -and -not $Local -and -not $NoUpload) {
    $dirty = & git -C $root status --porcelain
    if ($dirty) { throw 'Commit your changes first (git status is not clean).' }
    $cl0 = Get-Content -LiteralPath (Join-Path $root 'CHANGELOG.md') -Raw
    if ($cl0 -notmatch "(?m)^## $([regex]::Escape($ver))\b") { throw "Add a '## $ver' section to CHANGELOG.md first." }
    if (& git -C $root tag --list "v$ver") { throw "Tag v$ver already exists: bump <Version> in Directory.Build.props." }
    & git -C $root push origin HEAD
    if ($LASTEXITCODE -ne 0) { throw 'git push failed.' }
    & git -C $root tag -a "v$ver" -m "CP Solution Saver $ver"
    & git -C $root push origin "v$ver"
    if ($LASTEXITCODE -ne 0) { throw 'Pushing the tag failed.' }
    Write-Host "Pushed v$ver. GitHub is building the release (about 10 minutes):" -ForegroundColor Green
    Write-Host "  $repoUrl/actions"
    return
}

# 1. tests
if (-not $SkipTests) {
    & $dotnet run --project (Join-Path $root 'tests\CPSaver.Tests') -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed: no release.' }
}

# 2. self-contained build
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
& $dotnet publish (Join-Path $root 'src\CPSaver.App\CPSaver.App.csproj') -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -o $publish -nologo
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

# 3. vpk (Velopack's packaging tool)
$vpk = Join-Path $env:USERPROFILE '.dotnet\tools\vpk.exe'
$have = if (Test-Path $vpk) { (& $vpk --version 2>$null | Select-Object -First 1) } else { '' }
if ("$have" -notmatch [regex]::Escape($vpkVersion)) {
    & $dotnet tool update -g vpk --version $vpkVersion
    if ($LASTEXITCODE -ne 0) { & $dotnet tool install -g vpk --version $vpkVersion }
}
if (Test-Path $releases) { Remove-Item $releases -Recurse -Force }   # start clean: only this version + the previous one
New-Item -ItemType Directory -Force -Path $releases | Out-Null
$token = $null
if (-not $NoUpload) {
    $token = if ($env:GITHUB_TOKEN) { $env:GITHUB_TOKEN } else { Get-GitHubToken }
    if (-not $token) { throw 'No GitHub sign-in found in Git. Run "git push" once to sign in, then try again.' }
    # the previous release, so this one gets a small delta update package
    & $vpk download github --repoUrl $repoUrl --token $token -o $releases 2>&1 | Out-Host
}

# release notes = this version's CHANGELOG section
$notes = Join-Path $art 'release-notes.md'
$cl = Get-Content -LiteralPath (Join-Path $root 'CHANGELOG.md') -Raw
$m = [regex]::Match($cl, "(?ms)^## $([regex]::Escape($ver))[^\n]*\n(.*?)(?=^## |\z)")
$text = if ($m.Success) { $m.Groups[1].Value.Trim() } else { "CP Solution Saver $ver" }
$text += "`n`n---`nBuilt by GitHub Actions from the tagged source; checksums in SHA256SUMS.txt. [Code signing policy]($repoUrl/blob/main/CODE_SIGNING.md) - [Privacy]($repoUrl/blob/main/PRIVACY.md)"
[IO.File]::WriteAllText($notes, $text, (New-Object System.Text.UTF8Encoding($false)))

& $vpk pack --packId $packId --packVersion $ver --runtime win-x64 --packDir $publish --mainExe 'CPSolutionSaver.exe' `
    --packTitle 'CP Solution Saver' --packAuthors 'Mostafa Sami Fayez' --icon (Join-Path $root 'src\CPSaver.App\Assets\app.ico') `
    --releaseNotes $notes --outputDir $releases --shortcuts 'Desktop,StartMenuRoot'
if ($LASTEXITCODE -ne 0) { throw 'vpk pack failed.' }
Get-ChildItem $releases | Where-Object { $_.Name -like "*$ver*" -or $_.Name -like '*Setup*' -or $_.Name -like 'releases*' } |
    ForEach-Object { '{0,-50} {1,8:N1} MB' -f $_.Name, ($_.Length / 1MB) }

# 4. GitHub release
if ($NoUpload) { Write-Host "Built (not uploaded): $releases" -ForegroundColor Green; return }
$commit = (& git -C $root rev-parse HEAD).Trim()
& $vpk upload github --repoUrl $repoUrl --token $token -o $releases --publish --releaseName "CP Solution Saver $ver" --tag "v$ver" --targetCommitish $commit
if ($LASTEXITCODE -ne 0) { throw 'Upload failed.' }
Write-Host "Released v$ver : $repoUrl/releases/tag/v$ver" -ForegroundColor Green
Write-Host "Installer: $repoUrl/releases/latest/download/$packId-win-Setup.exe"
