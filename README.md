# Geurts Game Forge Diagnostics

See [release capabilities and supported AI usage](Documentation~/AIUsability.md) for operation inputs and [this release validation](Documentation~/AIUsabilityValidation.json) for tested scope. Older fixture counts below are historical evidence and do not certify this release.

This release requires **God 0.50.0**. Optional peer integrations retain their existing boundaries.

Version **0.11.24** has a Unity **6000.6.3f1** package minimum and was verified on **6000.6.10f1**. Standalone package `com.geurts.gameforge.diagnostics`; God **0.50.0** is its only brick dependency. Licensed Odin Inspector and Quantum Console are required external libraries and are not bundled.

Diagnostics extends the real Quantum Console with grouped Player/Developer channels, topic/severity filtering, paged temporary history, on-demand health checks, read-only inspection, gameplay cheat-session controls and six actual Windows performance metrics. Its runtime console uses dark panels and green active states, with labelled Channel, Views and Logs groups, short explanations, and an explicit Fullscreen/Restore button. Fullscreen expands the console inside its existing canvas and restores its previous window without changing the game's screen mode. The diagonal native grip remains a resize handle.

Its Odin Editor window shares the same God-owned service and uses the shared dark sci-fi interface with green accents. Editor windows reuse God's public `ForgeEditorTheme`; Forge-owned inspectors use its `ForgeThemedEditor` base, preserving Odin configuration and validation. Runtime styling stays local to the Diagnostics extension and adds no Editor dependency or game-authored UI theme requirement.

The Editor window and current/migration inspectors use boxed collapsible sections. Visible tab summaries and closed headers show severity text and distinct icons; preferences use cached read-only rules against actual values. God uses the same optional owner-provided settings rules. Ordinary invalid values explain corrections inline without Console spam. Runtime preference normalization and explicit saves retain their supported behavior; validation itself does not normalize or write data. Health summaries show the last requested results and never start checks automatically. Retained legacy assets explain their migration scope and no longer silently repair ignored data on validation; their explicit Reset action supports Undo.

Owner windows dispose their caches and Odin property trees on close, reload and quit, and avoid recreating resources during late drawing. See [Authoring Validation](Documentation~/AuthoringValidation.md) for scoped evidence and remaining native appearance/physical acceptance.

New Diagnostics windows prefer 1000 Ã— 760, reduced to fit the main Unity Editor where space permits, subject to the existing 480 Ã— 440 minimum. An already-open window keeps its size and docking; windows remain resizable.

Both consoles offer **Select text** in Logs. It holds a read-only snapshot of the current loaded page so you can drag across records, use Shift with navigation keys, or press Ctrl+A then Ctrl+C. Literal markup and expanded details are copied as plain text. Capture continues while you select. **Exit selection** returns to normal history without changing Pause logs; changing channel, filters, page or view also ends selection. Use Ctrl+V in the runtime command field or another editable field. Pasting never changes stored output or executes a command by itself. Runtime pages exceeding 12,000 rendered lines show an explanation instead of a partial selection; lower the History loaded limit or collapse expanded details and try again.

Diagnostics runtime hosts now belong to the ordinary retained bootstrap scene. The configured scene-owned console is obtained through God's `DeveloperConsoleBridge.CurrentConsole`, with Quantum Console Singleton Mode disabled. Existing projects use Diagnostics Console Setup after manual installation; package updates preserve saved scenes. Isolated native Editor and Windows Mono/IL2CPP integration checks passed; see [the scoped validation report](Documentation~/BootstrapOwnershipValidation.md) for exact evidence and remaining acceptance.

## Start here

Import the licensed tools, then use Unity Package Manager's **Install package from git URL** to install God first, then Diagnostics, using each current compatible release's immutable Git source from the [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). God minimum requirements remain explicit in the release context. Enable Diagnostics in **Tools â†’ Geurts Game Forge â†’ Game Forge God**. Acquire compatible Commandments through God, complete the separate Build Forge bootstrap, then open **Tools > Geurts Game Forge > Diagnostics Console Setup**. Import missing TMP resources with its separate explicit prerequisite action, then review implantation into saved SCN_BigBang. The passive Companion adapter is optional. Play from BigBang and press tilde/backquote. The console is available in release players. **Tools â†’ Geurts Game Forge â†’ Diagnostics** opens the Odin window.

Read the [Setup guide](Documentation~/GeurtsDiagnostics_SetupGuide.md) and [Command reference](Documentation~/GeurtsDiagnostics_CommandReference.md). Generic integration contracts belong to the authoritative documentation repository's manifest-selected Diagnostics Technique.

## Shared integration

Project code calls `ForgeLog` in God, without a hard Diagnostics dependency:

```csharp
ForgeLog.RegisterTopics("Inventory", "Rewards");
ForgeLog.Info("Reward granted.", FORGE_AUDIENCE.PLAYER, item, "Inventory", "Rewards");
```

