// IMPORTANT: This script must comply with Docs/GeurtsTechnicalGuidelines.md and folder placement rules in Docs/GeurtsFolderStructureGuidelines.md.
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>
    /// Runtime coordinator that initialises the Milestone 001 Geurts diagnostics logging spine.
    /// </summary>
    public sealed class GeurtsDiagnosticsManager : MonoBehaviour
    {
        private const float _initialisationMessageMinimumDelaySeconds = 0.25f;
        private const float _initialisationMessageRetryDurationSeconds = 5f;
        private const float _pendingFlushIntervalSeconds = 0.1f;

        [SerializeField, Tooltip("Optional settings asset used to configure Milestone 001 diagnostics logging defaults.")]
        private GeurtsDiagnosticsSettings _settings;

        [SerializeField, Tooltip("Initialise the diagnostics logging spine during Awake.")]
        private bool _initialiseOnAwake = true;

        [SerializeField, Tooltip("Keep this diagnostics manager alive when scenes change.")]
        private bool _dontDestroyOnLoad = true;

        [SerializeField, Tooltip("Emit a startup confirmation log when diagnostics initialises.")]
        private bool _logInitialisationMessage = true;

        private GeurtsQuantumConsoleLogSink _quantumConsoleLogSink;
        private bool _isInitialised;
        private bool _isInitialisationMessagePending;
        private bool _hasQueuedInitialisationMessage;
        private float _initialisationMessageQueuedAt;
        private float _nextPendingFlushTime;

        /// <summary>
        /// Gets the active diagnostics manager instance, if one has been initialised in the scene.
        /// </summary>
        public static GeurtsDiagnosticsManager Instance { get; private set; }

        /// <summary>
        /// Gets whether this manager has configured the Geurts logging spine.
        /// </summary>
        public bool IsInitialised => _isInitialised;

        /// <summary>
        /// Gets whether the startup message has been queued or emitted through the Geurts logging facade.
        /// </summary>
        public bool HasQueuedInitialisationMessage => _hasQueuedInitialisationMessage;

        /// <summary>
        /// Gets the settings asset currently assigned to this diagnostics manager.
        /// </summary>
        public GeurtsDiagnosticsSettings Settings => _settings;

        /// <summary>
        /// Initialises the Quantum Console log sink and prepares the Milestone 001 startup diagnostic message.
        /// </summary>
        public void Initialise()
        {
            if (_isInitialised)
            {
                return;
            }

            if (_quantumConsoleLogSink == null)
            {
                _quantumConsoleLogSink = new GeurtsQuantumConsoleLogSink();
            }

            ConfigureLoggerFromSettings();
            _isInitialised = true;

            if (_logInitialisationMessage)
            {
                QueueInitialisationMessage();
            }
        }

        /// <summary>
        /// Clears the active Geurts logging configuration owned by this manager.
        /// </summary>
        public void Shutdown()
        {
            if (!_isInitialised)
            {
                return;
            }

            if (_quantumConsoleLogSink != null)
            {
                _quantumConsoleLogSink.ClearPendingMessages();
            }

            GeurtsLogger.ClearConfiguration();
            _isInitialised = false;
            _isInitialisationMessagePending = false;
            _hasQueuedInitialisationMessage = false;
        }

        /// <summary>
        /// Assigns a settings asset and refreshes logger stack-trace settings when already initialised.
        /// </summary>
        /// <param name="settings">The settings asset to use for diagnostics logging defaults.</param>
        public void SetSettings(GeurtsDiagnosticsSettings settings)
        {
            _settings = settings;

            if (_isInitialised)
            {
                ConfigureLoggerFromSettings();
            }
        }

        private void Awake()
        {
            if (!TryClaimSingleton())
            {
                Destroy(gameObject);
                return;
            }

            if (_dontDestroyOnLoad)
            {
                DontDestroyOnLoad(gameObject);
            }

            if (_initialiseOnAwake)
            {
                Initialise();
            }
        }

        private void Update()
        {
            if (!_isInitialised || _quantumConsoleLogSink == null)
            {
                return;
            }

            if (Time.unscaledTime < _nextPendingFlushTime)
            {
                return;
            }

            _nextPendingFlushTime = Time.unscaledTime + _pendingFlushIntervalSeconds;
            TryEmitPendingInitialisationMessage();
            _quantumConsoleLogSink.FlushPendingMessages();
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            Shutdown();
            Instance = null;
        }

        private bool TryClaimSingleton()
        {
            if (Instance == null)
            {
                Instance = this;
                return true;
            }

            return Instance == this;
        }

        private void ConfigureLoggerFromSettings()
        {
            bool includeInfoStackTraces = _settings != null && _settings.IncludeInfoStackTraces;
            bool includeWarningStackTraces = _settings != null && _settings.IncludeWarningStackTraces;
            bool includeErrorStackTraces = _settings == null || _settings.IncludeErrorStackTraces;

            GeurtsLogger.Configure(
                _quantumConsoleLogSink,
                includeInfoStackTraces,
                includeWarningStackTraces,
                includeErrorStackTraces);
        }

        private void QueueInitialisationMessage()
        {
            _isInitialisationMessagePending = true;
            _hasQueuedInitialisationMessage = false;
            _initialisationMessageQueuedAt = Time.unscaledTime;
            _nextPendingFlushTime = 0f;
        }

        private void TryEmitPendingInitialisationMessage()
        {
            if (!_isInitialisationMessagePending)
            {
                return;
            }

            float elapsedSeconds = Time.unscaledTime - _initialisationMessageQueuedAt;

            if (elapsedSeconds < _initialisationMessageMinimumDelaySeconds)
            {
                return;
            }

            if (!_quantumConsoleLogSink.IsQuantumConsoleProcessorReady
                && elapsedSeconds < _initialisationMessageRetryDurationSeconds)
            {
                return;
            }

            GeurtsLogger.LogInfo("GeurtsDiagnostics initialised.", GEURTS_LOG_CATEGORY.DIAGNOSTICS, this);
            _hasQueuedInitialisationMessage = true;
            _isInitialisationMessagePending = false;
        }
    }
}
