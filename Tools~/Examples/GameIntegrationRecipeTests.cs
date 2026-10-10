// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using Geurts.GameForge.God;
using NUnit.Framework;
namespace Geurts.GameForge.Examples.Tests
{
    /// <summary>Exercises registered live game observations without requiring console implantation or log capture.</summary>
    public sealed class DiagnosticsIntegrationRecipeTests
    {
        /// <summary>Verifies failures remain readable, recovery uses live state and cleanup retains other registrations.</summary>
        [Test] public void TargetReadinessAndTeardownRemainIndependentOfCapture()
        {
            int checks = ForgeDiagnostics.Checks.Count, values = ForgeDiagnostics.Values.Count; bool ready = false;
            var connection = new GameTargetDiagnostics(() => ready, () => ready ? "Game ready" : "Assign game target");
            try
            {
                var check = ForgeDiagnostics.Checks.Single(value => value.Id == "game_example_ready");
                var inspection = ForgeDiagnostics.Values.Single(value => value.Id == "game_example_status");
                Assert.That(check.Run().Status, Is.EqualTo(FORGE_CHECK_STATUS.FAIL)); Assert.That(inspection.Read(), Is.EqualTo("Assign game target"));
                ready = true; Assert.That(check.Run().Status, Is.EqualTo(FORGE_CHECK_STATUS.PASS)); Assert.That(inspection.Read(), Is.EqualTo("Game ready"));
                Assert.That(GameTargetDiagnostics.Help(), Does.Contain("game_example_ready"));
            }
            finally { connection.Dispose(); connection.Dispose(); }
            Assert.That(ForgeDiagnostics.Checks.Count, Is.EqualTo(checks)); Assert.That(ForgeDiagnostics.Values.Count, Is.EqualTo(values));
        }
    }
}
