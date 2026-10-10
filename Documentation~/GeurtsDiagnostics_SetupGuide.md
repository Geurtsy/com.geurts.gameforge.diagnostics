# Diagnostics 0.11.0 setup

Use Unity 6000.6.3f1 with licensed Odin Inspector and Quantum Console imported. Historical isolated validation used Odin4.0.2.4 and QC2.6.7; older Unity6000.3 results are historical evidence. In Unity Package Manager, use **Install package from git URL** with [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json), then [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). Diagnostics0.11.0 requires God0.34.0 for shared Editor header layout; historical naming validation used God0.33.3; use the authoritative catalogue's immutable sources for specific releases. Git sources belong in the consuming project's manifest; package dependency versions stay semantic versions. See [Authoring Validation](AuthoringValidation.md) for exact checks and limitations.

The performance overlay fits enabled metric content automatically. Drag its top bar to reposition it or drag the bottom-left grip to choose a manual size. Manual layout persists; use the Metrics view's auto-fit toggle or reset action to return to content-sized defaults. In **Metrics**, move **Background transparency** from **0% solid** to **100% clear** for an immediate preview. It saves across launches and is also available in the Editor's Performance overlay preferences. The default 12% preserves the previous background; text and drag/resize handles retain their opacity. Resetting size and position does not reset transparency.

Enable Diagnostics in **Game Forge God**. Acquire the current Commandments snapshot through God's separate content action, with its displayed four-target confirmation; the passive Compatibility adapter is optional. Commandments 0.45.0 has folder definition 0.13.0 and content contract schema 3.0.0. Complete God's minimal bootstrap in **Build Forge**, then open **Tools → Geurts Game Forge → Diagnostics Console Setup**. Import missing TMP Essential Resources through its separate confirmed prerequisite action, then review implantation into saved SCN_BigBang. Existing incomplete resources require the native TextMeshPro repair path. Diagnostics configures the installed QC prefab and its panel without editing vendor sources. Save dirty target scenes first. Published packages and catalogue changes are installed manually; they do not rewrite saved scenes automatically.

Play from `SCN_BigBang`. Tilde/backquote toggles the single persistent console in all supported builds. Opening it suspends gameplay input maps, not simulation. Assign extra input assets on Diagnostics Console Bridge for input not managed by PlayerInput. Do not add competing EventSystems to destination scenes.

The runtime toolbar separates **Channel** (Player / Developer), **Views** (Logs, Filters, Health, Inspect, Metrics, History, Session) and **Logs** actions (Pause logs, Older, Newer, Latest, Select text, Help). Green text and an underline identify the selected channel and view; the explanation below the controls describes each view. Filters selects topics and severity overrides for the current channel. Metrics configures the on-screen performance overlay. Pause logs freezes displayed history while capture continues; it does not pause gameplay. Paging controls are available in Logs; Latest returns there from any view. Click a record for source/context/exception details. Responses return to latest Logs without resuming paused ordinary logs.

**Fullscreen** expands the existing console within its canvas; **Restore** returns to its prior size and position, bounded to the display if the display became smaller. Native zoom stays available. The diagonal grip is a drag-to-resize handle, separate from Fullscreen. Closing and reopening the console retains the current presentation; disabling Diagnostics releases its controls and restores the native QC presentation. Small windows grow within the available canvas when needed to keep labels, history and command input usable, including after zoom. This scoped runtime styling changes no vendor assets, application fullscreen mode or command permissions.

**Tools → Geurts Game Forge → Diagnostics** opens the dark sci-fi Odin window with green accents. Its Logs, Preferences, Health, Inspect and Session sections share the existing Diagnostics service and settings. Opening it never starts another service. Edit Mode checks inspect actual saved project setup read-only; runtime-only checks identify their Play Mode requirement.

Read the always-visible summary below each Editor workflow tab. Preferences report actual cached numeric/collection findings, including an unlimited-history warning; failed preference saves and active cheat/testing states remain visible while their workflows are inactive. Expand a boxed section to inspect its values and corrections. Health reports only the last explicitly requested results; skipped checks are **Unavailable**, and a scope with no results is **Not checked**. Incoming log records do not rerun preference rules. Actual preference saves, edits, Undo, selection and relevant owner changes refresh findings; closing/reloading/quitting disposes owned resources. Existing Runtime Validate/Save normalization remains explicit, separate from these read-only rules.

In God, Diagnostics preferences use the same owner rules. The standalone and embedded windows keep independent property trees/caches, and Back to God closes only the embedded view. Logs actions and selection exit remain outside collapsed content, while health progress/failures and gameplay operation controls retain their explanations. Legacy settings/managers are migration surfaces: their closed headers identify that scope, validation does not change their saved values, and explicit Reset of an old settings asset supports Undo.

In either console's Logs, click **Select text**, then drag across text or use Shift with navigation keys. Ctrl+A selects the loaded snapshot and Ctrl+C copies it as plain text, including expanded details and literal markup. Logs remain read-only and capture continues. Click **Exit selection** to return to normal history; changing channel, filters, page or view, closing the console, stopping Diagnostics or receiving an allowed command response ends selection. In the runtime console, click its command input and use Ctrl+V to paste; submitting remains a separate action. In the Editor, paste into any normal editable field or external application. The Editor window does not add a command executor. Runtime selection is limited to 12,000 rendered visual lines because of TMP's selection mesh capacity; oversized pages show a persistent explanation to reduce History's loaded limit or collapse expanded details. Resizing rechecks this bound; no text is silently truncated and retained history is unchanged.

The Editor window now reuses God's public `Geurts.GameForge.God.Editor.ForgeEditorTheme` instead of maintaining a private Diagnostics palette. Diagnostics settings, console-panel and legacy-manager inspectors use God's `ForgeThemedEditor` Odin base. The shared API and USS are Editor-only; Odin serialization, validation and normal authoring remain in place. Runtime console behavior and game-authored UI keep their existing contracts.

Import **Basic Diagnostics Setup** through Package Manager. Start explicitly using `GeurtsGameForge.Sample.Begin PLAYER_CHOICE`, enable cheats if desired, then switch Developer for `GeurtsGameForge.Sample.AddCoins 5`. Inspect or Save, then End. A new FORBIDDEN session is clean; loading a cheat-marked save preserves its flag. `Sample.Enter Restricted true true` simulates a failed transition without changing current-zone policy.

The matching Windows IL2CPP module, C++ tools and supported Windows SDK are needed for IL2CPP builds. Only Editor or explicit `GGF_INTERNAL_TESTS` builds grant testing override; a Development Build flag alone does not.

When Diagnostics is absent, stopped or faulted, ordinary Forge logs are dropped without Unity/QC fallback or mirroring. Guard expensive message formatting with ForgeLog.CaptureAvailable. Native Unity/vendor output retains its own route. God's verified read-only inventory command remains allowed through the separate command-policy gate. Storage and unavailable native-counter failures are shown explicitly. Register topics before logging; do not infer that no selected topic means capture failed.

Current sibling/numeric naming scope and fresh native/Windows checks: [Owned Naming Validation](OwnedNamingValidation.md). Earlier authoring records retain their actual revisions.

## Help

For example, complete God bootstrap, acquire compatible Commandments, then import missing TMP resources separately and implant one Diagnostics console. Play from BigBang and use backquote. Resolve inactive or competing authored console/input objects manually; setup never deletes them. Read capture, console and observer failures in Diagnostics status even when capture is unavailable. See IntegratedSetup.md for current evidence and manual migration.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.diagnostics",
  "packageVersion": "0.11.1",
  "dependencies": {
    "com.geurts.gameforge.god": "0.35.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
