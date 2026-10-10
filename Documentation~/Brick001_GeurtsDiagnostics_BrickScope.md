# Brick 001: GeurtsDiagnostics - Scope Document

> Historical planning record, superseded by the 0.3.0 README/setup/command guides and the authoritative manifest-selected Diagnostics Technique. This file does not direct current implementation or startup.

**Project:** Geurts Game Forge  
**Brick:** 001  
**Brick Name:** GeurtsDiagnostics  
**Document Type:** Scope and Architecture Contract  
**Version:** 0.1.0  
**Status:** Draft for implementation  
**Created:** 2026-05-27  
**Primary Purpose:** Define the scope, scripts, folder architecture, setup instructions, and implementation rules for the first reusable Geurts Game Forge Unity brick.

---

## 1. Quick Summary

`GeurtsDiagnostics` is the first foundational Unity brick for Geurts Game Forge.

It provides:

- Centralised runtime logging.
- Required Quantum Console integration.
- Required Odin Inspector editor tooling.
- Developer and Player diagnostic modes.
- Filterable logs by category and severity.
- Runtime command registration and help output.
- Performance monitoring with a small runtime overlay.
- Local log export for bug reporting and debugging.

This brick should be reusable across almost every future Geurts Unity project.

---

## 2. Locked Decisions

| Decision | Value |
|---|---|
| Brick number | `001` |
| Brick name | `GeurtsDiagnostics` |
| Package name | `com.geurts.gameforge.diagnostics` |
| Quantum Console | Required |
| Odin Inspector | Required |
| Performance monitoring | Included in Version 1 |
| Runtime debug output | Routed through Quantum Console |
| Editor tooling | Built with Odin Inspector |
| Default overlay state | Enabled by default |
| Default architecture | Unity Package Manager package |

---

## 3. Source Guideline Dependencies

This brick must comply with the latest valid versions of these Geurts project documents:

```text
Docs/GeurtsTechnicalGuidelines.md
Docs/GeurtsFolderStructureGuidelines.md
Docs/GeurtsAIAgentSetupGuidelines.md
Docs/GeurtsGameDesignDocumentationSetup.md
Docs/GameDesign/GameDesignManifest.md
```

If a listed document does not exist yet, implementation must state the assumption being made before creating or moving files.

---

## 4. Core Purpose

`GeurtsDiagnostics` gives every Geurts Game Forge project a standard diagnostic spine.

The brick should answer these questions during development and testing:

- What happened?
- When did it happen?
- Which system caused it?
- How severe was it?
- Can the player or developer see it?
- What was the current performance state?
- Can the issue be reproduced from exported diagnostic information?

The brick is not just a logger. It is the game's runtime visibility layer.

---

## 5. Version 1 Scope

Version 1 includes the following systems.

| System | Included | Notes |
|---|---:|---|
| Central logging API | Yes | Used by future bricks instead of direct `Debug.Log` calls. |
| Log categories | Yes | Used for filtering and command output. |
| Log severity levels | Yes | Info, Warning, Error. |
| In-memory log buffer | Yes | Stores recent session logs. |
| Quantum Console log sink | Yes | Required output target. |
| Quantum Console commands | Yes | Full-name category-prefixed commands. |
| Developer Mode | Yes | Shows all categories by default. |
| Player Mode | Yes | Shows essential diagnostics by default. |
| Odin settings asset | Yes | Required editor configuration asset. |
| Odin setup tools | Yes | Safe buttons and validation helpers. |
| Performance overlay | Yes | FPS, RAM, network metrics. |
| Local log export | Yes | Writes session logs to local storage. |
| Remote logging | No | Future feature. |
| Crash reporting | No | Future feature. |
| Cloud bug reports | No | Future feature. |

---

## 6. Version 1 Non-Goals

Do not build these in Version 1:

- Cloud logging.
- Remote developer console.
- Crash dump collection.
- Online bug report upload.
- Non-Odin custom inspector fallback.
- Non-Quantum Console fallback console.
- Advanced profiler graphs.
- Full multiplayer diagnostics dashboard.
- Save-game diagnostics.
- AI behaviour visualisation.

These can be added later if the brick proves stable.

---

## 7. Dependency Rules

### 7.1 Quantum Console

Quantum Console is required for:

- Runtime command execution.
- Runtime diagnostic visibility.
- Displaying logs.
- Running performance commands.
- Running diagnostics help commands.

Implementation assumption:

```text
Quantum Console integration will use the installed Quantum Console API directly.
Likely namespace: QFSW.QC
Verify the exact API and assembly names after the asset is installed.
```

No Version 1 fallback console should be created.

### 7.2 Odin Inspector

Odin Inspector is required for:

