# Milestone 002: Runtime Diagnostics Foundation Plan

> Historical plan, superseded by the complete 0.3.0 integration and current README/setup/command guides. Do not use its earlier APIs or scope limits as current instructions.

**Project:** Geurts Game Forge  
**Brick:** Brick 001: GeurtsDiagnostics  
**Milestone:** 002  
**Milestone Name:** Runtime Diagnostics Foundation  
**Document Type:** Implementation Plan + AI Prompt Pack  
**Document Version:** 0.1.0  
**Status:** Ready for implementation planning  
**Created:** 2026-05-28  
**Assumption:** Milestone 001 is effectively implemented and the first vertical slice is working or close enough to stabilise.

---

## TL;DR

Milestone 001 proved the diagnostics spine:

```text
GeurtsLogger
→ GeurtsLogEntry
→ GeurtsLogFormatter
→ GeurtsQuantumConsoleLogSink
→ Quantum Console
→ Diagnostics.Help
→ Performance.ToggleStats
→ Performance Overlay
```

Milestone 002 turns that first slice into a usable runtime diagnostics foundation by adding:

- Fixed-size log buffer.
- Category and severity filtering.
- Developer Mode and Player Mode runtime state.
- Command metadata and help generation.
- Mode-aware sensitive command visibility.
- Settings-driven defaults.
- Better validation around setup and package health.

This milestone should not add cloud logging, crash reporting, remote consoles, advanced profiler graphs, or full bug report export. The goblin still has a clipboard, not a jetpack. 🧌

---

## 1. Source Alignment

This plan is based on:

```text
Docs/Bricks/Brick001_GeurtsDiagnostics_BrickScope.md
Docs/GeurtsTechnicalGuidelines.md
Documentation~/Milestone001_GeurtsDiagnostics_ProjectSkeleton_FirstVerticalSlice_Plan.md
```

Key requirements carried forward:

- The package remains `com.geurts.gameforge.diagnostics`.
- The display name remains `Geurts Game Forge Diagnostics`.
- Quantum Console is required.
- Odin Inspector is required.
- Runtime diagnostics must route through Quantum Console.
- Commands must use full words, PascalCase, and category prefixes.
- Sensitive commands must be hidden from Player Mode help.
- Logs must support severity and category filtering.
- Performance overlay remains enabled by default and command-toggleable.
- Every generated C# script must include the Geurts compliance comment.
- Public methods require XML summaries.
- Serialized fields require `[Tooltip]`.
- Runtime scripts must not reference `UnityEditor`.

---

## 2. Milestone Goal

Milestone 002 makes the diagnostics brick reliable enough that future bricks can safely depend on it.

The target is to move from:

```text
“It logs and shows an overlay.”
```

to:

```text
“It stores, filters, explains, and controls diagnostics predictably.”
```

---

## 3. Milestone Success Criteria

Milestone 002 is complete when:

- Existing Milestone 001 behaviour still works.
- `GeurtsLogger` writes to a fixed-size in-memory log buffer.
- The default log buffer capacity is `500` entries.
- Old log entries are discarded predictably when capacity is exceeded.
- Logs can be filtered by severity.
- Logs can be filtered by category.
- Runtime mode can switch between Developer Mode and Player Mode.
- Developer Mode shows all command metadata and all default categories.
- Player Mode hides sensitive commands from help output.
- Command metadata exists for diagnostics and performance commands.
- `Diagnostics.Help` is generated from command metadata rather than hardcoded text where practical.
- `Performance.Help` exists.
- `Diagnostics.ShowMode` works.
- `Diagnostics.SetMode Developer` works in Developer Mode.
- `Diagnostics.SetMode Player` works.
- `Diagnostics.ShowCategories` works.
- `Diagnostics.ToggleCategory [Category]` works.
- `Diagnostics.SetMinimumSeverity [Info|Warning|Error]` works.
- `Diagnostics.ClearLogs` clears the runtime log buffer.
- `Diagnostics.TestInfoLog`, `Diagnostics.TestWarningLog`, and `Diagnostics.TestErrorLog` emit logs through `GeurtsLogger`.
- The performance overlay still shows FPS, RAM, and unavailable network metrics.
- Setup validation warns clearly if settings, manager, Quantum Console, or Odin are missing.
- No cloud logging, crash reporting, remote console, or advanced profiler graphs are added.

---

## 4. Human vs AI Responsibility Split

