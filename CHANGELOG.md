## [0.1.4] - 2026-06-06

### Fixed
- Delayed the Milestone 001 startup log until Quantum Console has finished processor startup.
- Added a small pending-message queue in GeurtsQuantumConsoleLogSink so early diagnostics are not lost during Quantum Console initialization.
- Preferred Quantum Console LogToConsole over async output when available for visible first-slice logs.
## [0.1.3] - 2026-06-05

### Added
- Added Milestone 001 Phase 3 logging spine.
- Added GeurtsLogEntry, GeurtsLogFormatter, GeurtsQuantumConsoleLogSink, GeurtsLogger, and GeurtsDiagnosticsManager.
- Added startup routing for [Diagnostics][Info] GeurtsDiagnostics initialised. through the Geurts logging facade.
## [0.1.2] - 2026-06-06

- Fixed Odin Inspector parent group errors in GeurtsDiagnosticsSettings by using flat Milestone 001 Odin groups.
- Updated the installer workflow to run from Project/Updates/<UpdateFolderName> and target Packages/com.geurts.gameforge.diagnostics.
- Preserved runtime-only separation with no UnityEditor references in runtime scripts.

# Changelog

## [0.3.0] - 2026-09-22

### Added
- Rebased the package on Geurts Game Forge God lifecycle and optional capability contracts.
- Added a thread-safe Unity log capture service, project logging facade, Player/Developer classification, multi-topic OR filtering, independent severity overrides, consecutive repeat grouping and per-application temporary JSONL history.
- Added persisted topic colour and display preferences, history load-limit controls, command hooks, health/inspection/session/network extension contracts and a `DisplayPause` command that continues recording.

### Changed
- Targets Unity 6000.3 and declares the God 0.4.2 dependency.
- Removed the old reflection-based Quantum Console sink from the active service path. Quantum Console continues to receive Unity logs through its supported built-in interception.

### Known integration boundary
- This release deliberately does not alter vendor Quantum Console prefabs or sources. A project-specific Quantum Console panel renderer must consume `IDiagnosticsService`; the API exposes the full filtered history state without creating a parallel console.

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



