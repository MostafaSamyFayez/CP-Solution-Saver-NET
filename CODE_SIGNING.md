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
| Committers and reviewers | [Mostafa Sami Fayez](https://github.com/MostafaSamyFayez) |
| Approvers (approve each signing request) | [Mostafa Sami Fayez](https://github.com/MostafaSamyFayez) |

All team members use multi-factor authentication on GitHub (and SignPath).

## What is signed

Only files built from this repository: `CPSolutionSaver.exe`, `CPSaver.Core.dll` and the Velopack
installer / updater produced for this app. Third-party libraries (.NET runtime, WPF-UI, AvalonEdit,
Velopack) are shipped as their authors published them and are not signed with this project's certificate.

## Privacy

The app sends no telemetry. The network requests it makes are listed in [PRIVACY.md](PRIVACY.md).
