# Privacy

CP Solution Saver runs on your PC and keeps your data there and in your own Git repository.

- **No accounts, no analytics, no telemetry, no ads.** The app never sends anything about you or your
  usage to the author or to anyone else.
- **Your code** goes only where you tell it to: your solutions folder and, if you set one up, your own
  Git remote (for example your GitHub repo). Pushing uses Git and your own Git sign-in.
- **Network requests the app makes**, and why:
  | To | When | What is sent |
  |---|---|---|
  | The problem's site (codeforces.com, leetcode.com, atcoder.jp, cses.fi ...) | "Look up online" / opening the save form | the problem link from your header (to read the name, difficulty and topics) |
  | api.github.com / github.com | checking for updates (twice a day, can be turned off in Settings) | nothing about you: it reads the list of releases |
  | api.github.com | only when you choose "Create a GitHub repo" in Settings | the repo name, using your Git sign-in |
- **Settings** are stored in `%APPDATA%\CPSolutionSaver` (config.json, templates, logs). Uninstall can
  delete them.
- The app does not read files other than your practice files, your solutions folder and its own settings.

The source code is public, so all of this can be checked: see `src/CPSaver.Core/ProblemMetadata.cs`,
`src/CPSaver.Core/GitHub.cs` and `src/CPSaver.App/Services/Updater.cs`.
