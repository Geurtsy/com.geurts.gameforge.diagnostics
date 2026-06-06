## [0.1.2] - 2026-06-06

- Fixed Odin Inspector parent group errors in GeurtsDiagnosticsSettings by using flat Milestone 001 Odin groups.
- Updated the installer workflow to run from Project/Updates/<UpdateFolderName> and target Packages/com.geurts.gameforge.diagnostics.
- Preserved runtime-only separation with no UnityEditor references in runtime scripts.

# Changelog

All notable changes to this package should be documented in this file.

## [0.1.1] - 2026-05-29

### Changed

- Updated the package display name to `Geurts Game Forge Diagnostics`.
- Added the project rule that every ChatGPT-generated package update must increment the package version.
- Standardised the ChatGPT update workflow so each update zip contains a single update folder and the `.bat` updater sits directly inside that folder.

### Notes

- No runtime scripts were added in this update.
- No cloud logging, crash reporting, or advanced profiler features were added.

## [0.1.0] - 2026-05-29

### Added

- Created initial Unity Package Manager package skeleton.
- Added `package.json`.
- Added `README.md`.
- Added `CHANGELOG.md`.
- Added Runtime and Editor assembly definition placeholders.
- Added documentation, samples, and tests folders.