| Area | Owner | Notes |
|---|---|---|
| Confirm Milestone 001 current state | **HUMAN STEPS** | Tell the AI whether the current package compiles and which commands already work. |
| Provide current package zip or files when needed | **HUMAN STEPS** | Required if repair depends on exact source state. |
| Generate new scripts and patches | AI STEPS | The AI writes code and documentation updates. |
| Include package update `.bat` | AI STEPS | Every ChatGPT package update must include the updater. |
| Increment package version | AI STEPS | The updater should bump the package patch version automatically. |
| Import update into Unity | **HUMAN STEPS** | Unzip update folder into `Packages/` and run the `.bat`. |
| Run Unity compile | **HUMAN STEPS** | Unity compiler output drives patching. |
| Run Play Mode smoke tests | **HUMAN STEPS** | Required because the AI cannot operate the Unity Editor directly. |
| Paste errors and observations | **HUMAN STEPS** | Needed for repair passes. |

---

## 5. Assumptions

Use these unless corrected before implementation:

```text
Package path:
Packages/com.geurts.gameforge.diagnostics/

Package source control:
The package folder is its own Git repository.

Display name:
Geurts Game Forge Diagnostics

Quantum Console namespace:
Likely QFSW.QC, but patch against the installed API if needed.

Odin namespace:
Sirenix.OdinInspector for runtime-safe attributes.
Sirenix.OdinInspector.Editor only inside Editor assembly if needed.

Milestone 001 status:
Implemented effectively, but Milestone 002 should preserve and re-test its behaviour.
```

---

## 6. Do Not Build Yet

Do not include these in Milestone 002:

- Cloud logging.
- Crash reporting.
- Remote developer console.
- Online bug report upload.
- Full bug report package export.
- Screenshot attachment.
- Advanced profiler graphs.
- Unity Netcode metrics provider.
- Full multiplayer diagnostics dashboard.
- Save-game diagnostics.
- AI behaviour visualisation.

These belong in later milestones.

---

## 7. Target File Changes

### 7.1 Runtime Core

Create or update:

```text
Runtime/Core/GeurtsDiagnosticsRuntimeState.cs
Runtime/Core/GeurtsDiagnosticsMode.cs
Runtime/Core/GeurtsDiagnosticsConstants.cs
Runtime/Core/GeurtsDiagnosticsManager.cs
```

Purpose:

- Store current diagnostics mode.
- Store active category filters.
- Store minimum severity.
- Store overlay state if not already centralised.
- Provide a single runtime state object used by commands and filters.

---

### 7.2 Runtime Configuration

Create or update:

```text
Runtime/Configuration/GeurtsDiagnosticsSettings.cs
Runtime/Configuration/GeurtsDiagnosticsSettingsProvider.cs
Runtime/Configuration/GeurtsDiagnosticsDefaultSettings.cs
```

Purpose:

- Drive default mode.
- Drive default enabled categories.
- Drive minimum severity.
- Drive log buffer capacity.
- Drive overlay sample and refresh intervals.
- Keep Odin grouping readable and safe.

---

### 7.3 Runtime Logging

Create or update:

```text
Runtime/Logging/GeurtsLogBuffer.cs
Runtime/Logging/GeurtsLogFilter.cs
Runtime/Logging/IGeurtsLogSink.cs
Runtime/Logging/GeurtsLogger.cs
Runtime/Logging/GeurtsLogEntry.cs
Runtime/Logging/GeurtsLogFormatter.cs
Runtime/Logging/GeurtsQuantumConsoleLogSink.cs
```

Purpose:

- Store recent logs in a fixed-size circular buffer.
- Filter logs by severity and category.
- Keep log output routing extensible.
- Preserve the Quantum Console sink as the required runtime output path.

---

### 7.4 Runtime Commands

Create or update:

```text
Runtime/Console/GeurtsCommandDefinition.cs
Runtime/Console/GeurtsCommandFlag.cs
Runtime/Console/GeurtsCommandRegistry.cs
Runtime/Console/GeurtsHelpTextBuilder.cs
Runtime/Console/GeurtsDiagnosticsCommands.cs
Runtime/Console/GeurtsPerformanceCommands.cs
```

Purpose:

- Track command metadata.
- Generate help output.
- Hide sensitive commands from Player Mode help.
- Keep command descriptions consistent.
- Avoid hardcoding long help strings in command methods.

---

### 7.5 Editor Setup and Validation

