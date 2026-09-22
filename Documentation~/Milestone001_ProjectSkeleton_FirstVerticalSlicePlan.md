# Milestone 001: Project Skeleton + First Vertical Slice Plan

> Historical plan, superseded by Diagnostics 0.3.0. The current God-owned service replaces independent startup; see the current README/setup/command guides.

**Project:** Geurts Game Forge  
**Brick:** Brick 001: GeurtsDiagnostics  
**Milestone:** 001  
**Milestone Name:** Project Skeleton + First Vertical Slice  
**Document Type:** Implementation Plan + AI Prompt Pack  
**Version:** 0.1.0  
**Status:** Ready for implementation planning  
**Created:** 2026-05-28  

---

## TL;DR

Build the smallest working version of `GeurtsDiagnostics` that proves the full diagnostic spine:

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

The milestone succeeds when Play Mode shows:

```text
[Diagnostics][Info] GeurtsDiagnostics initialised.
```

and these commands work:

```text
Diagnostics.Help
Diagnostics.TestInfoLog
Performance.ToggleStats
Performance.SetPosition TopRight
```

Manual work must be tagged as **HUMAN STEPS**.

---

## 1. Source Alignment

This plan is based on:

```text
Docs/Bricks/Brick001_GeurtsDiagnostics_BrickScope.md
Docs/GeurtsTechnicalGuidelines.md
```

Key requirements carried into this milestone:

- Use Unity Package Manager package architecture by default.
- Require Quantum Console.
- Require Odin Inspector.
- Route runtime diagnostics through Quantum Console.
- Use Odin for settings, setup, and validation tooling.
- Build the first vertical slice before expanding advanced features.
- Keep the implementation modular, readable, efficient, updated, and documented.
- Every generated C# script must include the required Geurts compliance comment.
- Public methods must include XML summaries.
- Serialized fields must include tooltips.

---

## 2. Milestone Goal

Create the package skeleton and enough code to prove that the brick works end-to-end.

This milestone is not the full Version 1. It is the first living skeleton. Bones first, dragon scales later. 🐉

---

## 3. Milestone Success Criteria

Milestone 001 is complete when:

- The package folder exists.
- `package.json` exists.
- Runtime assembly definition exists.
- Editor assembly definition exists.
- Required first-slice scripts exist.
- The project compiles with Quantum Console and Odin Inspector installed.
- A `GeurtsDiagnosticsSettings` asset can be created.
- A `GeurtsDiagnosticsManager` can initialise in Play Mode.
- `GeurtsLogger.LogInfo(...)` creates a log entry.
- The log entry is formatted.
- The formatted log routes to Quantum Console.
- `Diagnostics.Help` works.
- `Diagnostics.TestInfoLog` works.
- `Performance.ToggleStats` works.
- `Performance.SetPosition TopRight` works.
- The performance overlay appears in Play Mode.
- The overlay shows at least:
  - FPS
  - RAM usage
- Network metrics show `Unavailable` if no provider exists.
- No full Version 1 extras are started before the first slice compiles.

---

## 4. Human vs AI Responsibility Split

| Area | Owner | Notes |
|---|---|---|
| Install Quantum Console | **HUMAN STEPS** | Required before compiling code that references Quantum Console. |
| Install Odin Inspector | **HUMAN STEPS** | Required before compiling code that uses Odin attributes/editor tooling. |
| Confirm Unity version | **HUMAN STEPS** | Needed for `package.json` and UI decisions. |
| Confirm package path | **HUMAN STEPS** | Recommended: `Packages/com.geurts.gameforge.diagnostics/`. |
| Generate package files | AI STEPS | I create the package skeleton and source files. |
| Generate runtime scripts | AI STEPS | I write the logging, console, and performance first slice. |
| Generate editor scripts | AI STEPS | I write menu items and validation helpers. |
| Import files into Unity | **HUMAN STEPS** | You place generated files or unzip them into the project. |
| Run Unity compile | **HUMAN STEPS** | Unity compiler results guide patching. |
| Paste compiler errors | **HUMAN STEPS** | Needed for repair passes. |
| Fix compiler errors | AI STEPS | I patch files based on errors. |
| Run Play Mode smoke test | **HUMAN STEPS** | You confirm runtime behaviour in Unity. |

