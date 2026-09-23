# Diagnostics 0.5.0 setup

Use Unity 6000.3 with licensed Odin Inspector and Quantum Console imported. Prior integration validation used Unity 6000.3.24f1, Odin 4.0.2.4 and QC 2.6.7; this release's validation is recorded separately. In Unity Package Manager, use **Install package from git URL** with `https://github.com/Geurtsy/com.geurts.gameforge.god.git#main`, then `https://github.com/Geurtsy/com.geurts.gameforge.diagnostics.git#main`. Diagnostics 0.5.0 requires God 0.9.0; use the authoritative catalogue's immutable sources for specific releases. Git sources belong in the consuming project's manifest; package dependency versions stay semantic versions.

The performance overlay fits enabled metric content automatically. Drag its top bar to reposition it or drag the bottom-left grip to choose a manual size. Manual layout persists; use the Overlay view's auto-fit toggle or reset action to return to content-sized defaults.

Enable Diagnostics in **Game Forge God**. For Build Forge setup, install the optional Documentation Companion and acquire the documentation snapshot through God's separate package/content actions. Build Forge requires managed documentation folder definition 0.11.0 or newer; documentation 0.19.0 adds the mandatory shared Editor theme standard. Run **Tools → Geurts Game Forge → Build Forge**. It configures the installed QC prefab and Diagnostics panel without editing vendor sources. Save dirty target scenes first.

Play from `SCN_BigBang`. Tilde/backquote toggles the single persistent console in all supported builds. Opening it suspends gameplay input maps, not simulation. Assign extra input assets on Developer Console Bridge for input not managed by PlayerInput. Do not add competing EventSystems to destination scenes.

Runtime controls include Player/Developer, display pause, Logs, Topics, Health, Inspect, Overlay, History and gameplay-session controls. Select Topics and severity overrides separately. Use Older/Newer/Latest or scroll boundaries to fetch history. Click a record for source/context/exception details. Responses return to latest Logs from other views without resuming paused ordinary logs.

**Tools → Geurts Game Forge → Diagnostics** opens the dark sci-fi Odin window with green accents. Its Logs, Preferences, Health, Inspect and Session sections share the existing Diagnostics service and settings. Opening it never starts another service. Edit Mode checks inspect actual saved project setup read-only; runtime-only checks identify their Play Mode requirement.

The Editor window now reuses God's public `Geurts.GameForge.God.Editor.ForgeEditorTheme` instead of maintaining a private Diagnostics palette. Diagnostics settings, console-panel and legacy-manager inspectors use God's `ForgeThemedEditor` Odin base. The shared API and USS are Editor-only; Odin serialization, validation and normal authoring remain in place. Runtime console behavior and game-authored UI keep their existing contracts.

Import **Basic Diagnostics Setup** through Package Manager. Start explicitly using `GeurtsGameForge.Sample.Begin PLAYER_CHOICE`, enable cheats if desired, then switch Developer for `GeurtsGameForge.Sample.AddCoins 5`. Inspect or Save, then End. A new FORBIDDEN session is clean; loading a cheat-marked save preserves its flag. `Sample.Enter Restricted true true` simulates a failed transition without changing current-zone policy.

The matching Windows IL2CPP module, C++ tools and supported Windows SDK are needed for IL2CPP builds. Only Editor or explicit `GGF_INTERNAL_TESTS` builds grant testing override; a Development Build flag alone does not.

When Diagnostics is absent/stopped, Unity/QC fallback retains logs and only God's verified read-only inventory command is allowed. Storage and unavailable native-counter failures are shown explicitly. Register topics before logging; do not infer that no selected topic means capture failed.