Create or update:

```text
Editor/Validation/GeurtsDiagnosticsSetupValidator.cs
Editor/Setup/GeurtsDiagnosticsMenuItems.cs
```

Purpose:

- Validate that the settings asset exists.
- Validate that a manager exists in the active scene or expected prefab path.
- Validate Quantum Console and Odin availability.
- Validate that command registration can be found or checked safely.
- Keep validation messages clear and actionable.

---

### 7.6 Optional Tests for This Milestone

Create if the package already has test assembly setup:

```text
Tests/EditMode/GeurtsLogBufferTests.cs
Tests/EditMode/GeurtsLogFilterTests.cs
Tests/EditMode/GeurtsCommandRegistryTests.cs
Tests/EditMode/GeurtsHelpTextBuilderTests.cs
```

If tests would slow the milestone too much, document them as next-step test tasks rather than skipping them silently.

---

## 8. Required Commands

### 8.1 Diagnostics Commands

Milestone 002 should support:

```text
Diagnostics.Help
Diagnostics.ShowMode
Diagnostics.SetMode Developer
Diagnostics.SetMode Player
Diagnostics.ClearLogs
Diagnostics.ShowCategories
Diagnostics.ToggleCategory [Category]
Diagnostics.SetMinimumSeverity [Info|Warning|Error]
Diagnostics.TestInfoLog
Diagnostics.TestWarningLog
Diagnostics.TestErrorLog
```

### 8.2 Performance Commands

Milestone 002 should support:

```text
Performance.Help
Performance.ToggleStats
Performance.ShowStats
Performance.SetPosition TopLeft
Performance.SetPosition TopRight
Performance.SetPosition BottomLeft
Performance.SetPosition BottomRight
```

If all four position commands already exist from Milestone 001, this milestone should verify them. If only `TopRight` exists, expand to all four positions here.

---

## 9. Build Sequence

### Phase 0: Current Package Audit

#### HUMAN STEPS

1. Confirm the package currently compiles.
2. Confirm which Milestone 001 commands work:

```text
Diagnostics.Help
Diagnostics.TestInfoLog
Performance.ToggleStats
Performance.SetPosition TopRight
```

3. Confirm whether the package version in `package.json` is current.
4. Send the current package zip or relevant files if the AI needs exact source state.

#### AI STEPS

- Review the current source state if provided.
- Identify which Milestone 002 scripts are new versus updates.
- Avoid overwriting working Milestone 001 behaviour unnecessarily.

#### Prompt For Myself

```text
Audit the current GeurtsDiagnostics package before implementing Milestone 002.

Inputs:
- Current package files or zip: [PROVIDED BY HUMAN]
- Unity compile status: [PASS/FAIL]
- Working commands: [LIST]

Task:
Identify exactly which files must be created or changed for Milestone 002.
Do not expand into log export, cloud logging, crash reporting, or advanced profiler features.
Return a concise implementation batch plan.
```

---

### Phase 1: Runtime State and Settings Defaults

#### AI STEPS

Implement:

```text
Runtime/Core/GeurtsDiagnosticsRuntimeState.cs
Runtime/Core/GeurtsDiagnosticsMode.cs
Runtime/Core/GeurtsDiagnosticsConstants.cs
Runtime/Configuration/GeurtsDiagnosticsSettingsProvider.cs
Runtime/Configuration/GeurtsDiagnosticsDefaultSettings.cs
```

Update:

```text
Runtime/Configuration/GeurtsDiagnosticsSettings.cs
Runtime/Core/GeurtsDiagnosticsManager.cs
```

#### HUMAN STEPS

1. Run the update `.bat`.
2. Open Unity.
3. Let Unity compile.
4. Inspect the diagnostics settings asset.
5. Confirm default mode, buffer capacity, minimum severity, and category defaults are visible.
6. Paste compile or inspector errors.

#### Done When

- Runtime state exists.
- Settings defaults are readable in Odin.
- Runtime code does not reference `UnityEditor`.
- Existing Milestone 001 boot behaviour still works.

#### Prompt For Myself