---

## 5. Assumptions

Use these unless corrected before implementation:

```text
Package path:
Packages/com.geurts.gameforge.diagnostics/

Unity version:
Use project version confirmed by the human before final package.json.

Quantum Console namespace:
Likely QFSW.QC, but verify after import.

Odin namespace:
Sirenix.OdinInspector for runtime-safe attributes.
Sirenix.OdinInspector.Editor only inside Editor assembly if needed.

Overlay UI:
Prefer UI Toolkit where practical.
If UI Toolkit setup becomes too heavy for the first slice, use a minimal runtime-created uGUI overlay and document the reason.
```

---

## 6. Do Not Build Yet

Do not include these in Milestone 001 unless the first slice already compiles and runs:

- Cloud logging.
- Remote developer console.
- Crash reporting.
- Online bug report upload.
- Full JSON export.
- Full local log exporter.
- Full command registry metadata system.
- Full category filtering UI.
- Advanced profiler graphs.
- Full multiplayer diagnostics dashboard.
- Full sample scene polish.
- Full automated test suite.

These are Version 1 or later work. For this milestone, the goblin stays on a leash. 🧌

---

## 7. Target Folder Architecture

Create this first:

```text
Packages/com.geurts.gameforge.diagnostics/
├── package.json
├── README.md
├── CHANGELOG.md
├── Documentation~
│   └── Milestone001_ProjectSkeleton_FirstVerticalSlicePlan.md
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
└── Tests/
    ├── EditMode/
    └── PlayMode/
```

If package architecture is not ready, use this fallback:

```text
Assets/_Project/Bricks/GeurtsDiagnostics/
├── Runtime/
├── Editor/
├── Samples/
└── Documentation/
```

---

## 8. Required First-Slice Files

### 8.1 Package and Assembly Files

```text
package.json
README.md
CHANGELOG.md
Runtime/Geurts.GameForge.Diagnostics.Runtime.asmdef
Editor/Geurts.GameForge.Diagnostics.Editor.asmdef
```

### 8.2 Runtime Core

```text
Runtime/Core/GeurtsDiagnosticsManager.cs
```

### 8.3 Runtime Configuration

```text
Runtime/Configuration/GeurtsDiagnosticsSettings.cs
```

### 8.4 Runtime Logging

```text
Runtime/Logging/GeurtsLogger.cs
Runtime/Logging/GeurtsLogEntry.cs
Runtime/Logging/GeurtsLogSeverity.cs
Runtime/Logging/GeurtsLogCategory.cs
Runtime/Logging/GeurtsLogFormatter.cs
Runtime/Logging/GeurtsQuantumConsoleLogSink.cs
```

### 8.5 Runtime Console Commands

```text
Runtime/Console/GeurtsDiagnosticsCommands.cs
```

### 8.6 Runtime Performance

```text
Runtime/Performance/GeurtsPerformanceMonitor.cs
Runtime/Performance/GeurtsPerformanceSnapshot.cs
Runtime/Performance/GeurtsPerformanceOverlay.cs
Runtime/Performance/GeurtsPerformanceCommands.cs
```

### 8.7 Editor Setup and Validation

```text
Editor/Validation/GeurtsDiagnosticsSetupValidator.cs
Editor/Setup/GeurtsDiagnosticsMenuItems.cs
```

---

## 9. Build Sequence

### Phase 0: Dependency and Project Confirmation

#### HUMAN STEPS

1. Install **Quantum Console**.
2. Install **Odin Inspector**.
3. Confirm the Unity version.
4. Confirm the implementation path:
   - Preferred: `Packages/com.geurts.gameforge.diagnostics/`
   - Fallback: `Assets/_Project/Bricks/GeurtsDiagnostics/`