- Settings asset layout.
- Grouped inspector sections.
- Safe editor buttons.
- Validation helpers.
- Setup tooling.
- Clear developer-facing configuration.

Implementation assumption:

```text
Odin attributes will use Sirenix.OdinInspector.
Odin editor tooling will use Sirenix.OdinInspector.Editor when needed.
Verify concrete assembly names after Odin is installed.
```

No Version 1 fallback inspector should be created.

---

## 8. High-Level Architecture

```text
Game Systems and Future Bricks
        |
        v
GeurtsLogger
        |
        v
GeurtsLogBuffer + GeurtsLogFormatter + Log Filters
        |
        v
GeurtsQuantumConsoleLogSink
        |
        v
Quantum Console
```

Performance monitoring flows separately but shares commands and settings:

```text
GeurtsPerformanceMonitor
        |
        v
GeurtsPerformanceSnapshot
        |
        v
GeurtsPerformanceOverlay
        |
        v
Quantum Console Commands
```

Editor setup flows through Odin:

```text
GeurtsDiagnosticsSettings
        |
        v
Odin Inspector Groups, Buttons, Validation
        |
        v
GeurtsDiagnosticsSetupValidator
```

---

## 9. Folder Architecture

### 9.1 Preferred Package Architecture

Use this structure for the reusable brick package:

```text
Packages/com.geurts.gameforge.diagnostics/
├── package.json
├── README.md
├── CHANGELOG.md
├── Documentation~
│   ├── Brick001_GeurtsDiagnostics_BrickScope.md
│   ├── GeurtsDiagnostics_SetupGuide.md
│   └── GeurtsDiagnostics_CommandReference.md
├── Runtime/
│   ├── Geurts.GameForge.Diagnostics.Runtime.asmdef
│   ├── Core/
│   ├── Logging/
│   ├── Console/
│   ├── Performance/
│   ├── Configuration/
│   └── Utilities/
├── Editor/
│   ├── Geurts.GameForge.Diagnostics.Editor.asmdef
│   ├── Setup/
│   ├── Validation/
│   └── Odin/
├── Samples~
│   └── BasicDiagnosticsSetup/
│       ├── Scenes/
│       ├── Scripts/
│       └── README.md
└── Tests
    ├── EditMode/
    └── PlayMode/
```

### 9.2 Project Documentation Path

Also keep a project-level copy or reference here:

```text
Docs/Bricks/Brick001_GeurtsDiagnostics_BrickScope.md
```

### 9.3 Fallback If Package Layout Is Not Ready

If the project is not ready for package-based bricks, mirror the runtime content here:

```text
Assets/_Project/Bricks/GeurtsDiagnostics/
├── Runtime/
├── Editor/
├── Samples/
└── Documentation/
```

Use package architecture once the reusable brick workflow is ready.

---

## 10. Assembly Definition Plan

### 10.1 Runtime Assembly

```text
Runtime/Geurts.GameForge.Diagnostics.Runtime.asmdef
```

Responsibilities:

- Runtime logging.
- Runtime commands.
- Runtime performance monitoring.
- Runtime settings access.
- Quantum Console integration.

Expected references:

- Unity runtime assemblies.
- Quantum Console runtime assembly.
- Odin Inspector runtime assembly.

Concrete dependency assembly names must be confirmed after importing Quantum Console and Odin Inspector.

### 10.2 Editor Assembly

```text
Editor/Geurts.GameForge.Diagnostics.Editor.asmdef
```

Responsibilities:

- Odin setup tools.
- Editor validation.
- Asset creation menu items.
- Setup window.
- Dependency validation.

Expected references:

- `Geurts.GameForge.Diagnostics.Runtime`.
- Unity editor assemblies.
- Odin Inspector editor assembly.

### 10.3 Test Assemblies

```text
Tests/EditMode/Geurts.GameForge.Diagnostics.EditModeTests.asmdef
Tests/PlayMode/Geurts.GameForge.Diagnostics.PlayModeTests.asmdef
```

Responsibilities:

- Validate settings defaults.
- Validate log formatting.
- Validate command metadata.
- Validate performance sampler behaviour.
- Validate log buffer capacity.

---

## 11. Package Manifest Draft

```json
{
  "name": "com.geurts.gameforge.diagnostics",
  "version": "0.1.0",
  "displayName": "Geurts Diagnostics",
  "description": "Foundational diagnostics brick for Geurts Game Forge Unity projects. Requires Quantum Console and Odin Inspector.",
  "unity": "2022.3",
  "author": {
    "name": "Geurts Game Forge"
  },
  "samples": [
    {
      "displayName": "Basic Diagnostics Setup",
      "description": "Minimal scene showing logging, Quantum Console commands, and the performance overlay.",
      "path": "Samples~/BasicDiagnosticsSetup"
    }
  ]
}
```

