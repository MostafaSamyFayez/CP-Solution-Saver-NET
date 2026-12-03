# Architecture

CP Solution Saver 3 is a C# rewrite of the PowerShell app (2.x). The goal of this document: you can
find any feature in the code in a minute, and change it safely.

## Projects

```
CPSaver.sln
├── src/CPSaver.Core     net10.0 class library - ALL logic, no UI (builds and is tested on any OS)
├── src/CPSaver.App      net10.0-windows WPF app - windows, tray icon, hotkeys (calls Core)
├── tests/CPSaver.Tests  console test runner (no test packages needed) + parity fixtures
└── tools/               build.ps1 (build + test), make-parity-fixtures.ps1
```

Rule: anything that can be tested without a window goes into **Core**. The App only shows things and
calls Core.

## Compatibility with version 2

Version 3 reads and writes exactly what 2.x did:

- **Data folder** `%APPDATA%\CPSolutionSaver` (`config.json`, `templates\`, `backups\`,
  `last-quick-save.log`, `codeforces-problems.tsv`). `CPSAVER_DATA_DIR` overrides it (tests).
- **config.json** has the same keys; keys a version does not know are kept when saving (`AppConfig`).
- **Solution files, headers, file names, README progress section and `Index/*.md`** are identical.
  `tests/CPSaver.Tests/ParityTests.cs` checks this against outputs recorded from the PowerShell code
  (`tools/make-parity-fixtures.ps1` regenerates them from the old repo).

One intended difference: starring a Python solution keeps its `"""` header (2.x wrote `/* */`).
New config keys in 3.0: `Theme`, `StartWithWindows`, `KeepLegacyVersion`.

## Core (src/CPSaver.Core)

| File | What |
|---|---|
| `AppPaths.cs` | data folder and file locations |
| `AppConfig.cs` | settings: load (with migration of old configs) / save, practice files (active = edited last), `Validate()` |
| `TextFile.cs` | UTF-8 without BOM, line-ending detection |
| `Header.cs` | `Header.Parse` (`/* */`, `""" """`, `//` or `#` lines; aliases like Tags -> Topics; multi-line notes) and `Header.Format`; `HeaderFields` = ordered, case-insensitive |
| `Levels.cs` | Easy/Medium/Hard from words or rating cut-offs, sort key, truthy values |
| `Languages.cs` | extension -> language name + header style |
| `Platforms.cs` | platform + id from a link; `ProblemKey` = one identity for different spellings of a link |
| `ProblemMetadata.cs` | `MetadataFetcher`: online lookup (Codeforces API with a daily cache, LeetCode GraphQL, page titles); `MergeTopics` |
| `SolutionInfo.cs` | everything to save one solution: built from the code (+ lookup), `UpdatePath()` -> `Platform/Id_Name.ext`, `ToFileText()` |
| `SolutionRepo.cs` | scans the repo (`GetAll`, cached by file stamp), numbering in solve order, `FindExisting`, `SolvedBefore`, `Stats` |
| `Indexes.cs` | README progress section + `Index/BY_PLATFORM.md`, `BY_TOPIC.md`, `BY_DIFFICULTY.md` |
| `Git.cs` | runs the user's `git.exe` (`Run` never throws), identity, repo kind, init, web URLs |
| `Saver.cs` | `Save` (pull, choose path, write, indexes, commit, push), `SetHeaderField`, `SetStarred`, `RebuildIndexes` |
| `Templates.cs` | built-in templates (embedded from `Templates/`), list, default per language, reset the practice file, add missing header fields |
| `PracticeFiles.cs` | backup, load a saved solution back into a practice file, remove 2.x launchers |
| `QuickSave.cs` | the no-window save and its message |
| `GitHub.cs` | token from Git Credential Manager (never shown), create repo, connect + upload, clone |
| `ReportData.cs` | numbers for the analytics page (one entry per problem, streaks, per day, languages) |
| `BrowserSort.cs` | the solved-list sort after a column-header click (same column flips, from the remembered sort) |
| `SolveDate.cs` | the "Date Solved" value: new saves write `yyyy-MM-dd HH:mm`; date-only values (older files) read as midnight; sort keys and day keys for the list, numbering, indexes and analytics |
| `CodeTokenizer.cs` | colours for the code viewer / editor: comments, strings, numbers, keywords, types, library names, calls, preprocessor; 9 languages |
| `AppInfo.cs` | version, repo URL, update schedule, version-2 detection |

### Saving, step by step (`Saver.Save`)

1. Checks: link and name present, git installed; an empty folder becomes a repo; git knows your name/email.
2. Pull (`--rebase --autostash`) when push is on and the branch has an upstream. A connection problem
   is tried again (`Saver.RetryDelays`, 5 s then 15 s); still offline -> save and commit locally anyway.
3. Same problem (same `ProblemKey`) in the same language saved before -> update that file (keep its
   first date, star, hand-chosen level and link spelling), or `_v2` with "keep both".
4. Write the file; update README + indexes; `git add`; nothing staged -> "no changes" (but still step 6).
5. Commit `Add|Update <Platform> <Id> - <Name>` (+ difficulty, topics, link in the body).
6. Push when `Git.UnpushedCommits` > 0, so commits whose push failed earlier go up with the next save,
   even one with no changes (`SaveResult.PushedEarlier`). `Saver.PushWithRetry` tries again after a
   connection problem and pulls first when GitHub rejects the push; sign-in errors are not retried.
   No remote -> "not connected to GitHub; kept locally".

## App (src/CPSaver.App)

WPF on .NET 10, [WPF-UI](https://github.com/lepoco/wpfui) for the Fluent look, AvalonEdit for code,
Velopack for install / update / uninstall. Code-behind (no MVVM framework): each page reads
`App.Config` and calls Core; long work runs in `Task.Run` so the window stays responsive.

| File | What |
|---|---|
| `Program.cs` | entry point: Velopack hooks first (after install: start with Windows; before uninstall: remove it; first run flag), then WPF |
| `App.xaml(.cs)` | startup: single instance, config, theme, offer to remove version 2, tray, hotkeys, update timer, first-run setup; `Run(command)`, `QuickSaveAsync`, `CheckForUpdatesAsync` |
| `MainWindow.xaml(.cs)` | Fluent window + side menu; `ShowPage(name)`; sized to the screen |
| `Pages/SavePage` | the save form (lookup, preview path, solved before, options, log) -> `Saver.Save` |
| `Pages/SolvedPage` | list (`SolutionRow`), filters, remembered sort (`BrowserSort`), star, preview, load back, rebuild index |
| `Pages/AnalyticsPage` | `ReportData` drawn with `Controls/Charts` |
| `Pages/TemplatesPage` | template list + editor |
| `Pages/SettingsPage` | all settings (saved on change), GitHub create / connect / clone, updates, uninstall |
| `Controls/CodeEditor.cs` | AvalonEdit coloured by `CodeTokenizer` (same colours for every language), light/dark, Ctrl+wheel zoom |
| `Controls/Charts.cs` | tiles, bars, columns, progress line, activity calendar (WPF shapes, tooltips, validated palette) |
| `Windows/DialogWindow.cs` | base of the small windows (title bar, body, buttons) |
| `Windows/SetupWindow.cs` | first-run tour + setup; tour only for "How to use" |
| `Windows/ProgressWindow.cs` | "Saving ..." with a moving bar and the current step while a quick save runs; then the result message |
| `Windows/UpdateWindow.cs` | "version X is available", notes, progress, Skip this version |
| `Windows/UninstallWindow.cs` | keep or delete settings, then uninstall |
| `Windows/CodeViewerWindow.cs`, `GitIdentityWindow.cs`, `TopicPickerWindow.cs`, `InputWindow.cs`, `ResultWindow.cs` | the other windows |
| `Services/Updater.cs` | Velopack: `UpdateManager` + `GithubSource`, check / download / restart, uninstall (Windows' uninstall command), remove version 2 |
| `Services/SingleInstance.cs`, `Hotkeys.cs`, `TrayIcon.cs`, `AutoStart.cs`, `Ui.cs` | one copy (mutex + pipe), RegisterHotKey, tray menu + notifications, HKCU Run, dialogs and links |

Pages set `ScrollViewer.CanContentScroll="False"`: WPF-UI then does not wrap them in its own scroll
viewer, so they get the window's height and scroll themselves.

Commands (tray, hotkeys, later starts with `--<command>`): `open`, `quick`, `browse`, `report`,
`templates`, `settings`, `welcome`, `update`, `tray`, `exit`.
Hotkeys: Ctrl+Alt+Shift+S (save), +F (quick save), +B (solved problems).

## Install, update, uninstall (Velopack)

- `tools/release.ps1` on a PC checks the CHANGELOG, tags `v<version>` and pushes the tag.
  `.github/workflows/release.yml` then runs the same script on a clean Windows runner: tests,
  `dotnet publish` self-contained win-x64, `vpk pack` (Setup.exe, full + delta update packages,
  portable zip, release notes from CHANGELOG), `vpk upload github`; then `SHA256SUMS.txt` and a
  build-provenance attestation. `-NoUpload` builds locally only; `-Local` publishes from the PC.
- `.github/workflows/ci.yml` builds and tests every push and pull request.
- Setup.exe installs to `%LOCALAPPDATA%\CPSolutionSaver` (per user, no admin), with Start Menu and
  desktop shortcuts and an entry in Windows' Installed apps.
- The installed app checks `GithubSource(RepoUrl)` (`AppInfo.UpdateCheckDue`: every 12 hours, when on)
  and shows `UpdateWindow`; `ApplyUpdatesAndRestart` swaps the version and restarts.
- Uninstall: Windows' uninstall command (from the registry), after removing the autostart value and,
  if chosen, the data folder (deleted by a helper after the app exits).
- A build from source (`tools\build.ps1 -Run`) is "not installed": updates and uninstall say so.

## Demo data

`dotnet run --project tests/CPSaver.Tests -- demo <folder>` (`tests/CPSaver.Tests/Demo.cs`) makes a demo
repo with 58 real problems (dates and times over the last ~10 months, a recent streak), a practice
file and a settings folder. Start the app with `CPSAVER_DATA_DIR=<folder>\data` to use it: for
screenshots, UI checks and trying the app without touching real data.

## Tests

`dotnet run --project tests/CPSaver.Tests` (or `tools\build.ps1`). Add `-- online` for the online
lookups. Sections: parity with 2.x, header parsing, platforms, saving into a temporary repo with a
local bare "remote", same problem again, quick save, load back + backups, languages / link identity /
dates / templates / settings, local-only repo, first-time setup, levels / stars / numbers / report,
code colouring, topics / update schedule (`ExtraTests.cs`).

Writing a test: add a `Check("what it proves", condition)` in a section of `CoreTests.cs`.