5. Confirm whether the project already has:
   - `Docs/GeurtsTechnicalGuidelines.md`
   - `Docs/GeurtsFolderStructureGuidelines.md`
   - `Docs/GeurtsAIAgentSetupGuidelines.md`
6. Open Unity once after installing dependencies.
7. Confirm whether Unity compiles before adding this brick.

#### AI STEPS

- Prepare the package skeleton.
- Leave assembly dependency names easy to patch if Quantum Console or Odin assembly names differ.
- Avoid writing optional features before dependencies compile.

#### Prompt For Myself

```text
You are implementing Brick 001: GeurtsDiagnostics for Geurts Game Forge.

Start with dependency-aware planning only.

Inputs:
- Unity version: [HUMAN PROVIDES]
- Implementation path: [Packages/ or Assets/_Project/]
- Quantum Console installed: [YES/NO]
- Odin Inspector installed: [YES/NO]
- Existing compile status: [PASS/FAIL]

Task:
Confirm the exact first implementation batch.
Do not write optional Version 1 features yet.
List any dependency or assembly-name risks before generating files.
```

---

### Phase 1: Package Skeleton

#### AI STEPS

Create:

```text
Packages/com.geurts.gameforge.diagnostics/
package.json
README.md
CHANGELOG.md
Documentation~
Runtime/
Editor/
Samples~
Tests/
```

Create assembly definitions:

```text
Runtime/Geurts.GameForge.Diagnostics.Runtime.asmdef
Editor/Geurts.GameForge.Diagnostics.Editor.asmdef
```

Initial assembly strategy:

- Runtime assembly references:
  - Unity runtime assemblies.
  - Quantum Console runtime assembly once verified.
  - Odin runtime-safe assembly once verified.
- Editor assembly references:
  - `Geurts.GameForge.Diagnostics.Runtime`.
  - Unity editor assemblies.
  - Odin editor assembly once verified.

#### HUMAN STEPS

1. Place the generated package into the Unity project.
2. Open Unity.
3. Let Unity compile.
4. Copy any `.asmdef` reference errors back to me.

#### Done When

- Unity sees the package.
- Assembly definitions appear in Unity.
- The project either compiles or produces dependency-specific errors we can patch.

#### Prompt For Myself

```text
Generate the Milestone 001 package skeleton for Brick 001: GeurtsDiagnostics.

Requirements:
- Use package path: Packages/com.geurts.gameforge.diagnostics/
- Include package.json, README.md, CHANGELOG.md.
- Include Runtime and Editor assembly definitions.
- Keep assembly references minimal and easy to patch.
- Do not create runtime scripts yet unless requested.
- Use Unity Package Manager conventions.
- Do not include cloud logging, crash reporting, or advanced profiler features.
- Output files in a downloadable zip and list all file paths.
```

---

### Phase 2: Runtime Data and Settings

#### AI STEPS

Create:

```text
Runtime/Configuration/GeurtsDiagnosticsSettings.cs
Runtime/Logging/GeurtsLogSeverity.cs
Runtime/Logging/GeurtsLogCategory.cs
Runtime/Performance/GeurtsPerformanceSnapshot.cs
```

`GeurtsDiagnosticsSettings` should include:

- Default mode.
- Log buffer capacity setting.
- Minimum severity.
- Performance overlay enabled by default.
- Overlay position.
- FPS display toggle.
- RAM display toggle.
- Network display toggle.
- Sampling interval.
- Overlay refresh interval.

Odin should group the settings using:

- `[TabGroup]`
- `[BoxGroup]`
- `[FoldoutGroup]`
- `[Button]` for safe actions only.
- `[ValidateInput]` where useful.
- `[Tooltip]` on serialized fields.

Enums must follow Geurts convention:

```csharp
public enum GEURTS_LOG_SEVERITY
{
    INFO,
    WARNING,
    ERROR
}
```

#### HUMAN STEPS

1. Import the generated files.
2. Let Unity compile.
3. Create or inspect the settings asset once menu items exist later.
4. Send compile errors if Odin namespace or enum references fail.

