# Changelog

## 3.0.0 - in development

Rewrite of CP Solution Saver 2.8 in C# / .NET 10 with WPF.

### Step 1 (2026-12-01)
- New solution: `CPSaver.Core` (all logic), `CPSaver.App` (WPF window shell with side menu, tray icon,
  global hotkeys, single instance, light/dark theme), `CPSaver.Tests`.
- Core ported from 2.8: settings (same config.json), header parsing and writing, platforms and problem
  identity, levels, online lookups, file paths, scanning and numbering, README + indexes, git, saving,
  stars, templates, practice-file backups and loading, quick save, GitHub helpers, report data.
- Tests: the 2.x behaviour tests ported, plus parity tests that compare headers, saved files, README and
  indexes with outputs recorded from the PowerShell version.
- Fixed: starring a Python solution kept the file's `"""` header (2.x wrote a `/* */` header).