```text
Generate Milestone 002 runtime state and settings defaults for GeurtsDiagnostics.

Files:
- Runtime/Core/GeurtsDiagnosticsRuntimeState.cs
- Runtime/Core/GeurtsDiagnosticsMode.cs
- Runtime/Core/GeurtsDiagnosticsConstants.cs
- Runtime/Configuration/GeurtsDiagnosticsSettingsProvider.cs
- Runtime/Configuration/GeurtsDiagnosticsDefaultSettings.cs
- Update Runtime/Configuration/GeurtsDiagnosticsSettings.cs
- Update Runtime/Core/GeurtsDiagnosticsManager.cs

Rules:
- Every C# script starts with the required Geurts compliance comment.
- Namespace: Geurts.GameForge.Diagnostics.
- Runtime scripts must not reference UnityEditor.
- Use Odin runtime-safe attributes only where appropriate.
- Serialized fields require [Tooltip].
- Public methods require XML summaries.
- Enums use all caps with underscores.
- Keep settings readable and not bloated.
```

---

### Phase 2: Log Buffer and Filtering

#### AI STEPS

Implement:

```text
Runtime/Logging/GeurtsLogBuffer.cs
Runtime/Logging/GeurtsLogFilter.cs
Runtime/Logging/IGeurtsLogSink.cs
```

Update:

```text
Runtime/Logging/GeurtsLogger.cs
Runtime/Logging/GeurtsLogEntry.cs
Runtime/Logging/GeurtsLogFormatter.cs
Runtime/Logging/GeurtsQuantumConsoleLogSink.cs
```

#### HUMAN STEPS

1. Open Unity.
2. Enter Play Mode.
3. Emit Info, Warning, and Error test logs.
4. Confirm logs still appear in Quantum Console.
5. Run filter commands once implemented.
6. Paste any errors.

#### Done When

- Logs are stored in a fixed-size buffer.
- Buffer capacity is configurable.
- Filtering by severity works.
- Filtering by category works.
- Quantum Console output still works.

#### Prompt For Myself

```text
Generate Milestone 002 logging buffer and filtering for GeurtsDiagnostics.

Files:
- Runtime/Logging/GeurtsLogBuffer.cs
- Runtime/Logging/GeurtsLogFilter.cs
- Runtime/Logging/IGeurtsLogSink.cs
- Update Runtime/Logging/GeurtsLogger.cs
- Update Runtime/Logging/GeurtsLogEntry.cs
- Update Runtime/Logging/GeurtsLogFormatter.cs
- Update Runtime/Logging/GeurtsQuantumConsoleLogSink.cs

Requirements:
- Fixed-size circular buffer.
- Default capacity: 500.
- Severity filter.
- Category filter.
- No unnecessary per-frame allocations.
- Preserve existing Milestone 001 log output.
- Keep Quantum Console API calls isolated.
```

---

### Phase 3: Command Metadata and Help Builder

#### AI STEPS

Implement:

```text
Runtime/Console/GeurtsCommandDefinition.cs
Runtime/Console/GeurtsCommandFlag.cs
Runtime/Console/GeurtsCommandRegistry.cs
Runtime/Console/GeurtsHelpTextBuilder.cs
```

Update:

```text
Runtime/Console/GeurtsDiagnosticsCommands.cs
Runtime/Console/GeurtsPerformanceCommands.cs
```

#### HUMAN STEPS

1. Enter Play Mode.
2. Open Quantum Console.
3. Run:

```text
Diagnostics.Help
Performance.Help
```

4. Confirm commands are listed clearly.
5. Switch to Player Mode.
6. Confirm sensitive commands are hidden from help output.
7. Paste any command errors.

#### Done When

- Help output comes from command metadata where practical.
- Sensitive commands are hidden from Player Mode help.
- Developer Mode shows sensitive commands.
- Existing commands still work.

#### Prompt For Myself

```text
Generate Milestone 002 command metadata and help generation for GeurtsDiagnostics.

Files:
- Runtime/Console/GeurtsCommandDefinition.cs
- Runtime/Console/GeurtsCommandFlag.cs
- Runtime/Console/GeurtsCommandRegistry.cs
- Runtime/Console/GeurtsHelpTextBuilder.cs
- Update Runtime/Console/GeurtsDiagnosticsCommands.cs
- Update Runtime/Console/GeurtsPerformanceCommands.cs

Rules:
- Commands use full words, PascalCase, and category prefixes.
- Sensitive commands are hidden from Player Mode help.
- Cheat flag exists but no gameplay cheat commands are added.
- Commands call GeurtsLogger or safe Quantum Console output.
- Keep Quantum Console-specific attributes isolated to command classes.
```

---

### Phase 4: Mode, Category, and Severity Commands