#### Done When

- Settings and data scripts compile.
- Odin attributes display correctly.
- No editor-only Odin namespaces are referenced from runtime scripts.

#### Prompt For Myself

```text
Generate the runtime data and settings scripts for Brick 001: GeurtsDiagnostics.

Files:
- Runtime/Configuration/GeurtsDiagnosticsSettings.cs
- Runtime/Logging/GeurtsLogSeverity.cs
- Runtime/Logging/GeurtsLogCategory.cs
- Runtime/Performance/GeurtsPerformanceSnapshot.cs

Rules:
- Every C# file starts with the required Geurts compliance comment.
- Use namespace Geurts.GameForge.Diagnostics.
- Use Odin Inspector attributes only where runtime-safe.
- Do not reference UnityEditor in runtime.
- Public methods require XML summaries.
- Serialized fields require [Tooltip].
- Class-level private fields use underscore prefix.
- Enum values use all caps with underscores.
- Keep settings simple enough for Milestone 001.
```

---

### Phase 3: Logging Spine

#### AI STEPS

Create:

```text
Runtime/Logging/GeurtsLogEntry.cs
Runtime/Logging/GeurtsLogFormatter.cs
Runtime/Logging/GeurtsQuantumConsoleLogSink.cs
Runtime/Logging/GeurtsLogger.cs
Runtime/Core/GeurtsDiagnosticsManager.cs
```

Minimum flow:

```text
GeurtsDiagnosticsManager.Awake()
→ GeurtsLogger.LogInfo("GeurtsDiagnostics initialised.", GEURTS_LOG_CATEGORY.DIAGNOSTICS)
→ GeurtsLogEntry
→ GeurtsLogFormatter
→ GeurtsQuantumConsoleLogSink
→ Quantum Console
```

Implementation notes:

- `GeurtsLogger` should be the public facade for future bricks.
- Do not call `Debug.Log` as normal output.
- The Quantum Console sink can use direct Quantum Console API calls once verified.
- If the exact Quantum Console log output API is unknown, isolate the call in `GeurtsQuantumConsoleLogSink` so only one file needs patching.
- Include a minimal sink registration path:
  - `GeurtsDiagnosticsManager` creates/registers the Quantum Console sink.
  - `GeurtsLogger` forwards logs to the registered sink.

#### HUMAN STEPS

1. Import generated files.
2. Open Unity.
3. Let Unity compile.
4. Add `GeurtsDiagnosticsManager` to a test scene.
5. Enter Play Mode.
6. Open Quantum Console.
7. Check whether the boot log appears.
8. Paste any compile/runtime errors.

#### Done When

Quantum Console shows:

```text
[Diagnostics][Info] GeurtsDiagnostics initialised.
```

#### Prompt For Myself

```text
Generate the Milestone 001 logging spine for Brick 001: GeurtsDiagnostics.

Files:
- Runtime/Logging/GeurtsLogEntry.cs
- Runtime/Logging/GeurtsLogFormatter.cs
- Runtime/Logging/GeurtsQuantumConsoleLogSink.cs
- Runtime/Logging/GeurtsLogger.cs
- Runtime/Core/GeurtsDiagnosticsManager.cs

Goal:
In Play Mode, GeurtsDiagnosticsManager initialises and sends:
[Diagnostics][Info] GeurtsDiagnostics initialised.
to Quantum Console.

Rules:
- Use GeurtsLogger as the only public logging facade.
- Route runtime diagnostic output through Quantum Console.
- Do not build full log export yet.
- Do not build full filters yet.
- Keep Quantum Console calls isolated in GeurtsQuantumConsoleLogSink.
- Every script includes the required Geurts compliance comment.
- Public methods have XML summaries.
- Serialized fields have tooltips.
- Avoid per-frame allocation.
```

---

### Phase 4: Diagnostics Commands

#### AI STEPS

Create:

```text
Runtime/Console/GeurtsDiagnosticsCommands.cs
```