The `unity` field should be adjusted to the project's actual Unity version before implementation.

---

## 12. Required Script Inventory

Every generated Unity C# script must begin with this comment:

```csharp
// IMPORTANT: This script must comply with Docs/GeurtsTechnicalGuidelines.md and folder placement rules in Docs/GeurtsFolderStructureGuidelines.md.
```

All public methods require XML summaries. All `[SerializeField]` fields require `[Tooltip]`.

### 12.1 Runtime - Core

| Script | Primary Type | Purpose | Version |
|---|---|---|---|
| `GeurtsDiagnosticsManager.cs` | `GeurtsDiagnosticsManager` | Runtime coordinator for logging, settings, console bridge, and performance monitoring. | V1 |
| `GeurtsDiagnosticsBootstrapper.cs` | `GeurtsDiagnosticsBootstrapper` | Creates or validates runtime diagnostics objects during scene startup. | V1 |
| `GeurtsDiagnosticsRuntimeState.cs` | `GeurtsDiagnosticsRuntimeState` | Holds current mode, active filters, overlay state, and session state. | V1 |
| `GeurtsDiagnosticsConstants.cs` | `GeurtsDiagnosticsConstants` | Central constant strings for commands, paths, and default messages. | V1 |
| `GeurtsDiagnosticsMode.cs` | `GEURTS_DIAGNOSTICS_MODE` | Enum for `DEVELOPER` and `PLAYER` modes. | V1 |

### 12.2 Runtime - Configuration

| Script | Primary Type | Purpose | Version |
|---|---|---|---|
| `GeurtsDiagnosticsSettings.cs` | `GeurtsDiagnosticsSettings` | Odin-powered ScriptableObject containing logging, console, mode, export, and overlay settings. | V1 |
| `GeurtsDiagnosticsSettingsProvider.cs` | `GeurtsDiagnosticsSettingsProvider` | Loads and exposes the active diagnostics settings asset. | V1 |
| `GeurtsDiagnosticsDefaultSettings.cs` | `GeurtsDiagnosticsDefaultSettings` | Provides default values when creating a new settings asset. | V1 |

### 12.3 Runtime - Logging

| Script | Primary Type | Purpose | Version |
|---|---|---|---|
| `GeurtsLogger.cs` | `GeurtsLogger` | Static public logging API used by all future bricks. | V1 |
| `GeurtsLogEntry.cs` | `GeurtsLogEntry` | Immutable log data record with message, severity, category, timestamp, context, and stack trace info. | V1 |
| `GeurtsLogSeverity.cs` | `GEURTS_LOG_SEVERITY` | Enum for `INFO`, `WARNING`, and `ERROR`. | V1 |
| `GeurtsLogCategory.cs` | `GEURTS_LOG_CATEGORY` | Enum for core log categories. | V1 |
| `GeurtsLogFilter.cs` | `GeurtsLogFilter` | Determines whether a log entry should be visible in current mode and filter state. | V1 |
| `GeurtsLogBuffer.cs` | `GeurtsLogBuffer` | Fixed-size in-memory circular buffer for recent logs. | V1 |
| `GeurtsLogFormatter.cs` | `GeurtsLogFormatter` | Converts log entries into readable console and export text. | V1 |
| `IGeurtsLogSink.cs` | `IGeurtsLogSink` | Interface for log destinations. | V1 |
| `GeurtsQuantumConsoleLogSink.cs` | `GeurtsQuantumConsoleLogSink` | Sends formatted logs into Quantum Console. | V1 |
| `GeurtsLogExporter.cs` | `GeurtsLogExporter` | Exports current session logs to local persistent storage. | V1 |
| `GeurtsLogExportFormat.cs` | `GEURTS_LOG_EXPORT_FORMAT` | Enum for `PLAIN_TEXT` and `JSON`. | V1 |

### 12.4 Runtime - Quantum Console Commands

| Script | Primary Type | Purpose | Version |
|---|---|---|---|
| `GeurtsQuantumConsoleBridge.cs` | `GeurtsQuantumConsoleBridge` | Registers command classes and connects diagnostics systems to Quantum Console. | V1 |
| `GeurtsCommandDefinition.cs` | `GeurtsCommandDefinition` | Metadata record for command name, category, description, sensitivity, and cheat flags. | V1 |
| `GeurtsCommandRegistry.cs` | `GeurtsCommandRegistry` | Stores command metadata for help output and mode filtering. | V1 |
| `GeurtsCommandFlag.cs` | `GEURTS_COMMAND_FLAG` | Enum flags for `NONE`, `SENSITIVE`, and `CHEAT`. | V1 |
| `GeurtsDiagnosticsCommands.cs` | `GeurtsDiagnosticsCommands` | Quantum Console commands for diagnostics mode, filters, exports, and help. | V1 |
| `GeurtsPerformanceCommands.cs` | `GeurtsPerformanceCommands` | Quantum Console commands for performance overlay and metrics. | V1 |
| `GeurtsHelpTextBuilder.cs` | `GeurtsHelpTextBuilder` | Builds global and category-specific help output. | V1 |

