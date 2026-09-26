# Basic Diagnostics Setup Sample

Importable game-owned Diagnostics 0.6.1 integration sample. Use it with Diagnostics 0.6.1 and God 0.14.0. Its only brick dependency is God; session functionality requests the optional IForgeGameplaySession capability.

Import through Package Manager, enable Diagnostics and the sample in Game Forge God, and run Build Forge. Start from BigBang. In QC use `GeurtsGameForge.Sample.Begin PLAYER_CHOICE`, `GeurtsGameForge.Diagnostics.EnableCheats`, switch Developer, then `GeurtsGameForge.Sample.AddCoins 5`. Inspect shows real coins and zone; Health runs the sample's actual invariant. DeepHealth requires cheats for its coin-grant check.

`Sample.Enter Restricted true true` simulates a failed destination load without changing policy. `Sample.Enter Restricted true` commits only if allowed. Save writes actual sample coins plus cheat provenance; End discards the demo state; Load restores its saved flag into a new session. A fresh `Sample.Begin FORBIDDEN` after End is clean. These commands use the full `GeurtsGameForge.` prefix.

The game owns state, transitions and save integrity. This sample does not automatically begin gameplay, install a framework or export diagnostics reports.
