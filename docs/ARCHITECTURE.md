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

### Saving, step by step (`Saver.Save`)

1. Checks: link and name present, git installed; an empty folder becomes a repo; git knows your name/email.
2. Pull (`--rebase --autostash`) when push is on and the branch has an upstream.
3. Same problem (same `ProblemKey`) in the same language saved before -> update that file (keep its
   first date, star, hand-chosen level and link spelling), or `_v2` with "keep both".
4. Write the file; update README + indexes; `git add`; nothing staged -> "no changes".
5. Commit `Add|Update <Platform> <Id> - <Name>` (+ difficulty, topics, link in the body); push
   (or "not connected to GitHub; kept locally").

## App (src/CPSaver.App)

| File | What |
|---|---|
| `App.xaml(.cs)` | startup: single instance, config, theme, tray, hotkeys; `Run(command)` |
| `MainWindow.xaml(.cs)` | Fluent window (WPF-UI) with a side menu; `ShowPage(name)` |
| `Pages/*` | Save, Solved problems, Analytics, Templates, Settings |
| `ResultWindow.cs` | the message after a quick save / an error |
| `Services/SingleInstance.cs` | named mutex + pipe: a second start passes its command and exits |
| `Services/Hotkeys.cs` | `RegisterHotKey` on a message-only window |
| `Services/TrayIcon.cs` | tray icon and menu (WinForms `NotifyIcon`) |
| `Services/AutoStart.cs` | start with Windows (HKCU Run, `--tray`) |

Commands (tray, hotkeys, later starts with `--<command>`): `open`, `quick`, `browse`, `report`,
`templates`, `settings`, `welcome`, `update`, `tray`, `exit`.
Hotkeys: Ctrl+Alt+Shift+S (save), +F (quick save), +B (solved problems).

UI library: [WPF-UI](https://github.com/lepoco/wpfui) (Fluent design, light/dark, Mica).

## Tests

`dotnet run --project tests/CPSaver.Tests` (or `tools\build.ps1`). Add `-- online` for the online
lookups. Sections: parity with 2.x, header parsing, platforms, saving into a temporary repo with a
local bare "remote", same problem again, quick save, load back + backups, languages / link identity /
dates / templates / settings, local-only repo, first-time setup, levels / stars / numbers / report.

Writing a test: add a `Check("what it proves", condition)` in a section of `CoreTests.cs`.