Minimum commands:

```text
Diagnostics.Help
Diagnostics.TestInfoLog
```

Expected behaviour:

- `Diagnostics.Help` prints the available Milestone 001 diagnostics commands.
- `Diagnostics.TestInfoLog` emits a test info log through `GeurtsLogger`.

Command rules:

- Full words only.
- PascalCase.
- Category prefix.
- No abbreviations.
- Sensitive test commands can be labelled or grouped for Developer Mode later, but full mode-gating can wait until after the first slice compiles.

#### HUMAN STEPS

1. Enter Play Mode.
2. Open Quantum Console.
3. Run:

```text
Diagnostics.Help
Diagnostics.TestInfoLog
```

4. Confirm help output appears.
5. Confirm test log appears.
6. Paste any command registration or attribute errors.

#### Done When

Both commands work in Quantum Console.

#### Prompt For Myself

```text
Generate the Milestone 001 diagnostics command script for Brick 001: GeurtsDiagnostics.

File:
- Runtime/Console/GeurtsDiagnosticsCommands.cs

Commands:
- Diagnostics.Help
- Diagnostics.TestInfoLog

Rules:
- Use Quantum Console command attributes after verifying the installed API.
- Commands must use full words, PascalCase, and category prefixes.
- Commands must call GeurtsLogger, not Debug.Log.
- Keep mode filtering minimal for this milestone.
- Isolate any API-specific Quantum Console usage for easy patching.
- Include required Geurts compliance comment.
- Public methods need XML summaries.
```

---

### Phase 5: Performance Monitor and Overlay

#### AI STEPS

Create:

```text
Runtime/Performance/GeurtsPerformanceMonitor.cs
Runtime/Performance/GeurtsPerformanceOverlay.cs
Runtime/Performance/GeurtsPerformanceCommands.cs
```

Minimum metrics:

- FPS.
- RAM usage.
- Network values displayed as `Unavailable`.

Minimum commands:

```text
Performance.ToggleStats
Performance.SetPosition TopRight
```

Overlay rules:

- Enabled by default.
- Small.
- Readable.
- Non-invasive.
- Supports at least TopRight in the first slice.
- Structure should allow all four positions later:
  - TopLeft
  - TopRight
  - BottomLeft
  - BottomRight

Performance rules:

- Use sampling intervals.
- Do not rebuild overlay every frame unless unavoidable.
- Avoid unnecessary allocations.
- Keep string formatting controlled.

#### HUMAN STEPS

1. Enter Play Mode.
2. Open Quantum Console.
3. Run:

```text
Performance.ToggleStats
Performance.SetPosition TopRight
```

4. Confirm overlay appears/disappears.
5. Confirm TopRight position works.
6. Confirm FPS and RAM appear.
7. Confirm network fields show `Unavailable`.
8. Paste any UI/runtime errors.

#### Done When

The overlay appears and responds to the required commands.

#### Prompt For Myself

```text
Generate the Milestone 001 performance monitor and overlay for Brick 001: GeurtsDiagnostics.

Files:
- Runtime/Performance/GeurtsPerformanceMonitor.cs
- Runtime/Performance/GeurtsPerformanceOverlay.cs
- Runtime/Performance/GeurtsPerformanceCommands.cs

Required commands:
- Performance.ToggleStats
- Performance.SetPosition TopRight

Required display:
- FPS
- RAM usage
- Network ping: Unavailable
- Packet loss: Unavailable
- Upload rate: Unavailable
- Download rate: Unavailable

Rules:
- Use configurable sampling and overlay refresh intervals.
- Avoid unnecessary per-frame allocations.
- Prefer UI Toolkit if practical for runtime package setup.
- If UI Toolkit needs too much asset setup for the first slice, use minimal uGUI and document the reason in comments.
- Route command output through GeurtsLogger or Quantum Console-safe output.
- Include required Geurts compliance comment.
- Public methods need XML summaries.
- Serialized fields need tooltips.
```

---