### 12.5 Runtime - Performance Monitoring

| Script | Primary Type | Purpose | Version |
|---|---|---|---|
| `GeurtsPerformanceMonitor.cs` | `GeurtsPerformanceMonitor` | Coordinates metric sampling and exposes current performance snapshot. | V1 |
| `GeurtsPerformanceSnapshot.cs` | `GeurtsPerformanceSnapshot` | Immutable snapshot containing FPS, memory, ping, packet loss, upload, and download metrics. | V1 |
| `GeurtsFrameRateSampler.cs` | `GeurtsFrameRateSampler` | Samples frame time and calculates FPS without unnecessary allocations. | V1 |
| `GeurtsMemorySampler.cs` | `GeurtsMemorySampler` | Samples RAM usage and exposes formatted values. | V1 |
| `IGeurtsNetworkMetricsProvider.cs` | `IGeurtsNetworkMetricsProvider` | Interface for network ping, packet loss, upload, and download metrics. | V1 |
| `GeurtsUnavailableNetworkMetricsProvider.cs` | `GeurtsUnavailableNetworkMetricsProvider` | Provides `Unavailable` network metrics when no network provider is registered. | V1 |
| `GeurtsPerformanceOverlay.cs` | `GeurtsPerformanceOverlay` | Runtime overlay controller. | V1 |
| `GeurtsPerformanceOverlayView.cs` | `GeurtsPerformanceOverlayView` | UI view for rendering overlay text and layout. | V1 |
| `GeurtsPerformanceOverlayPosition.cs` | `GEURTS_PERFORMANCE_OVERLAY_POSITION` | Enum for `TOP_LEFT`, `TOP_RIGHT`, `BOTTOM_LEFT`, `BOTTOM_RIGHT`. | V1 |
| `GeurtsPerformanceMetricToggle.cs` | `GeurtsPerformanceMetricToggle` | Holds display toggle state for each performance metric. | V1 |

### 12.6 Runtime - Utilities

| Script | Primary Type | Purpose | Version |
|---|---|---|---|
| `GeurtsTimeUtility.cs` | `GeurtsTimeUtility` | Centralised timestamp formatting for logs and exports. | V1 |
| `GeurtsFilePathUtility.cs` | `GeurtsFilePathUtility` | Builds safe local export paths. | V1 |
| `GeurtsStringBuilderCache.cs` | `GeurtsStringBuilderCache` | Reduces allocations for repeated formatting. | V1 |

### 12.7 Editor - Odin Setup and Validation

| Script | Primary Type | Purpose | Version |
|---|---|---|---|
| `GeurtsDiagnosticsSetupWindow.cs` | `GeurtsDiagnosticsSetupWindow` | Odin-powered setup window for installing and validating the brick. | V1 |
| `GeurtsDiagnosticsSetupValidator.cs` | `GeurtsDiagnosticsSetupValidator` | Validates required assets, settings, manager prefab, and scene setup. | V1 |
| `GeurtsDiagnosticsDependencyValidator.cs` | `GeurtsDiagnosticsDependencyValidator` | Checks that Quantum Console and Odin Inspector are installed. | V1 |
| `GeurtsDiagnosticsAssetCreator.cs` | `GeurtsDiagnosticsAssetCreator` | Creates default settings asset and optional manager prefab. | V1 |
| `GeurtsDiagnosticsMenuItems.cs` | `GeurtsDiagnosticsMenuItems` | Adds menu items for opening setup, creating settings, and validating setup. | V1 |
| `GeurtsDiagnosticsSettingsOdinButtons.cs` | `GeurtsDiagnosticsSettingsOdinButtons` | Houses safe Odin button actions for testing logs and overlay commands. | V1 |
| `GeurtsDiagnosticsEditorConstants.cs` | `GeurtsDiagnosticsEditorConstants` | Editor-only paths, labels, and menu item names. | V1 |

### 12.8 Samples

| Script | Primary Type | Purpose | Version |
|---|---|---|---|
| `GeurtsDiagnosticsDemoLogger.cs` | `GeurtsDiagnosticsDemoLogger` | Sample script that emits info, warning, and error logs. | V1 Sample |
| `GeurtsDiagnosticsDemoPerformanceLoad.cs` | `GeurtsDiagnosticsDemoPerformanceLoad` | Optional sample script to create safe artificial load for overlay testing. | V1 Sample |
| `GeurtsDiagnosticsDemoCommands.cs` | `GeurtsDiagnosticsDemoCommands` | Demonstrates safe custom command registration pattern for future bricks. | V1 Sample |

