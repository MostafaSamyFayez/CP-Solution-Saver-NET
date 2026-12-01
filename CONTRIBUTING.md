# Contributing

Thanks for helping! Bug reports, ideas and pull requests are all welcome.

## Reporting a bug or asking for a feature

Open an [issue](https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/issues/new/choose) and pick
the template. For bugs, the app's log helps a lot: `%APPDATA%\CPSolutionSaver\errors.log`.

## Building

You need Windows 10/11 and Git. Then:

```
git clone https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET
cd CP-Solution-Saver-NET
powershell -ExecutionPolicy Bypass -File tools\build.ps1 -Run
```

`build.ps1` installs a private .NET 10 SDK if you do not have one, builds, runs the tests and (with
`-Run`) starts the app. To try it without touching your real settings, set a demo data folder first:
`set CPSAVER_DATA_DIR=%TEMP%\cp-demo`.

Visual Studio 2026, VS Code (C# Dev Kit) or Rider can open `CPSaver.sln`.

## Where things are

- `src/CPSaver.Core`: all the logic (headers, saving, indexes, git, lookups). No UI; tested on any OS.
- `src/CPSaver.App`: the WPF app (pages, windows, tray, updates).
- `tests/CPSaver.Tests`: a small test runner (`dotnet run --project tests/CPSaver.Tests`).
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) explains how it fits together.

## Pull requests

- Keep each pull request about one thing, and add or update tests in `tests/CPSaver.Tests` for Core changes.
- The files the app writes (headers, README section, indexes) must stay compatible with existing
  repos: the parity tests check this.
- GitHub Actions builds and tests every pull request.

## Releases (maintainer)

Bump `<Version>` in `Directory.Build.props`, add a `## <version>` section to `CHANGELOG.md`, commit,
then run `tools\release.ps1`. It pushes a tag and GitHub Actions builds and publishes the release.
