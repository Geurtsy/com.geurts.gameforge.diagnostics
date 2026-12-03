// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Shared Editor/runtime service, started and stopped exclusively by God.</summary>
    public sealed class DiagnosticsService : IForgeLogCapture, IDisposable
    {
        private readonly ConcurrentQueue<ForgeLogMessage> _pending = new ConcurrentQueue<ForgeLogMessage>();
        private static readonly string[] _unityTopics = { "Unity" };
        private readonly object _captureGate = new object();
        private bool _accepting = true;
        private readonly BrickSettingsStore _store;
        private readonly HashSet<string> _configuredTopicNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _synchronizedTopicColourNames = new List<string>();
        private IReadOnlyList<string> _synchronizedTopics;
        private IDisposable _attachment;
        private IDisposable _commandPolicy;
        private ContextLogHandler _handler;
        private bool _disposed, _dirty;
        private long _pausedAt = long.MaxValue;
        public static DiagnosticsService Current { get; internal set; }
        public DiagnosticsHistory History { get; }
        public DiagnosticsPreferences Preferences { get; }
        public DiagnosticsSession Session => DiagnosticsApplication.Session;
        public List<ForgeCheckResult> CheckResults { get; } = new List<ForgeCheckResult>();
        public bool Checking { get; private set; }
        public string Stage { get; private set; } = "Checks run only when requested.";
        public string StorageError { get; private set; }
        public string SettingsError { get; private set; }
        public string ObserverError { get; private set; }
        /// <summary>Logging-provider failure retained independently of the failed logging route.</summary>
        public string CaptureError => ForgeLog.CaptureFailure;
        public string ConsoleError { get; private set; }
        /// <summary>Updates the console error and notifies observers when its value changes.</summary>
        /// <param name="reason">The current console error, or null when cleared.</param>
        internal void SetConsoleError(string reason) { if (ConsoleError == reason) return; ConsoleError = reason; Notify(); }
        public int Revision { get; private set; }
        public int ContractVersion => 1;
        public bool DisplayPaused => _pausedAt != long.MaxValue;
        public bool IsDisposed => _disposed;
        public event Action Changed;
        /// <summary>Signals a completed explicit preference save/normalization independently of incoming log records.</summary>
        public event Action PreferencesChanged;
        public event Action ResponseReceived;
        /// <summary>Starts capture using God's settings and an application-owned history.</summary>
        public DiagnosticsService(BrickSettingsStore store, DiagnosticsHistory history)
        {
            _store = store; History = history; Preferences = store.Load<DiagnosticsPreferences>(DiagnosticsBrick.PackageId); Preferences.Validate();
            ForgeLog.RegisterTopics("GameForge", "Diagnostics", "Unity", "QuantumConsole");
            SynchronizeTopics();
            try
            {
                _attachment = ForgeLog.Attach(this);
                _commandPolicy = ForgeDiagnostics.RegisterCommandPolicy(this);
                _handler = new ContextLogHandler(Debug.unityLogger.logHandler); Debug.unityLogger.logHandler = _handler;
                Application.logMessageReceivedThreaded += UnityLog;
            }
            catch
            {
                Application.logMessageReceivedThreaded -= UnityLog;
                if (_handler != null && ReferenceEquals(Debug.unityLogger.logHandler, _handler)) Debug.unityLogger.logHandler = _handler.Previous;
                _commandPolicy?.Dispose(); _attachment?.Dispose(); throw;
            }
        }
        /// <summary>Queues a record from any thread; serialization and Unity context inspection happen on the main thread.</summary>
        /// <param name="message">Caller-supplied ForgeLogMessage input selecting the message for this operation.</param>
        public void Capture(ForgeLogMessage message) { lock (_captureGate) if (_accepting) _pending.Enqueue(message); }
        /// <summary>Converts a Unity log callback into a pending developer Diagnostics record with the current Unity context.</summary>
        /// <param name="message">The Unity log message.</param>
        /// <param name="trace">The Unity stack trace.</param>
        /// <param name="type">The Unity log category.</param>
        private void UnityLog(string message, string trace, LogType type)
        {
            if (!ForgeLog.CaptureAvailable || ForgeLog.IsForwarding) return;
            ForgeLog.CaptureExternal(new ForgeLogMessage(message, type == LogType.Warning ? FORGE_SEVERITY.WARNING : type == LogType.Log ? FORGE_SEVERITY.INFO : FORGE_SEVERITY.ERROR,
                FORGE_AUDIENCE.DEVELOPER, _unityTopics, trace, ContextLogHandler.Context));
        }
        /// <summary>Drains a bounded batch and updates registered topics. Called by the owning runtime or Editor pump.</summary>
        public void Tick()
        {
            if (_disposed) return;
            bool changed = false, response = false;
            for (int i = 0; i < 2048 && _pending.TryDequeue(out var message); i++)
            {
                string contextName = "";
                if (message.Context) contextName = message.Context.name + " (" + message.Context.GetType().Name + ")";
                Append(new DiagnosticsRecord { UtcTicks = message.TimestampUtc.Ticks, Message = message.Message, Details = message.Details, ContextName = contextName,
                    Severity = message.Severity, Audience = message.Audience, Topics = message.Topics, Context = message.Context, Response = message.Response }); changed = true;
                response |= message.Response && (message.Audience == FORGE_AUDIENCE.PLAYER || Preferences.LastTab == FORGE_AUDIENCE.DEVELOPER);
            }
            if (changed) FlushHistory();
            SynchronizeTopics();
            if (_dirty) Save();
            if (changed && (!DisplayPaused || response)) Notify();
            if (response) NotifyObservers(ResponseReceived);
        }
        /// <summary>Appends a record to session history and records storage failures for Diagnostics to expose.</summary>
        /// <param name="record">The captured record to store.</param>
        private void Append(DiagnosticsRecord record)
        {
            try { History.Append(record); }
            catch (Exception error) when (error is System.IO.IOException || error is UnauthorizedAccessException) { StorageError = "Session history storage failed: " + error.Message; }
        }
        /// <summary>Settles buffered history at the capture boundary and reports file failures.</summary>
        private void FlushHistory()
        {
            try { History.Flush(); }
            catch (Exception error) when (error is System.IO.IOException || error is UnauthorizedAccessException)
            { StorageError = "Session history storage failed: " + error.Message; }
        }
        /// <summary>Stores a direct response; responses remain readable while display is paused.</summary>
        /// <param name="message">Caller-supplied string input selecting the message for this operation.</param>
        /// <param name="audience">Caller-supplied FORGE_AUDIENCE? input selecting the audience for this operation.</param>
        /// <param name="severity">Caller-supplied FORGE_SEVERITY input selecting the severity for this operation.</param>
        /// <param name="details">Caller-supplied string input selecting the details for this operation.</param>
        public void Response(string message, FORGE_AUDIENCE? audience = null, FORGE_SEVERITY severity = FORGE_SEVERITY.INFO, string details = "Command response")
        {
            Append(new DiagnosticsRecord { UtcTicks = DateTime.UtcNow.Ticks, Message = message, Details = details, Severity = severity,
                Audience = audience ?? Preferences.LastTab, Topics = new[] { "QuantumConsole" }, Response = true });
            FlushHistory(); Notify();
            if ((audience ?? Preferences.LastTab) == FORGE_AUDIENCE.PLAYER || Preferences.LastTab == FORGE_AUDIENCE.DEVELOPER) NotifyObservers(ResponseReceived);
        }
        /// <summary>Gets a page with current filters, retaining older records on disk.</summary>
        /// <param name="before">Caller-supplied long input selecting the before for this operation.</param>
        /// <returns>The List&lt;DiagnosticsRow&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public List<DiagnosticsRow> ReadPage(long before = long.MaxValue) => History.Read(Preferences.Filter, Preferences.LastTab, Preferences.LoadedHistoryLimit, before, _pausedAt, Preferences.GroupConsecutiveRepeats);
        /// <summary>Persists independent filters and appearance through God.</summary>
        public void Save()
        {
            Preferences.Validate();
            try { _store.Save(DiagnosticsBrick.PackageId, Preferences); SettingsError = null; }
            catch (Exception error) when (error is System.IO.IOException || error is UnauthorizedAccessException) { SettingsError = "Preferences could not be saved: " + error.Message; }
            _dirty = false; Notify(); NotifyObservers(PreferencesChanged);
        }
        /// <summary>Switches freely between Player and Developer and saves the selection.</summary>
        /// <param name="tab">Caller-supplied FORGE_AUDIENCE input selecting the tab for this operation.</param>
        public void SelectTab(FORGE_AUDIENCE tab) { Preferences.LastTab = tab; Save(); }
        /// <summary>Pauses display only; capture, commands and responses continue.</summary>
        /// <param name="value">The bool value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        public void PauseDisplay(bool value) { _pausedAt = value ? History.Count : long.MaxValue; Notify(); }
        /// <summary>Sets loaded capacity without changing retention; returns the required unlimited warning.</summary>
        /// <param name="value">The int value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public string SetHistoryLimit(int value)
        {
            if (!DiagnosticsPreferenceRules.ValidHistoryLimit(value)) throw new ArgumentOutOfRangeException(nameof(value), "Use a positive record count or -1 for unlimited.");
            Preferences.LoadedHistoryLimit = value; Save();
            return value == -1 ? "Unlimited loaded history can use substantial memory and reduce performance." : "Loaded history limit: " + value + ". Earlier records remain on disk.";
        }
        /// <summary>Returns one persisted readable topic colour across both tabs.</summary>
        /// <param name="name">Caller-supplied string input selecting the name for this operation.</param>
        /// <returns>The Color result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public Color TopicColour(string name) => Preferences.TopicColours.Find(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))?.Colour ?? Color.gray;
        /// <summary>Assigns distinguishable default colours to newly discovered log topics and marks the preferences dirty.</summary>
        private void SynchronizeTopics()
        {
            var colours = Preferences.TopicColours;
            var topics = ForgeLog.TopicSnapshot;
            if (ReferenceEquals(_synchronizedTopics, topics) && TopicColourNamesMatch(colours))
                return;

            _configuredTopicNames.Clear();
            foreach (var colour in colours)
                _configuredTopicNames.Add(colour.Name);

            for (int index = 0; index < topics.Count; index++)
            {
                var topic = topics[index];
                if (!_configuredTopicNames.Contains(topic))
                    AssignTopicColour(topic, colours);
            }

            _synchronizedTopicColourNames.Clear();
            foreach (var colour in colours)
                _synchronizedTopicColourNames.Add(colour.Name);
            _synchronizedTopics = topics;
        }

        /// <summary>Detects direct edits to the public preference list and its entries.</summary>
        /// <param name="colours">The current topic colour entries.</param>
        /// <returns>Whether the names match those from the last synchronization.</returns>
        private bool TopicColourNamesMatch(List<DiagnosticsTopic> colours)
        {
            if (colours.Count != _synchronizedTopicColourNames.Count)
                return false;

            for (int index = 0; index < colours.Count; index++)
            {
                if (!string.Equals(colours[index].Name, _synchronizedTopicColourNames[index], StringComparison.Ordinal))
                    return false;
            }

            return true;
        }

        /// <summary>Assigns a colour only when the registered topic has no preference.</summary>
        /// <param name="topic">The registered topic name.</param>
        /// <param name="colours">The current preference entries used to avoid similar colours.</param>
        private void AssignTopicColour(string topic, List<DiagnosticsTopic> colours)
        {
            var random = new System.Random(Guid.NewGuid().GetHashCode());
            Color colour = Color.white;
            for (int attempt = 0; attempt < 64; attempt++)
            {
                colour = Color.HSVToRGB((float)random.NextDouble(), .45f + (float)random.NextDouble() * .25f, .9f + (float)random.NextDouble() * .1f);
                if (colours.All(entry => Vector3.Distance(new Vector3(entry.Colour.r, entry.Colour.g, entry.Colour.b), new Vector3(colour.r, colour.g, colour.b)) > .18f))
                    break;
            }
            colours.Add(new DiagnosticsTopic { Name = topic, Assigned = colour, Colour = colour });
            _dirty = true;
        }
        /// <summary>Runs only explicitly requested checks, one check per yielded stage; gameplay-changing deep checks require cheat policy.</summary>
        /// <param name="owner">Caller-supplied string input selecting the owner for this operation.</param>
        /// <param name="deep">Caller-supplied bool input selecting the deep for this operation.</param>
        /// <returns>The System.Collections.IEnumerator result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public System.Collections.IEnumerator RunChecks(string owner = null, bool deep = false)
        {
            if (Checking || _disposed) yield break;
            Checking = true; CheckResults.Clear();
            try
            {
                foreach (var check in ForgeDiagnostics.Checks.Where(x => owner == null || x.Owner == owner))
                {
                    if ((check.Deep || check.ChangesGameplay) && !deep) continue;
                    Stage = check.Owner + " / " + check.Description; Notify(); yield return null;
                    if (_disposed) yield break;
                    ForgeCheckResult result;
                    try { if (check.ChangesGameplay) Session.RequireCheat(); result = check.Run(); }
                    catch (Exception error) { result = new ForgeCheckResult(check.Id, FORGE_CHECK_STATUS.FAIL, error.Message, "Resolve this condition in " + check.Owner + " and run the check again."); }
                    CheckResults.Add(result); Notify();
                }
            }
            finally { Checking = false; Stage = "Completed " + CheckResults.Count + " requested checks."; Notify(); }
        }
        /// <summary>Advances the Diagnostics revision and notifies change subscribers.</summary>
        private void Notify() { Revision++; NotifyObservers(Changed); }
        /// <summary>Invokes each subscriber independently and records failures from observer callbacks.</summary>
        /// <param name="observers">The subscribers to notify.</param>
        private void NotifyObservers(Action observers)
        {
            if (observers == null) return;
            foreach (Action observer in observers.GetInvocationList())
                try { observer(); } catch (Exception error) { ObserverError = "Diagnostics observer failed: " + error.Message; }
        }
        /// <summary>Stops subscriptions and drains captured records; history belongs to the application and survives disable/enable.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            Application.logMessageReceivedThreaded -= UnityLog; _commandPolicy.Dispose(); _attachment.Dispose();
            if (ReferenceEquals(Debug.unityLogger.logHandler, _handler)) Debug.unityLogger.logHandler = _handler.Previous;
            _handler.Active = false;
            lock (_captureGate) _accepting = false;
            try { do { Tick(); } while (!_pending.IsEmpty); }
            finally { _disposed = true; Changed = null; ResponseReceived = null; PreferencesChanged = null; }
        }
        /// <summary>Wraps Unity's log handler to preserve the object context for the active thread during log callbacks.</summary>
        private sealed class ContextLogHandler : ILogHandler
        {
            [ThreadStatic] private static UnityEngine.Object _context;
            public static UnityEngine.Object Context => _context;
            public readonly ILogHandler Previous;
            public bool Active = true;
            /// <summary>Wraps an existing Unity log handler.</summary>
            /// <param name="previous">The handler that receives forwarded calls.</param>
            public ContextLogHandler(ILogHandler previous) { Previous = previous; }
            /// <summary>Forwards a formatted Unity log and restores the prior thread context after logging.</summary>
            /// <param name="type">The Unity log category.</param>
            /// <param name="context">The Unity object associated with the log.</param>
            /// <param name="format">The message format string.</param>
            /// <param name="args">The arguments for the format string.</param>
            public void LogFormat(LogType type, UnityEngine.Object context, string format, params object[] args)
            { var old = _context; if (Active) _context = context; try { Previous.LogFormat(type, context, format, args); } finally { _context = old; } }
            /// <summary>Forwards a Unity exception and restores the prior thread context after logging.</summary>
            /// <param name="exception">The exception to log.</param>
            /// <param name="context">The Unity object associated with the exception.</param>
            public void LogException(Exception exception, UnityEngine.Object context)
            { var old = _context; if (Active) _context = context; try { Previous.LogException(exception, context); } finally { _context = old; } }
        }
    }
}
