// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Geurts.GameForge.God;
using QFSW.QC;
using UnityEngine;
using UnityEngine.Scripting;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>God lifecycle consumer. Captures every Unity callback without forwarding back into Unity, preventing recursive log sinks.</summary>
    [Brick, Preserve]
    public sealed class DiagnosticsBrick : IBrick, IBrickSettingsEditor
    {
        public const string PackageId = "com.geurts.gameforge.diagnostics";
        private BrickContext _context;
        private DiagnosticsPreferences _preferences;
        private DiagnosticsRuntime _runtime;
        public string Id => PackageId;
        public string DisplayName => "Geurts Game Forge Diagnostics";
        public string Version => "0.3.0";
        public string[] Dependencies => new[] { BrickHost.GodId };
        public object Settings => _preferences;
        public void Start(BrickContext context)
        {
            _context = context;
            _preferences = context.Settings.Load<DiagnosticsPreferences>(Id);
            _runtime = DiagnosticsRuntime.Create(_preferences);
            context.Provide<IDiagnosticsService>(_runtime);
            context.Provide<IGameForgeLogSink>(_runtime);
        }
        public void Stop() { _runtime?.Dispose(); _runtime = null; _context = null; }
        public void Save() { (_context?.Settings ?? BrickHost.Current?.Settings)?.Save(Id, _preferences); }
    }

    [DefaultExecutionOrder(-9999)]
    public sealed class DiagnosticsRuntime : MonoBehaviour, IDiagnosticsService, IGameForgeLogSink
    {
        private const string Marker = "[GGF-DIAG]";
        private readonly ConcurrentQueue<PendingLog> _pending = new ConcurrentQueue<PendingLog>();
        private readonly List<DiagnosticsLogRecord> _history = new List<DiagnosticsLogRecord>();
        private readonly List<DiagnosticsLogRecord> _loaded = new List<DiagnosticsLogRecord>();
        private readonly HashSet<string> _topics = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private DiagnosticsPreferences _preferences;
        private string _historyPath;
        private long _sequence;
        private bool _displayPaused;
        public static DiagnosticsRuntime Instance { get; private set; }
        public bool IsDisplayPaused => _displayPaused;
        public IReadOnlyList<DiagnosticsLogRecord> LoadedRecords => _loaded;
        public IReadOnlyCollection<string> Topics => _topics;
        public event Action Changed;

        public static DiagnosticsRuntime Create(DiagnosticsPreferences preferences)
        {
            if (Instance) return Instance;
            var host = new GameObject("Geurts Diagnostics Runtime").AddComponent<DiagnosticsRuntime>();
            host._preferences = preferences ?? new DiagnosticsPreferences();
            DontDestroyOnLoad(host.gameObject);
            return host;
        }
        private void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _historyPath = Path.Combine(Application.temporaryCachePath, "geurts-diagnostics-" + Guid.NewGuid().ToString("N") + ".jsonl");
            Application.logMessageReceivedThreaded += CaptureUnityLog;
        }
        private void Update()
        {
            bool changed = false;
            while (_pending.TryDequeue(out var pending)) { Append(pending); changed = true; }
            if (changed && !_displayPaused) Changed?.Invoke();
        }
        private void OnDestroy() { Dispose(); }
        public void Dispose()
        {
            Application.logMessageReceivedThreaded -= CaptureUnityLog;
            if (Instance == this) Instance = null;
            try { if (!string.IsNullOrEmpty(_historyPath) && File.Exists(_historyPath)) File.Delete(_historyPath); } catch (IOException) { }
        }

        public static string Encode(string message, DiagnosticsAudience audience, string[] topics)
        {
            return Marker + (audience == DiagnosticsAudience.Player ? "P" : "D") + "|" + string.Join(",", (topics ?? Array.Empty<string>()).Where(t => !string.IsNullOrWhiteSpace(t)).Distinct()) + "|" + (message ?? string.Empty);
        }
        private void CaptureUnityLog(string condition, string stackTrace, LogType type)
        {
            DiagnosticsAudience audience = DiagnosticsAudience.Developer;
            string[] topics = Array.Empty<string>();
            string message = condition ?? string.Empty;
            if (message.StartsWith(Marker, StringComparison.Ordinal))
            {
                string[] pieces = message.Substring(Marker.Length).Split(new[] { '|' }, 3);
                if (pieces.Length == 3) { audience = pieces[0] == "P" ? DiagnosticsAudience.Player : DiagnosticsAudience.Developer; topics = pieces[1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries); message = pieces[2]; }
            }
            _pending.Enqueue(new PendingLog { Message = message, Stack = stackTrace, Severity = ToSeverity(type), Audience = audience, Topics = topics });
        }
        public void Log(string message, DiagnosticsSeverity severity, DiagnosticsAudience audience, string[] topics, UnityEngine.Object context = null) => DiagnosticsLogDispatch(message, severity, audience, topics, context);
        public void Write(string message, GameForgeLogSeverity severity)
        {
            DiagnosticsSeverity converted = severity == GameForgeLogSeverity.Warning ? DiagnosticsSeverity.Warning : severity == GameForgeLogSeverity.Error ? DiagnosticsSeverity.Error : DiagnosticsSeverity.Info;
            DiagnosticsLogDispatch("[Geurts Game Forge] " + message, converted, DiagnosticsAudience.Developer, new[] { "GameForge" }, null);
        }
        private static void DiagnosticsLogDispatch(string message, DiagnosticsSeverity severity, DiagnosticsAudience audience, string[] topics, UnityEngine.Object context)
        {
            string decorated = Encode(message, audience, topics);
            if (severity == DiagnosticsSeverity.Warning) Debug.LogWarning(decorated, context); else if (severity == DiagnosticsSeverity.Error) Debug.LogError(decorated, context); else Debug.Log(decorated, context);
        }
        private void Append(PendingLog pending)
        {
            var record = new DiagnosticsLogRecord { Sequence = ++_sequence, TimestampUtc = DateTime.UtcNow.ToString("O"), Message = pending.Message, StackTrace = pending.Stack, Severity = pending.Severity, Audience = pending.Audience, Topics = pending.Topics ?? Array.Empty<string>() };
            _history.Add(record);
            foreach (string topic in record.Topics) if (!string.IsNullOrWhiteSpace(topic)) _topics.Add(topic);
            if (_preferences.GroupConsecutiveRepeats && _loaded.Count > 0 && Same(_loaded[_loaded.Count - 1], record)) _loaded[_loaded.Count - 1].RepeatCount++;
            else _loaded.Add(record);
            TrimLoaded();
            try { File.AppendAllText(_historyPath, JsonUtility.ToJson(record) + "\n"); } catch (IOException) { }
        }
        public bool IsVisible(DiagnosticsLogRecord record, DiagnosticsAudience tab)
        {
            if (record.IsCommandResponse) return true;
            if (tab == DiagnosticsAudience.Player && record.Audience != DiagnosticsAudience.Player) return false;
            DiagnosticsFilterState filter = tab == DiagnosticsAudience.Player ? _preferences.Player : _preferences.Developer;
            bool overrideSeverity = record.Severity == DiagnosticsSeverity.Info ? filter.AlwaysInfo : record.Severity == DiagnosticsSeverity.Warning ? filter.AlwaysWarning : filter.AlwaysError;
            return overrideSeverity || (filter.Topics.Count > 0 && record.Topics.Any(topic => filter.Topics.Contains(topic)));
        }
        public void SetDisplayPaused(bool paused) { _displayPaused = paused; if (!paused) Changed?.Invoke(); }
        public void SetLoadedHistoryLimit(int limit) { _preferences.LoadedHistoryLimit = limit < 0 ? -1 : Mathf.Max(1, limit); TrimLoaded(); Changed?.Invoke(); }
        private void TrimLoaded() { if (_preferences.LoadedHistoryLimit > 0 && _loaded.Count > _preferences.LoadedHistoryLimit) _loaded.RemoveRange(0, _loaded.Count - _preferences.LoadedHistoryLimit); }
        private static bool Same(DiagnosticsLogRecord a, DiagnosticsLogRecord b) => a.Message == b.Message && a.Severity == b.Severity && a.Audience == b.Audience && string.Join("|", a.Topics) == string.Join("|", b.Topics);
        private static DiagnosticsSeverity ToSeverity(LogType type) => type == LogType.Warning ? DiagnosticsSeverity.Warning : type == LogType.Error || type == LogType.Exception || type == LogType.Assert ? DiagnosticsSeverity.Error : DiagnosticsSeverity.Info;
        private struct PendingLog { public string Message; public string Stack; public DiagnosticsSeverity Severity; public DiagnosticsAudience Audience; public string[] Topics; }

        [Command("GeurtsGameForge.Diagnostics.DisplayPause", "Pauses or resumes only the Diagnostics display; recording continues."), Preserve]
        private static string DisplayPause(bool paused) { if (!Instance) return "Diagnostics is unavailable."; Instance.SetDisplayPaused(paused); return paused ? "Diagnostics display paused; recording continues." : "Diagnostics display resumed."; }
        [Command("GeurtsGameForge.Diagnostics.HistoryLimit", "Sets loaded history rows. Use -1 for unlimited (may affect performance)."), Preserve]
        private static string HistoryLimit(int limit) { if (!Instance) return "Diagnostics is unavailable."; Instance.SetLoadedHistoryLimit(limit); return limit < 0 ? "Unlimited history loaded; this can affect performance." : "Loaded history limit: " + limit; }
    }
}
