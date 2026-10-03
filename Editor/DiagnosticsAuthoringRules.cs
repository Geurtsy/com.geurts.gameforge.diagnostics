// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;

namespace Geurts.GameForge.Diagnostics.Editor
{
    /// <summary>Read-only owner adapters for actual preferences, configured console references and retained migration data.</summary>
    public static class DiagnosticsAuthoringRules
    {
        public static ForgeAuthoringObjectResult Preferences(DiagnosticsPreferences value, string owner = "Diagnostics preferences") => value == null
            ? new ForgeAuthoringObjectResult(owner, FORGE_AUTHORING_STATE.UNAVAILABLE, detail: "Enable Diagnostics through God to make its preferences available.")
            : new ForgeAuthoringObjectResult(owner, FORGE_AUTHORING_STATE.CHECKED, DiagnosticsPreferenceRules.Issues(value).Select(issue =>
                new ForgeAuthoringFinding(issue.Section, issue.Field, issue.Message, issue.Warning ? FORGE_AUTHORING_SEVERITY.WARNING : FORGE_AUTHORING_SEVERITY.ERROR)));
        public static ForgeAuthoringObjectResult Console(DiagnosticsConsolePanel panel)
        {
            if (!panel) return new ForgeAuthoringObjectResult("Missing console panel", FORGE_AUTHORING_STATE.UNAVAILABLE);
            var findings = new List<ForgeAuthoringFinding>(); var data = new SerializedObject(panel);
            foreach (string field in new[] { "_console", "_container", "_scroll", "_nativeText" })
                if (!data.FindProperty(field).objectReferenceValue) findings.Add(new ForgeAuthoringFinding("Console connection", field,
                    "Choose the existing configured console reference. Run the explicit Build Forge console setup to wire the Diagnostics panel; validation does not create another console."));
            return ForgeAuthoringObjectResult.Checked(panel, findings.ToArray());
        }
#pragma warning disable CS0618
        public static ForgeAuthoringObjectResult Legacy(GeurtsDiagnosticsSettings value)
        {
            if (!value) return new ForgeAuthoringObjectResult("Missing migration asset", FORGE_AUTHORING_STATE.UNAVAILABLE);
            var findings = new List<ForgeAuthoringFinding> { new ForgeAuthoringFinding("Validation And Defaults", "Migration data", "This asset is retained for migration and does not control current Diagnostics. Edit active preferences through God or the Diagnostics window.", FORGE_AUTHORING_SEVERITY.WARNING) };
            if (value.LogBufferCapacity < GeurtsDiagnosticsSettings.MIN_LOG_BUFFER_CAPACITY || value.LogBufferCapacity > GeurtsDiagnosticsSettings.MAX_LOG_BUFFER_CAPACITY)
                findings.Add(new ForgeAuthoringFinding("Logging Buffer", "LogBufferCapacity", "Choose a retained legacy capacity from 50 to 10000; inspected migration data is not automatically changed."));
            if (!DiagnosticsPreferenceRules.Finite(value.PerformanceSampleIntervalSeconds) || value.PerformanceSampleIntervalSeconds < .05f || value.PerformanceSampleIntervalSeconds > 5)
                findings.Add(new ForgeAuthoringFinding("Performance Overlay Sampling", "PerformanceSampleIntervalSeconds", "Choose a finite legacy sample interval from 0.05 to 5 seconds."));
            if (!DiagnosticsPreferenceRules.Finite(value.OverlayRefreshIntervalSeconds) || value.OverlayRefreshIntervalSeconds < .05f || value.OverlayRefreshIntervalSeconds > 5)
                findings.Add(new ForgeAuthoringFinding("Performance Overlay Sampling", "OverlayRefreshIntervalSeconds", "Choose a finite legacy refresh interval from 0.05 to 5 seconds."));
            return ForgeAuthoringObjectResult.Checked(value, findings.ToArray());
        }
        public static ForgeAuthoringObjectResult Legacy(GeurtsDiagnosticsManager value) => value
            ? ForgeAuthoringObjectResult.Checked(value, new ForgeAuthoringFinding("Migration data", "Legacy manager", "God owns Diagnostics lifecycle. This retained component cannot start or stop an independent service; remove it explicitly after migrating existing references.", FORGE_AUTHORING_SEVERITY.WARNING))
            : new ForgeAuthoringObjectResult("Missing migration component", FORGE_AUTHORING_STATE.UNAVAILABLE);
#pragma warning restore CS0618
    }

    /// <summary>Owns the optional God settings provider and changes only its cached rule registration on real preference changes.</summary>
    [InitializeOnLoad]
    internal static class DiagnosticsSettingsValidation
    {
        private static IDisposable _registration;
        private static DiagnosticsService _service;
        static DiagnosticsSettingsValidation()
        {
            Register(); EditorApplication.update += ObserveOwner;
            AssemblyReloadEvents.beforeAssemblyReload += Dispose; EditorApplication.quitting += Dispose;
        }
        private static void Register()
        {
            var previous = _registration;
            _registration = ForgeSettingsValidationRegistry.Register<DiagnosticsPreferences>(value => DiagnosticsAuthoringRules.Preferences(value));
            previous?.Dispose();
        }
        private static void ObserveOwner()
        {
            var current = DiagnosticsService.Current;
            if (ReferenceEquals(current, _service)) return;
            if (_service != null) _service.PreferencesChanged -= Register;
            _service = current;
            if (_service != null) _service.PreferencesChanged += Register;
            Register();
        }
        private static void Dispose()
        {
            EditorApplication.update -= ObserveOwner;
            AssemblyReloadEvents.beforeAssemblyReload -= Dispose; EditorApplication.quitting -= Dispose;
            if (_service != null) _service.PreferencesChanged -= Register;
            _service = null; _registration?.Dispose(); _registration = null;
        }
    }
}
