# Practical game integration

Select the latest compatible released package and its exact immutable Git source from the [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). Install through God or Unity Package Manager, then verify resolved package versions and compilation. Catalogue refresh alone does not install packages. Dependency versions below are minimum requirements, not current installation recommendations.

## Add readable game diagnostics

1. Enable Diagnostics when available. Use its existing Editor inspection and health surfaces. Only implant the optional runtime console through the separately confirmed Diagnostics-owned setup into the retained bootstrap; the recipe never adds console objects or another logging framework.
2. Add game-specific health/inspection through GameTargetDiagnostics with read-only target callbacks. Register once for the live owner, use distinct lower_snake_case IDs for additional targets and retain the disposable registration. Capture availability is separate from the target's actual readiness.
3. Run game_example_ready and inspect game_example_status through Diagnostics. The example Game.ExampleStatus command carries a real Quantum Console declaration and Developer classification; God's and Diagnostics' existing command gates still apply. Its Help text identifies the observations rather than executing a game mutation. If command tooling is unavailable, inspect the same observations through the owner API/Editor view.
4. Emit detailed ForgeLog.Info with suitable registered topics when capture is available and verbose inspection is useful; there is no ForgeLog.Verbose API. Optional uncaptured ordinary logs are no-ops. Keep actual failure/status readable on the owning component. Dispose on owner disable/unload, retaining unrelated registrations.

Expected result: target absence reports FAIL and a remedy, live recovery reports PASS, and teardown removes only the target registrations. The test executes the real registered callbacks and checks cleanup independently of capture/console. Interactive console input, presentation and logging-device acceptance remain separate.

Diagnostics reads the God 0.50.0 registry snapshot during each service tick. New labels are available to the filter even before their first log. Their colours are persisted through the existing preferences, and case-insensitive matches retain user choices. The service reuses a name lookup across ticks and observes direct preference-list edits on the next tick.

## Checked source and fixture

This standalone example is outside normal package import. For a deliberate custom extension, adapt the source into the game's existing Scripts location, with the owning package assembly reference. For Editor-only workflows use its Editor subfolder. Create only missing folder-template paths; reuse existing ones and keep foreseeable absolute/generated paths below 260 characters. No example installs optional peers, rewrites scenes or invents game policy. Test source belongs only in a disposable test assembly, never in shipped game code.

<!-- GEURTS-EXAMPLE: Tools~/Examples/GameIntegrationRecipe.cs -->
```csharp
// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using QFSW.QC;
namespace Geurts.GameForge.Examples
{
    /// <summary>Registers read-only health and inspection for a game-owned target with exact lifetime cleanup.</summary>
    public sealed class GameTargetDiagnostics : IDisposable
    {
        private IDisposable _check, _inspection;
        /// <summary>Registers current target observations. No logging provider or console is created.</summary>
        /// <param name="ready">Reads the target's actual readiness without changing gameplay.</param>
        /// <param name="detail">Reads actionable status that remains useful without logging capture.</param>
        public GameTargetDiagnostics(Func<bool> ready, Func<string> detail)
        {
            if (ready == null || detail == null) throw new ArgumentNullException("Assign target status readers.");
            _check = ForgeDiagnostics.Register(new ForgeHealthCheck { Owner = "game_example", Id = "game_example_ready",
                Description = "Game target readiness", Run = () => new ForgeCheckResult("game_example_ready",
                    ready() ? FORGE_CHECK_STATUS.PASS : FORGE_CHECK_STATUS.FAIL, detail(), "Inspect the game's authored target assignments.") });
            try { _inspection = ForgeDiagnostics.Register(new ForgeInspection { Owner = "game_example", Id = "game_example_status",
                Label = "Game target", Audience = FORGE_AUDIENCE.DEVELOPER, Read = detail }); }
            catch { _check.Dispose(); throw; }
        }
        /// <summary>A safe command example explaining how to reach the registered live observations.</summary>
        /// <returns>Developer instructions; live status is read by the registered check and inspection.</returns>
        [Command("Game.ExampleStatus"), CommandDescription("Explains where to inspect the game target; changes no gameplay.")]
        [ForgeCommand(FORGE_AUDIENCE.DEVELOPER)]
        public static string Help() => "Inspect game_example_ready and game_example_status in Diagnostics. Fix target assignments before retrying.";
        /// <summary>Withdraws only these registrations; repeated cleanup is harmless.</summary>
        public void Dispose() { var value = _inspection; _inspection = null; var health = _check; _check = null; value?.Dispose(); health?.Dispose(); }
    }
}
```

### Reproduce the recipe test (maintainers)

Complete the [account-free Steamworks.NET prerequisite](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsSteamIntegrationTechnique.md#package-prerequisite-and-installation) as part of fixture project setup; native Steam remains off.

Use a disposable Unity 6000.6.10f1 project with God, this package's exact catalogue Git pin, licensed Odin Inspector/Quantum Console and Test Framework 1.8.0. Add `com.geurts.gameforge.diagnostics` to the disposable manifest's `testables`. In an existing test folder under `Assets/_Project/Scripts/Testing/EditMode/`, import exactly [the recipe source](../Tools~/Examples/GameIntegrationRecipe.cs) and [its test](../Tools~/Examples/GameIntegrationRecipeTests.cs); create `Recipe.asmref` containing `{"reference":"Geurts.GameForge.Diagnostics.EditModeTests"}`. This targets the owner's Editor test assembly, with its actual references and player exclusion. Never overwrite existing scripts or import into a shipped assembly.

Run the installed `Unity.exe` with `-batchmode -nographics -disable-audio -projectPath <ShortFixtureRoot> -runTests -testPlatform EditMode -testFilter Geurts.GameForge.Examples.Tests.DiagnosticsIntegrationRecipeTests.TargetReadinessAndTeardownRemainIndependentOfCapture -testResults <ShortFixtureRoot>/recipe-results.xml -logFile <ShortFixtureRoot>/recipe.log`. Omit `-quit`; require completed exit code 0 and the named non-skipped passing XML case. This recipe needs no separately authored scenes or project marker. Keep logs/temporary storage under the task's short root. Release Git pins, verification results and limits are in [AIUsabilityValidation.json](AIUsabilityValidation.json).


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
