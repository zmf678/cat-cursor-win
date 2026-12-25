# Code Signing Policy

This project intends to use free code signing provided by [SignPath.io](https://signpath.io/), with certificates issued by the [SignPath Foundation](https://signpath.org/).

## Team Roles

- **Committers & Reviewers**: Repository maintainers with write access and GitHub MFA enabled.
- **Approvers**: Project owners authorized to approve release signing requests on SignPath.

## Signing Scope & Build Provenance

- Only official release binaries built from tagged commits on the default branch via GitHub Actions on GitHub-hosted `windows-latest` runners are submitted for release signing.
- Source code is compiled directly from `src/` using the standard Windows `.NET Framework 4.x` C# compiler (`csc.exe`) with zero third-party binary dependencies.
- All release packages publish SHA-256 checksums (`SHA256.txt`) alongside downloadable artifacts.

## Privacy Policy

- **No Data Collection**: Cat Cursor Win runs 100% locally on your Windows desktop. It makes **zero network connections**, contains **no telemetry or analytics**, and does not collect, store, or transmit any personal information or input logs.
- **Input Usage**: Mouse cursor position, button clicks, wheel scroll events, and volume key states are read solely in memory to drive real-time cat animations and are never logged, stored, or sent anywhere.
- **Local Preferences**: Only visual preferences (cat coat, follow mode, scale, sound toggle) are saved locally in `%APPDATA%\CatCursorWin\settings.ini`.
