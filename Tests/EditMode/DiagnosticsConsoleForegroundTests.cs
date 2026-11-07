// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using NUnit.Framework;
using QFSW.QC;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Diagnostics.Tests
{
    /// <summary>Verifies runtime foreground reservation, late UI creation and restoration without touching authored scenes.</summary>
    public sealed class DiagnosticsConsoleForegroundTests
    {
        /// <summary>Exercises real render callbacks, maximum-order game canvases, nested overrides and close/reopen cleanup.</summary>
        [Test]
        public void RenderCallbackKeepsLateGameCanvasBehindAndRestoresOnClose()
        {
            var root = new GameObject("Foreground console fixture", typeof(Canvas));
            var canvas = root.GetComponent<Canvas>(); canvas.sortingOrder = 7;
            var nested = new GameObject("Existing console child canvas", typeof(Canvas)); nested.transform.SetParent(root.transform, false);
            var child = nested.GetComponent<Canvas>(); child.overrideSorting = true; child.sortingOrder = -100;
            var camera = new GameObject("Original console camera").AddComponent<Camera>();
            canvas.worldCamera = camera; canvas.renderMode = RenderMode.ScreenSpaceCamera;
            var foreground = new DiagnosticsConsoleForeground(canvas);
            GameObject game = null;
            try
            {
                Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceCamera), "The native fixture must begin in camera mode.");
                foreground.Open();
                game = new GameObject("Late game UI", typeof(Canvas));
                var rival = game.GetComponent<Canvas>(); rival.renderMode = RenderMode.ScreenSpaceOverlay; rival.sortingOrder = short.MaxValue;
                Canvas.ForceUpdateCanvases();
                Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                Assert.That(canvas.sortingOrder, Is.EqualTo(short.MaxValue));
                Assert.That(rival.sortingOrder, Is.LessThan(canvas.sortingOrder));
                Assert.That(canvas.renderOrder, Is.GreaterThan(rival.renderOrder), "The real Unity canvas order must agree with the priority policy.");
                Assert.That(child.overrideSorting, Is.False, "Nested console UI must inherit the reserved foreground slot.");
                rival.sortingOrder = short.MaxValue;
                canvas.sortingOrder = 0;
                Canvas.ForceUpdateCanvases();
                Assert.That(canvas.sortingOrder, Is.GreaterThan(rival.sortingOrder));
                foreground.Dispose();
                Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceCamera));
                Assert.That(canvas.sortingOrder, Is.EqualTo(7));
                Assert.That(child.overrideSorting, Is.True); Assert.That(child.sortingOrder, Is.EqualTo(-100));
                Assert.That(rival.sortingOrder, Is.EqualTo(short.MaxValue));
                Canvas.ForceUpdateCanvases();
                Assert.That(canvas.sortingOrder, Is.EqualTo(7), "Closing must remove the render subscription.");
                foreground.Open(); foreground.Dispose();
                Assert.That(canvas.sortingOrder, Is.EqualTo(7));
            }
            finally { foreground.Dispose(); Object.DestroyImmediate(game); Object.DestroyImmediate(root); Object.DestroyImmediate(camera.gameObject); }
        }

        /// <summary>Ensures runtime UI Toolkit panels on the console display cannot exceed its reserved slot and preserve later authored changes.</summary>
        [Test]
        public void ToolkitPriorityIsTemporaryAndOtherDisplaysRemainUntouched()
        {
            var root = new GameObject("Foreground console fixture", typeof(Canvas));
            var game = new GameObject("Game UI Toolkit fixture"); game.SetActive(false);
            var panel = ScriptableObject.CreateInstance<PanelSettings>(); panel.sortingOrder = 50000;
            var document = game.AddComponent<UIDocument>(); document.panelSettings = panel;
            var foreground = new DiagnosticsConsoleForeground(root.GetComponent<Canvas>());
            try
            {
                game.SetActive(true); foreground.Open(); Canvas.ForceUpdateCanvases();
                Assert.That(panel.sortingOrder, Is.LessThan(short.MaxValue));
                foreground.Dispose(); Assert.That(panel.sortingOrder, Is.EqualTo(50000));
                panel.targetDisplay = 1; foreground.Open(); Canvas.ForceUpdateCanvases();
                Assert.That(panel.sortingOrder, Is.EqualTo(50000), "UI on another display has no priority conflict.");
                foreground.Dispose(); panel.targetDisplay = 0;
                foreground.Open(); panel.sortingOrder = 17; foreground.Dispose();
                Assert.That(panel.sortingOrder, Is.EqualTo(17), "Cleanup must retain a later game-owned priority change.");
            }
            finally { foreground.Dispose(); Object.DestroyImmediate(game); Object.DestroyImmediate(panel); Object.DestroyImmediate(root); }
        }

        /// <summary>Exercises Unity's independent native renderer, shared panels, late reprioritization and restoration.</summary>
        [Test]
        public void NativePanelRendererPriorityIsTemporaryAndTracksLaterGameChanges()
        {
            var root = new GameObject("Foreground console fixture", typeof(Canvas));
            var game = new GameObject("Late native Toolkit fixture"); game.SetActive(false);
            var panel = ScriptableObject.CreateInstance<PanelSettings>(); panel.sortingOrder = 50000;
            var renderer = game.AddComponent<PanelRenderer>(); renderer.panelSettings = panel;
            var foreground = new DiagnosticsConsoleForeground(root.GetComponent<Canvas>());
            try
            {
                foreground.Open(); game.SetActive(true); Canvas.ForceUpdateCanvases();
                Assert.That(game.GetComponent<UIDocument>(), Is.Null, "The native path must be tested independently of legacy UI.");
                Assert.That(panel.sortingOrder, Is.LessThan(short.MaxValue));
                panel.sortingOrder = 60000; Canvas.ForceUpdateCanvases();
                Assert.That(panel.sortingOrder, Is.LessThan(short.MaxValue));
                foreground.Dispose(); Assert.That(panel.sortingOrder, Is.EqualTo(60000));
                panel.targetDisplay = 1; foreground.Open(); Canvas.ForceUpdateCanvases();
                Assert.That(panel.sortingOrder, Is.EqualTo(60000));
                foreground.Dispose(); panel.targetDisplay = 0;
                foreground.Open(); panel.sortingOrder = 19; foreground.Dispose();
                Assert.That(panel.sortingOrder, Is.EqualTo(19), "Later game-authored changes survive close.");
            }
            finally { foreground.Dispose(); Object.DestroyImmediate(game); Object.DestroyImmediate(panel); Object.DestroyImmediate(root); }
        }

        /// <summary>Exercises the actual Diagnostics input connection so scene ownership, focus and foreground lifetime share cleanup.</summary>
        [Test]
        public void ConsoleConnectionOwnsForegroundUntilCloseOrDispose()
        {
            var root = new GameObject("Bootstrap console fixture", typeof(Canvas)); root.SetActive(false);
            var ownership = root.scene;
            var canvas = root.GetComponent<Canvas>(); canvas.sortingOrder = 3;
            var console = root.AddComponent<QuantumConsole>();
            var connection = new DiagnosticsConsoleConnection(console, null);
            try
            {
                connection.PauseInput();
                Canvas.ForceUpdateCanvases();
                Assert.That(root.scene, Is.EqualTo(ownership)); Assert.That(canvas.sortingOrder, Is.EqualTo(short.MaxValue));
                connection.ResumeInput(); Assert.That(canvas.sortingOrder, Is.EqualTo(3));
                connection.PauseInput(); connection.Dispose();
                Canvas.ForceUpdateCanvases(); Assert.That(canvas.sortingOrder, Is.EqualTo(3));
            }
            finally
            {
                connection.Dispose(); Object.DestroyImmediate(root);
            }
        }
    }
}
