// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections;
using System.IO;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Diagnostics.Tests
{
    public sealed class DiagnosticsPlayTransitionTests
    {
        [UnityTest] public IEnumerator RepeatedPlayWithDomainReload() => Run(false);
        [UnityTest] public IEnumerator RepeatedPlayWithoutDomainReload() => Run(true);
        private static IEnumerator Run(bool disableReload)
        {
            bool enabled = EditorSettings.enterPlayModeOptionsEnabled;
            var options = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = disableReload;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            try
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    yield return new EnterPlayMode(); yield return null;
                    Assert.That(DiagnosticsService.Current, Is.Not.Null);
                    Assert.That(ForgeDiagnostics.CommandPolicyAvailable, Is.True);
                    Assert.That(Object.FindObjectsByType<DiagnosticsRuntime>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
                    var history = DiagnosticsService.Current.History; string path = history.Path;
                    ForgeLog.CaptureExternal(new ForgeLogMessage("play transition", FORGE_SEVERITY.INFO, FORGE_AUDIENCE.PLAYER, new[] { "Tests" }));
                    DiagnosticsService.Current.Tick(); Assert.That(history.Count, Is.GreaterThan(0));
                    yield return new ExitPlayMode(); yield return null;
                    Assert.That(File.Exists(path), Is.False, "Previous play context owns and removes its own history.");
                    Assert.That(DiagnosticsService.Current, Is.Not.Null);
                    Assert.That(DiagnosticsService.Current.History.Path, Is.Not.EqualTo(path));
                }
            }
            finally { EditorSettings.enterPlayModeOptions = options; EditorSettings.enterPlayModeOptionsEnabled = enabled; }
        }
    }
}
