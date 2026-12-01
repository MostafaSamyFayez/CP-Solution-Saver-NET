# Code signing policy

Windows release files (the installer `CPSolutionSaver-win-Setup.exe`, the portable zip and the update
packages) are built by GitHub Actions from the tagged source in this public repository
([release workflow](.github/workflows/release.yml)).

**Signing status:** applying to the [SignPath Foundation](https://signpath.org) open-source program.
Once accepted: *Free code signing provided by [SignPath.io](https://signpath.io), certificate by
[SignPath Foundation](https://signpath.org).* Until then the files are not signed; every release has
SHA-256 checksums and a build-provenance attestation (see [SECURITY.md](SECURITY.md)).

## Team and roles

| Role | Who |
|---|---|
| Authors (change the source code) | [Mostafa Sami Fayez](https://github.com/MostafaSamyFayez) |
| Reviewers (review every change from others, such as pull requests) | [Mostafa Sami Fayez](https://github.com/MostafaSamyFayez) |
| Approvers (approve each signing request) | [Mostafa Sami Fayez](https://github.com/MostafaSamyFayez) |

All team members use multi-factor authentication on GitHub (and SignPath).

## What is signed

Only files built from this repository: `CPSolutionSaver.exe`, `CPSaver.Core.dll` and the Velopack
installer / updater produced for this app. Third-party libraries (.NET runtime, WPF-UI, AvalonEdit,
Velopack) are shipped as their authors published them and are not signed with this project's certificate.

## Privacy

This program will not transfer any information to other networked systems unless specifically requested
by the user or the person installing or operating it: it looks up a problem on its judge's site when you
save it, checks GitHub for updates (can be turned off), and pushes to the Git repository you chose.
Details: [PRIVACY.md](PRIVACY.md).
