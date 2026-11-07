# Quantum Console Unity 6.6 compatibility

**Version:** 0.11.4

## Supported baseline and ownership

Diagnostics 0.11.4 supports separately licensed Quantum Console 2.6.7 with the Geurts-maintained `quantum_console_267_unity_66` compatibility profile 1.0.0. This is an explicitly applied integration repair, not an official QFSW release. The package contains only bounded edits and fingerprints, never the complete commercial library, fonts, themes or prefabs. Odin Inspector and Quantum Console remain required separately acquired libraries. No warning suppression, console replacement or assembly exclusion is used.

The eight-file repair replaces deprecated Unity object discovery, uses `CurrentAssemblies.GetLoadedAssemblies()` for the current assembly context and checks `Debug.isDebugBuild` at runtime for player support state. It retains active-only discovery, alphanumeric all-target ordering, parser/suggestor behavior and earlier-Unity conditional branches. Single-target discovery selects any eligible active object; Unity no longer promises historical instance-ID ordering.

## Explicit repair

Close Unity for the selected project. From the owning Git source, run the command below with that project's actual licensed QC **Source** directory. The default is read-only; inspect its reported eight pending files, then repeat with `-Apply` only for an authorized repair.

```powershell
& './Tools~/RepairQuantumConsoleUnity66.ps1' -ProjectRoot 'C:/YourProject' -QuantumConsoleSource 'C:/YourProject/Assets/Plugins/QFSW/Quantum Console/Source'
& './Tools~/RepairQuantumConsoleUnity66.ps1' -ProjectRoot 'C:/YourProject' -QuantumConsoleSource 'C:/YourProject/Assets/Plugins/QFSW/Quantum Console/Source' -Apply
```

The tool verifies all 227 known source/assembly inputs before any write. Unknown versions or local source edits abort without changing files. It edits only the eight reviewed sources, retains UTF-8 BOM/newlines and every `.meta`/GUID, then verifies the writes. Rerunning an already repaired installation changes nothing. Linked paths, targets outside the selected project's Assets, older/unknown Editor versions and an active Unity lock are rejected. A write failure reports the completed paths for review; no rollback is implied.

A pre-existing compile failure cannot be repaired by an Editor assembly that cannot load. This one-time external host action is the narrow setup exception; normal console implantation, controls and use remain available through Diagnostics' Editor UI without editing C#. Never run this tool automatically during package registration, setup, Update or project startup. No live project is repaired or updated by publishing this release.

Reopen Unity, compile with warnings-as-errors and use the [foreground release evidence](ConsoleForegroundReleaseValidation.json) for the exact tested dependencies, source and actual acceptance. Native/player validation must use the repaired licensed sources; historical private test profiles do not authorize deployment.

## TMP resource shaders

Unity uGUI 2.6.0 TMP Essential Resources also contain the deprecated `enable_d3d11_debug_symbols` directive in two imported shaders. For the verified Unity 6.6 baseline, the same explicit tool supports `text_mesh_pro_ugui_260_unity_66` profile 1.0.0. With Unity closed, review then apply it only to the imported Assets shader directory:

```powershell
& './Tools~/RepairQuantumConsoleUnity66.ps1' -ProjectRoot 'C:/YourProject' -TextMeshProShaders 'C:/YourProject/Assets/TextMesh Pro/Shaders' -Library TextMeshPro
& './Tools~/RepairQuantumConsoleUnity66.ps1' -ProjectRoot 'C:/YourProject' -TextMeshProShaders 'C:/YourProject/Assets/TextMesh Pro/Shaders' -Library TextMeshPro -Apply
```

This changes only the supported pragma spelling to `enable_debug_symbols`, retaining debug-symbol generation, shader logic, source encoding and metadata. Unknown shader inputs are preserved and rejected. It does not suppress a warning or remove debug information. See [Unity's deprecation notice](https://unity.com/releases/editor/alpha/6000.6.0a7). Apply this resource repair after native TMP import and before the strict Windows builds. No shader is replaced or automatically patched by console installation.

Unity separately tracks [UUM-145600](https://issuetracker.unity3d.com/issues/textmeshpro-warnings-are-thrown-after-building-ar-mobile-vr-and-mixed-reality-projects): initial IL2CPP conversion can report three TMP method-splitting warnings that are absent on a repeat build. This repair does not fix or suppress that engine regression. Retain the failed strict report and distinguish final incremental acceptance from warning-free cold-build acceptance; the final build must still pass the unchanged zero-warning gate.

## Reproduce isolated acceptance

Use a short disposable Unity 6000.6.3f1 project, import licensed Odin 4.0.2.4 and QC 2.6.7, apply the explicit repair, and resolve God, Diagnostics and the official Steamworks.NET prerequisite from the exact Git pins recorded in the evidence. Native Steam initialization is not used. Copy current Commandments into the fixture and enable warnings-as-errors through `Assets/csc.rsp` containing `-warnaserror+`. Include God and Diagnostics in manifest `testables`.

Copy the exact [player probe](../Tools~/Validation/ConsoleForegroundPlayerProbe.cs) into a disposable runtime assembly referencing God, Diagnostics Runtime, QFSW.QC, Unity.ugui, Unity.TextMeshPro and Unity.InputSystem. Copy the exact [build helper](../Tools~/Validation/ConsoleForegroundBuild.cs) into the Diagnostics EditModeTests assembly using an `.asmref`; this intentionally uses the owner's tested internal scene authoring. Mark the fixture root with `ConsoleForegroundValidation.marker`. The helper refuses any unmarked project. Do not import these tooling sources into a real game.

Invoke `Geurts.GameForge.Diagnostics.Editor.Tests.ConsoleForegroundBuild.Prepare` using `-batchmode -nographics -disable-audio -executeMethod`; omit `-quit` because native TMP import completes asynchronously. Preparation installs real TMP resources, configures both input backends for QC legacy keys plus the Input System EventSystem, creates the bootstrap/content scene pair with one configured licensed console and returns an explicit process exit.

Run the owner's focused Edit Mode tests and `DiagnosticsConsolePresentationTests` in actual Editor Play Mode with graphics enabled. Use `-runTests -testPlatform PlayMode -testResults <path>` without `-quit`; the existing real-prefab fixture verifies channel/layout/fullscreen behavior and the foreground case verifies later game UI, pointer routing, restoration and additive content unload. The [recorded results](ConsoleForegroundReleaseValidation.json) identify the exact executed methods and limits.

For Windows builds invoke `ConsoleForegroundBuild.MonoRelease`, `MonoDevelopment` or `Il2CppRelease` with `-batchmode -nographics -disable-audio -quit -executeMethod`. The helper requires strict builds with zero errors/warnings; IL2CPP uses High stripping. For rendered acceptance, launch each resulting player through [RunConsoleForegroundPlayer.ps1](../Tools~/Validation/RunConsoleForegroundPlayer.ps1) with `-ProjectRoot`, `-PlayerPath` and a fresh `-ReportDirectory` below the fixture Evidence/Players directory. Unity batch mode does not produce the required screenshot; this explicit launcher uses a separate unselected Windows desktop and enables background rendering without switching desktops, injecting desktop input or creating player windows on the original desktop. Audio is disabled from launch, the process is bounded, owned handles are released and timeout stops only the owned test player. Require exit code zero, `Passed: true` and the rendered screenshot. Synthetic pointer dispatch and rendered pixels are verified separately from physical-device or live-game acceptance.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.diagnostics",
  "packageVersion": "0.11.4",
  "dependencies": {
    "com.geurts.gameforge.god": "0.38.3",
    "com.unity.modules.uielements": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
