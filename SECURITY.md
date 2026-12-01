# Security

## Supported versions

Only the latest release gets fixes. The installed app updates itself, so please update before reporting.

## Reporting a vulnerability

Please **do not open a public issue** for security problems. Use GitHub's private reporting instead:
[Report a vulnerability](https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/security/advisories/new).

Include what you found, how to reproduce it, and the version (Settings shows it). You will get an
answer within a week.

## How releases are built

- Every release is built by GitHub Actions from the tagged public source
  ([release workflow](.github/workflows/release.yml)), never on a personal PC.
- Each release lists SHA-256 checksums (`SHA256SUMS.txt`) and has a
  [build-provenance attestation](https://github.com/MostafaSamyFayez/CP-Solution-Saver-NET/attestations)
  proving which commit and workflow produced the files. Check a download with the GitHub CLI:

  ```
  gh attestation verify CPSolutionSaver-win-Setup.exe --repo MostafaSamyFayez/CP-Solution-Saver-NET
  ```
- Updates are downloaded from this repository's GitHub releases only, over HTTPS, and checked
  against the checksums in the release feed before they are applied.
