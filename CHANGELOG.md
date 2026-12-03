# Changelog

## 3.2.1 - 2026-12-03

- **Saves that did not reach GitHub are pushed next time**: if a push failed (for example the internet
  dropped for a moment), the solution was committed on your PC but saving the same problem again only
  said "nothing new to commit" and never pushed it. Now every save (quick save or the window) first
  sends any earlier saves that are still waiting, even when there is nothing new, and tells you so.
- **A short connection drop no longer fails the save**: pulling and pushing are tried again after a few
  seconds. If GitHub still cannot be reached, the solution is saved and committed on your PC, and it goes
  up with your next save. Wrong sign-in or a missing repo is reported at once (no waiting).
- If GitHub has commits your PC does not have yet (pushed from another PC), the push pulls them first
  instead of failing.
- Solved problems > Rebuild index also pushes saves that are still waiting.

## 3.2.0 - 2026-12-02

- **Quick save shows its progress**: pressing Ctrl+Alt+Shift+F (or Quick save in the tray menu) opens a
  small "Saving main.cpp..." window with a moving bar and the current step (looking up the problem,
  updating the README, committing, pushing). When the save is done it closes and the usual result
  message appears, as before. With "Windows notification" chosen in Settings there are still no windows.
- Pressing the shortcut again while a quick save is running no longer starts a second save.

## 3.1.0 - 2026-12-02

- **Date solved now includes the time**: new saves write `Date Solved: 2026-12-02 14:33`. Solutions
  saved before keep their date (they count as the start of that day); saving the same problem again
  still keeps the first date and time.
- **Solved problems: the Solved column sorts correctly** by date and time, newest or oldest first,
  including a mix of older date-only solutions and new ones. Clicking a column header a second time
  now reliably flips between newest/oldest (or A-Z/Z-A); before, some columns stayed in one direction.
- Numbering (#1 = first solved), the README / index lists and the analytics follow the time inside a day.

## 3.0.2 - 2026-12-01

- Windows opened from the tray, a hotkey or the update check (update available, quick-save result ...)
  now come to the front instead of opening behind other apps.
- The update window shows the release notes as whole sentences.
- winget manifest (`winget install MostafaSamyFayez.CPSolutionSaver` once it is accepted).

## 3.0.1 - 2026-12-01

- Releases are now built by GitHub Actions from the public source, with SHA-256 checksums and a
  build-provenance attestation for every download (see "Is it safe?" in the README).
- The save button says "Save" (not "Save and push") when Push to GitHub is off.
- New: PRIVACY.md (what the app sends where: no telemetry), SECURITY.md, CONTRIBUTING.md, issue templates.
- README screenshots; a demo generator for trying the app without your real data
  (`dotnet run --project tests/CPSaver.Tests -- demo <folder>`).

## 3.0.0 - 2026-12-01

CP Solution Saver rewritten in C# / .NET 10 with WPF: a modern Windows 11 look, one Setup.exe,
automatic updates, and the same files as version 2 (your settings, templates and solutions repo carry over).

### Install, update, uninstall
- **Setup.exe** installs for your user in seconds (no admin rights, nothing else needed), adds Start
  Menu and desktop shortcuts, and starts with Windows (in the tray).
- **Automatic updates**: checks GitHub twice a day and asks (Update now / Later / Skip this version);
  only the changed parts are downloaded. Settings > Check for updates any time.
- **Uninstall** from Settings (choose to keep or delete your settings) or Windows Settings > Apps.
- Offers to remove version 2 (PowerShell) if it is still installed.

### App
- Fluent window with a side menu: Save solution, Solved problems, Analytics, Templates, Settings.
  Light / dark theme (or follow Windows).
- **Save**: the header of the practice file you edited last, looked up online (Codeforces, LeetCode,
  AtCoder, CSES), where it will be saved, "solved before" (update, or keep both), topic picker,
  level, star; Ctrl+S.
- **Quick save** (Ctrl+Alt+Shift+F) with a message or a Windows notification.
- **Solved problems**: search, filters, sorting (remembered), stars, coloured preview, code viewer
  (line numbers, dark, zoom, copy), load back into the practice file, open on GitHub, rebuild index.
- **Analytics** inside the app: totals, streaks, 12-month calendar, progress over time, by level,
  platform, rating, topic and language, starred problems.
- **Templates**: coloured editor, new / duplicate / rename / delete, the one used after saving.
- **Settings**: practice files, solutions folder, create / connect / clone GitHub repos, saving
  options, level cut-offs, theme, start with Windows, updates, git name and email.
- First start: a short tour and the setup (practice file, solutions folder, git name). Tray menu >
  How to use shows the tour again.

### Under the hood
- `CPSaver.Core` (all logic, tested on any OS) ported from 2.8, with parity tests that compare
  headers, saved files, README and indexes with outputs recorded from the PowerShell version.
- Fixed: starring a Python solution keeps its `"""` header (2.x wrote `/* */`).