#### AI STEPS

Update:

```text
Runtime/Console/GeurtsDiagnosticsCommands.cs
Runtime/Core/GeurtsDiagnosticsRuntimeState.cs
Runtime/Logging/GeurtsLogFilter.cs
```

Add or finalise commands:

```text
Diagnostics.ShowMode
Diagnostics.SetMode Developer
Diagnostics.SetMode Player
Diagnostics.ClearLogs
Diagnostics.ShowCategories
Diagnostics.ToggleCategory [Category]
Diagnostics.SetMinimumSeverity [Info|Warning|Error]
Diagnostics.TestInfoLog
Diagnostics.TestWarningLog
Diagnostics.TestErrorLog
```

#### HUMAN STEPS

1. Enter Play Mode.
2. Run:

```text
Diagnostics.ShowMode
Diagnostics.SetMode Player
Diagnostics.Help
Diagnostics.SetMode Developer
Diagnostics.Help
Diagnostics.ShowCategories
Diagnostics.ToggleCategory Performance
Diagnostics.SetMinimumSeverity Warning
Diagnostics.TestInfoLog
Diagnostics.TestWarningLog
Diagnostics.TestErrorLog
Diagnostics.ClearLogs
```

3. Confirm filtering behaviour is understandable.
4. Confirm mode switching does not break overlay commands.
5. Paste errors or confusing output.

#### Done When

- Mode switching works.
- Category toggling works.
- Minimum severity works.
- Clear logs works.
- Test logs work.

#### Prompt For Myself

```text
Generate Milestone 002 mode, category, and severity commands for GeurtsDiagnostics.

Update files:
- Runtime/Console/GeurtsDiagnosticsCommands.cs
- Runtime/Core/GeurtsDiagnosticsRuntimeState.cs
- Runtime/Logging/GeurtsLogFilter.cs

Commands:
- Diagnostics.ShowMode
- Diagnostics.SetMode Developer
- Diagnostics.SetMode Player
- Diagnostics.ClearLogs
- Diagnostics.ShowCategories
- Diagnostics.ToggleCategory [Category]
- Diagnostics.SetMinimumSeverity [Info|Warning|Error]
- Diagnostics.TestInfoLog
- Diagnostics.TestWarningLog
- Diagnostics.TestErrorLog

Rules:
- Do not add log export yet.
- Do not add remote logging.
- Keep command feedback clear and short.
- Invalid category or severity values should produce helpful output.
```

---

### Phase 5: Performance Command Polish

#### AI STEPS

Update:

```text
Runtime/Console/GeurtsPerformanceCommands.cs
Runtime/Performance/GeurtsPerformanceMonitor.cs
Runtime/Performance/GeurtsPerformanceOverlay.cs
```

Commands:

```text
Performance.Help
Performance.ShowStats
Performance.ToggleStats
Performance.SetPosition TopLeft
Performance.SetPosition TopRight
Performance.SetPosition BottomLeft
Performance.SetPosition BottomRight
```

#### HUMAN STEPS

1. Enter Play Mode.
2. Run:

```text
Performance.Help
Performance.ShowStats
Performance.ToggleStats
Performance.SetPosition TopLeft
Performance.SetPosition TopRight
Performance.SetPosition BottomLeft
Performance.SetPosition BottomRight
```

3. Confirm overlay position changes.
4. Confirm `Performance.ShowStats` outputs readable metrics.
5. Confirm unavailable network metrics remain visible as `Unavailable`.

#### Done When

- Performance help works.
- ShowStats works.
- All overlay positions work.
- The overlay remains readable.

#### Prompt For Myself

```text
Generate Milestone 002 performance command polish for GeurtsDiagnostics.

Update files:
- Runtime/Console/GeurtsPerformanceCommands.cs
- Runtime/Performance/GeurtsPerformanceMonitor.cs
- Runtime/Performance/GeurtsPerformanceOverlay.cs

Commands:
- Performance.Help
- Performance.ShowStats
- Performance.ToggleStats
- Performance.SetPosition TopLeft
- Performance.SetPosition TopRight
- Performance.SetPosition BottomLeft
- Performance.SetPosition BottomRight

Rules:
- Keep overlay small and readable.
- Use refresh intervals.
- Avoid unnecessary allocations.
- Network metrics show Unavailable if no provider exists.
```

---

### Phase 6: Validation and Lightweight Tests

#### AI STEPS

Update:

```text
Editor/Validation/GeurtsDiagnosticsSetupValidator.cs
Editor/Setup/GeurtsDiagnosticsMenuItems.cs
```

Optionally add:

```text
Tests/EditMode/GeurtsLogBufferTests.cs
Tests/EditMode/GeurtsLogFilterTests.cs
Tests/EditMode/GeurtsCommandRegistryTests.cs
Tests/EditMode/GeurtsHelpTextBuilderTests.cs
```

#### HUMAN STEPS

1. Run:

```text
Geurts Game Forge/Diagnostics/Validate Setup
```

2. Confirm validation messages are understandable.
3. Run Edit Mode tests if test files are included.
4. Paste test failures or validation problems.

#### Done When

- Validation checks the Milestone 002 systems.
- Validation does not perform destructive actions.
- Tests pass if included.

#### Prompt For Myself

```text
Generate Milestone 002 validation and lightweight tests for GeurtsDiagnostics.

Update files:
- Editor/Validation/GeurtsDiagnosticsSetupValidator.cs
- Editor/Setup/GeurtsDiagnosticsMenuItems.cs

Optional test files:
- Tests/EditMode/GeurtsLogBufferTests.cs
- Tests/EditMode/GeurtsLogFilterTests.cs
- Tests/EditMode/GeurtsCommandRegistryTests.cs
- Tests/EditMode/GeurtsHelpTextBuilderTests.cs

Rules:
- Validation must be clear and actionable.
- Setup actions may create missing folders but must not delete, move, overwrite, or rename unrelated files.
- Editor scripts may use UnityEditor.
- Runtime scripts must not use UnityEditor.
- Keep tests focused on Milestone 002 logic.
```

---

## 10. Full Milestone 002 Smoke Test

### HUMAN STEPS

Run this after the generated Milestone 002 batch compiles.

1. Open Unity.
2. Open the test scene.
3. Ensure there is one `GeurtsDiagnosticsManager`.
4. Enter Play Mode.
5. Open Quantum Console.
6. Confirm Milestone 001 still works:

```text
Diagnostics.Help
Diagnostics.TestInfoLog
Performance.ToggleStats
Performance.SetPosition TopRight
```

7. Run Milestone 002 diagnostics commands:

```text
Diagnostics.ShowMode
Diagnostics.SetMode Player
Diagnostics.Help
Diagnostics.SetMode Developer
Diagnostics.Help
Diagnostics.ShowCategories
Diagnostics.ToggleCategory Performance
Diagnostics.SetMinimumSeverity Warning
Diagnostics.TestInfoLog
Diagnostics.TestWarningLog
Diagnostics.TestErrorLog
Diagnostics.ClearLogs
```

8. Run Milestone 002 performance commands:

```text
Performance.Help
Performance.ShowStats
Performance.SetPosition TopLeft
Performance.SetPosition TopRight
Performance.SetPosition BottomLeft
Performance.SetPosition BottomRight
```

9. Confirm:

- Player Mode hides sensitive commands from help output.
- Developer Mode shows sensitive commands.
- Category toggling produces clear output.
- Minimum severity affects visible logs.
- Clear logs empties the runtime buffer.
- Performance overlay still works.
- Network metrics still show `Unavailable` if no provider exists.

10. Send me:

- Compiler errors.
- Runtime errors.
- Command output problems.
- Screenshots if overlay or help output is messy.

---

## 11. Milestone Quality Gate

Before calling Milestone 002 done, verify:

### Code Quality

- [ ] Every new C# script starts with the required Geurts compliance comment.
- [ ] Public methods have XML summaries.
- [ ] Serialized fields have tooltips.
- [ ] Class-level private fields use underscore prefixes.
- [ ] Enums use all caps with underscores.
- [ ] Runtime scripts do not reference `UnityEditor`.
- [ ] Editor scripts stay inside the Editor assembly.
- [ ] Quantum Console API calls remain isolated.
- [ ] Odin editor-only code stays in Editor.

### Runtime Behaviour

- [ ] Milestone 001 boot log still appears.
- [ ] Log buffer works.
- [ ] Buffer capacity is respected.
- [ ] Severity filtering works.
- [ ] Category filtering works.
- [ ] Developer Mode works.
- [ ] Player Mode works.
- [ ] Sensitive commands are hidden from Player Mode help.
- [ ] Diagnostics commands work.
- [ ] Performance commands work.
- [ ] Overlay still works.

