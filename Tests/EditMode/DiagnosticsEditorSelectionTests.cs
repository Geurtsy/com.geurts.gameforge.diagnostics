// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Geurts.GameForge.Diagnostics.Editor;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Diagnostics.Tests
{
    /// <summary>Exercises Diagnostics Editor Selection behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class DiagnosticsEditorSelectionTests
    {
        private string _directory;
        private DiagnosticsHistory _history;
        private DiagnosticsService _service;
        private DiagnosticsWindow _window;

        /// <summary>Uses a fresh test-owned store instead of project or player preferences.</summary>
        [SetUp]
        public void SetUp()
        {
            BrickHost.Shutdown();
            _directory = Path.Combine(Path.GetTempPath(), "GGF-EditorSelection-" + Guid.NewGuid().ToString("N"));
            _history = new DiagnosticsHistory(_directory);
            _service = new DiagnosticsService(new BrickSettingsStore(_directory), _history);
            DiagnosticsService.Current = _service;
            _window = ScriptableObject.CreateInstance<DiagnosticsWindow>();
            Set("_service", _service);
            for (int index = 0; index < 80; index++)
                _service.Capture(new ForgeLogMessage("Player row " + index + " <literal-tag>", FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Selection" }));
            _service.Capture(new ForgeLogMessage("Developer-only row", FORGE_SEVERITY.ERROR, FORGE_AUDIENCE.DEVELOPER, new[] { "Selection" }));
            _service.Tick();
            Set("_rows", _service.ReadPage());
        }

        /// <summary>Restores global providers and removes only the fresh GUID directory owned by this fixture.</summary>
        [TearDown]
        public void TearDown()
        {
            try
            {
                // Most cases never show the window, so there is no native host for Close().
                if (_window) UnityEngine.Object.DestroyImmediate(_window);
            }
            finally
            {
                try { _service?.Dispose(); }
                finally
                {
                    DiagnosticsService.Current = null;
                    _history?.Dispose(); BrickHost.Shutdown(); DiagnosticsApplication.Close();
                    string full = Path.GetFullPath(_directory);
                    Assert.That(full.StartsWith(Path.Combine(Path.GetTempPath(), "GGF-EditorSelection-"), StringComparison.OrdinalIgnoreCase), Is.True);
                    if (Directory.Exists(full)) Directory.Delete(full, true);
                }
            }
        }

        /// <summary>Checks cached row offsets, exact visibility boundaries and invalidation without opening an Editor window.</summary>
        [Test]
        public void LogPageLayoutReusesMeasurementsAndRefreshesChangedInputs()
        {
            var layout = new DiagnosticsWindow.LogPageLayout();
            var page = _service.ReadPage();
            var expanded = new HashSet<long>();
            var style = new GUIStyle { fixedHeight = 48 };
            var topic = new DiagnosticsTopic { Name = "Selection", Colour = Color.white };
            _service.Preferences.TopicColours.Add(topic);
            layout.Refresh(page, expanded, _service, style, 400, 1);
            Assert.That(layout.Rows.Count, Is.EqualTo(80));
            Assert.That(layout.Height, Is.EqualTo(4000));
            Assert.That(layout.FirstVisible(48), Is.Zero);
            Assert.That(layout.FirstVisible(49), Is.EqualTo(1));
            Assert.That(layout.FirstVisible(3999), Is.EqualTo(80));
            var first = layout.Rows[0].Content;
            Assert.That(first.text, Is.EqualTo(DiagnosticsConsolePanel.FormatRow(page[0], _service, false)));

            layout.Refresh(page, expanded, _service, style, 400, 1);
            Assert.That(layout.Rows[0].Content, Is.SameAs(first));

            topic.Colour = Color.black;
            layout.Refresh(page, expanded, _service, style, 400, 1);
            Assert.That(layout.Rows[0].Content, Is.Not.SameAs(first));
            Assert.That(layout.Rows[0].Content.text, Does.Contain("#000000"));
            var recoloured = layout.Rows[0].Content;

            layout.Refresh(page, expanded, _service, style, 350, 1);
            Assert.That(layout.Rows[0].Content, Is.Not.SameAs(recoloured));
            var resized = layout.Rows[0].Content;
            layout.Refresh(page, expanded, _service, style, 350, 2);
            Assert.That(layout.Rows[0].Content, Is.Not.SameAs(resized));

            expanded.Add(page[0].Record.Sequence);
            layout.Invalidate();
            layout.Refresh(page, expanded, _service, style, 350, 2);
            Assert.That(layout.Rows[0].Content.text, Is.EqualTo(DiagnosticsConsolePanel.FormatRow(page[0], _service, true)));

            var empty = new List<DiagnosticsRow>();
            layout.Refresh(empty, expanded, _service, style, 350, 2);
            Assert.That(layout.Rows, Is.Empty);
            Assert.That(layout.Height, Is.Zero);
            Assert.That(layout.FirstVisible(0), Is.Zero);
        }

        /// <summary>Capture and display pause do not rewrite the page being selected or mutate its source records.</summary>
        [Test]
        public void SnapshotSurvivesLiveCapturePauseAndUnrelatedPreferences()
        {
            Invoke("BeginTextSelection");
            string snapshot = Get<string>("_selectionText");
            Assert.That(snapshot, Does.Contain("Player row 0 <literal-tag>"));
            Assert.That(snapshot, Does.Not.Contain("Developer-only row"));
            Capture("Arrived after selection");
            _service.PauseDisplay(true);
            _service.Preferences.OverlayBackgroundTransparency = 47;
            _service.Save();
            Invoke("ValidateTextSelection");
            Assert.That(Get<string>("_selectionText"), Is.SameAs(snapshot));
            Assert.That(snapshot, Does.Not.Contain("Arrived after selection"));
            Assert.That(_service.DisplayPaused, Is.True);
            Invoke("EndTextSelection");
            Assert.That(Get<string>("_selectionText"), Is.Null);
            Assert.That(_service.DisplayPaused, Is.True, "Selection must not own or change the separate display-pause setting.");
            Assert.That(_service.ReadPage().Exists(row => row.Record.Message == "Arrived after selection"), Is.True);
        }

        /// <summary>Leaving the selected page or changing its audience/filter rules drops the old snapshot.</summary>
        /// <param name="change">Caller-supplied string input selecting the change for this operation.</param>
        [TestCase("channel")]
        [TestCase("topics")]
        [TestCase("severity")]
        [TestCase("limit")]
        [TestCase("grouping")]
        [TestCase("history")]
        [TestCase("view")]
        [TestCase("service")]
        public void ChangedDisplayContextExitsSelection(string change)
        {
            Invoke("BeginTextSelection");
            switch (change)
            {
                case "channel": _service.SelectTab(FORGE_AUDIENCE.DEVELOPER); break;
                case "topics": _service.Preferences.Filter.Topics.Add("Another topic"); break;
                case "severity": _service.Preferences.Filter.Warning = false; break;
                case "limit": _service.Preferences.LoadedHistoryLimit = 7; break;
                case "grouping": _service.Preferences.GroupConsecutiveRepeats = true; break;
                case "history": Set("_before", 42L); break;
                case "view": Set("_section", 1); break;
                case "service": Set<DiagnosticsService>("_service", null); break;
            }
            Invoke("ValidateTextSelection");
            Assert.That(Get<string>("_selectionText"), Is.Null);
        }

        /// <summary>Allowed command responses reveal the latest logs without changing the independent pause state.</summary>
        /// <param name="channel">Caller-supplied FORGE_AUDIENCE input selecting the channel for this operation.</param>
        /// <param name="audience">Caller-supplied FORGE_AUDIENCE input selecting the audience for this operation.</param>
        [TestCase(FORGE_AUDIENCE.PLAYER, FORGE_AUDIENCE.PLAYER)]
        [TestCase(FORGE_AUDIENCE.DEVELOPER, FORGE_AUDIENCE.PLAYER)]
        [TestCase(FORGE_AUDIENCE.DEVELOPER, FORGE_AUDIENCE.DEVELOPER)]
        public void AllowedResponseExitsSelectionAndRevealsLatest(FORGE_AUDIENCE channel, FORGE_AUDIENCE audience)
        {
            _service.SelectTab(channel);
            _service.PauseDisplay(true);
            Set("_before", 42L);
            Get<Stack<long>>("_newer").Push(long.MaxValue);
            Invoke("BeginTextSelection");
            _service.Response("Allowed response", audience);
            Assert.That(Get<string>("_selectionText"), Is.Null);
            Assert.That(Get<int>("_section"), Is.Zero);
            Assert.That(Get<long>("_before"), Is.EqualTo(long.MaxValue));
            Assert.That(Get<Stack<long>>("_newer"), Is.Empty);
            Assert.That(_service.DisplayPaused, Is.True);
            Assert.That(_service.ReadPage().Exists(row => row.Record.Message == "Allowed response"), Is.True);
        }

        /// <summary>A hidden Developer response cannot interrupt or expose a Player snapshot.</summary>
        [Test]
        public void HiddenDeveloperResponsePreservesPlayerSelection()
        {
            Set("_before", 42L);
            Invoke("BeginTextSelection");
            string snapshot = Get<string>("_selectionText");
            _service.Response("Hidden response", FORGE_AUDIENCE.DEVELOPER);
            Invoke("ValidateTextSelection");
            Assert.That(Get<string>("_selectionText"), Is.SameAs(snapshot));
            Assert.That(Get<long>("_before"), Is.EqualTo(42));
        }

        /// <summary>Leaving selection removes its response listener, including after the window changes service.</summary>
        /// <param name="serviceChanged">Caller-supplied bool input selecting the service changed for this operation.</param>
        [TestCase(false)]
        [TestCase(true)]
        public void ExitedSelectionDoesNotHandleLaterResponses(bool serviceChanged)
        {
            Invoke("BeginTextSelection");
            if (serviceChanged) { Set<DiagnosticsService>("_service", null); Invoke("ValidateTextSelection"); }
            else Invoke("EndTextSelection");
            Set("_section", 1);
            Set("_before", 42L);
            _service.Response("Later response", FORGE_AUDIENCE.PLAYER);
            Assert.That(Get<int>("_section"), Is.EqualTo(1));
            Assert.That(Get<long>("_before"), Is.EqualTo(42));
        }

        /// <summary>The real Editor read-only text control copies the complete snapshot and rejects paste without losing selection to live updates.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator RealSelectableSnapshotCopiesAndRemainsReadOnly()
        {
            string clipboard = GUIUtility.systemCopyBuffer;
            try
            {
                _window.position = new Rect(50, 50, 580, 720);
                Invoke("BeginTextSelection");
                string snapshot = Get<string>("_selectionText");
                _window.Show(); _window.Focus();
                for (int frame = 0; frame < 5; frame++) { _window.Repaint(); yield return null; }
                var style = Get<GUIStyle>("_selectionStyle");
                Assert.That(style, Is.Not.Null);
                Assert.That(style.richText, Is.False, "Caller text remains literal, including angle-bracket markup.");
                _window.SendEvent(new Event { type = EventType.ExecuteCommand, commandName = "SelectAll" });
                _window.SendEvent(new Event { type = EventType.ExecuteCommand, commandName = "Copy" });
                Assert.That(NormalizeLines(GUIUtility.systemCopyBuffer), Is.EqualTo(NormalizeLines(snapshot)));

                Set("_selectionScroll", new Vector2(0, 60));
                Capture("New live record");
                for (int frame = 0; frame < 3; frame++) { _window.Repaint(); yield return null; }
                Assert.That(Get<string>("_selectionText"), Is.SameAs(snapshot));
                Assert.That(Get<Vector2>("_selectionScroll").y, Is.EqualTo(60).Within(1));
                _window.SendEvent(new Event { type = EventType.ExecuteCommand, commandName = "Copy" });
                Assert.That(NormalizeLines(GUIUtility.systemCopyBuffer), Is.EqualTo(NormalizeLines(snapshot)), "A repaint or new log must preserve the existing text selection.");

                GUIUtility.systemCopyBuffer = "Attempted replacement";
                _window.SendEvent(new Event { type = EventType.ExecuteCommand, commandName = "Paste" });
                _window.Repaint(); yield return null;
                Assert.That(Get<string>("_selectionText"), Is.SameAs(snapshot));
                Assert.That(_service.ReadPage().Exists(row => row.Record.Message == "Attempted replacement"), Is.False);
            }
            finally { GUIUtility.systemCopyBuffer = clipboard; }
        }

        /// <summary>Reads one owned window field for a selection assertion.</summary>
        private T Get<T>(string name) => (T)typeof(DiagnosticsWindow).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_window);
        /// <summary>Captures a fixture Player record and drains the owning service queue.</summary>
        private void Capture(string message)
        {
            _service.Capture(new ForgeLogMessage(message, FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Selection" }));
            _service.Tick();
        }
        /// <summary>Normalizes clipboard line endings for the existing snapshot comparison.</summary>
        private static string NormalizeLines(string text) => text.Replace("\r\n", "\n");
        /// <summary>Supplies a controlled window field value for the test scenario.</summary>
        private void Set<T>(string name, T value) => typeof(DiagnosticsWindow).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_window, value);
        /// <summary>Runs a private window lifecycle action under the isolated test owner.</summary>
        private void Invoke(string name) => typeof(DiagnosticsWindow).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_window, null);
    }
}
