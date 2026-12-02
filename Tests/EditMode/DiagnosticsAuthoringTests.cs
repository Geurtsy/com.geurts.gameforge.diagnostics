// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.Diagnostics.Editor;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Diagnostics.Tests
{
    /// <summary>Exercises Diagnostics Authoring behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class DiagnosticsAuthoringTests
    {
        private string _directory;
        private DiagnosticsHistory _history;
        private DiagnosticsService _service;
        private DiagnosticsWindow _window;
        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp] public void Setup()
        {
            BrickHost.Shutdown();
            _directory = Path.Combine(Path.GetTempPath(), "GGF-DiagnosticsAuthoring-" + Guid.NewGuid().ToString("N"));
            _history = new DiagnosticsHistory(_directory);
            _service = new DiagnosticsService(new BrickSettingsStore(_directory), _history); DiagnosticsService.Current = _service;
            _window = ScriptableObject.CreateInstance<DiagnosticsWindow>();
            typeof(DiagnosticsWindow).GetMethod("BindService", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_window, new object[] { _service });
        }
        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        [TearDown] public void Cleanup()
        {
            if (_window) Object.DestroyImmediate(_window);
            _service?.Dispose(); DiagnosticsService.Current = null; _history?.Dispose();
            BrickHost.Shutdown(); DiagnosticsApplication.Close();
            if (_directory != null && Path.GetFileName(_directory).StartsWith("GGF-DiagnosticsAuthoring-", StringComparison.Ordinal)) Directory.Delete(_directory, true);
        }
        private ForgeAuthoringValidation Cache => (ForgeAuthoringValidation)typeof(DiagnosticsWindow).GetField("_authoring", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_window);
        /// <summary>Reads the owning Diagnostics window's status for one tab.</summary>
        /// <param name="index">Tab index.</param>
        /// <returns>The tab's text and severity icon.</returns>
        private GUIContent Summary(int index) => (GUIContent)typeof(DiagnosticsWindow).GetMethod("TabSummary", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_window, new object[] { index });
        /// <summary>Asserts shared Preference Rules Collect Hidden Issues Without Normalization Or Logging using isolated fixture state.</summary>
        [Test] public void SharedPreferenceRulesCollectHiddenIssuesWithoutNormalizationOrLogging()
        {
            var preferences = new DiagnosticsPreferences { LastTab = (FORGE_AUDIENCE)99, LoadedHistoryLimit = 0, OverlayPosition = new Vector2(float.NaN, 0), OverlaySize = Vector2.zero, OverlayBackgroundTransparency = -5 };
            preferences.Player = null; preferences.Developer.Topics.Add(" ");
            preferences.TopicColours.Add(null); preferences.TopicColours.Add(new DiagnosticsTopic { Name = "Duplicate" }); preferences.TopicColours.Add(new DiagnosticsTopic { Name = "duplicate" });
            string before = JsonUtility.ToJson(preferences);
            var result = DiagnosticsAuthoringRules.Preferences(preferences);
            using (var cache = new ForgeAuthoringValidation(() => new[] { result }))
            {
                foreach (string section in new[] { "Console", "History", "Filters", "Topic colours", "Performance overlay" }) Assert.That(cache.Summary(section).Severity, Is.EqualTo(FORGE_AUTHORING_SEVERITY.ERROR), section);
                Assert.That(JsonUtility.ToJson(preferences), Is.EqualTo(before));
                preferences.Validate(); Assert.That(DiagnosticsPreferenceRules.Issues(preferences), Is.Empty, "Explicit runtime normalization still repairs the same supported invalid values.");
            }
            LogAssert.NoUnexpectedReceived();
        }
        /// <summary>Asserts inactive Tabs Report Actual Preference And Health Evidence Before Opening using isolated fixture state.</summary>
        [Test] public void InactiveTabsReportActualPreferenceAndHealthEvidenceBeforeOpening()
        {
            Assert.That(Summary(2).text, Does.Contain("Not checked")); Assert.That(_service.CheckResults, Is.Empty);
            _service.Preferences.LoadedHistoryLimit = -1; Cache.Invalidate();
            Assert.That(Summary(1).text, Does.Contain("Warning")); Assert.That(Summary(1).image, Is.Not.Null);
            _service.Preferences.OverlaySize = Vector2.zero; Cache.Invalidate();
            Assert.That(Summary(1).text, Does.Contain("Error"));
            _service.CheckResults.Add(new ForgeCheckResult("Actual fixture result", FORGE_CHECK_STATUS.FAIL, "Failure details", "Correct the registered owner."));
            Assert.That(Summary(2).text, Does.Contain("Error")); Assert.That(Summary(2).image, Is.Not.Null);
            Assert.That(_service.Checking, Is.False, "Reading inactive summaries must not start health work.");
            _service.CheckResults.Clear(); Assert.That(Summary(2).text, Does.Contain("Not checked"));
            _service.Session.Begin("authoring_session", FORGE_CHEAT_POLICY.PLAYER_CHOICE); _service.Session.EnableCheats();
            Assert.That(Summary(4).text, Does.Contain("Warning")); Assert.That(Summary(4).text, Does.Contain("cheats enabled"));
            _service.Session.End(); Assert.That(Summary(4).text, Does.Contain("Not checked"));
            LogAssert.NoUnexpectedReceived();
        }
        /// <summary>Asserts actual Preference Save Invalidates Window And Registry While Log Capture Does Not using isolated fixture state.</summary>
        [Test] public void ActualPreferenceSaveInvalidatesWindowAndRegistryWhileLogCaptureDoesNot()
        {
            var provider = typeof(DiagnosticsWindow).Assembly.GetType("Geurts.GameForge.Diagnostics.Editor.DiagnosticsSettingsValidation");
            provider.GetMethod("ObserveOwner", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            _service.Save(); int registryChanges = 0; Action changed = () => registryChanges++;
            ForgeSettingsValidationRegistry.Changed += changed;
            try
            {
                _service.Preferences.LoadedHistoryLimit = -1; Cache.Invalidate(); Assert.That(Summary(1).text, Does.Contain("Warning"));
                _service.Preferences.LoadedHistoryLimit = 10; _service.Save();
                Assert.That(Summary(1).text, Does.Contain("Checked")); Assert.That(Cache.Summary().FindingCount, Is.Zero);
                Assert.That(registryChanges, Is.EqualTo(1));
                Assert.That(ForgeSettingsValidationRegistry.Evaluate(_service.Preferences, "God native settings").State, Is.EqualTo(FORGE_AUTHORING_STATE.CHECKED));
                ForgeLog.Info("Authoring fixture capture", FORGE_AUDIENCE.DEVELOPER); _service.Tick();
                Assert.That(registryChanges, Is.EqualTo(1), "Incoming log records must not invalidate preference rules.");
            }
            finally { ForgeSettingsValidationRegistry.Changed -= changed; }
        }
        /// <summary>Asserts closing Window Disposes Its Preference Cache And Owned Callbacks using isolated fixture state.</summary>
        [Test] public void ClosingWindowDisposesItsPreferenceCacheAndOwnedCallbacks()
        {
            var cache = Cache; cache.Refresh(); Object.DestroyImmediate(_window); _window = null;
            _service.Save(); Assert.Throws<ObjectDisposedException>(() => cache.Refresh()); LogAssert.NoUnexpectedReceived();
        }
        /// <summary>Asserts reload And Quit Release Prevents Late Native Draw From Recreating An Odin Tree using isolated fixture state.</summary>
        [Test] public void ReloadAndQuitReleasePreventsLateNativeDrawFromRecreatingAnOdinTree()
        {
            var cache = Cache; cache.Refresh();
            var release = typeof(DiagnosticsWindow).GetMethod("ReleaseResources", BindingFlags.Instance | BindingFlags.NonPublic);
            release.Invoke(_window, null);
            typeof(DiagnosticsWindow).GetMethod("DrawEditors", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_window, null);
            typeof(DiagnosticsWindow).GetMethod("BindService", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_window, new object[] { _service });
            Assert.That(typeof(DiagnosticsWindow).GetField("_preferences", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_window), Is.Null);
            Assert.That(Cache, Is.Null); Assert.Throws<ObjectDisposedException>(() => cache.Refresh());
            _service.Save(); LogAssert.NoUnexpectedReceived();
        }
#pragma warning disable CS0618
        /// <summary>Asserts retained Legacy Asset Is Read Only And Explicit Reset Supports Undo using isolated fixture state.</summary>
        [Test] public void RetainedLegacyAssetIsReadOnlyAndExplicitResetSupportsUndo()
        {
            var asset = ScriptableObject.CreateInstance<GeurtsDiagnosticsSettings>();
            try
            {
                var data = new SerializedObject(asset); data.FindProperty("_logBufferCapacity").intValue = 2; data.FindProperty("_performanceSampleIntervalSeconds").floatValue = -1; data.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(asset.LogBufferCapacity, Is.EqualTo(2), "Native authoring must not silently repair ignored migration data.");
                string before = EditorJsonUtility.ToJson(asset);
                var result = DiagnosticsAuthoringRules.Legacy(asset);
                Assert.That(result.Findings.Count, Is.EqualTo(3)); Assert.That(EditorJsonUtility.ToJson(asset), Is.EqualTo(before));
                asset.ResetToMilestone001Defaults(); Undo.FlushUndoRecordObjects(); Assert.That(asset.LogBufferCapacity, Is.EqualTo(500));
                Undo.PerformUndo(); Assert.That(asset.LogBufferCapacity, Is.EqualTo(2)); Assert.That(asset.PerformanceSampleIntervalSeconds, Is.EqualTo(-1));
                LogAssert.NoUnexpectedReceived();
            }
            finally { Undo.ClearUndo(asset); Object.DestroyImmediate(asset); }
        }
#pragma warning restore CS0618
        /// <summary>Asserts native Multi Object Console Inspector Keeps Actual Reference Context And Undo using isolated fixture state.</summary>
        [Test] public void NativeMultiObjectConsoleInspectorKeepsActualReferenceContextAndUndo()
        {
            var first = new GameObject("CTRL_Diagnostics_First", typeof(RectTransform)); var second = new GameObject("CTRL_Diagnostics_Second", typeof(RectTransform)); UnityEditor.Editor inspector = null;
            try
            {
                var a = first.AddComponent<DiagnosticsConsolePanel>(); var b = second.AddComponent<DiagnosticsConsolePanel>();
                b.Configure(null, (RectTransform)second.transform, null, null);
                inspector = UnityEditor.Editor.CreateEditor(new Object[] { a, b });
                var results = ((System.Collections.Generic.IEnumerable<ForgeAuthoringObjectResult>)inspector.GetType().GetMethod("EvaluateAuthoring", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(inspector, null)).ToArray();
                Assert.That(results.Count(), Is.EqualTo(2)); Assert.That(results[0].Owner, Does.Contain(first.name)); Assert.That(results[0].Findings.Count, Is.EqualTo(4)); Assert.That(results[1].Findings.Count, Is.EqualTo(3));
                string before = EditorJsonUtility.ToJson(b); DiagnosticsAuthoringRules.Console(b); Assert.That(EditorJsonUtility.ToJson(b), Is.EqualTo(before));
                Undo.RecordObject(b, "Diagnostics connection fixture"); b.Configure(null, null, null, null); Undo.FlushUndoRecordObjects();
                Assert.That(DiagnosticsAuthoringRules.Console(b).Findings.Count, Is.EqualTo(4)); Undo.PerformUndo(); Assert.That(DiagnosticsAuthoringRules.Console(b).Findings.Count, Is.EqualTo(3));
                LogAssert.NoUnexpectedReceived();
            }
            finally { if (inspector) Object.DestroyImmediate(inspector); Undo.ClearUndo(second.GetComponent<DiagnosticsConsolePanel>()); Object.DestroyImmediate(first); Object.DestroyImmediate(second); }
        }
    }
}
