// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections;
using Geurts.GameForge.God;
using QFSW.QC;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>God-created main-thread pump, independent of scene lifetime.</summary>
    public sealed class DiagnosticsRuntime : MonoBehaviour
    {
        private DiagnosticsService _service;
        private DiagnosticsConsolePanel _panel;
        private DiagnosticsPerformance _performance;
        private DiagnosticsConsoleOwner _consoleOwner;
        private IEnumerator _checks;
        private float _nextRefresh, _previousScale = 1;
        private bool _pausedGameplay;
        public static DiagnosticsRuntime Instance { get; private set; }
        public DiagnosticsPerformance Performance => _performance;
        /// <summary>Acquires the runtime presentation and Windows sampler after God starts this brick.</summary>
        /// <param name="service">Existing registered service used by this view; creating the view does not enable its owner.</param>
        public void Initialize(DiagnosticsService service) { Instance = this; _service = service; _service.Session.Ended += ReleaseSessionPause; _consoleOwner = new DiagnosticsConsoleOwner(service); _performance = new DiagnosticsPerformance(); _performance.Start(); }
        /// <summary>Restores the gameplay time scale when Diagnostics releases its session pause.</summary>
        private void ReleaseSessionPause() { if (_pausedGameplay) { Time.timeScale = _previousScale; _pausedGameplay = false; } }
        /// <summary>Processes pending Diagnostics work and updates the runtime console and performance sample for the frame.</summary>
        private void Update()
        {
            if (_service == null) return;
            _service.Tick(); _performance.Tick(Time.unscaledDeltaTime);
            if (_checks != null && !_checks.MoveNext()) { _checks = null; _service.Response(_service.Stage, FORGE_AUDIENCE.DEVELOPER); }
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + .2f;
            var selectedConsole = DeveloperConsoleBridge.CurrentConsole;
            if (_panel && (!selectedConsole || _panel.gameObject != selectedConsole.gameObject)) { _panel.Detach(); _panel = null; }
            if (!_panel)
            {
                var console = selectedConsole;
                if (console) { _panel = console.GetComponent<DiagnosticsConsolePanel>(); if (_panel) _panel.Attach(_service); }
            }
        }
        /// <summary>Starts on-demand runtime checks without blocking the command input.</summary>
        /// <param name="owner">Caller-supplied string input selecting the owner for this operation.</param>
        /// <param name="deep">Caller-supplied bool input selecting the deep for this operation.</param>
        public static void StartChecks(string owner = null, bool deep = false)
        {
            if (!Instance) throw new System.InvalidOperationException("Run runtime checks in Play Mode, or use the Diagnostics Editor window.");
            if (Instance._checks == null) Instance._checks = Instance._service.RunChecks(owner, deep);
        }
        /// <summary>Pauses simulation only, preserving real-time diagnostics.</summary>
        /// <param name="paused">Caller-supplied bool input selecting the paused for this operation.</param>
        public static void PauseGameplay(bool paused)
        {
            if (!Instance) throw new System.InvalidOperationException("Gameplay is not running.");
            Instance._service.Session.RequireCheat();
            if (paused && !Instance._pausedGameplay) { Instance._previousScale = Time.timeScale; Time.timeScale = 0; }
            if (!paused && Instance._pausedGameplay) Time.timeScale = Instance._previousScale;
            Instance._pausedGameplay = paused;
        }
        /// <summary>Releases UI and sampler resources once and restores a pause owned by this component.</summary>
        public void Shutdown()
        {
            if (_service == null) return;
            ReleaseSessionPause(); _service.Session.Ended -= ReleaseSessionPause;
            _consoleOwner?.Dispose(); _consoleOwner = null;
            (_checks as System.IDisposable)?.Dispose(); _checks = null;
            if (_panel) _panel.Detach(); _performance?.Dispose(); _service = null;
            if (Instance == this) Instance = null;
        }
        /// <summary>Shuts down the runtime Diagnostics owner when its Unity component is destroyed.</summary>
        private void OnDestroy() { Shutdown(); }
    }
}
