# CLAUDE.md: start here

Context for Claude (or any developer) working on this repo. Read this first, then
[docs/PROJECT_HISTORY.md](docs/PROJECT_HISTORY.md) (how the project got here, decisions, open items) and
[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) (where everything is in the code).

## What this is

**CP Solution Saver 3**: a Windows app (C# / .NET 10, WPF) that saves accepted competitive-programming
solutions from a practice file (main.cpp, main.py ...) into the user's own Git/GitHub repo with one
hotkey: header with name / link / difficulty / topics, file `Platform/Id_Name.ext`, README progress +
indexes, commit, push. Plus a solved-problems browser, analytics, templates, stars, levels.

- Owner: **Mostafa Sami Fayez** (GitHub `MostafaSamyFayez`), a competitive programmer / .NET student in
  Egypt (timezone Africa/Cairo). He uses the app daily for his own practice.
- Repo: https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET (public, MIT)
- Installer for users: https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/releases/latest/download/CPSolutionSaver-win-Setup.exe
- Predecessor (2.x, PowerShell, same files on disk): https://github.com/MostafaSamyFayez/CP-Solution-Saver
- Current version: see `<Version>` in `Directory.Build.props` and the top of `CHANGELOG.md`
  (3.2.0 on 2026-12-03).

## The owner's preferences (follow these)

- **Easy for users above all**: one Setup.exe, no admin rights, automatic updates that ask first,
  uninstall from the app or Windows Settings. Every user-visible change should reach users as a
  release (the installed app updates itself).
- **Finish the job**: he likes the work done end to end (code, tests, docs, release) rather than
  plans that wait for approval. He has granted broad permission to act on his PC and repo for this
  project; still ask before anything irreversible or anything done in his name in public.
- **Never type passwords or handle secrets.** GitHub access only through Git Credential Manager's
  stored sign-in (`Get-GitHubToken` in `tools/common.ps1`); never print or log a token.
- **Never use his real data for testing.** Use demo data: `CPSAVER_DATA_DIR` points the app at another
  data folder; `dotnet run --project tests/CPSaver.Tests -- demo <folder>` builds a demo repo
  (58 real problems with dates and times), practice file and settings. Do not save, reset or commit
  his real practice file or solutions repo.
- **Verify in the real app**, not only in tests: build on Windows, open the window with demo data and
  look (screenshots), especially for UI changes.
- Plain, friendly explanations; he is learning, so say what changed and why in simple words.
- Keep files written by the app **compatible with version 2** (parity tests) unless a change is
  deliberate and recorded in the CHANGELOG.

## Build, test, run

- Windows: `powershell -ExecutionPolicy Bypass -File tools\build.ps1` (builds, runs all tests;
  `-Run` starts the app). It installs a private .NET 10 SDK if needed.
- Tests: `dotnet run --project tests/CPSaver.Tests` (own tiny runner, no packages; 347 tests).
  `-- online` adds live Codeforces/LeetCode lookups. Core and tests build on Linux/macOS too.
- The WPF app (`src/CPSaver.App`) builds only on Windows (or with the Windows Desktop targeting pack).
- Try the app without touching real data:
  ```
  dotnet run --project tests/CPSaver.Tests -- demo %TEMP%\cp-demo
  set CPSAVER_DATA_DIR=%TEMP%\cp-demo\data
  src\CPSaver.App\bin\Debug\net10.0-windows\CPSolutionSaver.exe --browse
  ```
  The app is **single-instance per Windows user**: if the installed copy is running, a second start
  just hands its command to it (and shows real data!). Exit the installed copy first
  (tray > Exit, or stop the CPSolutionSaver process) and start it again afterwards with `--tray`.
- Commands (`--<name>`, also from tray/hotkeys): `open` (save form), `quick`, `browse`, `report`,
  `templates`, `settings`, `welcome`, `update`, `tray`, `exit`.
  Hotkeys: Ctrl+Alt+Shift+S save form, +F quick save, +B solved problems.

## Releasing (how every change reaches users)

1. Bump `<Version>` in `Directory.Build.props` (semver: fixes 3.2.x, features 3.x.0).
2. Add `## <version> - <date>` at the top of `CHANGELOG.md`: written for users, it becomes the release
   notes and the "What's new" text of the in-app update window.
3. Commit, then run `tools\release.ps1` on the PC: it checks the changelog, pushes `main`, creates and
   pushes tag `v<version>`. **GitHub Actions** (`.github/workflows/release.yml`) then runs the tests,
   builds self-contained win-x64, packs with Velopack (Setup.exe, full + delta packages, portable zip),
   publishes the GitHub release, adds `SHA256SUMS.txt` and a build-provenance attestation (~3 minutes).
4. Installed apps find it within 12 hours (or Settings > Check for updates) and ask before updating.
- `tools\release.ps1 -NoUpload` = local build only; `-Local` = build and publish from the PC.
- `ci.yml` builds and tests every push / PR.
- winget: after a release, update `tools/winget/manifests/...` (new version folder, URL, SHA256 of the
  Setup.exe from `SHA256SUMS.txt`) and submit with `wingetcreate` (see `tools/winget/README.md`).

## Rules of the codebase

- All logic in `src/CPSaver.Core` (no UI, tested); `src/CPSaver.App` only shows things and calls Core.
- Add tests in `tests/CPSaver.Tests` for every Core change (`ExtraTests.cs` for new features).
- Settings live in `%APPDATA%\CPSolutionSaver\config.json`; unknown keys are preserved; add new keys to
  `AppConfig` (load, save and the known-keys list).
- Dates: use `SolveDate` (writes `yyyy-MM-dd HH:mm`, reads old date-only values as midnight). Never
  compare raw date strings.
- Text files: `TextFile` (UTF-8 without BOM, keeps the file's line endings).

## Gotchas learned the hard way

- **WPF-UI pages**: set `ScrollViewer.CanContentScroll="False"` on every page, or WPF-UI wraps it in its
  own scroll viewer and the page gets infinite height.
- **WPF-UI windows have a tall minimum height** from their style: a small fixed-size window must set
  `MinHeight = 0` and a `MaxHeight` (see `Windows/ProgressWindow.cs`).
- **DataGrid sorting**: the grid resets the column's `SortDirection` when we apply our own sort, so the
  next direction is computed from the remembered sort (`Core/BrowserSort.Next`), not from the arrow.
  Sort keys must be real values (`SolutionRow.DateSort` is a number of minutes), not joined strings.
- Windows opened from the tray / hotkeys have no owner: `DialogWindow` makes them topmost briefly so
  they do not open behind other apps. A dialog shown with `Show()` (not `ShowDialog()`) must not set
  `DialogResult`.
- Velopack: pack with `--runtime win-x64`; the app's own update check uses `GithubSource(RepoUrl)`.
  The uninstall hook cannot show UI, so the in-app Uninstall window asks first, then runs Windows'
  uninstall command.
- `Windows SmartScreen` warns on the installer because it is not code-signed yet (see open items).
  Updates downloaded by the app do not trigger it.
- The owner's PC sometimes loses the connection to github.com for ~20 s; a failed `git push` in
  `release.ps1` is safe to retry (the tag is only created after the push succeeds).

## Open items (as of 2026-12-03)

- **winget**: PR https://github.com/microsoft/winget-pkgs/pull/494375 (version 3.0.2) passed all automated
  validation (Azure-Pipeline-Passed); waiting for a moderator (assigned: stephengillie) because of the
  Policy-Test-2.9 label. When merged: add `winget install MostafaSamyFayez.CPSolutionSaver` to the
  README and send a winget update for the newest version.
- **Code signing (SignPath Foundation)**: the repo meets their conditions (CODE_SIGNING.md, PRIVACY.md,
  GitHub Actions builds). The owner applies at https://signpath.org/apply; when accepted, add their
  signing step to `release.yml` and the attribution line to README / release notes.
- **Microsoft Store (MSIX)**: the only way to remove the SmartScreen warning immediately. Needs the
  owner's free Partner Center account and the product identity (Package Name, Publisher CN, Publisher
  display name). Then: a Store build without the Velopack updater/uninstaller, MSIX packed in the
  release workflow.
- **Launch posts** (Codeforces blog, Reddit, LinkedIn, Egyptian CP groups in English + Arabic) were
  drafted for the owner to publish; nothing posted by Claude.
- Version 2 (PowerShell) is still installed on the owner's PC; the app offers to remove it, he chose
  to keep it for now (`KeepLegacyVersion`).