---

## 13. Logging Design

### 13.1 Public Logging API

Future systems should call only the Geurts logging facade:

```csharp
GeurtsLogger.LogInfo("Message", GEURTS_LOG_CATEGORY.GAMEPLAY);
GeurtsLogger.LogWarning("Message", GEURTS_LOG_CATEGORY.PERFORMANCE);
GeurtsLogger.LogError("Message", GEURTS_LOG_CATEGORY.DIAGNOSTICS);
```

Do not call `Debug.Log`, `Debug.LogWarning`, or `Debug.LogError` directly in new Geurts systems unless specifically justified.

### 13.2 Required Log Entry Fields

Each `GeurtsLogEntry` must store:

- Timestamp.
- Message.
- Severity.
- Category.
- Optional Unity object context.
- Optional stack trace.
- Current diagnostics mode.
- Frame count.
- Scene name, if available.

### 13.3 Severity Levels

| Severity | Enum Value | Default Colour |
|---|---|---|
| Info | `INFO` | White |
| Warning | `WARNING` | Yellow |
| Error | `ERROR` | Red |

### 13.4 Initial Categories

Use these categories in Version 1:

| Category | Enum Value |
|---|---|
| Core | `CORE` |
| Diagnostics | `DIAGNOSTICS` |
| Performance | `PERFORMANCE` |
| Multiplayer | `MULTIPLAYER` |
| Artificial Intelligence | `ARTIFICIAL_INTELLIGENCE` |
| Gameplay | `GAMEPLAY` |
| User Interface | `USER_INTERFACE` |
| Audio | `AUDIO` |
| Save Load | `SAVE_LOAD` |
| Scene Loading | `SCENE_LOADING` |
| Input | `INPUT` |
| Settings | `SETTINGS` |
| Bug Reports | `BUG_REPORTS` |

### 13.5 Log Buffer

`GeurtsLogBuffer` should use a fixed-size circular buffer.

Default capacity:

```text
500 entries
```

Settings should allow the value to be changed through the Odin settings asset.

### 13.6 Log Export

`GeurtsLogExporter` should support:

- Plain text export.
- JSON export.
- Export to `Application.persistentDataPath`.
- Command-based export through Quantum Console.
- Optional inclusion of performance snapshot.

Remote upload is not part of Version 1.

---

## 14. Runtime Modes

### 14.1 Developer Mode

Developer Mode default filters:

- Core.
- Diagnostics.
- Performance.
- Multiplayer.
- Artificial Intelligence.
- Gameplay.
- User Interface.
- Audio.
- Save Load.
- Scene Loading.
- Input.
- Settings.
- Bug Reports.

Developer Mode can see:

- Sensitive commands.
- Cheat commands.
- All log categories.
- Full diagnostic help output.

### 14.2 Player Mode

Player Mode default filters:

- Performance.
- Errors.
- Bug Reports.

Player Mode can see:

- Safe performance commands.
- Safe diagnostic commands.
- Bug report export commands.
- Non-sensitive help output.

Players can toggle filters freely unless a specific game project later restricts that behaviour.

---

## 15. Quantum Console Command Scope

Commands must use:

- Full words.
- PascalCase.
- Category prefixes.
- No abbreviations.

### 15.1 Diagnostics Commands

| Command | Mode | Flags | Purpose |
|---|---|---|---|
| `Diagnostics.Help` | Player and Developer | None | Shows diagnostics command help. |
| `Diagnostics.ShowMode` | Player and Developer | None | Shows current diagnostics mode. |
| `Diagnostics.SetMode Developer` | Developer | Sensitive | Switches to Developer Mode. |
| `Diagnostics.SetMode Player` | Developer | Sensitive | Switches to Player Mode. |
| `Diagnostics.ClearLogs` | Player and Developer | None | Clears visible log history. |
| `Diagnostics.ShowCategories` | Player and Developer | None | Lists log categories and filter state. |
| `Diagnostics.ToggleCategory [Category]` | Player and Developer | None | Toggles category visibility. |
| `Diagnostics.SetMinimumSeverity [Info\|Warning\|Error]` | Player and Developer | None | Sets minimum visible severity. |
| `Diagnostics.ExportLogs` | Player and Developer | None | Exports current log buffer locally. |
| `Diagnostics.TestInfoLog` | Developer | Sensitive | Emits a test info log. |
| `Diagnostics.TestWarningLog` | Developer | Sensitive | Emits a test warning log. |
| `Diagnostics.TestErrorLog` | Developer | Sensitive | Emits a test error log. |

### 15.2 Performance Commands

