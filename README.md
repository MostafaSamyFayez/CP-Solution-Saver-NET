# CP Solution Saver

[![Download for Windows](https://img.shields.io/badge/Download-Setup.exe%20for%20Windows-0078D4?style=for-the-badge&logo=windows)](https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/releases/latest/download/CPSolutionSaver-win-Setup.exe)
&nbsp; [All releases](https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/releases)

[![Latest release](https://img.shields.io/github/v/release/MostafaSamyFayez/CP-Solution-Saver-NET)](https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/MostafaSamyFayez/CP-Solution-Saver-NET/total)](https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/releases)
[![Build and test](https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/actions/workflows/ci.yml/badge.svg)](https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)

Save every accepted competitive-programming solution to your Git / GitHub solutions repo with **one
keystroke**. The problem's name, link, difficulty and topics go into a clean header, the file goes to
`Platform/Id_Name.ext`, your README progress and indexes are updated, and it is committed and pushed.

![The save form](docs/screenshot-save.png)


## Install

1. **[Download CPSolutionSaver-win-Setup.exe](https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/releases/latest/download/CPSolutionSaver-win-Setup.exe)** and run it.
   It installs in a few seconds for your Windows user: no admin rights, nothing else to install.
2. Windows may say *"Windows protected your PC"*: the app is new and not code-signed yet, so Windows
   does not know it. Click **More info > Run anyway**. (Want to check the file first? See
   [Is it safe?](#is-it-safe))
3. The app opens with a short tour and the setup: choose your practice file (main.cpp, main.py ...)
   and your solutions folder. Done: it lives in the tray next to the clock and starts with Windows.

You need [Git for Windows](https://git-scm.com/download/win) (to save into a git repo). GitHub is
optional: an empty folder becomes a local repo, and you can connect GitHub later (Settings).

**Updating:** automatic. The app checks for a new version twice a day and asks before updating (only
the changed parts are downloaded). Check any time: Settings > *Check for updates*, or the tray menu.

**Uninstalling:** Settings > *Uninstall...* (asks whether to keep your settings), or Windows
Settings > Apps > Installed apps > CP Solution Saver > Uninstall. Your solutions repo is never touched.

**Coming from version 2 (PowerShell)?** Install this one: it uses your existing settings, templates
and solutions, and offers to remove version 2 (they share the hotkeys).

## How it works

Write your solution in your practice file with a small header at the top:

```cpp
/*
 * Problem Name: Watermelon
 * Problem Link: https://codeforces.com/problemset/problem/4/A
 */
```

Only the **link** is required: it identifies the problem, so the same problem is never saved twice.
The name, difficulty and topics are looked up online for **Codeforces, LeetCode, AtCoder and CSES**.
Python files use a `"""` docstring header; `//` or `#` comment headers work too.

| Hotkey | |
|---|---|
| **Ctrl + Alt + Shift + S** | Save solution: the form with everything read from your file; check it, press Save (Ctrl+S) |
| **Ctrl + Alt + Shift + F** | Quick save: saves the practice file you edited last, no window |
| **Ctrl + Alt + Shift + B** | Solved problems |

Saved as `Codeforces/4A_Watermelon.cpp` with a tidy header (name, link, platform, id, difficulty,
level, topics, date, notes). Saving the same problem again updates that file (keeping the first
date and the star); another language goes next to it. After saving, the practice file is reset to
your template.

### Solved problems

Search, filter (platform, topic, level, language, starred), sort by any column, star problems,
double-click to read the code with syntax colouring, and load a solution back into your practice
file to review it (your current file is backed up first).

![Solved problems](docs/screenshot-solved.png)


### Analytics

Totals, streaks, a 12-month activity calendar, problems over time, and breakdowns by level, rating,
platform, topic and language, all read from your saved solutions (so everything you solved before
counts too).

![Analytics](docs/screenshot-analytics.png)


### More

- **Levels** Easy / Medium / Hard: LeetCode's words, your own choice, or the rating (cut-offs in Settings).
- **Stars** and **numbering** (#1 = the first problem you solved).
- **Templates** per language (C++, C, Python ...), with a coloured editor ([screenshot](docs/screenshot-templates.png)).
- Your solutions repo gets a **README progress section** and indexes **by platform, topic and difficulty**.
- **GitHub from the app**: create a repo, connect an existing one, or clone yours on a new PC.
- C++, C, Python, Java, C#, JavaScript, Kotlin, Go, Rust. Light and dark theme.

## Is it safe?

- **Open source** (MIT): everything the app does is in this repository.
- **Built by GitHub, not on a personal PC**: every release is built by
  [GitHub Actions](.github/workflows/release.yml) from the tagged source, with SHA-256 checksums
  (`SHA256SUMS.txt` in each release) and a build-provenance attestation you can verify:
  `gh attestation verify CPSolutionSaver-win-Setup.exe --repo MostafaSamyFayez/CP-Solution-Saver-NET`
- **No telemetry, no account**: it only talks to the problem sites (to look up names and difficulty)
  and to GitHub (updates, your own repo). Details: [PRIVACY.md](PRIVACY.md).
- **No admin rights**: it installs for your user only.
- Security problems: [SECURITY.md](SECURITY.md). [Code signing policy](CODE_SIGNING.md).

## For developers

C# / .NET 10, WPF with [WPF-UI](https://github.com/lepoco/wpfui) (Fluent design),
[AvalonEdit](https://github.com/icsharpcode/AvalonEdit) and [Velopack](https://velopack.io)
(installer and updates). All logic is in `src/CPSaver.Core` (tested on any OS); the app is `src/CPSaver.App`.

- Build and test: `powershell -ExecutionPolicy Bypass -File tools\build.ps1` (`-Run` starts the app).
  It installs a private .NET 10 SDK if you do not have one.
- Release: bump the version, add a CHANGELOG section, run `tools\release.ps1`: it pushes a tag and
  GitHub Actions tests, builds Setup.exe and publishes the release. See [CONTRIBUTING.md](CONTRIBUTING.md).
- Open `CPSaver.sln` in Visual Studio 2026, VS Code (C# Dev Kit) or Rider.
- Architecture, files and how saving works: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
- Project history, decisions and open items: [docs/PROJECT_HISTORY.md](docs/PROJECT_HISTORY.md); working notes for contributors and AI assistants: [CLAUDE.md](CLAUDE.md).

Version 3 is a rewrite of [CP Solution Saver 2](https://github.com/MostafaSamyFayez/CP-Solution-Saver)
(PowerShell) and reads and writes exactly the same files.

## License

MIT - see [LICENSE](LICENSE).