### Scope Control

- [ ] No cloud logging.
- [ ] No crash reporting.
- [ ] No remote console.
- [ ] No full log export.
- [ ] No advanced profiler graphs.
- [ ] No full multiplayer diagnostics dashboard.
- [ ] No speculative systems beyond the runtime diagnostics foundation.

---

## 12. Likely Issue Log

| Issue | Likely Cause | Fix Strategy |
|---|---|---|
| Help output duplicates commands | Commands registered multiple times | Add registry clear or singleton registration guard. |
| Player Mode still shows sensitive commands | Help builder ignores flags | Filter command definitions by mode before output. |
| Category toggle fails | String parsing does not match enum names | Add case-insensitive enum parsing with friendly errors. |
| Severity filtering seems wrong | Minimum severity comparison order is wrong | Define explicit severity ordering. |
| Buffer drops wrong entries | Circular buffer index logic issue | Add edit mode tests for overflow behaviour. |
| ClearLogs clears console but not buffer | Command only clears visual output | Ensure log buffer clear method is called. |
| Odin settings do not update runtime state | Settings provider not connected | Apply settings during manager initialisation. |
| Commands vanish after scene reload | Static registry reset or duplicate manager issue | Add manager initialisation and registration guard. |

---

## 13. Prompt Pack: One-Shot Full Milestone 002 Implementation

Use this when ready to generate the complete implementation batch.

```text
Build Milestone 002: Runtime Diagnostics Foundation for Brick 001: GeurtsDiagnostics.

Context:
Milestone 001 is effectively implemented. Preserve its working behaviour.

Source documents:
- Docs/Bricks/Brick001_GeurtsDiagnostics_BrickScope.md
- Docs/GeurtsTechnicalGuidelines.md
- Documentation~/Milestone001_GeurtsDiagnostics_ProjectSkeleton_FirstVerticalSlice_Plan.md
- Documentation~/Milestone002_GeurtsDiagnostics_RuntimeDiagnosticsFoundation_Plan.md

Package:
- Package name: com.geurts.gameforge.diagnostics
- Display name: Geurts Game Forge Diagnostics
- Package path: Packages/com.geurts.gameforge.diagnostics/
- Package is a Git repo inside the test project's Packages folder.

Required dependencies:
- Quantum Console is required.
- Odin Inspector is required.

Milestone 002 goal:
Add fixed log buffer, filtering, runtime modes, command metadata, help generation, and validation polish.

Required behaviour:
- Existing Milestone 001 boot log and commands still work.
- Logs are stored in a fixed-size buffer.
- Default buffer capacity is 500.
- Logs can be filtered by category.
- Logs can be filtered by minimum severity.
- Developer Mode and Player Mode exist.
- Sensitive commands are hidden from Player Mode help.
- Diagnostics.Help and Performance.Help use command metadata where practical.
- Performance overlay continues to work.

Likely files:
- Runtime/Core/GeurtsDiagnosticsRuntimeState.cs
- Runtime/Core/GeurtsDiagnosticsMode.cs
- Runtime/Core/GeurtsDiagnosticsConstants.cs
- Runtime/Configuration/GeurtsDiagnosticsSettingsProvider.cs
- Runtime/Configuration/GeurtsDiagnosticsDefaultSettings.cs
- Runtime/Logging/GeurtsLogBuffer.cs
- Runtime/Logging/GeurtsLogFilter.cs
- Runtime/Logging/IGeurtsLogSink.cs
- Runtime/Console/GeurtsCommandDefinition.cs
- Runtime/Console/GeurtsCommandFlag.cs
- Runtime/Console/GeurtsCommandRegistry.cs
- Runtime/Console/GeurtsHelpTextBuilder.cs
- Update existing diagnostics, logging, performance, settings, and validation files as needed.

Commands to support:
- Diagnostics.Help
- Diagnostics.ShowMode
- Diagnostics.SetMode Developer
- Diagnostics.SetMode Player
- Diagnostics.ClearLogs
- Diagnostics.ShowCategories
- Diagnostics.ToggleCategory [Category]
- Diagnostics.SetMinimumSeverity [Info|Warning|Error]
- Diagnostics.TestInfoLog
- Diagnostics.TestWarningLog
- Diagnostics.TestErrorLog
- Performance.Help
- Performance.ToggleStats
- Performance.ShowStats
- Performance.SetPosition TopLeft
- Performance.SetPosition TopRight
- Performance.SetPosition BottomLeft
- Performance.SetPosition BottomRight

Implementation rules:
- Every Unity C# script must start with the required Geurts compliance comment.
- Public methods require XML summaries.
- Serialized fields require [Tooltip].
- Class-level private fields use underscore prefixes.
- Enums use all caps with underscores.
- Runtime scripts must not reference UnityEditor.
- Editor scripts must be under Editor.
- Use Quantum Console for runtime logs and commands.
- Use Odin Inspector for settings and editor setup.
- Keep Quantum Console API calls isolated for easy patching.
- Avoid unnecessary per-frame allocations.
- Do not build cloud logging, crash reporting, remote console, full export, or advanced profiler graphs.
- Output a downloadable update zip with the required .bat updater.
- The updater must increment package version and include a changelog entry.
- The updater .bat must include this fixed path conversion line inside the copy loop:
  set "RELATIVE_FILE=!RELATIVE_FILE:/=\!"
```

