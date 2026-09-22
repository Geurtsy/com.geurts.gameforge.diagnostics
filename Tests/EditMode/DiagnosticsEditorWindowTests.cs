// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections;
using System.Reflection;
using Geurts.GameForge.Diagnostics.Editor;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Diagnostics.Tests
{
    public sealed class DiagnosticsEditorWindowTests
    {
        [UnityTest] public IEnumerator RealOdinWindowDrawsAllSectionsAtNarrowWidth()
        {
            BrickHost.Initialize(); Assert.That(DiagnosticsService.Current, Is.Not.Null);
            var window = EditorWindow.GetWindow<DiagnosticsWindow>(); window.position = new Rect(40, 40, 580, 720); window.Show();
            var section = typeof(DiagnosticsWindow).GetField("_section", BindingFlags.Instance | BindingFlags.NonPublic);
            var preferences = typeof(DiagnosticsWindow).GetField("_preferences", BindingFlags.Instance | BindingFlags.NonPublic);
            try
            {
                DiagnosticsService.Current.SelectTab(FORGE_AUDIENCE.DEVELOPER);
                for (int view = 0; view < 5; view++)
                {
                    section.SetValue(window, view);
                    for (int frame = 0; frame < 8; frame++) { window.Repaint(); yield return null; }
                    Assert.That(preferences.GetValue(window), Is.Not.Null, "The real Odin property tree must be drawn.");
                    // The test runner still fails unexpected warnings/errors. Ordinary God startup logs are allowed.
                }
            }
            finally { window.Close(); }
        }
    }
}
