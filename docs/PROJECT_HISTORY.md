# Project history and decisions

A summary of how CP Solution Saver 3 was built (with Claude, in one long working chat from
November to December 2026), what was decided and why, and what is still open. For the code layout
see [ARCHITECTURE.md](ARCHITECTURE.md); for working rules see [../CLAUDE.md](../CLAUDE.md).

## Why version 3 exists

Version 2.x (repo `MostafaSamyFayez/CP-Solution-Saver`, last 2.8.0) was a PowerShell app with a
WinForms GUI, installed by a script into `%LOCALAPPDATA%\Programs\CPSolutionSaver`. It had all the
features (save, quick save, solved problems browser, levels, stars, numbering, sorting, an HTML
analytics report, templates, settings, first-run tour, updates), but the owner wanted:

1. a **better-looking GUI**, and
2. something **easy to install on any PC** (and to uninstall and update).

Options considered: Python, C++, HTML/Node (Electron), .NET. **Chosen: C# / .NET 10 + WPF**, because:
native Windows look (Windows 11 Fluent via WPF-UI), one self-contained installer with automatic delta
updates (Velopack), the owner studies .NET, and the 2.x logic ports cleanly to C#. The new repo is
`CP-Solution-Saver-NET`, cloned on the owner's PC at `C:\Users\Lenovo\Desktop\CP-Solution-Saver-NET`.

Requirement kept from day one: **the same files as 2.x** (data folder `%APPDATA%\CPSolutionSaver`,
config.json keys, solution headers, file names, README progress section, `Index/*.md`), so users
switch without migrating anything. Parity tests compare 3.x output with outputs recorded from the
PowerShell code.

## Timeline

| Date | Version | What happened |
|---|---|---|
| Nov 2026 | - | Step 1: solution layout, Core ported from 2.8 (headers, platforms, saving, indexes, git, lookups), parity fixtures, WPF shell |
| Nov 2026 | - | Steps 2-4: save form, settings, templates, solved problems + code viewer, analytics (charts drawn in WPF), setup tour, tray, hotkeys, updates, uninstall, release script |
| Nov 30-Dec 1 | - | Tested on the owner's PC with demo data; fixed layout issues (title overlap, window size, calendar labels), version-2 prompt repeating (`KeepLegacyVersion`), CRLF comment colouring |
| 2026-12-01 | **3.0.0** | First release (built on the PC). Owner installed it: works; asked why Windows SmartScreen warns -> explained code signing / reputation |
| 2026-12-01 | **3.0.1** | Trust work: releases built by GitHub Actions with checksums + build provenance, CI, PRIVACY / SECURITY / CONTRIBUTING / CODE_SIGNING, issue templates, README badges + screenshots + "Is it safe?", demo generator, repo topics. Verified the **automatic update 3.0.0 -> 3.0.1** on the owner's installed copy |
| 2026-12-01 | **3.0.2** | Dialogs opened from tray/hotkeys come to the front; update notes unwrapped; winget manifest |
| 2026-12-01 | - | winget PR #494375 opened by the owner (wingetcreate); CLA signed; all validation passed; waiting for moderator |
| 2026-12-02 | **3.1.0** | "Date Solved" includes the time (`yyyy-MM-dd HH:mm`); Solved column sorts by real date+time; fixed header clicks that never flipped to ascending |
| 2026-12-02 | **3.2.0** | Quick save shows a progress window (moving bar + current step) until the result message |

## Decisions worth knowing

- **Velopack** for install/update: per-user install to `%LOCALAPPDATA%\CPSolutionSaver`, no admin,
  delta updates (~0.2 MB), `GithubSource` for update checks, Setup.exe name
  `CPSolutionSaver-win-Setup.exe` (stable URL via `releases/latest/download/`). Updates ask first
  (Update now / Later / Skip this version); checked every 12 h when Settings > automatic updates is on.
- **Start with Windows** (HKCU Run, `--tray`) is turned on by the installer and removed on uninstall.
- **Uninstall** from Settings asks whether to keep the settings folder; it never touches the solutions repo.
- **Releases are built by GitHub Actions, not on the PC** (trust: provenance attestation, checksums).
  The PC only tags and pushes (`tools/release.ps1`).
- **Version 2 coexistence**: same hotkeys, so the app offers to remove 2.x; "Keep it" is remembered.
- **Dates with time** (3.1.0): new saves only. Old date-only files are not rewritten; they sort as
  midnight. Files with no date in the header use the file's date, without a time (a guess).
- **Quick save progress** (3.2.0) only when the result is shown as a message; with "Windows
  notification" chosen there are still no windows.
- **SmartScreen**: the warning comes from the unsigned installer. Options (researched 2026-12-01):
  Microsoft Store (removes it immediately, free account), SignPath Foundation (free signing for OSS,
  warning fades with reputation), paid certificate (not worth it; EV no longer skips the warning),
  Azure Artifact Signing (not available to individuals in Egypt). Plan: Store + keep GitHub Setup.exe,
  and SignPath.

## How the work was done (useful for future sessions)

- Claude worked in a Linux cloud workspace (Core + tests build there; the WPF app needs Windows), and
  on the owner's PC through the Claude desktop app: files moved as git bundles into a helper folder,
  scripts run by double-click in File Explorer, screenshots to check the UI. Builds and releases ran
  on the PC with `tools\build.ps1` / `tools\release.ps1`.
- UI checks used the demo data (`tests/CPSaver.Tests -- demo`), never the owner's real repo.
  Screenshots for the README were captured from the demo with PrintWindow (docs/*.png).
- Launch material (to-do list, SignPath answers, Store steps, Codeforces / Reddit / LinkedIn posts,
  an English + Arabic message for CP groups) was written in a private Claude doc for the owner,
  "CP Solution Saver: launch kit".

## The owner's PC (for reference)

- Repo clone: `C:\Users\Lenovo\Desktop\CP-Solution-Saver-NET`
- Practice code folder: `C:\Users\Lenovo\Desktop\Full Stack Dot Net Study\Problem Solving 2026\Problem_Solving_Practice_Code_2026`
- Installed app: `%LOCALAPPDATA%\CPSolutionSaver\current\CPSolutionSaver.exe`; data `%APPDATA%\CPSolutionSaver`
- .NET SDK: private copy at `%LOCALAPPDATA%\Microsoft\dotnet` (installed by `tools\build.ps1`)
- Git with Git Credential Manager (GitHub sign-in stored); GitHub CLI not required.

## Open items

See "Open items" in [../CLAUDE.md](../CLAUDE.md): winget moderator review, SignPath application,
Microsoft Store build, launch posts.

## Ideas mentioned but not built

- Fill in times for old date-only solutions from their git commit time.
- More judges (Kattis, HackerRank, SPOJ lookups), suggested as a question in the launch posts.
- Store build (MSIX) once the Partner Center identity exists.
