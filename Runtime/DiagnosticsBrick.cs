// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.Scripting;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>The sole entry point is God's brick lifecycle. No independent auto-start manager exists.</summary>
    [Brick, Preserve]
    public sealed class DiagnosticsBrick : IBrick, IBrickSettingsEditor, IBrickSettingsValidation
    {
        /// <summary>Checks supported saved configuration while disabled or running, without starting services or repairing stored values.</summary>
        /// <param name="json">The complete object payload from this owner's settings envelope.</param>
        public void ValidateSettingsJson(string json) => BrickSettingsStore.ValidateJson<DiagnosticsPreferences>(json);

        public const string PackageId = "com.geurts.gameforge.diagnostics";
        private DiagnosticsService _service;
        private DiagnosticsRuntime _runner;
        private GameObject _owner;
        public string Id => PackageId;
        public string DisplayName => "Geurts Game Forge Diagnostics";
        public string Version => "0.11.10";
        public string[] Dependencies => new[] { BrickHost.GodId };
        public object Settings => _service?.Preferences;
        /// <summary>Acquires the optional capability and capture hooks; creates a persistent pump only in a running game.</summary>
        /// <param name="context">Owning lifecycle or contextual evidence supplied by the caller; unrelated ownership is preserved.</param>
        public void Start(BrickContext context)
        {
            _service = new DiagnosticsService(context.Settings, DiagnosticsApplication.History);
            DiagnosticsService.Current = _service;
            context.Provide<IForgeLogCapture>(_service);
            context.Provide<IForgeGameplaySession>(DiagnosticsApplication.Session);
            context.Own(ForgeDiagnostics.Register(new ForgeHealthCheck { Owner = Id, Id = "Logging", Description = "Diagnostics capture and session storage", Run = () =>
                new ForgeCheckResult("Logging", _service.StorageError == null && _service.CaptureError == null && ForgeLog.CaptureAvailable ? FORGE_CHECK_STATUS.PASS : FORGE_CHECK_STATUS.FAIL,
                    _service.CaptureError ?? _service.StorageError ?? ("Capture available: " + ForgeLog.CaptureAvailable + "; " + _service.History.Count + " original records retained; " + _service.History.Bytes + " bytes on disk."), "Review capture/storage status in Diagnostics. Restart the provider after correcting a failure.") }));
            context.Own(ForgeDiagnostics.Register(new ForgeHealthCheck { Owner = Id, Id = "QuantumConsole", Description = "Runtime Quantum Console and Diagnostics panel connection", Run = DiagnosticsConsolePanel.CheckConnection }));
            context.Own(ForgeDiagnostics.Register(new ForgeInspection { Owner = Id, Id = "Session", Label = "Gameplay session", Audience = FORGE_AUDIENCE.PLAYER,
                Read = () => DiagnosticsApplication.Session.Active ? DiagnosticsApplication.Session.SessionId + (DiagnosticsApplication.Session.CheatsEnabled ? " — cheats enabled" : " — cheats off") : "Menu / no gameplay session" }));
            if (Application.isPlaying)
            {
                _owner = ForgeBootstrap.CreateRuntimeHost("CTRL_Diagnostics_Runtime");
                _runner = _owner.AddComponent<DiagnosticsRuntime>(); _runner.Initialize(_service);
            }
        }
        /// <summary>Stops all brick-owned work. Application history and gameplay-session flags survive re-enabling.</summary>
        public void Stop()
        {
            try { if (_runner) _runner.Shutdown(); }
            finally
            {
                if (_owner) UnityEngine.Object.Destroy(_owner);
                _runner = null; _owner = null;
                try { _service?.Dispose(); }
                finally { if (ReferenceEquals(DiagnosticsService.Current, _service)) DiagnosticsService.Current = null; _service = null; }
            }
        }
        /// <summary>Saves the brick's settings through God.</summary>
        public void Save() => _service?.Save();
    }
    /// <summary>Resources whose lifetime is the application session, distinct from provider enable/disable and gameplay sessions.</summary>
    public static class DiagnosticsApplication
    {
        private static DiagnosticsHistory _history;
        private static DiagnosticsSession _session = new DiagnosticsSession();
        public static DiagnosticsHistory History => _history ?? (_history = new DiagnosticsHistory(Application.temporaryCachePath));
        public static DiagnosticsSession Session => _session;
        /// <summary>Closes session resources when the app or Editor execution context ends.</summary>
        public static void Close() { BrickHost.Shutdown(); _history?.Dispose(); _history = null; _session = new DiagnosticsSession(); }
        /// <summary>Resets Diagnostics session resources and registers one shutdown callback for the new execution context.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Close(); Application.quitting -= Close; Application.quitting += Close; }
    }
}
