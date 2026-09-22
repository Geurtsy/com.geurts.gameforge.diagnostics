// IMPORTANT: This script must comply with Docs/GeurtsTechnicalGuidelines.md and folder placement rules in Docs/GeurtsFolderStructureGuidelines.md.
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>
    /// Runtime-safe ScriptableObject settings for the Milestone 001 Geurts diagnostics brick.
    /// </summary>
    [System.Obsolete("Retained migration data only. Active preferences are DiagnosticsPreferences stored by God; this asset no longer controls runtime logging, export, overlay or history.")]
    public sealed class GeurtsDiagnosticsSettings : ScriptableObject
    {
        /// <summary>
        /// Minimum supported in-memory log buffer capacity.
        /// </summary>
        public const int MIN_LOG_BUFFER_CAPACITY = 50;

        /// <summary>
        /// Default in-memory log buffer capacity for Milestone 001.
        /// </summary>
        public const int DEFAULT_LOG_BUFFER_CAPACITY = 500;

        /// <summary>
        /// Maximum supported in-memory log buffer capacity for simple Milestone 001 settings.
        /// </summary>
        public const int MAX_LOG_BUFFER_CAPACITY = 10000;

        /// <summary>
        /// Minimum supported performance sample interval in seconds.
        /// </summary>
        public const float MIN_SAMPLE_INTERVAL_SECONDS = 0.05f;

        /// <summary>
        /// Default performance sample and overlay refresh interval in seconds.
        /// </summary>
        public const float DEFAULT_SAMPLE_INTERVAL_SECONDS = 0.25f;

        /// <summary>
        /// Maximum supported performance sample interval in seconds.
        /// </summary>
        public const float MAX_SAMPLE_INTERVAL_SECONDS = 5f;

        /// <summary>
        /// Default local export folder name under Application.persistentDataPath.
        /// </summary>
        public const string DEFAULT_EXPORT_FOLDER_NAME = "Diagnostics";

        /// <summary>
        /// Default performance overlay anchor name until the overlay position enum is introduced.
        /// </summary>
        public const string DEFAULT_OVERLAY_POSITION_NAME = "TopLeft";

        [BoxGroup("Runtime Mode Defaults")]
        [SerializeField, Tooltip("When enabled, diagnostics boot into developer-facing defaults. Disable for player-facing defaults.")]
        private bool _startInDeveloperMode = true;

        [BoxGroup("Logging Severity")]
        [SerializeField, Tooltip("The minimum severity shown when developer diagnostics defaults are active.")]
        private GEURTS_LOG_SEVERITY _developerMinimumSeverity = GEURTS_LOG_SEVERITY.INFO;

        [BoxGroup("Logging Severity")]
        [SerializeField, Tooltip("The minimum severity shown when player diagnostics defaults are active.")]
        private GEURTS_LOG_SEVERITY _playerMinimumSeverity = GEURTS_LOG_SEVERITY.INFO;

        [BoxGroup("Logging Severity")]
        [SerializeField, Tooltip("When enabled, player-facing filters can display error logs even when the source category is disabled.")]
        private bool _alwaysShowErrorsInPlayerMode = true;

        [BoxGroup("Logging Categories")]
        [SerializeField, Tooltip("Log categories enabled by default while developer diagnostics defaults are active.")]
        private List<GEURTS_LOG_CATEGORY> _developerVisibleCategories = CreateDeveloperDefaultCategories();

        [BoxGroup("Logging Categories")]
        [SerializeField, Tooltip("Log categories enabled by default while player diagnostics defaults are active.")]
        private List<GEURTS_LOG_CATEGORY> _playerVisibleCategories = CreatePlayerDefaultCategories();

        [BoxGroup("Logging Buffer")]
        [MinValue(MIN_LOG_BUFFER_CAPACITY)]
        [MaxValue(MAX_LOG_BUFFER_CAPACITY)]
        [SerializeField, Tooltip("Maximum number of log entries stored in memory before the oldest entries are overwritten.")]
        private int _logBufferCapacity = DEFAULT_LOG_BUFFER_CAPACITY;

        [FoldoutGroup("Logging Stack Traces")]
        [SerializeField, Tooltip("Include stack traces for info logs when entries are captured.")]
        private bool _includeInfoStackTraces;

        [FoldoutGroup("Logging Stack Traces")]
        [SerializeField, Tooltip("Include stack traces for warning logs when entries are captured.")]
        private bool _includeWarningStackTraces;

        [FoldoutGroup("Logging Stack Traces")]
        [SerializeField, Tooltip("Include stack traces for error logs when entries are captured.")]
        private bool _includeErrorStackTraces = true;

        [FoldoutGroup("Logging Export")]
        [SerializeField, Tooltip("Export the latest performance snapshot alongside local log exports when supported.")]
        private bool _includePerformanceSnapshotInExports = true;

        [FoldoutGroup("Logging Export")]
        [SerializeField, Tooltip("Relative folder name under Application.persistentDataPath used for local diagnostics exports.")]
        private string _exportFolderName = DEFAULT_EXPORT_FOLDER_NAME;

        [BoxGroup("Quantum Console Commands")]
        [SerializeField, Tooltip("Register diagnostics and performance commands with Quantum Console during startup.")]
        private bool _registerQuantumConsoleCommandsOnStartup = true;

        [BoxGroup("Quantum Console Commands")]
        [SerializeField, Tooltip("Hide commands marked as sensitive when the brick is running in player-facing mode.")]
        private bool _hideSensitiveCommandsInPlayerMode = true;

        [BoxGroup("Quantum Console Help")]
        [SerializeField, Tooltip("Show command flag labels such as Sensitive and Cheat in developer help output.")]
        private bool _showCommandFlagsInHelp = true;

        [BoxGroup("Performance Overlay Visibility")]
        [SerializeField, Tooltip("Display the performance overlay when diagnostics starts.")]
        private bool _overlayEnabledByDefault = true;

        [BoxGroup("Performance Overlay Position")]
        [SerializeField, Tooltip("Anchor position used by the runtime performance overlay. Stored as text until the overlay position enum is added in a later slice.")]
        private string _overlayPositionName = DEFAULT_OVERLAY_POSITION_NAME;

        [BoxGroup("Performance Overlay Metric Toggles")]
        [SerializeField, Tooltip("Display frames per second in the performance overlay.")]
        private bool _showFramesPerSecond = true;

        [BoxGroup("Performance Overlay Metric Toggles")]
        [SerializeField, Tooltip("Display runtime memory usage in the performance overlay.")]
        private bool _showMemoryUsage = true;

        [BoxGroup("Performance Overlay Metric Toggles")]
        [SerializeField, Tooltip("Display network ping in the performance overlay.")]
        private bool _showNetworkPing = true;

        [BoxGroup("Performance Overlay Metric Toggles")]
        [SerializeField, Tooltip("Display network packet loss in the performance overlay.")]
        private bool _showPacketLoss = true;

        [BoxGroup("Performance Overlay Metric Toggles")]
        [SerializeField, Tooltip("Display network upload rate in the performance overlay.")]
        private bool _showUploadRate = true;

        [BoxGroup("Performance Overlay Metric Toggles")]
        [SerializeField, Tooltip("Display network download rate in the performance overlay.")]
        private bool _showDownloadRate = true;

        [BoxGroup("Performance Overlay Sampling")]
        [MinValue(MIN_SAMPLE_INTERVAL_SECONDS)]
        [MaxValue(MAX_SAMPLE_INTERVAL_SECONDS)]
        [SerializeField, Tooltip("Seconds between performance metric samples.")]
        private float _performanceSampleIntervalSeconds = DEFAULT_SAMPLE_INTERVAL_SECONDS;

        [BoxGroup("Performance Overlay Sampling")]
        [MinValue(MIN_SAMPLE_INTERVAL_SECONDS)]
        [MaxValue(MAX_SAMPLE_INTERVAL_SECONDS)]
        [SerializeField, Tooltip("Seconds between overlay text refreshes.")]
        private float _overlayRefreshIntervalSeconds = DEFAULT_SAMPLE_INTERVAL_SECONDS;

        /// <summary>
        /// Gets whether diagnostics should start with developer-facing defaults enabled.
        /// </summary>
        public bool StartInDeveloperMode => _startInDeveloperMode;

        /// <summary>
        /// Gets the minimum visible severity for developer-facing defaults.
        /// </summary>
        public GEURTS_LOG_SEVERITY DeveloperMinimumSeverity => _developerMinimumSeverity;

        /// <summary>
        /// Gets the minimum visible severity for player-facing defaults.
        /// </summary>
        public GEURTS_LOG_SEVERITY PlayerMinimumSeverity => _playerMinimumSeverity;

        /// <summary>
        /// Gets whether player-facing defaults should surface error logs from categories that are otherwise hidden.
        /// </summary>
        public bool AlwaysShowErrorsInPlayerMode => _alwaysShowErrorsInPlayerMode;

        /// <summary>
        /// Gets the categories visible by default in developer-facing diagnostics.
        /// </summary>
        public IReadOnlyList<GEURTS_LOG_CATEGORY> DeveloperVisibleCategories => _developerVisibleCategories;

        /// <summary>
        /// Gets the categories visible by default in player-facing diagnostics.
        /// </summary>
        public IReadOnlyList<GEURTS_LOG_CATEGORY> PlayerVisibleCategories => _playerVisibleCategories;

        /// <summary>
        /// Gets the maximum number of recent log entries held in memory.
        /// </summary>
        public int LogBufferCapacity => _logBufferCapacity;

        /// <summary>
        /// Gets whether info log entries should capture stack traces.
        /// </summary>
        public bool IncludeInfoStackTraces => _includeInfoStackTraces;

        /// <summary>
        /// Gets whether warning log entries should capture stack traces.
        /// </summary>
        public bool IncludeWarningStackTraces => _includeWarningStackTraces;

        /// <summary>
        /// Gets whether error log entries should capture stack traces.
        /// </summary>
        public bool IncludeErrorStackTraces => _includeErrorStackTraces;

        /// <summary>
        /// Gets whether exports should include the latest performance snapshot when available.
        /// </summary>
        public bool IncludePerformanceSnapshotInExports => _includePerformanceSnapshotInExports;

        /// <summary>
        /// Gets the relative diagnostics export folder name under Application.persistentDataPath.
        /// </summary>
        public string ExportFolderName => _exportFolderName;

        /// <summary>
        /// Gets whether Quantum Console diagnostics commands should register on startup.
        /// </summary>
        public bool RegisterQuantumConsoleCommandsOnStartup => _registerQuantumConsoleCommandsOnStartup;

        /// <summary>
        /// Gets whether sensitive command metadata should be hidden in player-facing help output.
        /// </summary>
        public bool HideSensitiveCommandsInPlayerMode => _hideSensitiveCommandsInPlayerMode;

        /// <summary>
        /// Gets whether command flags should be displayed in help output where visible.
        /// </summary>
        public bool ShowCommandFlagsInHelp => _showCommandFlagsInHelp;

        /// <summary>
        /// Gets whether the performance overlay should be visible when diagnostics starts.
        /// </summary>
        public bool OverlayEnabledByDefault => _overlayEnabledByDefault;

        /// <summary>
        /// Gets the configured performance overlay position name.
        /// </summary>
        public string OverlayPositionName => _overlayPositionName;

        /// <summary>
        /// Gets whether FPS should be displayed by the performance overlay.
        /// </summary>
        public bool ShowFramesPerSecond => _showFramesPerSecond;

        /// <summary>
        /// Gets whether memory usage should be displayed by the performance overlay.
        /// </summary>
        public bool ShowMemoryUsage => _showMemoryUsage;

        /// <summary>
        /// Gets whether network ping should be displayed by the performance overlay.
        /// </summary>
        public bool ShowNetworkPing => _showNetworkPing;

        /// <summary>
        /// Gets whether packet loss should be displayed by the performance overlay.
        /// </summary>
        public bool ShowPacketLoss => _showPacketLoss;

        /// <summary>
        /// Gets whether upload rate should be displayed by the performance overlay.
        /// </summary>
        public bool ShowUploadRate => _showUploadRate;

        /// <summary>
        /// Gets whether download rate should be displayed by the performance overlay.
        /// </summary>
        public bool ShowDownloadRate => _showDownloadRate;

        /// <summary>
        /// Gets the configured seconds between performance metric samples.
        /// </summary>
        public float PerformanceSampleIntervalSeconds => _performanceSampleIntervalSeconds;

        /// <summary>
        /// Gets the configured seconds between performance overlay text refreshes.
        /// </summary>
        public float OverlayRefreshIntervalSeconds => _overlayRefreshIntervalSeconds;

        /// <summary>
        /// Gets the minimum visible severity for the selected diagnostics mode.
        /// </summary>
        /// <param name="developerMode">Whether the caller is resolving developer-facing defaults.</param>
        /// <returns>The configured minimum severity for the selected mode.</returns>
        public GEURTS_LOG_SEVERITY GetMinimumSeverity(bool developerMode)
        {
            return developerMode ? _developerMinimumSeverity : _playerMinimumSeverity;
        }

        /// <summary>
        /// Checks whether a category is visible by default for the selected diagnostics mode.
        /// </summary>
        /// <param name="category">The category to test.</param>
        /// <param name="developerMode">Whether the caller is resolving developer-facing defaults.</param>
        /// <returns>True when the category is visible by default for the selected mode.</returns>
        public bool IsCategoryVisibleByDefault(GEURTS_LOG_CATEGORY category, bool developerMode)
        {
            return ContainsCategory(developerMode ? _developerVisibleCategories : _playerVisibleCategories, category);
        }

        /// <summary>
        /// Checks whether a log entry with the supplied severity should capture a stack trace.
        /// </summary>
        /// <param name="severity">The severity of the log entry being captured.</param>
        /// <returns>True when stack traces should be captured for the supplied severity.</returns>
        public bool ShouldIncludeStackTrace(GEURTS_LOG_SEVERITY severity)
        {
            switch (severity)
            {
                case GEURTS_LOG_SEVERITY.INFO:
                    return _includeInfoStackTraces;
                case GEURTS_LOG_SEVERITY.WARNING:
                    return _includeWarningStackTraces;
                case GEURTS_LOG_SEVERITY.ERROR:
                    return _includeErrorStackTraces;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Restores the settings asset to the Milestone 001 default diagnostics values.
        /// </summary>
        [BoxGroup("Validation And Defaults")]
        [Button(ButtonSizes.Medium)]
        public void ResetToMilestone001Defaults()
        {
            _startInDeveloperMode = true;
            _developerMinimumSeverity = GEURTS_LOG_SEVERITY.INFO;
            _playerMinimumSeverity = GEURTS_LOG_SEVERITY.INFO;
            _alwaysShowErrorsInPlayerMode = true;
            _developerVisibleCategories = CreateDeveloperDefaultCategories();
            _playerVisibleCategories = CreatePlayerDefaultCategories();
            _logBufferCapacity = DEFAULT_LOG_BUFFER_CAPACITY;
            _includeInfoStackTraces = false;
            _includeWarningStackTraces = false;
            _includeErrorStackTraces = true;
            _includePerformanceSnapshotInExports = true;
            _exportFolderName = DEFAULT_EXPORT_FOLDER_NAME;
            _registerQuantumConsoleCommandsOnStartup = true;
            _hideSensitiveCommandsInPlayerMode = true;
            _showCommandFlagsInHelp = true;
            _overlayEnabledByDefault = true;
            _overlayPositionName = DEFAULT_OVERLAY_POSITION_NAME;
            _showFramesPerSecond = true;
            _showMemoryUsage = true;
            _showNetworkPing = true;
            _showPacketLoss = true;
            _showUploadRate = true;
            _showDownloadRate = true;
            _performanceSampleIntervalSeconds = DEFAULT_SAMPLE_INTERVAL_SECONDS;
            _overlayRefreshIntervalSeconds = DEFAULT_SAMPLE_INTERVAL_SECONDS;
        }

        private void OnValidate()
        {
            _logBufferCapacity = Mathf.Clamp(_logBufferCapacity, MIN_LOG_BUFFER_CAPACITY, MAX_LOG_BUFFER_CAPACITY);
            _performanceSampleIntervalSeconds = Mathf.Clamp(
                _performanceSampleIntervalSeconds,
                MIN_SAMPLE_INTERVAL_SECONDS,
                MAX_SAMPLE_INTERVAL_SECONDS);
            _overlayRefreshIntervalSeconds = Mathf.Clamp(
                _overlayRefreshIntervalSeconds,
                MIN_SAMPLE_INTERVAL_SECONDS,
                MAX_SAMPLE_INTERVAL_SECONDS);

            _exportFolderName = string.IsNullOrWhiteSpace(_exportFolderName)
                ? DEFAULT_EXPORT_FOLDER_NAME
                : _exportFolderName.Trim();

            _overlayPositionName = string.IsNullOrWhiteSpace(_overlayPositionName)
                ? DEFAULT_OVERLAY_POSITION_NAME
                : _overlayPositionName.Trim();

            if (_developerVisibleCategories == null || _developerVisibleCategories.Count == 0)
            {
                _developerVisibleCategories = CreateDeveloperDefaultCategories();
            }

            if (_playerVisibleCategories == null || _playerVisibleCategories.Count == 0)
            {
                _playerVisibleCategories = CreatePlayerDefaultCategories();
            }

            RemoveDuplicateCategories(_developerVisibleCategories);
            RemoveDuplicateCategories(_playerVisibleCategories);
        }

        private static bool ContainsCategory(IReadOnlyList<GEURTS_LOG_CATEGORY> categories, GEURTS_LOG_CATEGORY category)
        {
            if (categories == null)
            {
                return false;
            }

            for (int index = 0; index < categories.Count; index++)
            {
                if (categories[index] == category)
                {
                    return true;
                }
            }

            return false;
        }

        private static List<GEURTS_LOG_CATEGORY> CreateDeveloperDefaultCategories()
        {
            return new List<GEURTS_LOG_CATEGORY>
            {
                GEURTS_LOG_CATEGORY.CORE,
                GEURTS_LOG_CATEGORY.DIAGNOSTICS,
                GEURTS_LOG_CATEGORY.PERFORMANCE,
                GEURTS_LOG_CATEGORY.MULTIPLAYER,
                GEURTS_LOG_CATEGORY.ARTIFICIAL_INTELLIGENCE,
                GEURTS_LOG_CATEGORY.GAMEPLAY,
                GEURTS_LOG_CATEGORY.USER_INTERFACE,
                GEURTS_LOG_CATEGORY.AUDIO,
                GEURTS_LOG_CATEGORY.SAVE_LOAD,
                GEURTS_LOG_CATEGORY.SCENE_LOADING,
                GEURTS_LOG_CATEGORY.INPUT,
                GEURTS_LOG_CATEGORY.SETTINGS,
                GEURTS_LOG_CATEGORY.BUG_REPORTS
            };
        }

        private static List<GEURTS_LOG_CATEGORY> CreatePlayerDefaultCategories()
        {
            return new List<GEURTS_LOG_CATEGORY>
            {
                GEURTS_LOG_CATEGORY.PERFORMANCE,
                GEURTS_LOG_CATEGORY.BUG_REPORTS
            };
        }

        private static void RemoveDuplicateCategories(List<GEURTS_LOG_CATEGORY> categories)
        {
            if (categories == null)
            {
                return;
            }

            for (int index = categories.Count - 1; index >= 0; index--)
            {
                GEURTS_LOG_CATEGORY category = categories[index];

                if (categories.IndexOf(category) != index)
                {
                    categories.RemoveAt(index);
                }
            }
        }
    }
}
