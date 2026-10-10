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