| Command | Mode | Flags | Purpose |
|---|---|---|---|
| `Performance.Help` | Player and Developer | None | Shows performance command help. |
| `Performance.ToggleStats` | Player and Developer | None | Toggles performance overlay visibility. |
| `Performance.ShowStats` | Player and Developer | None | Shows current performance snapshot in console. |
| `Performance.SetPosition TopLeft` | Player and Developer | None | Moves overlay to top-left. |
| `Performance.SetPosition TopRight` | Player and Developer | None | Moves overlay to top-right. |
| `Performance.SetPosition BottomLeft` | Player and Developer | None | Moves overlay to bottom-left. |
| `Performance.SetPosition BottomRight` | Player and Developer | None | Moves overlay to bottom-right. |
| `Performance.ToggleFramesPerSecond` | Player and Developer | None | Toggles FPS display. |
| `Performance.ToggleMemoryUsage` | Player and Developer | None | Toggles RAM display. |
| `Performance.ToggleNetworkStats` | Player and Developer | None | Toggles ping, packet loss, upload, and download display. |

---

## 16. Performance Monitoring Scope

### 16.1 Required Metrics

The overlay must track and display:

- Frames per second.
- RAM usage.
- Network ping.
- Packet loss.
- Upload rate.
- Download rate.

If the project does not currently have a network provider, network values must display as:

```text
Unavailable
```

They must not silently disappear unless the corresponding metric toggle is disabled.

### 16.2 Overlay Design

The overlay should be:

- Minimalistic.
- Small.
- Readable.
- Non-invasive.
- Semi-transparent.
- Enabled by default.
- Toggleable through Quantum Console.

### 16.3 Overlay Positions

Supported positions:

```text
TopLeft
TopRight
BottomLeft
BottomRight
```

Internal enum values:

```text
TOP_LEFT
TOP_RIGHT
BOTTOM_LEFT
BOTTOM_RIGHT
```

### 16.4 UI System

Use Unity's newer UI approach where practical. UI Toolkit is preferred for the overlay unless implementation testing shows it is unsuitable for the target Unity version or runtime environment.

If a different UI system is chosen, the implementation must document the reason.

---

## 17. Odin Inspector Configuration

`GeurtsDiagnosticsSettings` should use Odin grouping.

Recommended layout:

```text
Diagnostics Settings
├── Runtime Mode
├── Logging
│   ├── Severity
│   ├── Categories
│   ├── Buffer
│   └── Export
├── Quantum Console
│   ├── Command Settings
│   └── Help Settings
├── Performance Overlay
│   ├── Visibility
│   ├── Position
│   ├── Metric Toggles
│   └── Sampling
├── Player Mode
├── Developer Mode
└── Validation and Test Buttons
```

Recommended Odin attributes:

- `[TabGroup]` for major sections.
- `[BoxGroup]` for related settings.
- `[FoldoutGroup]` for advanced settings.
- `[Button]` for safe setup and test actions.
- `[ValidateInput]` for safe ranges.
- `[Required]` for required references.
- `[Tooltip]` on every serialized field.

Odin buttons must be safe and non-destructive unless explicitly labelled and guarded.

---

## 18. Setup Instructions

### 18.1 Prerequisites

Before importing or compiling the brick:

1. Install Quantum Console.
2. Install Odin Inspector.
3. Confirm the Unity project uses the intended Unity version.
4. Confirm the project has the Geurts guideline documents in `Docs/`.

### 18.2 Import the Brick

Preferred method:

```text
Packages/com.geurts.gameforge.diagnostics/
```

Alternative method if packages are not ready:

```text
Assets/_Project/Bricks/GeurtsDiagnostics/
```

### 18.3 Create Settings Asset

Use the menu item:

```text
Geurts Game Forge/Diagnostics/Create Default Diagnostics Settings
```

Recommended settings asset path:

```text
Assets/_Project/Settings/Diagnostics/GeurtsDiagnosticsSettings.asset
```

If the folder does not exist, the setup tool may create missing folders. It must not delete, move, overwrite, or rename unrelated files.

### 18.4 Add Runtime Manager

Use the menu item:

```text
Geurts Game Forge/Diagnostics/Create Diagnostics Manager
```

This should create or configure:

```text
GeurtsDiagnosticsManager
```

Recommended prefab path:

```text
Assets/_Project/Prefabs/Diagnostics/GeurtsDiagnosticsManager.prefab
```

The manager should be added to the bootstrap scene or the first scene loaded by the project.

### 18.5 Validate Setup

Use the menu item:

```text
Geurts Game Forge/Diagnostics/Validate Setup
```

Validation should check:

- Quantum Console is installed.
- Odin Inspector is installed.
- Runtime assembly references compile.
- Editor assembly references compile.
- Settings asset exists.
- Diagnostics manager exists.
- Quantum Console bridge is present.
- Performance overlay can be created.
- Required commands are registered.
- Test logs appear in Quantum Console.

