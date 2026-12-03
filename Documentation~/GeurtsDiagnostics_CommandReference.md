# Diagnostics command reference

Prefix every Diagnostics command below with `GeurtsGameForge.Diagnostics.`. They use the real QC parser. Player commands work in either tab. Developer commands require switching tabs, including when manually typed; this is not authentication.

`Help` displays each command name on its own line, with permitted signatures, classifications and descriptions indented beneath it.

| Name and arguments | Tab | Effect |
|---|---|---|
| `Help [name]` | Player | Permitted signatures, classifications and descriptions. |
| `SelectTab PLAYER` or `DEVELOPER` | Player | Freely switch audience tab. |
| `Listen topic [true]` | Player | Select/unselect a registered topic for this tab. |
| `AlwaysShow INFO true` | Player | Set INFO, WARNING or ERROR override. |
| `DisplayPause true` | Player | Freeze ordinary display; keep recording and responses. |
| `HistoryLimit 1000` | Player | Set loaded count, never retention; -1 is unlimited. |
| `GroupRepeats true` | Player | Group consecutive identical occurrences. |
| `TopicColour topic #7BDFF2` | Player | Customize shared colour; use reset to restore assigned colour. |
| `Inspect` | Player | Read registered values allowed in the tab. |
| `EnableCheats` | Player | Enable sticky cheats subject to session/host policy. |
| `Overlay FramesPerSecond true` | Player | Toggle one metric independently. |
| `Health [owner]` | Developer | Ordinary checks, excluding deep/mutating checks. |
| `DeepHealth [owner]` | Developer | Explicit deep checks; each mutation rechecks cheat/host permission. |
| `TestingOverride true` | Developer | Editor/GGF_INTERNAL_TESTS only; never bypass host/server. |
| `PauseGameplay true` | Developer + Cheat | Pause simulation separately from display; End releases owned pause. |
| `TestLog` | Developer | Send configured test text through ForgeLog. |

## Help with session history

`HistoryLimit` counts matching original occurrences before grouping. Use **Older**, **Newer** or **Latest** in Logs to move between pages. Pausing the display keeps capture active and preserves ordinary displayed records at the pause boundary; command responses stay visible through the live response path. Grouped rows describe consecutive identical occurrences on the loaded page. The row keeps the oldest occurrence in the group, and ordered topic labels are compared individually.

Overlay names: FramesPerSecond, ProcessMemory, SystemMemory, GpuUtilization, GraphicsMemory, Ping. Quote topics containing spaces. Topic matches are ANY; severity overrides never reveal Developer messages in Player.

`GeurtsGameForge.ListBricks` is God's inventory, the only allowed read-only fallback when Diagnostics stops.

The importable sample supplies `GeurtsGameForge.Sample.Begin [PLAYER_CHOICE|FORBIDDEN|REQUIRED]`, End, `Enter zone noCheats [simulateFailure]`, `AddCoins count` (Developer + Cheat), Save and Load. Save stores gameplay state/provenance, not diagnostics.

New commands need real QC [Command] and God [ForgeCommand] metadata. Unclassified commands, unapproved setter overloads, internal-dispatch spoofing and nested expressions are rejected. Ordinary QC logs stay Developer. Deferred work needs captured-audience `ForgeLog.CommandResponse` and permission rechecking immediately before mutation; native async/task/action forms require explicit adapters.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.diagnostics",
  "packageVersion": "0.11.21",
  "dependencies": {
    "com.geurts.gameforge.god": "0.50.0",
    "com.unity.modules.uielements": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