### Phase 6: Odin Editor Setup and Validation

#### AI STEPS

Create:

```text
Editor/Validation/GeurtsDiagnosticsSetupValidator.cs
Editor/Setup/GeurtsDiagnosticsMenuItems.cs
```

Minimum menu items:

```text
Geurts Game Forge/Diagnostics/Create Default Diagnostics Settings
Geurts Game Forge/Diagnostics/Create Diagnostics Manager
Geurts Game Forge/Diagnostics/Validate Setup
```

Minimum validation checks:

- Quantum Console type or assembly is available.
- Odin Inspector type or assembly is available.
- Settings asset exists.
- Diagnostics manager exists in scene or prefab path.
- Runtime assembly compiles.
- Editor assembly compiles.

Editor-only rules:

- Editor scripts may reference `UnityEditor`.
- Runtime scripts must not reference `UnityEditor`.
- Odin editor namespaces stay inside the Editor assembly.

#### HUMAN STEPS

1. Import editor files.
2. Open Unity.
3. Run:

```text
Geurts Game Forge/Diagnostics/Create Default Diagnostics Settings
Geurts Game Forge/Diagnostics/Create Diagnostics Manager
Geurts Game Forge/Diagnostics/Validate Setup
```

4. Confirm settings asset is created.
5. Confirm manager is created or added.
6. Confirm validation output is understandable.
7. Paste any editor compile or menu errors.

#### Done When

The setup menu can create assets and validate the basic scene setup.

#### Prompt For Myself

```text
Generate the Milestone 001 editor setup and validation scripts for Brick 001: GeurtsDiagnostics.

Files:
- Editor/Validation/GeurtsDiagnosticsSetupValidator.cs
- Editor/Setup/GeurtsDiagnosticsMenuItems.cs

Menu items:
- Geurts Game Forge/Diagnostics/Create Default Diagnostics Settings
- Geurts Game Forge/Diagnostics/Create Diagnostics Manager
- Geurts Game Forge/Diagnostics/Validate Setup

Rules:
- Editor scripts may use UnityEditor.
- Runtime scripts must not use UnityEditor.
- Use Odin only where useful and safe.
- Validation output should be clear and actionable.
- Setup actions may create missing folders but must not delete, move, overwrite, or rename unrelated files.
- Include required Geurts compliance comment.
- Public methods need XML summaries.
```

---

### Phase 7: First Full Smoke Test

#### HUMAN STEPS

Run this test exactly after the first generated batch compiles.

1. Open Unity.
2. Open the test scene.
3. Ensure there is one `GeurtsDiagnosticsManager`.
4. Enter Play Mode.
5. Open Quantum Console.
6. Confirm boot log appears:

```text
[Diagnostics][Info] GeurtsDiagnostics initialised.
```

7. Run:

```text
Diagnostics.Help
Diagnostics.TestInfoLog
Performance.ToggleStats
Performance.SetPosition TopRight
```

8. Confirm:
   - Help output appears.
   - Test info log appears.
   - Overlay toggles.
   - Overlay moves to TopRight.
   - FPS appears.
   - RAM usage appears.
   - Network metrics show `Unavailable`.
9. Exit Play Mode.
10. Send me:
    - Any compiler errors.
    - Any runtime errors.
    - A screenshot if the overlay is ugly or misplaced.
    - Notes on anything that worked.

#### AI STEPS

- Patch compiler errors.
- Patch command registration issues.
- Patch overlay layout issues.
- Patch assembly references.
- Keep fixes narrow.
- Do not start Version 1 extras during bug fixing.

#### Prompt For Myself

```text
Patch Milestone 001 based on Unity feedback.

Inputs:
- Compiler errors:
[PASTE ERRORS]
- Runtime errors:
[PASTE ERRORS]
- Behaviour notes:
[PASTE NOTES]

Rules:
- Fix only issues blocking Milestone 001.
- Do not expand scope into full Version 1.
- Preserve Geurts coding standards.
- Keep runtime/editor separation clean.
- If Quantum Console or Odin assembly names are wrong, patch asmdefs and using statements.
- Return changed files only unless a full regenerated package is safer.
```