### 18.6 Runtime Smoke Test

In Play Mode:

1. Open Quantum Console.
2. Run `Diagnostics.Help`.
3. Run `Diagnostics.TestInfoLog`.
4. Run `Performance.ToggleStats`.
5. Run `Performance.SetPosition TopRight`.
6. Run `Diagnostics.ExportLogs`.
7. Confirm the exported log file exists in local persistent storage.

---

## 19. First Vertical Slice

The first implementation pass should prove the full spine with the fewest scripts possible.

### 19.1 Required First Slice Scripts

```text
GeurtsDiagnosticsSettings.cs
GeurtsDiagnosticsManager.cs
GeurtsLogger.cs
GeurtsLogEntry.cs
GeurtsLogSeverity.cs
GeurtsLogCategory.cs
GeurtsLogFormatter.cs
GeurtsQuantumConsoleLogSink.cs
GeurtsDiagnosticsCommands.cs
GeurtsPerformanceMonitor.cs
GeurtsPerformanceSnapshot.cs
GeurtsPerformanceOverlay.cs
GeurtsPerformanceCommands.cs
GeurtsDiagnosticsSetupValidator.cs
GeurtsDiagnosticsMenuItems.cs
```

### 19.2 First Slice Success Criteria

The first slice succeeds when:

```text
GeurtsLogger.LogInfo("Diagnostics booted", GEURTS_LOG_CATEGORY.DIAGNOSTICS)
```

routes to Quantum Console, and these commands work:

```text
Diagnostics.Help
Diagnostics.TestInfoLog
Performance.ToggleStats
Performance.SetPosition TopRight
```

The performance overlay must appear in Play Mode and show at least FPS and RAM usage. Network metrics may show `Unavailable` until a network provider is connected.

---

## 20. Implementation Phases

### Phase 1 - Scope and Package Skeleton

- Create package folder.
- Create package manifest.
- Create documentation files.
- Create runtime and editor assembly definitions.

### Phase 2 - Logging Core

- Create log entry model.
- Create severity enum.
- Create category enum.
- Create logger facade.
- Create formatter.
- Create fixed-size log buffer.

### Phase 3 - Quantum Console Bridge

- Create Quantum Console log sink.
- Create diagnostics commands.
- Create command registry.
- Create help text builder.

### Phase 4 - Odin Settings and Setup

- Create settings ScriptableObject.
- Add Odin groups.
- Add safe test buttons.
- Add setup validator.
- Add menu items.

### Phase 5 - Performance Monitoring

- Create performance snapshot.
- Create FPS sampler.
- Create memory sampler.
- Create network metrics provider interface.
- Create unavailable network provider.
- Create overlay.
- Create performance commands.

### Phase 6 - Export and Samples

- Create local log exporter.
- Create sample scene.
- Create demo logger.
- Create setup guide.
- Create command reference.

### Phase 7 - Tests and Polish

- Add edit mode tests.
- Add play mode tests.
- Validate no unnecessary allocations in common update paths.
- Validate all public methods have XML summaries.
- Validate all serialized fields have tooltips.

---

## 21. Testing Plan

### 21.1 Edit Mode Tests

Required tests:

- Settings default values are valid.
- Log formatter outputs category, severity, timestamp, and message.
- Log buffer respects capacity.
- Log filter respects severity.
- Log filter respects categories.
- Command metadata flags Sensitive and Cheat commands correctly.
- Exporter creates valid plain text.
- Exporter creates valid JSON.

### 21.2 Play Mode Tests

Required tests:

- Diagnostics manager initialises.
- Logger sends entry to registered sink.
- Quantum Console bridge registers commands.
- Performance monitor produces FPS and memory metrics.
- Overlay can toggle on and off.
- Overlay position changes correctly.
- Player Mode hides sensitive commands from help output.
- Developer Mode shows all command metadata.

### 21.3 Manual Tests

Required manual tests:

- Open Quantum Console in Play Mode.
- Run all Version 1 commands.
- Confirm test logs show expected colours.
- Confirm category filters work.
- Confirm severity filter works.
- Confirm overlay remains readable in each screen corner.
- Confirm exported logs can be found and opened.

---

## 22. Performance Requirements

The diagnostics brick must avoid becoming the performance problem it measures.

Rules:

- Avoid unnecessary per-frame allocations.
- Avoid expensive logic inside `Update()` unless justified.
- Use configurable sampling intervals for performance metrics.
- Use fixed-size buffers for logs.
- Reuse string builders where practical.
- Avoid scanning all scene objects during runtime except during explicit validation or setup.
- Keep overlay text updates at a configurable interval, not necessarily every frame.

Recommended defaults:

