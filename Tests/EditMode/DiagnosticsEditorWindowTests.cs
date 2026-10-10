// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections;
using System.Reflection;
using System.Linq;
using Geurts.GameForge.Diagnostics.Editor;
using Geurts.GameForge.God;
using NUnit.Framework;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Diagnostics.Tests
{
    /// <summary>Exercises Diagnostics Editor Window behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class DiagnosticsEditorWindowTests
    {
        /// <summary>Asserts real Odin Window Draws All Sections At Narrow Width using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator RealOdinWindowDrawsAllSectionsAtNarrowWidth()
        {
            BrickHost.Initialize(); Assert.That(DiagnosticsService.Current, Is.Not.Null);
            var window = EditorWindow.GetWindow<DiagnosticsWindow>(); window.position = new Rect(40, 40, 580, 720); window.Show();
            var section = typeof(DiagnosticsWindow).GetField("_section", BindingFlags.Instance | BindingFlags.NonPublic);
            var preferences = typeof(DiagnosticsWindow).GetField("_preferences", BindingFlags.Instance | BindingFlags.NonPublic);
            const string multiline = "Line 1\nLine 2\nLine 3\nLine 4\nLine 5\nLine 6: a long inspection value that must wrap at narrow width without clipping or hiding its final content.";
            var registration = ForgeDiagnostics.Register(new ForgeInspection { Owner = "Native layout regression", Id = "Multiline", Label = "Long value", Audience = FORGE_AUDIENCE.DEVELOPER, Read = () => multiline });
            try
            {
                DiagnosticsService.Current.SelectTab(FORGE_AUDIENCE.DEVELOPER);
                foreach (float width in new[] { 480f, 1000f })
                for (int view = 0; view < 5; view++)
                {
                    window.position = new Rect(40, 40, width, 720);
                    section.SetValue(window, view);
                    for (int frame = 0; frame < 8; frame++) { window.Repaint(); yield return null; }
                    Assert.That(preferences.GetValue(window), Is.Not.Null, "The real Odin property tree must be drawn.");
                    if (view == 1)
                    {
                        var tree = (PropertyTree)preferences.GetValue(window);
                        var limit = tree.EnumerateTree(true).Single(property => property.Name == "LoadedHistoryLimit").LastDrawnValueRect;
                        var repeat = tree.EnumerateTree(true).Single(property => property.Name == "GroupConsecutiveRepeats").LastDrawnValueRect;
                        Assert.That(limit.width, Is.GreaterThan(350), "Preference control rows retain usable width.");
                        Assert.That(repeat.yMin, Is.GreaterThanOrEqualTo(limit.yMax - 1), "History fields must not overlap.");
                        Assert.That(limit.xMax, Is.LessThanOrEqualTo(width), "Preference fields remain inside the owner.");
                    }
                    if (view == 3)
                    {
                        var style = (GUIStyle)typeof(DiagnosticsWindow).GetField("_inspectionStyle", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
                        float height = (float)typeof(DiagnosticsWindow).GetMethod("InspectionHeight", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { multiline, style, width - 24 });
                        Assert.That(style.wordWrap, Is.True);
                        Assert.That(height, Is.GreaterThan(60), "Multiline inspection values must not be truncated to a fixed forty-pixel field.");
                    }
                    // The test runner still fails unexpected warnings/errors. Ordinary God startup logs are allowed.
                }
            }
            finally { registration.Dispose(); window.Close(); }
        }
    }
}
