// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using QFSW.QC;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Owned extension inside the existing Quantum Console canvas, scroll view and input. Never creates a second console.</summary>
    public sealed partial class DiagnosticsConsolePanel : MonoBehaviour
    {
        internal const string ResizeGripLabel = "//";
        [ForgeSection("Console connection"), BoxGroup("Console connection/Values", false), SerializeField, Tooltip("The existing licensed Quantum Console configured by Build Forge.")] private QuantumConsole _console;
        [ForgeSection("Console connection"), BoxGroup("Console connection/Values", false), SerializeField, Tooltip("The existing console presentation container.")] private RectTransform _container;
        [ForgeSection("Console connection"), BoxGroup("Console connection/Values", false), SerializeField, Tooltip("The existing console scroll view used for paged history.")] private ScrollRect _scroll;
        [ForgeSection("Console connection"), BoxGroup("Console connection/Values", false), SerializeField, Tooltip("The native console text restored when Diagnostics stops.")] private TextMeshProUGUI _nativeText;
        private DiagnosticsService _service;
        private RectTransform _header, _content, _oldContent, _overlay, _viewportFrame;
        private Vector2 _oldOffsetMin, _oldOffsetMax;
        private bool _oldContentActive;
        private readonly List<Entry> _entries = new List<Entry>();
        private readonly List<Button> _pool = new List<Button>();
        private int _virtualRowNameWidth = 2;
        private readonly Dictionary<string, Button> _controls = new Dictionary<string, Button>();
        private readonly HashSet<long> _expanded = new HashSet<long>();
        private readonly Stack<long> _newer = new Stack<long>();
        private readonly ConcurrentQueue<ConsoleRecord> _incoming = new ConcurrentQueue<ConsoleRecord>();
        private TextMeshProUGUI _status, _overlayText, _measure;
        private string _overlayLayoutText;
        private Vector2 _overlayParentSize;
        private bool _overlayAutoSize;
        private long _before = long.MaxValue, _first;
        private int _revision = -1;
        private float _nextRefresh;
        private bool _dirty = true, _movingPage, _resetScroll;
        private float _lastWidth;
        private string _view = "Logs", _colourTopic;
        /// <summary>Represents one measured row and its optional action in a virtualized console view.</summary>
        private sealed class Entry { public string Text; public float Top, Height; public Action Click; public bool Transparency; }
        private struct ConsoleRecord { public string Text; public LogType Type; public bool Response; public FORGE_AUDIENCE Audience; }
        public bool Configured => _console && _container && _scroll && _nativeText;
        public bool Connected => _service != null && _content;
        /// <summary>Stores explicit vendor references during project setup; runtime uses no private field reflection.</summary>
        /// <param name="console">Caller-supplied QuantumConsole input selecting the console for this operation.</param>
        /// <param name="container">Caller-supplied RectTransform input selecting the container for this operation.</param>
        /// <param name="scroll">Caller-supplied ScrollRect input selecting the scroll for this operation.</param>
        /// <param name="nativeText">Caller-supplied TextMeshProUGUI input selecting the native text for this operation.</param>
        public void Configure(QuantumConsole console, RectTransform container, ScrollRect scroll, TextMeshProUGUI nativeText)
        { _console = console; _container = container; _scroll = scroll; _nativeText = nativeText; }
        /// <summary>Connects a God-owned service and replaces only the console's presentation area.</summary>
        /// <param name="service">Existing registered service used by this view; creating the view does not enable its owner.</param>
        public void Attach(DiagnosticsService service)
        {
            if (_service == service) return;
            Detach(); if (!Configured) return;
            _service = service;
            _oldContent = _scroll.content; _oldContentActive = _oldContent.gameObject.activeSelf;
            _viewportFrame = (RectTransform)_scroll.viewport.parent; _oldOffsetMin = _viewportFrame.offsetMin; _oldOffsetMax = _viewportFrame.offsetMax;
            // QC owns the container's VerticalLayoutGroup and input bar. Reserve only its inner viewport.
            BuildToolbar();
            _oldContent.gameObject.SetActive(false);
            _content = Rect("Diagnostics virtual history", _scroll.viewport); _content.anchorMin = new Vector2(0, 1); _content.anchorMax = Vector2.one; _content.pivot = new Vector2(.5f, 1); _content.sizeDelta = Vector2.zero;
            _scroll.content = _content; _scroll.onValueChanged.AddListener(Scrolled);
            _measure = Label(_header, ""); _measure.fontSize = 18;
            // Created while QC is closed: TMP Awake has not set UI orthographic scaling yet.
            // Measurement must explicitly use the same scale/wrapping as the subsequently visible rows.
            _measure.isOrthographic = true; _measure.textWrappingMode = TextWrappingModes.Normal; _measure.gameObject.SetActive(false);
            // Sibling of the console container: visible when the console is closed, but still part of its existing canvas.
            _overlay = Rect("Diagnostics performance overlay", _container.parent); _overlay.anchorMin = Vector2.one; _overlay.anchorMax = Vector2.one; _overlay.pivot = Vector2.one;
            _overlayBackground = Background(_overlay, new Color(.02f, .025f, .035f, .88f)); _overlayBackground.raycastTarget = false;
            BuildTransparencyControl();
            ApplyOverlayTransparency();
            _overlayText = Label(_overlay, ""); _overlayText.fontSize = 15; _overlayText.raycastTarget = false;
            // Keep the small interactive overlay above the console canvas so its handles remain raycastable.
            _overlay.SetAsLastSibling();
            var overlayRect = (RectTransform)_overlayText.transform; overlayRect.offsetMin = new Vector2(10, 8); overlayRect.offsetMax = new Vector2(-10, -25);
            AddOverlayHandle("Move performance overlay", _overlay, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -22), new Vector2(0, 0),
                new Color(.16f, .34f, .25f, .95f), "Performance · drag", null, MoveOverlay);
            AddOverlayHandle("Resize performance overlay", _overlay, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(22, 22),
                _accent, ResizeGripLabel, BeginResize, ResizeOverlay);
            ApplyOverlayLayout(true);
            _console.OnLog += CaptureConsole;
            _console.OnDeactivate += ConsoleDeactivated;
            _service.Changed += Changed; _service.ResponseReceived += ShowResponse; _dirty = true;
        }
        /// <summary>Restores the native fallback display, removes callbacks and releases all owned UI.</summary>
        public void Detach()
        {
            if (_service == null) return;
            EndTextSelection(false);
            _console.OnDeactivate -= ConsoleDeactivated;
            _service.Changed -= Changed; _service.ResponseReceived -= ShowResponse; _console.OnLog -= CaptureConsole; _scroll.onValueChanged.RemoveListener(Scrolled);
            if (_oldContent) { _scroll.content = _oldContent; _oldContent.gameObject.SetActive(_oldContentActive); }
            ReleaseToolbar();
            _viewportFrame.offsetMin = _oldOffsetMin; _viewportFrame.offsetMax = _oldOffsetMax;
            if (_content) Destroy(_content.gameObject); if (_header) Destroy(_header.gameObject); if (_overlay) Destroy(_overlay.gameObject);
            if (_selectionRoot) Destroy(_selectionRoot.gameObject);
            _selectionRoot = null; _selectionInput = null;
            _pool.Clear(); _controls.Clear(); _entries.Clear(); _newer.Clear(); _expanded.Clear(); _before = long.MaxValue;
            while (_incoming.TryDequeue(out var item)) StoreConsole(item);
            _service = null; _content = null; _header = null; _overlay = null;
            _transparencyRow = null; _transparencySlider = null; _transparencyLabel = null; _overlayBackground = null;
        }
        /// <summary>Detaches the Diagnostics view when Unity destroys its presentation component.</summary>
        private void OnDestroy() { Detach(); }
        /// <summary>Queues ordinary Quantum Console output as Developer capture without implying a command response.</summary>
        /// <param name="log">The emitted native console log.</param>
        private void CaptureConsole(ILog log)
        {
            // Responses are captured explicitly by the QC dispatcher. This public callback represents ordinary
            // external console output (including input echoes), never implicit Player content.
            _incoming.Enqueue(new ConsoleRecord { Text = log.Text, Type = log.Type, Response = false, Audience = FORGE_AUDIENCE.DEVELOPER });
        }
        /// <summary>Routes a queued console record to the explicit response or ordinary capture path.</summary>
        /// <param name="item">The retained console record and audience.</param>
        private void StoreConsole(ConsoleRecord item)
        {
            if (string.IsNullOrEmpty(item.Text)) return;
            if (item.Response) _service.Response(item.Text, item.Audience);
            else _service.Capture(new ForgeLogMessage(item.Text, item.Type == LogType.Log ? FORGE_SEVERITY.INFO : item.Type == LogType.Warning ? FORGE_SEVERITY.WARNING : FORGE_SEVERITY.ERROR, FORGE_AUDIENCE.DEVELOPER, new[] { "QuantumConsole" }));
        }
        /// <summary>Drains queued console records and refreshes active presentation on the unscaled cadence.</summary>
        private void Update()
        {
            if (_service == null) return;
            for (int i = 0; i < 2048 && _incoming.TryDequeue(out var item); i++) StoreConsole(item);
            if (Time.unscaledTime < _nextRefresh) return; _nextRefresh = Time.unscaledTime + .2f;
            string overlay = DiagnosticsRuntime.Instance?.Performance?.Format(_service.Preferences) ?? "";
            if (_service.Session.TestingOverride) overlay = "TESTING OVERRIDE ACTIVE\nHost/server rules still apply\n" + overlay;
            _overlay.gameObject.SetActive(overlay.Length > 0); _overlayText.text = overlay;
            ApplyOverlayTransparency();
            if (overlay.Length > 0) ApplyOverlayLayout(overlay != _overlayLayoutText);
            if (!_console.IsActive) return;
            if (_selectingText)
            {
                if (!_selectionScope.Matches(_service.Preferences)) EndTextSelection(false);
                else { if (_dirty || _revision != _service.Revision) { _dirty = false; _revision = _service.Revision; UpdateToolbarState(); } return; }
            }
            RefreshToolbarLayout();
            if (Mathf.Abs(_lastWidth - _scroll.viewport.rect.width) > .5f) { _lastWidth = _scroll.viewport.rect.width; _dirty = true; }
            if (_revision != _service.Revision || _dirty || _view == "Inspect" || (_view == "Health" && _service.Checking)) Rebuild();
        }
        /// <summary>Marks the view dirty and closes text selection if its filter scope changed.</summary>
        private void Changed() { if (_selectingText && !_selectionScope.Matches(_service.Preferences)) EndTextSelection(false); _dirty = true; }
        /// <summary>Returns the console to its latest log page when a response needs attention.</summary>
        private void ShowResponse() { Show("Logs"); Latest(); _scroll.verticalNormalizedPosition = 0; }
        /// <summary>Selects a new audience and resets paging and native input for the active view.</summary>
        /// <param name="tab">The requested log and command audience.</param>
        private void Switch(FORGE_AUDIENCE tab) { EndTextSelection(false); _service.SelectTab(tab); _console.OverrideConsoleInput(""); if (_view == "Health") _view = "Logs"; Latest(); }
        /// <summary>Selects a console view and resets its scroll and text-selection state.</summary>
        /// <param name="view">The supported view to show.</param>
        private void Show(string view) { EndTextSelection(false); _selectionNotice = null; _view = view; _colourTopic = null; _dirty = true; _resetScroll = true; }
        /// <summary>Clears the pagination stack and requests the latest eligible logs.</summary>
        private void Latest() { EndTextSelection(false); _before = long.MaxValue; _newer.Clear(); _movingPage = false; _dirty = true; }
        /// <summary>Stores the current cursor and requests a page ending before its first visible record.</summary>
        private void Older() { if (_view != "Logs" || _first <= 1) return; EndTextSelection(false); _newer.Push(_before); _before = _first; _dirty = true; _movingPage = true; }
        /// <summary>Restores the preceding newer cursor or returns to the latest logs.</summary>
        private void Newer() { EndTextSelection(false); if (_newer.Count == 0) { Latest(); return; } _before = _newer.Pop(); _dirty = true; _movingPage = true; }
        /// <summary>Updates the visible row pool and pages at scroll-wheel boundaries.</summary>
        /// <param name="value">The current normalized scroll position.</param>
        private void Scrolled(Vector2 value)
        {
            if (_selectingText) return;
            DrawVisible();
            // Reaching a boundary with the wheel fetches the neighboring section, without retaining both pages.
            float wheel = UnityEngine.InputSystem.Mouse.current?.scroll.ReadValue().y ?? 0;
            if (!_dirty && _view == "Logs" && Mathf.Abs(wheel) > 0)
            { if (value.y > .999f && wheel > 0) Older(); else if (value.y < .001f && wheel < 0 && _before != long.MaxValue) Newer(); }
        }
        /// <summary>Rebuilds the active view from its service data and restores the intended scroll position.</summary>
        private void Rebuild()
        {
            bool atLatest = _scroll.verticalNormalizedPosition < .03f;
            _entries.Clear(); _dirty = false; _revision = _service.Revision;
            var p = _service.Preferences; var filter = p.Filter;
            if (_service.StorageError != null) EntryText(_service.StorageError);
            if (_service.SettingsError != null) EntryText(_service.SettingsError);
            if (_service.CaptureError != null) EntryText(_service.CaptureError);
            if (_view == "Logs")
            {
                var rows = _service.ReadPage(_before); _first = rows.Count == 0 ? 0 : rows[0].Record.Sequence;
                if (rows.Count == 0) EntryText("No matching records. Open Filters to choose topics or severity overrides. Player shows only explicitly Player-classified messages; command responses stay visible.");
                foreach (var row in rows)
                {
                    var record = row.Record; bool expanded = _expanded.Contains(record.Sequence);
                    EntryText(FormatRow(row, _service, expanded), () => { if (!_expanded.Add(record.Sequence)) _expanded.Remove(record.Sequence); _dirty = true; });
                }
            }
            else if (_view == "Topics")
            {
                EntryText("Topic selections and severity overrides apply only to " + p.LastTab + ". Selected topics match ANY. Overrides never bypass audience classification.");
                Option("Always show Info", filter.Info, () => filter.Info = !filter.Info);
                Option("Always show Warning", filter.Warning, () => filter.Warning = !filter.Warning);
                Option("Always show Error", filter.Error, () => filter.Error = !filter.Error);
                foreach (var topic in p.TopicColours)
                {
                    var selected = filter.Topics.Contains(topic.Name);
                    Option("<color=#" + ColorUtility.ToHtmlStringRGB(topic.Colour) + ">" + Escape(topic.Name) + "</color>", selected,
                        () => { if (!filter.Topics.Remove(topic.Name)) filter.Topics.Add(topic.Name); });
                    EntryText("     Colour: " + Escape(topic.Name) + " — customize / reset", () => { _colourTopic = topic.Name; _view = "Colour"; _dirty = true; });
                }
            }
            else if (_view == "Colour")
            {
                var topic = p.TopicColours.Find(x => x.Name == _colourTopic);
                if (topic != null)
                {
                    EntryText("Colour for " + Escape(topic.Name) + " is shared between both tabs.");
                    foreach (var colour in new[] { "#7BDFF2", "#F2B5D4", "#B2F7B8", "#FFE08A", "#B4A7FF", "#FFAD80" })
                    { string c = colour; EntryText("<color=" + c + ">[colour] " + c + "</color>", () => { ColorUtility.TryParseHtmlString(c, out var parsed); topic.Colour = parsed; _service.Save(); }); }
                    EntryText("Reset assigned random colour", () => { topic.Colour = topic.Assigned; _service.Save(); });
                    EntryText("Custom #RRGGBB… (opens the console command)", () => _console.OverrideConsoleInput("GeurtsGameForge.Diagnostics.TopicColour \"" + topic.Name + "\" #"));
                }
            }
            else if (_view == "History")
            {
                EntryText("Retention lasts for this application launch, across scenes and gameplay sessions. Loading fewer records does not delete history. Scroll to either edge or use Older/Newer section.");
                foreach (int value in new[] { 100, 1000, 10000, -1 }) { int count = value; EntryText(value < 0 ? "Unlimited — WARNING: increased memory and slower filtering" : "Load at most " + value + " records", () => _service.Response(_service.SetHistoryLimit(count))); }
                EntryText("Custom loaded limit…", () => _console.OverrideConsoleInput("GeurtsGameForge.Diagnostics.HistoryLimit "));
                Option("Group consecutive identical records", p.GroupConsecutiveRepeats, () => p.GroupConsecutiveRepeats = !p.GroupConsecutiveRepeats);
            }
            else if (_view == "Health")
            {
                if (p.LastTab != FORGE_AUDIENCE.DEVELOPER) EntryText("Switch to the Developer tab to view and run system health checks.");
                else
                {
                    EntryText("Run overall health checks (on demand)", () => DiagnosticsRuntime.StartChecks());
                    foreach (var owner in ForgeDiagnostics.Checks.Select(x => x.Owner).Distinct()) { string id = owner; EntryText("Run: " + Escape(owner), () => DiagnosticsRuntime.StartChecks(id)); }
                    EntryText("Deep checks… (gameplay-changing checks require enabled cheats)", () => _console.OverrideConsoleInput("GeurtsGameForge.Diagnostics.DeepHealth"));
                    EntryText(_service.Stage);
                    foreach (var result in _service.CheckResults) EntryText(result.Status + " · " + result.Id + "\n" + result.Details + (string.IsNullOrEmpty(result.NextStep) ? "" : "\nNext: " + result.NextStep));
                }
            }
            else if (_view == "Inspect")
            {
                foreach (var value in ForgeDiagnostics.Values.Where(x => x.Audience == FORGE_AUDIENCE.PLAYER || p.LastTab == FORGE_AUDIENCE.DEVELOPER)) EntryText(Escape(value.Owner + " / " + value.Label + "\n" + DiagnosticsCommands.ReadValue(value)));
                if (_entries.Count == 0) EntryText("No values registered for this tab.");
            }
            else if (_view == "Overlay")
            {
                float top = _entries.Count == 0 ? 0 : _entries[_entries.Count - 1].Top + _entries[_entries.Count - 1].Height;
                _entries.Add(new Entry { Top = top, Height = 90, Transparency = true });
                Option("FPS", p.FramesPerSecond, () => p.FramesPerSecond = !p.FramesPerSecond);
                Option("Game RAM — process working set", p.ProcessMemory, () => p.ProcessMemory = !p.ProcessMemory);
                Option("PC RAM — used / total", p.SystemMemory, () => p.SystemMemory = !p.SystemMemory);
                Option("PC GPU — busiest engine", p.GpuUtilization, () => p.GpuUtilization = !p.GpuUtilization);
                Option("PC graphics memory — dedicated / shared", p.GraphicsMemory, () => p.GraphicsMemory = !p.GraphicsMemory);
                Option("Current server ping — 0 ms disconnected", p.Ping, () => p.Ping = !p.Ping);
                Option("Auto-fit performance box to current content", p.OverlayAutoSize, () => p.OverlayAutoSize = !p.OverlayAutoSize);
                EntryText("Reset performance box size and position", ResetOverlayLayout);
            }
            else if (_view == "Session")
            {
                var session = _service.Session;
                EntryText(session.Active ? "Session: " + Escape(session.SessionId) + " · " + session.Policy + " · Cheats " + session.CheatsEnabled : "No gameplay session. The game must explicitly start one.");
                EntryText("Enable cheats for this session — sticky until the game ends it", () => Try(() => { session.EnableCheats(); _service.Response("Cheats enabled until session end; saves retain the flag."); }));
                if (p.LastTab == FORGE_AUDIENCE.DEVELOPER) EntryText("Pause / resume gameplay… (separate from log pause)", () => _console.OverrideConsoleInput("GeurtsGameForge.Diagnostics.PauseGameplay "));
                if (DiagnosticsSession.TestingAvailable && p.LastTab == FORGE_AUDIENCE.DEVELOPER)
                    EntryText("TESTING OVERRIDE " + (session.TestingOverride ? "ACTIVE" : "OFF") + " — toggle (never bypasses host/server)", () => Try(() => { session.SetTestingOverride(!session.TestingOverride); _service.Save(); }));
            }
            float total = _entries.Count == 0 ? 0 : _entries[_entries.Count - 1].Top + _entries[_entries.Count - 1].Height;
            _content.sizeDelta = new Vector2(0, total);
            if (_view != "Logs" && _resetScroll) { _scroll.verticalNormalizedPosition = 1; _resetScroll = false; }
            else if (_movingPage) { _scroll.verticalNormalizedPosition = .5f; _movingPage = false; }
            else if (atLatest && _before == long.MaxValue) _scroll.verticalNormalizedPosition = 0;
            UpdateToolbarState();
            DrawVisible();
        }
        /// <summary>Executes a view action, reports failures through the service and requests a refresh.</summary>
        /// <param name="action">The selected view operation.</param>
        private void Try(Action action) { try { action(); } catch (Exception error) { _service.Response(error.Message); } _dirty = true; }
        /// <summary>Adds a toggle row whose action updates and saves the supplied preference.</summary>
        /// <param name="label">The setting label.</param>
        /// <param name="enabled">The displayed state.</param>
        /// <param name="change">The callback applying the selected toggle.</param>
        private void Option(string label, bool enabled, Action change) => EntryText((enabled ? "[x] " : "[ ] ") + label, () => { change(); _service.Save(); });
        /// <summary>Measures a text row and appends it at the next virtual offset.</summary>
        /// <param name="text">The formatted row text.</param>
        /// <param name="click">The optional activation action.</param>
        private void EntryText(string text, Action click = null)
        {
            float width = Mathf.Max(100, _scroll.viewport.rect.width - 24);
            float height = Mathf.Max(30, _measure.GetPreferredValues(text, width, 100000).y + 12);
            float top = _entries.Count == 0 ? 0 : _entries[_entries.Count - 1].Top + _entries[_entries.Count - 1].Height;
            _entries.Add(new Entry { Text = text, Top = top, Height = height, Click = click });
        }
        /// <summary>Reuses native row controls for the currently visible entries and hides unused controls.</summary>
        private void DrawVisible()
        {
            if (!_content || _selectingText) return;
            float top = Mathf.Max(0, _content.anchoredPosition.y), bottom = top + _scroll.viewport.rect.height;
            int low = 0, high = _entries.Count;
            while (low < high) { int mid = (low + high) / 2; if (_entries[mid].Top + _entries[mid].Height < top) low = mid + 1; else high = mid; }
            int used = 0;
            bool transparencyVisible = false;
            for (int index = low; index < _entries.Count && _entries[index].Top < bottom + 30; index++)
            {
                var entry = _entries[index];
                if (entry.Transparency)
                {
                    transparencyVisible = true;
                    _transparencyRow.anchoredPosition = new Vector2(0, -entry.Top);
                    SyncTransparencyControl();
                    continue;
                }
                if (used == _pool.Count) _pool.Add(CreateVirtualRow());
                var button = _pool[used++]; button.gameObject.SetActive(true);
                var rect = (RectTransform)button.transform; rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, 1); rect.anchoredPosition = new Vector2(0, -entry.Top); rect.sizeDelta = new Vector2(-4, entry.Height - 2);
                var label = button.GetComponentInChildren<TextMeshProUGUI>(); label.text = entry.Text; label.alignment = TextAlignmentOptions.TopLeft; label.fontSize = 18;
                button.onClick.RemoveAllListeners(); if (entry.Click != null) button.onClick.AddListener(() => Try(entry.Click));
            }
            for (int i = used; i < _pool.Count; i++) _pool[i].gameObject.SetActive(false);
            _transparencyRow.gameObject.SetActive(transparencyVisible);
        }
        /// <summary>Formats a record using persisted topic colours; raw source text remains unchanged in storage.</summary>
        /// <param name="row">Caller-supplied DiagnosticsRow input selecting the row for this operation.</param>
        /// <param name="service">Existing registered service used by this view; creating the view does not enable its owner.</param>
        /// <param name="expanded">Caller-supplied bool input selecting the expanded for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static string FormatRow(DiagnosticsRow row, DiagnosticsService service, bool expanded)
        {
            var record = row.Record; var builder = new StringBuilder();
            builder.Append(expanded ? "[-] " : "[+] ").Append(new DateTime(record.UtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm:ss.fff")).Append(' ');
            foreach (string topic in record.Topics) builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(service.TopicColour(topic))).Append(">[").Append(Escape(topic)).Append("]</color> ");
            string colour = record.Severity == FORGE_SEVERITY.INFO ? "FFFFFF" : record.Severity == FORGE_SEVERITY.WARNING ? "FFE66D" : "FF6B6B";
            builder.Append("<color=#").Append(colour).Append('>').Append(record.Severity).Append(" · ").Append(Escape(record.Message)).Append("</color>");
            if (row.Count > 1) builder.Append("  ×").Append(row.Count);
            if (expanded) builder.Append("\n").Append(Escape(record.ContextName)).Append("\n").Append(Escape(record.Details));
            return builder.ToString();
        }
        /// <summary>Prevents caller-supplied TMP tags from changing the surrounding record's formatting.</summary>
        /// <param name="text">Caller-supplied string input selecting the text for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static string Escape(string text) => (text ?? "").Replace("<", "<\u200b");
        /// <summary>Builds a named Diagnostics visual object identifier from a readable description.</summary>
        /// <param name="name">The description to normalize.</param>
        /// <returns>The registry-style presentation object name.</returns>
        private static string ObjectName(string name)
        {
            string description = string.Concat(System.Text.RegularExpressions.Regex.Split(name ?? "", "[^A-Za-z0-9]+")
                .Where(word => word.Length > 0).Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1)));
            return "UI_Diagnostics_" + (description.Length == 0 ? "Element" : description);
        }
        /// <summary>Creates and parents an owned RectTransform for one console element.</summary>
        /// <param name="name">The readable name used to derive the object name.</param>
        /// <param name="parent">The parent receiving the new transform.</param>
        /// <returns>The new child transform.</returns>
        private static RectTransform Rect(string name, Transform parent) { var rect = new GameObject(ObjectName(name), typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); return rect; }
        /// <summary>Adds a colored background image to an owned transform.</summary>
        /// <param name="rect">The transform receiving the image.</param>
        /// <param name="colour">The background color.</param>
        /// <returns>The new image component.</returns>
        private static Image Background(RectTransform rect, Color colour) { var image = rect.gameObject.AddComponent<Image>(); image.color = colour; return image; }
        /// <summary>Creates a TMP label using the retained native console font and default text styling.</summary>
        /// <param name="parent">The transform receiving the label.</param>
        /// <param name="text">The label's initial text.</param>
        /// <returns>The new label component.</returns>
        private TextMeshProUGUI Label(RectTransform parent, string text)
        {
            var rect = Rect("Label", parent); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(6, 3); rect.offsetMax = new Vector2(-6, -3);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>(); label.font = _nativeText.font; label.fontSize = 15; label.text = text; label.color = _text; label.richText = true; label.raycastTarget = false; label.isOrthographic = true; label.textWrappingMode = TextWrappingModes.Normal; label.alignment = TextAlignmentOptions.MidlineLeft; return label;
        }
        /// <summary>Creates a native console button with its optional action and named-control registration.</summary>
        /// <param name="parent">The transform receiving the button.</param>
        /// <param name="title">The displayed caption and optional control key.</param>
        /// <param name="action">The callback to invoke when clicked.</param>
        /// <returns>The new native button.</returns>
        private Button AddButton(RectTransform parent, string title, Action action)
        {
            var rect = Rect(title.Length == 0 ? "Virtual row" : title, parent); Background(rect, Color.white); var button = rect.gameObject.AddComponent<Button>();
            button.colors = ButtonColours(false);
            var label = Label(rect, title); label.alignment = TextAlignmentOptions.MidlineLeft;
            if (title.Length > 0) { _controls[title] = button; label.enableAutoSizing = true; label.fontSizeMin = 12; label.fontSizeMax = 16; label.alignment = TextAlignmentOptions.Center; }
            if (action != null) button.onClick.AddListener(() => Try(action)); return button;
        }
        /// <summary>Adds a reusable log row to the content view and widens row names at numeric boundaries.</summary>
        /// <returns>The newly created row button.</returns>
        private Button CreateVirtualRow()
        {
            int number = _pool.Count + 1;
            int width = Math.Max(2, number.ToString(System.Globalization.CultureInfo.InvariantCulture).Length);
            if (width > _virtualRowNameWidth)
            {
                _virtualRowNameWidth = width;
                for (int i = 0; i < _pool.Count; i++) _pool[i].name = VirtualRowName(i + 1);
            }
            var button = AddButton(_content, "", null); button.name = VirtualRowName(number); return button;
        }
        /// <summary>Formats a stable virtual row number using the current shared width.</summary>
        /// <param name="number">The one-based row index.</param>
        /// <returns>The row's Diagnostics presentation name.</returns>
        private string VirtualRowName(int number) => ObjectName("VirtualRow" + number.ToString("D" + _virtualRowNameWidth, System.Globalization.CultureInfo.InvariantCulture));
        /// <summary>Creates a native pointer handle for metrics overlay movement or resizing.</summary>
        /// <param name="name">The human-readable handle identity.</param>
        /// <param name="parent">The containing overlay transform.</param>
        /// <param name="anchorMin">The handle's minimum anchor.</param>
        /// <param name="anchorMax">The handle's maximum anchor.</param>
        /// <param name="offsetMin">The lower inset.</param>
        /// <param name="offsetMax">The upper inset.</param>
        /// <param name="colour">The handle's background color.</param>
        /// <param name="label">The displayed handle label.</param>
        /// <param name="begin">The action invoked when a drag starts.</param>
        /// <param name="drag">The callback receiving pointer movement.</param>
        private void AddOverlayHandle(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            Color colour, string label, Action begin, Action<Vector2> drag)
        {
            var rect = Rect(name, parent); rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
            var image = Background(rect, colour); image.raycastTarget = true;
            var text = Label(rect, label); text.alignment = TextAlignmentOptions.Center; text.fontSize = 12;
            rect.gameObject.AddComponent<DiagnosticsOverlayHandle>().Configure(begin, drag, SaveOverlayLayout);
        }
        /// <summary>Switches the overlay to a manual size as the user begins resizing.</summary>
        private void BeginResize() { _service.Preferences.OverlayAutoSize = false; _overlayAutoSize = false; }
        /// <summary>Moves the metrics overlay within its available parent bounds.</summary>
        /// <param name="delta">The pointer movement in canvas coordinates.</param>
        private void MoveOverlay(Vector2 delta)
        {
            _overlay.anchoredPosition += delta;
            ClampOverlay();
            _service.Preferences.OverlayPosition = _overlay.anchoredPosition;
        }
        /// <summary>Resizes the metrics overlay within its allowed minimum and parent bounds.</summary>
        /// <param name="delta">The pointer movement in canvas coordinates.</param>
        private void ResizeOverlay(Vector2 delta)
        {
            _overlay.sizeDelta = ClampOverlaySize(_overlay.sizeDelta + new Vector2(-delta.x, -delta.y), ParentSize());
            ClampOverlay();
            _service.Preferences.OverlaySize = _overlay.sizeDelta;
            _service.Preferences.OverlayPosition = _overlay.anchoredPosition;
        }
        /// <summary>Persists the current metrics overlay position and size.</summary>
        private void SaveOverlayLayout()
        {
            _service.Preferences.OverlayPosition = _overlay.anchoredPosition;
            _service.Preferences.OverlaySize = _overlay.sizeDelta;
            _service.Save();
        }
        /// <summary>Restores the metrics overlay's default placement, size and automatic layout.</summary>
        private void ResetOverlayLayout()
        {
            var preferences = _service.Preferences;
            preferences.OverlayAutoSize = true;
            preferences.OverlayPosition = new Vector2(-16, -16);
            preferences.OverlaySize = new Vector2(410, 210);
            _overlayLayoutText = null;
            ApplyOverlayLayout(true);
            _service.Save();
        }
        /// <summary>Applies automatic or manual metrics overlay sizing and keeps its final bounds reachable.</summary>
        /// <param name="contentChanged">Whether the overlay text needs a new preferred-size measurement.</param>
        private void ApplyOverlayLayout(bool contentChanged)
        {
            if (!_overlay || !_overlayText || _service == null) return;
            Vector2 parentSize = ParentSize();
            var preferences = _service.Preferences;
            if (preferences.OverlayAutoSize && (contentChanged || !_overlayAutoSize || parentSize != _overlayParentSize))
            {
                float contentWidth = Mathf.Max(180, Mathf.Min(500, parentSize.x - 36));
                Vector2 preferred = _overlayText.GetPreferredValues(_overlayText.text, contentWidth, 100000);
                _overlay.sizeDelta = ClampOverlaySize(new Vector2(preferred.x + 20, preferred.y + 37), parentSize);
                preferences.OverlaySize = _overlay.sizeDelta;
            }
            else if (!_overlayAutoSize || parentSize != _overlayParentSize) _overlay.sizeDelta = ClampOverlaySize(preferences.OverlaySize, parentSize);
            if (!_overlayAutoSize) _overlay.anchoredPosition = preferences.OverlayPosition;
            _overlayLayoutText = _overlayText.text; _overlayParentSize = parentSize; _overlayAutoSize = preferences.OverlayAutoSize;
            ClampOverlay();
        }
        /// <summary>Reads the overlay parent's size, using screen dimensions when no transform is supplied.</summary>
        /// <returns>The available width and height for the overlay.</returns>
        private Vector2 ParentSize() => _overlay.parent is RectTransform parent ? parent.rect.size : new Vector2(Screen.width, Screen.height);
        /// <summary>Clamps a requested overlay size against its minimums and available area.</summary>
        /// <param name="size">The requested overlay dimensions.</param>
        /// <param name="parentSize">The available dimensions.</param>
        /// <returns>The reachable overlay dimensions.</returns>
        internal static Vector2 ClampOverlaySize(Vector2 size, Vector2 parentSize)
        {
            float maxWidth = Mathf.Max(1, parentSize.x - 16), maxHeight = Mathf.Max(1, parentSize.y - 16);
            return new Vector2(Mathf.Clamp(size.x, Mathf.Min(220, maxWidth), maxWidth), Mathf.Clamp(size.y, Mathf.Min(60, maxHeight), maxHeight));
        }
        /// <summary>Clamps the overlay position within its parent in the retained upper-right coordinate space.</summary>
        /// <param name="position">The requested overlay position.</param>
        /// <param name="size">The overlay dimensions.</param>
        /// <param name="parentSize">The available parent dimensions.</param>
        /// <returns>The reachable overlay position.</returns>
        internal static Vector2 ClampOverlayPosition(Vector2 position, Vector2 size, Vector2 parentSize) => new Vector2(
            Mathf.Clamp(position.x, -parentSize.x + size.x + 8, -8),
            Mathf.Clamp(position.y, -parentSize.y + size.y + 8, -8));
        /// <summary>Clamps the current metrics overlay position and retains it in its preferences.</summary>
        private void ClampOverlay()
        {
            _overlay.anchoredPosition = ClampOverlayPosition(_overlay.anchoredPosition, _overlay.sizeDelta, ParentSize());
            _service.Preferences.OverlayPosition = _overlay.anchoredPosition;
        }
        /// <summary>Checks the real runtime presentation only when explicitly requested.</summary>
        /// <returns>The ForgeCheckResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeCheckResult CheckConnection()
        {
            if (!Application.isPlaying) return new ForgeCheckResult("QuantumConsole", FORGE_CHECK_STATUS.SKIPPED, "Runtime connection requires Play Mode; use God project-setup checks for saved scene validation.");
            var console = DeveloperConsoleBridge.CurrentConsole; var panel = console ? console.GetComponent<DiagnosticsConsolePanel>() : null;
            bool ready = panel && panel.Connected;
            return new ForgeCheckResult("QuantumConsole", ready ? FORGE_CHECK_STATUS.PASS : FORGE_CHECK_STATUS.FAIL, ready ? "Actual Quantum Console is connected to the Diagnostics service." : "Quantum Console or its configured Diagnostics panel is missing.", ready ? "" : "Run God > Build Forge setup with Diagnostics enabled, then restart the bootstrap scene.");
        }
    }
}
