# CP Solution Saver (.NET)

Save an accepted competitive-programming solution to your Git/GitHub solutions repo with one
keystroke: the problem's name, link, difficulty and topics go into a clean header, the file is put in
`Platform/Id_Name.ext`, your README progress and indexes are updated, and it is committed and pushed.

This is version 3: a rewrite of [CP Solution Saver](https://github.com/MostafaSamyFayez/CP-Solution-Saver)
(PowerShell, 2.x) in **C# / .NET 10 with WPF**, for a modern Windows 11 look and a one-file installer
with automatic updates. It reads and writes exactly the same files as version 2, so your existing
solutions repo, settings and templates keep working.

> **Status: in development.** The core (headers, saving, git, README/indexes, templates, quick save,
> report data) is ported and tested. The windows are being built step by step; until the first
> release, use [version 2](https://github.com/MostafaSamyFayez/CP-Solution-Saver/releases/latest).

## Roadmap

| Step | What | Status |
|---|---|---|
| 1 | Repo, project structure, core logic ported from 2.x, tests (incl. identical output to 2.x) | done |
| 2 | Save window, tray icon, hotkeys, quick save, templates, settings, first-run setup | in progress |
| 3 | Solved problems: search, filters, sorting, stars, code viewer with syntax colouring | |
| 4 | Analytics page with charts inside the app | |
| 5 | Setup.exe + automatic updates (Velopack), welcome tour, first release | |

## Features (from version 2, all coming to this version)

- **Save** (Ctrl+Alt+Shift+S): a form with the header's data; name, difficulty and topics looked up
  online for Codeforces, LeetCode, AtCoder and CSES.
- **Quick save** (Ctrl+Alt+Shift+F): saves the practice file you edited last, no questions.
- **Solved problems** (Ctrl+Alt+Shift+B): search, filter (platform, topic, level, language, starred),
  sort, star, view the code with syntax colouring, load a solution back into your practice file.
- **Levels** Easy / Medium / Hard (from LeetCode words or rating cut-offs), **stars**, **numbering**
  in solve order.
- **Analytics**: totals, streaks, calendar, progress over time, by level / rating / platform / topic / language.
- **Templates** per language (C++, C, Python, ...), reset the practice file after saving.
- Works **without GitHub** (local git repo), connect GitHub later; an empty folder becomes a repo.
- C++, C, Python, Java, C#, JavaScript, Kotlin, Go, Rust.

## For developers

- Requirements: Windows 10/11, [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), git.
  `tools\build.ps1` installs a private .NET 10 SDK if you do not have one.
- Build and test: `powershell -ExecutionPolicy Bypass -File tools\build.ps1` (add `-Run` to start the app).
- Open `CPSaver.sln` in Visual Studio 2026 (or VS Code with C# Dev Kit, or Rider).
- How it is built: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## License

MIT - see [LICENSE](LICENSE).