---

## 10. Milestone Quality Gate

Before calling Milestone 001 done, verify:

### Code Quality

- [ ] Every C# script starts with:

```csharp
// IMPORTANT: This script must comply with Docs/GeurtsTechnicalGuidelines.md and folder placement rules in Docs/GeurtsFolderStructureGuidelines.md.
```

- [ ] Public methods have XML summaries.
- [ ] Serialized fields have tooltips.
- [ ] Class-level private fields use underscore prefixes.
- [ ] Enums use all caps with underscores.
- [ ] Runtime scripts do not reference `UnityEditor`.
- [ ] Editor scripts are inside the Editor assembly.
- [ ] Commands use full words and category prefixes.
- [ ] Runtime logs route through `GeurtsLogger`.

### Runtime Behaviour

- [ ] Manager initialises once.
- [ ] Boot log appears in Quantum Console.
- [ ] `Diagnostics.Help` works.
- [ ] `Diagnostics.TestInfoLog` works.
- [ ] `Performance.ToggleStats` works.
- [ ] `Performance.SetPosition TopRight` works.
- [ ] Overlay shows FPS.
- [ ] Overlay shows RAM usage.
- [ ] Network metrics show `Unavailable`.

### Scope Control

- [ ] No cloud logging.
- [ ] No crash reporting.
- [ ] No remote console.
- [ ] No advanced profiler graphs.
- [ ] No full multiplayer dashboard.
- [ ] No speculative systems beyond the first slice.

---

## 11. Likely Issue Log

| Issue | Likely Cause | Fix Strategy |
|---|---|---|
| Quantum Console namespace fails | Asset namespace or asmdef name differs | Patch `using` statements and asmdef references. |
| Odin namespace fails | Odin assembly reference missing | Patch asmdef references or move Odin-heavy code to editor. |
| Runtime asmdef fails because of editor code | `UnityEditor` leaked into Runtime | Move script to Editor folder or wrap properly. |
| Commands do not appear | Quantum Console command registration/attributes incorrect | Patch command attributes after checking installed API. |
| Overlay does not render | UI system setup issue | Use simpler runtime-created overlay for first slice. |
| Excess allocations in overlay | Text rebuilt every frame | Add refresh interval and cache strings. |
| Duplicate managers | Scene and bootstrap both create manager | Add singleton guard or setup validation warning. |

---

## 12. Prompt Pack: One-Shot Full Milestone Implementation

Use this when you want me to generate the complete first implementation batch in one go.

