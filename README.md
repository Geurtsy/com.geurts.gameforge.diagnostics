# Geurts Game Forge Diagnostics

**Package Name:** `com.geurts.gameforge.diagnostics`  
**Display Name:** `Geurts Game Forge Diagnostics`  
**Current Version:** `0.3.0`
**Status:** God-integrated runtime diagnostics foundation

`Geurts Game Forge Diagnostics` is the foundational diagnostics brick for Geurts Game Forge Unity projects.

It provides:

- A central `DiagnosticsLog` facade that preserves Unity Console output and safely captures Unity, plug-in and generated logs through Unity's threaded callback.
- Player/Developer classification, multi-topic records, OR topic filtering, severity overrides, repeated-row grouping and current-application temporary history.
- `IDiagnosticsService`, health-check, read-only inspection, network metric and gameplay-session policy contracts for game-owned systems.
- Quantum Console commands `GeurtsGameForge.Diagnostics.DisplayPause` and `GeurtsGameForge.Diagnostics.HistoryLimit`. The latter accepts `-1` for unlimited loaded history and reports the performance consequence.

## Integration

Install God first, then this package. God stays independent: when Diagnostics is absent, `GodLog` falls back to Unity logging. When Diagnostics is running, its optional `IGameForgeLogSink` captures those messages with the `GameForge` topic.

Project scripts should use `DiagnosticsLog.Info`, `Warning` and `Error`, registering their topic names before their first messages. Only messages explicitly marked `DiagnosticsAudience.Player` can appear on the Player tab; Developer may display both. Player defaults show player warnings and errors without a selected topic.

The temporary JSONL history belongs to one application launch, not a scene or gameplay session. It is deleted on clean service shutdown. A loaded-history limit affects rendering only; it never discards the full session history.

## Extension contracts

`IDiagnosticsHealthContributor` supplies on-demand checks; `IDiagnosticsInspectable` supplies read-only values. `IDiagnosticsGameplaySessionPolicy` keeps cheat, save and no-cheats-zone decisions in the owning game. `IDiagnosticsNetworkMetricsProvider` supplies actual ping without introducing a networking framework.

The package does not export diagnostic reports and does not change vendor Quantum Console assets. A Quantum Console UI adapter must render `IDiagnosticsService` in the installed console window rather than duplicating the command system.

## Required Dependencies

Install these in the Unity project before implementing or compiling the runtime slice:

1. Quantum Console.
2. Odin Inspector.

## Development Workflow

This package is intended to be developed as a Unity Package Manager package.

Recommended package folder:

```text
Packages/com.geurts.gameforge.diagnostics/
```

Recommended Git repository name:

```text
com.geurts.gameforge.diagnostics
```

## Versioning Rule

Every ChatGPT-generated package update should increment the package version in `package.json`.

This update sets the version to:

```text
0.1.1
```

## Current Update Notes

This update locks the human-facing display name as:

```text
Geurts Game Forge Diagnostics
```

The technical package name remains:

```text
com.geurts.gameforge.diagnostics
```