| Setting | Default |
|---|---:|
| Log buffer capacity | 500 entries |
| Performance sample interval | 0.25 seconds |
| Overlay refresh interval | 0.25 seconds |
| Include stack traces for info logs | false |
| Include stack traces for warnings | false by default |
| Include stack traces for errors | true |

---

## 23. Security and Visibility Rules

### 23.1 Sensitive Commands

A command is Sensitive if it exposes private data, internal-only state, or developer-only configuration.

Sensitive commands:

- Appear in Developer Mode help.
- Do not appear in Player Mode help.
- May still be executable only if Developer Mode is active.

### 23.2 Cheat Commands

A command is Cheat if it changes gameplay state.

Version 1 should not include gameplay cheat commands. The flag exists so future bricks can register command metadata consistently.

### 23.3 Player Access

Players can access safe logs and performance tools by default.

Player Mode should never expose private data, secret keys, authentication details, machine-specific user paths beyond safe log export locations, or hidden developer commands.

---

## 24. Definition of Done

Version 1 is complete when:

- Package folder exists.
- Package manifest exists.
- Runtime assembly definition exists.
- Editor assembly definition exists.
- All required V1 scripts exist.
- All scripts include the required Geurts compliance comment.
- All public methods have XML summaries.
- All serialized fields have tooltips.
- Odin settings asset exists and is cleanly grouped.
- Odin setup and validation tools exist.
- Quantum Console is required and integrated.
- Logs route through `GeurtsLogger` into Quantum Console.
- Logs support severity and category filtering.
- Developer Mode and Player Mode exist.
- Sensitive commands are hidden from Player Mode help.
- Performance overlay is enabled by default.
- Performance overlay can be toggled through Quantum Console.
- Overlay supports all four required positions.
- FPS and RAM metrics work.
- Network metrics display real values when a provider exists or `Unavailable` otherwise.
- Logs can be exported locally.
- Basic sample scene exists.
- Edit Mode tests exist for logging core.
- Play Mode tests exist for overlay and command basics.
- No unnecessary per-frame allocations are introduced in normal logging or overlay refresh paths.

---

## 25. Risks and Mitigations

| Risk | Mitigation |
|---|---|
| Quantum Console assembly names differ from expectation | Verify after import before creating asmdef references. |
| Odin assembly names differ from expectation | Verify after import before creating asmdef references. |
| Package cannot compile without dependencies | Treat dependencies as mandatory prerequisites and document setup clearly. |
| Performance overlay creates garbage allocations | Use fixed intervals, reusable builders, and profiling checks. |
| Network metrics are unavailable in single-player projects | Display `Unavailable` clearly and provide provider interface. |
| Too many commands too early | Implement the first vertical slice first, then expand command coverage. |
| Settings become cluttered | Use Odin tabs, boxes, foldouts, and validation groups. |

---

## 26. Future Roadmap

Potential future versions:

### Version 1.1

- Better JSON export.
- Bug report package export.
- Screenshot attachment.
- Scene and build metadata in exports.
- More detailed command reference documentation.

### Version 1.2

- Unity Netcode metrics provider.
- Advanced multiplayer diagnostics.
- Network graph overlay.

### Version 2.0

- Remote logging.
- Cloud bug report upload.
- Crash report integration.
- Runtime diagnostics dashboard.
- Cross-brick diagnostics registry.

---

## 27. Codex Handoff Summary

When implementing this brick, Codex or any AI coding agent must:

1. Follow `Docs/GeurtsTechnicalGuidelines.md`.
2. Follow `Docs/GeurtsFolderStructureGuidelines.md` if it exists.
3. Use package architecture unless the project requires `Assets/_Project` placement.
4. Require Quantum Console.
5. Require Odin Inspector.
6. Create the first vertical slice before building advanced features.
7. Route all runtime diagnostic output through Quantum Console.
8. Use Odin for settings, validation, and setup tools.
9. Avoid direct `Debug.Log` usage in new Geurts runtime systems.
10. Keep the implementation modular, readable, efficient, updated, and documented.

---

## 28. Initial Implementation Target

The first coding task should be:

```text
Build the first vertical slice for Brick 001: GeurtsDiagnostics.
```

The slice should prove:

```text
GeurtsLogger -> Log Entry -> Formatter -> Quantum Console -> Command Help -> Performance Overlay
```

Minimum visible result in Play Mode:

```text
[Diagnostics][Info] GeurtsDiagnostics initialised.
```

and working commands:

```text
Diagnostics.Help
Diagnostics.TestInfoLog
Performance.ToggleStats
Performance.SetPosition TopRight
```

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.diagnostics",
  "packageVersion": "0.11.1",
  "dependencies": {
    "com.geurts.gameforge.god": "0.38.2"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