```text
Build Milestone 001: Project Skeleton + First Vertical Slice for Brick 001: GeurtsDiagnostics.

Source documents:
- Docs/Bricks/Brick001_GeurtsDiagnostics_BrickScope.md
- Docs/GeurtsTechnicalGuidelines.md

Target:
Create a Unity Package Manager package at:
Packages/com.geurts.gameforge.diagnostics/

Required dependencies:
- Quantum Console is required.
- Odin Inspector is required.

Milestone goal:
Prove this full spine:
GeurtsLogger -> GeurtsLogEntry -> GeurtsLogFormatter -> GeurtsQuantumConsoleLogSink -> Quantum Console -> Diagnostics.Help -> Performance.ToggleStats -> Performance Overlay

Minimum Play Mode result:
[Diagnostics][Info] GeurtsDiagnostics initialised.

Required commands:
- Diagnostics.Help
- Diagnostics.TestInfoLog
- Performance.ToggleStats
- Performance.SetPosition TopRight

Required first-slice files:
- package.json
- README.md
- CHANGELOG.md
- Runtime/Geurts.GameForge.Diagnostics.Runtime.asmdef
- Editor/Geurts.GameForge.Diagnostics.Editor.asmdef
- Runtime/Core/GeurtsDiagnosticsManager.cs
- Runtime/Configuration/GeurtsDiagnosticsSettings.cs
- Runtime/Logging/GeurtsLogger.cs
- Runtime/Logging/GeurtsLogEntry.cs
- Runtime/Logging/GeurtsLogSeverity.cs
- Runtime/Logging/GeurtsLogCategory.cs
- Runtime/Logging/GeurtsLogFormatter.cs
- Runtime/Logging/GeurtsQuantumConsoleLogSink.cs
- Runtime/Console/GeurtsDiagnosticsCommands.cs
- Runtime/Performance/GeurtsPerformanceMonitor.cs
- Runtime/Performance/GeurtsPerformanceSnapshot.cs
- Runtime/Performance/GeurtsPerformanceOverlay.cs
- Runtime/Performance/GeurtsPerformanceCommands.cs
- Editor/Validation/GeurtsDiagnosticsSetupValidator.cs
- Editor/Setup/GeurtsDiagnosticsMenuItems.cs

Implementation rules:
- Every Unity C# script must start with the required Geurts compliance comment.
- Follow Geurts coding standards.
- Public methods need XML summaries.
- Serialized fields need tooltips.
- Class-level private fields use underscore prefixes.
- Enums use all caps with underscores.
- Runtime scripts must not reference UnityEditor.
- Editor scripts must be under Editor.
- Use Quantum Console for runtime logs and commands.
- Use Odin Inspector for settings and editor setup.
- Keep Quantum Console API calls isolated for easy patching.
- Avoid unnecessary per-frame allocations.
- Do not build cloud logging, crash reporting, remote console, or advanced profiler graphs.
- Output a downloadable zip and list all generated files.
```

---

## 13. Prompt Pack: Compiler Repair Pass

Use this after Unity shows errors.

```text
Repair Milestone 001: GeurtsDiagnostics.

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
- Return changed files and explain each fix briefly.
```

---

## 14. Prompt Pack: Runtime Behaviour Repair Pass

Use this after code compiles but the runtime behaviour is wrong.

```text
Patch Milestone 001 runtime behaviour.

Current status:
- Compiles: [YES/NO]
- Boot log appears: [YES/NO]
- Diagnostics.Help works: [YES/NO]
- Diagnostics.TestInfoLog works: [YES/NO]
- Performance.ToggleStats works: [YES/NO]
- Performance.SetPosition TopRight works: [YES/NO]
- Overlay appears: [YES/NO]
- FPS appears: [YES/NO]
- RAM appears: [YES/NO]
- Network shows Unavailable: [YES/NO]

Errors or observations:
[PASTE NOTES]

Rules:
- Fix only Milestone 001 blockers.
- Do not add Version 1 extras.
- Keep code simple, readable, and extensible.
- Return only changed files unless the dependency graph requires a full package refresh.
```

---

## 15. Prompt Pack: Scope Guard

Use this when the implementation starts getting too chonky.

```text
Review the current GeurtsDiagnostics Milestone 001 implementation for scope creep.

Goal:
Keep only the project skeleton and first vertical slice.

Allowed:
- Package skeleton
- Runtime/editor asmdefs
- Settings asset
- Logger
- Log entry
- Formatter
- Quantum Console sink
- Diagnostics.Help
- Diagnostics.TestInfoLog
- Performance monitor
- Performance overlay
- Performance.ToggleStats
- Performance.SetPosition TopRight
- Minimal editor setup/validation

Not allowed yet:
- Cloud logging
- Crash reporting
- Remote console
- Full JSON export
- Full command registry
- Advanced profiler graphs
- Full multiplayer diagnostics
- Full bug report packaging

Output:
- Keep list
- Cut list
- Fix recommendations
```

---

## 16. Recommended Next Action

Use the **One-Shot Full Milestone Implementation** prompt when ready.

Before that, complete these **HUMAN STEPS**:

1. Confirm Quantum Console is installed.
2. Confirm Odin Inspector is installed.
3. Confirm Unity version.
4. Confirm package path.
5. Confirm the project compiles before adding the brick.

After that, the implementation can begin cleanly.