---

## 14. Prompt Pack: Compiler Repair Pass

Use this after Unity shows errors.

```text
Repair Milestone 002: GeurtsDiagnostics.

Here are the Unity compiler errors:
[PASTE ERRORS]

Here are the generated files currently in the project:
[PASTE FILE LIST OR ZIP]

Rules:
- Fix compile errors only.
- Do not expand scope.
- Preserve runtime/editor assembly separation.
- Patch asmdef references if dependency assembly names are wrong.
- Keep Quantum Console calls isolated.
- Keep Odin editor-only code out of runtime.
- Preserve Milestone 001 behaviour.
- Return changed files and explain each fix briefly.
- Include update .bat and version bump.
```

---

## 15. Prompt Pack: Runtime Behaviour Repair Pass

Use this after code compiles but runtime behaviour is wrong.

```text
Patch Milestone 002 runtime behaviour.

Current status:
- Compiles: [YES/NO]
- Milestone 001 boot log appears: [YES/NO]
- Diagnostics.Help works: [YES/NO]
- Performance.ToggleStats works: [YES/NO]
- Log buffer works: [YES/NO]
- Severity filter works: [YES/NO]
- Category filter works: [YES/NO]
- Developer Mode works: [YES/NO]
- Player Mode works: [YES/NO]
- Sensitive commands hidden in Player Mode help: [YES/NO]
- Performance.Help works: [YES/NO]
- Performance.ShowStats works: [YES/NO]

Errors or observations:
[PASTE NOTES]

Rules:
- Fix only Milestone 002 blockers.
- Do not add Milestone 003 export features.
- Keep code simple, readable, and extensible.
- Return only changed files unless a full package refresh is safer.
- Include update .bat and version bump.
```

---

## 16. Prompt Pack: Scope Guard

Use this if implementation starts growing too large.

```text
Review the current GeurtsDiagnostics Milestone 002 implementation for scope creep.

Goal:
Keep only runtime diagnostics foundation work.

Allowed:
- Runtime state
- Settings defaults
- Log buffer
- Log filtering
- Command metadata
- Help text builder
- Developer Mode
- Player Mode
- Sensitive command visibility
- Diagnostics command expansion
- Performance command polish
- Setup validation polish
- Lightweight edit mode tests if already practical

Not allowed yet:
- Cloud logging
- Crash reporting
- Remote console
- Full JSON export
- Full bug report package export
- Screenshot attachment
- Advanced profiler graphs
- Full multiplayer diagnostics
- Save-game diagnostics

Output:
- Keep list
- Cut list
- Fix recommendations
```

---

## 17. Recommended Next Action

Generate the Milestone 002 implementation batch only after confirming:

### HUMAN STEPS

1. The current package compiles.
2. Milestone 001 smoke test mostly passes.
3. The real package folder is a Git repo.
4. You have committed the latest Milestone 001 state.
5. You are ready for the updater to bump the package patch version.

Then use the **One-Shot Full Milestone 002 Implementation** prompt above.

---

## 18. Planned Milestone 003 Preview

Milestone 003 should likely focus on:

```text
Local Log Export + Bug Report Package Foundation
```

Likely features:

- Plain text log export.
- JSON log export.
- Export path utility.
- Session metadata.
- Optional performance snapshot in export.
- `Diagnostics.ExportLogs`.
- Basic edit mode tests for export output.

Do not start Milestone 003 until Milestone 002 is stable.