Forge messages go directly to Diagnostics capture and are never mirrored to Unity. Missing, stopped or faulted Diagnostics drops those messages without a logging fallback. Guard expensive message formatting with ForgeLog.CaptureAvailable. External Unity/vendor output keeps its native route once and can be captured as Developer records; a failed adapter is reported independently. God's read-only command-policy fallback gate remains separate from logging.

Diagnostics reuses its topic-name lookup between ticks while registered names and configured entries are stable. Late registrations and direct changes to configured topic names are still picked up on the next tick.

Player shows only explicitly Player-classified records; Developer shows both. Both tabs are freely switchable, not authentication boundaries. First launch selects Player with no topics, Info override off and Warning/Error on. Selected topics match ANY. Responses remain visible through filters and display pause and return runtime presentation to latest Logs.

Register actual checks, read-only values and networking facts through `ForgeDiagnostics`, owning tokens with `BrickContext.Own`. Games use `IForgeGameplaySession` for explicit Begin/End, sticky cheats, pure zone preflight/commit and save provenance. The importable **Basic Diagnostics Setup** sample demonstrates real coin, zone and save state without adding frameworks.

## Lifetime and performance

The history writer streams consecutive records into the temporary file and flushes completed capture batches. Short history pages can start near the requested cursor using sparse file checkpoints. Temporary on-disk history lasts for one application launch, across scenes, gameplay sessions and disable/enable. Stop drains all accepted messages; application-context exit removes only its owned file. The default loaded cap is 1,000 matching original records per channel. In Logs, use **Older** and **Newer** to page or **Latest** to jump to the current display boundary. Paging skips newer records when reading older sections. While display is paused, history reads skip newer blocks without a response visible in the selected channel. Capture and retention continue during pause. Grouping combines consecutive matching records without deleting occurrences. Keep a finite limit when working with large histories to bound the loaded records and rendered rows.

Six independent overlay toggles: FPS, process working-set RAM, PC physical RAM, actual GPU utilization, dedicated/shared graphics memory, and current-server ping (0 ms disconnected). The overlay automatically fits enabled content, can be dragged and resized at runtime, and persists its manual layout. In **Metrics**, the **Background transparency** slider ranges from **0% solid** to **100% clear**, previews immediately and saves between launches. Its default is 12%, preserving the previous appearance. Metric text and drag/resize handles stay readable. The same preference is available in the Editor's Performance overlay settings; resetting size and position leaves transparency unchanged. Native Windows sampling runs away from the main thread; unavailable data is labelled honestly. No frame-time/error-count overlays or diagnostic export commands exist.

Testing override is compiled only for Editor or `GGF_INTERNAL_TESTS`, visibly labelled, and never bypasses host/server authority. Developer tab alone grants no override. Ending gameplay releases Diagnostics' owned simulation pause without cleaning old saves.

Legacy manager/logger/sink/settings types are compatibility surfaces only; God alone starts/stops the service. Historical milestone plans are superseded. Users install published updates manually; catalogue publication does not update their installed project packages.

New controlled creation follows the current Naming registry; existing assets, scene objects, prefab identities and displayed labels stay preserved. See [historical0.9.1 naming acceptance](Documentation~/NamingPreservationValidation.md) for exact source, native workflow and Windows evidence. Historical authoring records retain their originally tested revisions.

Diagnostics0.9.2 makes newly owned sibling names distinguishable, retaining original record text/controls/vendor identities. Native74/74, consolePlay11/11 and fresh Windows peer34/console142 checks pass; see [historical owned naming validation](Documentation~/OwnedNamingValidation.md).

Diagnostics 0.11.2 owns explicit saved-bootstrap console installation, configuration, input cooperation and capture-only logging. That release used God for shared lifecycle, neutral capture contracts and authoring presentation. Install the compatible pair manually; existing preferences, console references and scene contents are preserved.

See [historical preferences layout validation](Documentation~/PreferencesLayoutValidation.md) for its original geometry checks, and [integrated setup](Documentation~/IntegratedSetup.md) for that earlier integration.

## Help for console setup and migration

Use the standalone Diagnostics Console Setup window for scene implantation, resource prerequisites and conflict explanations. The bridge inspector explains gameplay-input bindings. No console, resources or scene changes occur merely by opening a window or enabling Diagnostics. The runtime owner releases its callbacks, presentation accessor and input lease when stopped. See [integrated setup](Documentation~/IntegratedSetup.md) for its original evidence and the [Setup guide](Documentation~/GeurtsDiagnostics_SetupGuide.md) for current instructions.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.diagnostics",
  "packageVersion": "0.11.24",
  "dependencies": {
    "com.geurts.gameforge.god": "0.50.0",
    "com.unity.modules.uielements": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->

Use [practical game integration](Documentation~/GameIntegration.md) for setup, use, failure handling and cleanup.
