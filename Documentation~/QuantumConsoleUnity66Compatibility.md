# Quantum Console Unity 6.6 compatibility

**Version:** 0.11.11

## Supported baseline and ownership

Diagnostics supports separately licensed Quantum Console 2.6.7 with the Geurts-maintained `quantum_console_267_unity_66` compatibility profile 2.0.0. This Geurts-maintained integration repair ships bounded edits for a separately acquired copy of the library. Odin Inspector and Quantum Console remain required separately acquired libraries. No warning suppression, console replacement or assembly exclusion is used.

The eight-file repair replaces deprecated Unity object discovery, uses `CurrentAssemblies.GetLoadedAssemblies()` for the current assembly context and checks `Debug.isDebugBuild` at runtime for player support state. It retains active-only discovery, alphanumeric all-target ordering, parser/suggestor behavior and earlier-Unity conditional branches. Single-target discovery selects any eligible active object; Unity no longer promises historical instance-ID ordering.

## Explicit repair

Close Unity for the selected project. From the owning Git source, run the command below with that project's actual licensed QC **Source** directory. The default is read-only; inspect its reported eight pending files, then repeat with `-Apply` only for an authorized repair.

```powershell
& './Tools~/RepairQuantumConsoleUnity66.ps1' -ProjectRoot 'C:/YourProject' -QuantumConsoleSource 'C:/YourProject/Assets/Plugins/QFSW/Quantum Console/Source'
& './Tools~/RepairQuantumConsoleUnity66.ps1' -ProjectRoot 'C:/YourProject' -QuantumConsoleSource 'C:/YourProject/Assets/Plugins/QFSW/Quantum Console/Source' -SourceVersion '2.6.7' -Apply
```

The tool checks the 227 required source and assembly members and requires a single exact context for each reviewed edit. Confirm the acquired library's version and supply it with `-SourceVersion` when applying. The tool preserves unrelated edits outside reviewed contexts, UTF-8 BOMs, and the existing `.meta` files and GUIDs. An unknown, duplicated or partially repaired context stops the operation before writing. An already repaired file is skipped. Originals are retained under `Library/GeurtsDiagnostics/CompatibilityBackups`. The report lists completed files and backup location if a write fails. Linked paths, out-of-project sources, unsupported Editor versions and a Unity project lock are rejected.

A pre-existing compile failure cannot be repaired by an Editor assembly that cannot load. This one-time external host action is the narrow setup exception; normal console implantation, controls and use remain available through Diagnostics' Editor UI without editing C#. Never run this tool automatically during package registration, setup, Update or project startup. No live project is repaired or updated by publishing this release.

Reopen Unity and compile with warnings-as-errors. The [current validation record](AIUsabilityValidation.json) identifies the tested source and dependencies. The Unity 6000.6.10f1 disposable fixture also includes the exact Compatibility Git release recorded alongside the tested sources. Its QC profile also covers two dynamic-code assembly APIs.

## TMP resource shaders

Unity uGUI 2.6.0 TMP Essential Resources also contain the deprecated `enable_d3d11_debug_symbols` directive in two imported shaders. For the verified Unity 6.6 baseline, the same explicit tool supports `text_mesh_pro_ugui_260_unity_66` profile 2.0.0 for resources that still contain the reviewed pragmas. With Unity closed, review then apply it only to the imported Assets shader directory:

```powershell
& './Tools~/RepairQuantumConsoleUnity66.ps1' -ProjectRoot 'C:/YourProject' -TextMeshProShaders 'C:/YourProject/Assets/TextMesh Pro/Shaders' -Library TextMeshPro
& './Tools~/RepairQuantumConsoleUnity66.ps1' -ProjectRoot 'C:/YourProject' -TextMeshProShaders 'C:/YourProject/Assets/TextMesh Pro/Shaders' -Library TextMeshPro -SourceVersion '2.6.0' -Apply
```

This changes only the supported pragma spelling to `enable_debug_symbols`, retaining debug-symbol generation, shader logic, source encoding and metadata. A different resource revision without the reviewed contexts is refused. Where the deprecated directives are already absent, compile the assets directly. It does not suppress a warning or remove debug information. See [Unity's deprecation notice](https://unity.com/releases/editor/alpha/6000.6.0a7). Apply this resource repair after native TMP import and before the strict Windows builds. No shader is replaced or automatically patched by console installation.

Unity separately tracks [UUM-145600](https://issuetracker.unity3d.com/issues/textmeshpro-warnings-are-thrown-after-building-ar-mobile-vr-and-mixed-reality-projects): initial IL2CPP conversion can report three TMP method-splitting warnings that are absent on a repeat build. This repair does not fix or suppress that engine regression. Retain the failed strict report and distinguish final incremental acceptance from warning-free cold-build acceptance; the final build must still pass the unchanged zero-warning gate.

## Release verification

Verify the current release in a disposable Unity 6000.6.10f1 project using the source pins and repaired licensed dependencies recorded in the [current validation record](AIUsabilityValidation.json). Run the native Diagnostics history, console text and integration recipe checks. The strict compiler replay covers every response in the resolved Editor graph with default diagnostics and warnings treated as errors. The release gate checks source-matched functional and compiler evidence. The [foreground record](ConsoleForegroundReleaseValidation.json) retains the original Windows build and player results for the earlier release.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.diagnostics",
  "packageVersion": "0.11.11",
  "dependencies": {
    "com.geurts.gameforge.god": "0.38.3",
    "com.unity.modules.uielements": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
