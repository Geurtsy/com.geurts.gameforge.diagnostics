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
        /// <summary>Reads the supplied preference values and returns owner rules; unavailable preferences remain explicit.</summary>
        /// <param name="value">The DiagnosticsPreferences value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <param name="owner">Caller-supplied string input selecting the owner for this operation.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Preferences(DiagnosticsPreferences value, string owner = "Diagnostics preferences") => value == null
            ? new ForgeAuthoringObjectResult(owner, FORGE_AUTHORING_STATE.UNAVAILABLE, detail: "Enable Diagnostics through God to make its preferences available.")
            : new ForgeAuthoringObjectResult(owner, FORGE_AUTHORING_STATE.CHECKED, DiagnosticsPreferenceRules.Issues(value).Select(issue =>
                ForgeAuthoringFinding.Detailed(issue.Section, issue.Field, issue.Message, issue.Warning ? FORGE_AUTHORING_SEVERITY.WARNING : FORGE_AUTHORING_SEVERITY.ERROR, ruleId: "preferences_configuration", ownerPackageId: "com.geurts.gameforge.diagnostics", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing.")));
        /// <summary>Checks the selected Diagnostics panel references without configuring or creating console objects.</summary>
        /// <param name="panel">Caller-supplied DiagnosticsConsolePanel input selecting the panel for this operation.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Console(DiagnosticsConsolePanel panel)
        {
            if (!panel) return new ForgeAuthoringObjectResult("Missing console panel", FORGE_AUTHORING_STATE.UNAVAILABLE);
            var findings = new List<ForgeAuthoringFinding>(); var data = new SerializedObject(panel);
            foreach (string field in new[] { "_console", "_container", "_scroll", "_nativeText" })
                if (!data.FindProperty(field).objectReferenceValue) findings.Add(ForgeAuthoringFinding.Detailed("Console connection", field,
                    "Choose the existing configured console reference. Run the explicit Build Forge console setup to wire the Diagnostics panel; validation does not create another console.", ruleId: "console_reference", ownerPackageId: "com.geurts.gameforge.diagnostics", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            return ForgeAuthoringObjectResult.Checked(panel, findings.Select(finding => finding.ForObject(panel, finding.Field == "Id" ? "_id" : finding.Field)).ToArray());
        }
#pragma warning disable CS0618
        /// <summary>Reports retained migration data and current owner boundaries without starting an independent legacy service.</summary>
        /// <param name="value">The GeurtsDiagnosticsSettings value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Legacy(GeurtsDiagnosticsSettings value)
        {
            if (!value) return new ForgeAuthoringObjectResult("Missing migration asset", FORGE_AUTHORING_STATE.UNAVAILABLE);
            var findings = new List<ForgeAuthoringFinding> { ForgeAuthoringFinding.Detailed("Validation And Defaults", "Migration data", "This asset is retained for migration and does not control current Diagnostics. Edit active preferences through God or the Diagnostics window.", FORGE_AUTHORING_SEVERITY.WARNING, ruleId: "migration_asset", ownerPackageId: "com.geurts.gameforge.diagnostics", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing.") };
            if (value.LogBufferCapacity < GeurtsDiagnosticsSettings.MIN_LOG_BUFFER_CAPACITY || value.LogBufferCapacity > GeurtsDiagnosticsSettings.MAX_LOG_BUFFER_CAPACITY)
                findings.Add(ForgeAuthoringFinding.Detailed("Logging Buffer", "LogBufferCapacity", "Choose a retained legacy capacity from 50 to 10000; inspected migration data is not automatically changed.", ruleId: "legacy_log_capacity", ownerPackageId: "com.geurts.gameforge.diagnostics", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            if (!DiagnosticsPreferenceRules.Finite(value.PerformanceSampleIntervalSeconds) || value.PerformanceSampleIntervalSeconds < .05f || value.PerformanceSampleIntervalSeconds > 5)
                findings.Add(ForgeAuthoringFinding.Detailed("Performance Overlay Sampling", "PerformanceSampleIntervalSeconds", "Choose a finite legacy sample interval from 0.05 to 5 seconds.", ruleId: "legacy_sample_interval", ownerPackageId: "com.geurts.gameforge.diagnostics", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            if (!DiagnosticsPreferenceRules.Finite(value.OverlayRefreshIntervalSeconds) || value.OverlayRefreshIntervalSeconds < .05f || value.OverlayRefreshIntervalSeconds > 5)
                findings.Add(ForgeAuthoringFinding.Detailed("Performance Overlay Sampling", "OverlayRefreshIntervalSeconds", "Choose a finite legacy refresh interval from 0.05 to 5 seconds.", ruleId: "legacy_refresh_interval", ownerPackageId: "com.geurts.gameforge.diagnostics", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            return ForgeAuthoringObjectResult.Checked(value, findings.Select(finding => finding.ForObject(value, finding.Field == "Id" ? "_id" : finding.Field)).ToArray());
        }
        /// <summary>Reports retained migration data and current owner boundaries without starting an independent legacy service.</summary>
        /// <param name="value">The GeurtsDiagnosticsManager value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Legacy(GeurtsDiagnosticsManager value) => value
            ? ForgeAuthoringObjectResult.Checked(value, ForgeAuthoringFinding.Detailed("Migration data", "Legacy manager", "God owns Diagnostics lifecycle. This retained component cannot start or stop an independent service; remove it explicitly after migrating existing references.", FORGE_AUTHORING_SEVERITY.WARNING, ruleId: "migration_manager", ownerPackageId: "com.geurts.gameforge.diagnostics", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."))
            : new ForgeAuthoringObjectResult("Missing migration component", FORGE_AUTHORING_STATE.UNAVAILABLE);
#pragma warning restore CS0618
    }

    /// <summary>Owns the optional God settings provider and changes only its cached rule registration on real preference changes.</summary>
    [InitializeOnLoad]
    internal static class DiagnosticsSettingsValidation
    {
        private static IDisposable _registration;
        private static DiagnosticsService _service;
        /// <summary>Registers the preference validator and observes service changes until reload or shutdown.</summary>
        static DiagnosticsSettingsValidation()
        {
            Register(); EditorApplication.update += ObserveOwner;
            AssemblyReloadEvents.beforeAssemblyReload += Dispose; EditorApplication.quitting += Dispose;
        }
        /// <summary>Replaces the current God settings validation registration with one for Diagnostics preferences.</summary>
        private static void Register()
        {
            var previous = _registration;
            _registration = ForgeSettingsValidationRegistry.Register<DiagnosticsPreferences>(value => DiagnosticsAuthoringRules.Preferences(value));
            previous?.Dispose();
        }
        /// <summary>Moves the preference-change subscription when God changes the active Diagnostics service.</summary>
        private static void ObserveOwner()
        {
            var current = DiagnosticsService.Current;
            if (ReferenceEquals(current, _service)) return;
            if (_service != null) _service.PreferencesChanged -= Register;
            _service = current;
            if (_service != null) _service.PreferencesChanged += Register;
            Register();
        }
        /// <summary>Detaches Editor and service callbacks and releases the validation registration.</summary>
        private static void Dispose()
        {
            EditorApplication.update -= ObserveOwner;
            AssemblyReloadEvents.beforeAssemblyReload -= Dispose; EditorApplication.quitting -= Dispose;
            if (_service != null) _service.PreferencesChanged -= Register;
            _service = null; _registration?.Dispose(); _registration = null;
        }
    }
}
