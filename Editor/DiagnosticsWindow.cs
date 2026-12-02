// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using DiagnosticsEditorTheme = Geurts.GameForge.God.Editor.ForgeEditorTheme;

namespace Geurts.GameForge.Diagnostics.Editor
{
    /// <summary>Odin Editor view of the same God-owned service, history, checks and read-only inspection contracts.</summary>
    public sealed class DiagnosticsWindow : OdinEditorWindow
    {
        private DiagnosticsService _service;
        private PropertyTree _preferences;
        private List<DiagnosticsRow> _rows = new List<DiagnosticsRow>();
        private readonly HashSet<long> _expanded = new HashSet<long>();
        private readonly Stack<long> _newer = new Stack<long>();
        private long _before = long.MaxValue;
        private int _revision = -1, _section;
        private Vector2 _scroll;
        private GUIStyle _logStyle, _inspectionStyle, _inspectionTitleStyle, _selectionStyle;
        private string _selectionText;
        private DiagnosticsConsoleText.SelectionScope _selectionScope;
        private DiagnosticsService _selectionOwner;
        private long _selectionBefore;
        private Vector2 _selectionScroll;
        private bool _focusSelection;
        private float _selectionWidth = -1, _selectionHeight;
        private GUIContent _selectionContent;
        private DiagnosticsEditorTheme _theme;
        private ForgeAuthoringValidation _authoring;
        private GUIStyle _sectionHeader;
        private float _preferencesWidth = 440;
        private bool _resourcesReleased;
        private bool _seenCheats, _seenTesting, _seenSession;
        private const string SelectionControlName = "ForgeDiagnosticsTextSelection";
        private static readonly string[] _sections = { "Logs", "Preferences", "Health", "Inspect", "Session" };
        /// <summary>Opens the shared Diagnostics Editor window through the Forge menu.</summary>
        [MenuItem("Tools/Geurts Game Forge/Diagnostics", priority = 20)]
        private static void Open() { DiagnosticsEditorTheme.OpenWindow<DiagnosticsWindow>(new Vector2(480, 440), "Forge Diagnostics").Show(); }
        /// <summary>Configures the Editor host and subscribes to reload and shutdown cleanup.</summary>
        protected override void OnEnable()
        {
            base.OnEnable(); _resourcesReleased = false; UseScrollView = false; minSize = new Vector2(480, 440); wantsMouseMove = true;
            EditorApplication.quitting += ReleaseResources; AssemblyReloadEvents.beforeAssemblyReload += ReleaseResources;
        }
        /// <summary>Releases the window's subscriptions, authoring state and presentation resources.</summary>
        protected override void OnDisable()
        {
            EditorApplication.quitting -= ReleaseResources; AssemblyReloadEvents.beforeAssemblyReload -= ReleaseResources;
            ReleaseResources(); base.OnDisable();
        }
        /// <summary>Detaches the service and disposes owned controls and styles before shutdown or reload.</summary>
        private void ReleaseResources()
        {
            _resourcesReleased = true;
            BindService(null);
            EndTextSelection();
            _theme?.Dispose(); _theme = null; _logStyle = _inspectionStyle = _inspectionTitleStyle = _selectionStyle = _sectionHeader = null;
        }
        /// <summary>Requests a repaint when the service, session or active live view needs new presentation.</summary>
        private void OnInspectorUpdate()
        {
            if (_resourcesReleased) return;
            var session = _service?.Session;
            bool cheats = session?.CheatsEnabled ?? false, testing = session?.TestingOverride ?? false, active = session?.Active ?? false;
            bool sessionChanged = cheats != _seenCheats || testing != _seenTesting || active != _seenSession;
            _seenCheats = cheats; _seenTesting = testing; _seenSession = active;
            if (_service != DiagnosticsService.Current || sessionChanged || (_service != null && (_service.Revision != _revision || _section == 3 || _section == 4 || _service.Checking))) Repaint();
        }
        /// <summary>Draws the shared service while keeping gameplay/session controls distinct from audience tabs.</summary>
        protected override void DrawEditors()
        {
            if (_resourcesReleased) return;
            _theme = _theme ?? new DiagnosticsEditorTheme();
            _logStyle = _theme.Log; _inspectionStyle = _theme.Inspection; _inspectionTitleStyle = _theme.Section;
            EditorGUI.DrawRect(new Rect(0, 0, position.width, position.height), DiagnosticsEditorTheme.Background);
            var current = DiagnosticsService.Current;
            if (_service != current) BindService(current);
            ValidateTextSelection();
            using (_theme.Scope())
            using (new EditorGUILayout.VerticalScope(_theme.Window))
            {
                Header();
                if (GUILayout.Button("Console setup · SCN_BigBang", _theme.Button)) DiagnosticsConsoleSetupWindow.Open();
                if (_service == null)
                {
                    _theme.Heading("00", "Awaiting Diagnostics", "The shared service is currently offline.");
                    _theme.Notice("Enable Diagnostics", "Open Game Forge God and enable Geurts Game Forge Diagnostics. This window uses the existing God-owned service.", DiagnosticsEditorTheme.Green);
                    if (GUILayout.Button("Open Game Forge God", _theme.Button)) EditorApplication.ExecuteMenuItem("Tools/Geurts Game Forge/Game Forge God");
                    return;
                }
                Channels();
                if (_service.StorageError != null) _theme.Notice("History storage error", _service.StorageError, DiagnosticsEditorTheme.Error);
                if (_service.SettingsError != null) _theme.Notice("Preferences save failed", _service.SettingsError, DiagnosticsEditorTheme.Error);
                if (_service.CaptureError != null) _theme.Notice("Capture stopped", _service.CaptureError, DiagnosticsEditorTheme.Error);
            if (_service.ObserverError != null) EditorGUILayout.HelpBox(_service.ObserverError, MessageType.Error);
                if (_service.Session.TestingOverride) _theme.Notice("TESTING OVERRIDE ACTIVE", "Multiplayer host/server authority still applies.", DiagnosticsEditorTheme.Warning);
                Navigation();
                switch (_section)
                {
                    case 0: Logs(); break;
                    case 1: Preferences(); break;
                    case 2: Health(); break;
                    case 3: Inspect(); break;
                    case 4: Session(); break;
                }
            }
        }

        /// <summary>Connects the current God-owned service and replaces the previous preference validation tree.</summary>
        private void BindService(DiagnosticsService current)
        {
            if (_resourcesReleased && current != null) return;
            EndTextSelection();
            if (_service != null) _service.PreferencesChanged -= PreferencesChanged;
            _preferences?.Dispose(); _preferences = null; _authoring?.Dispose(); _authoring = null;
            _service = current; _revision = -1;
            if (current == null) return;
            _preferences = PropertyTree.Create(current.Preferences);
            _authoring = new ForgeAuthoringValidation(() => new[] { DiagnosticsAuthoringRules.Preferences(_service?.Preferences) });
            _authoring.Invalidated += Repaint; current.PreferencesChanged += PreferencesChanged;
        }
        /// <summary>Invalidates cached authoring findings and repaints after a preference edit.</summary>
        private void PreferencesChanged() { _authoring?.Invalidate(); Repaint(); }

        // Adjacent summaries stay visible for every workflow; on-demand health never runs merely to draw its badge.
        /// <summary>Builds the current tab status from owned findings, completed checks and gameplay session state.</summary>
        private GUIContent TabSummary(int index)
        {
            var severity = FORGE_AUTHORING_SEVERITY.INFORMATION; string text = "Not checked";
            if (_service == null) text = "Unavailable · enable Diagnostics";
            else if (index == 1)
            {
                var summary = _authoring?.Summary(); severity = summary?.Severity ?? severity; text = summary?.Text ?? "Not checked";
                if (_service.SettingsError != null) { severity = FORGE_AUTHORING_SEVERITY.ERROR; text = "Error · preferences save; " + text; }
            }
            else if (index == 0 && _service.StorageError != null) { severity = FORGE_AUTHORING_SEVERITY.ERROR; text = "Error · history storage"; }
            else if (index == 2)
            {
                if (_service.CheckResults.Any(result => result.Status == FORGE_CHECK_STATUS.FAIL)) { severity = FORGE_AUTHORING_SEVERITY.ERROR; text = "Error · health result"; }
                else if (_service.CheckResults.Any(result => result.Status == FORGE_CHECK_STATUS.WARNING)) { severity = FORGE_AUTHORING_SEVERITY.WARNING; text = "Warning · health result"; }
                else if (_service.CheckResults.Any(result => result.Status == FORGE_CHECK_STATUS.SKIPPED)) text = "Unavailable · skipped check(s)";
                else if (_service.CheckResults.Count > 0) text = "Checked · last requested results";
                if (_service.Checking) text += " · running";
            }
            else if (index == 4 && (_service.Session.TestingOverride || _service.Session.CheatsEnabled))
            { severity = FORGE_AUTHORING_SEVERITY.WARNING; text = _service.Session.TestingOverride ? "Warning · testing override" : "Warning · cheats enabled"; }
            return new GUIContent(text, ForgeAuthoringPresentation.Icon(severity));
        }
        /// <summary>Owns a collapsible section and its Editor layout scope.</summary>
        private sealed class ContentSection : IDisposable
        {
            private readonly EditorGUILayout.VerticalScope _box;
            public bool Expanded { get; }
            /// <summary>Draws the section's heading and restores the remembered foldout state.</summary>
            public ContentSection(DiagnosticsWindow owner, string key, string title, GUIContent summary)
            {
                _box = new EditorGUILayout.VerticalScope(owner._theme.Card);
                owner._sectionHeader = owner._sectionHeader ?? ForgeAuthoringPresentation.CreateFoldoutStyle(owner._theme.Foldout);
                string state = "Geurts.Diagnostics.Section." + key;
                var heading = new GUIContent(title + " — " + summary.text, summary.image);
                bool prior = SessionState.GetBool(state, true);
                Expanded = ForgeAuthoringPresentation.DrawFoldout(prior, heading, owner._sectionHeader);
                if (Expanded != prior) SessionState.SetBool(state, Expanded);
            }
            /// <summary>Closes the layout scope for this content section.</summary>
            public void Dispose() => _box.Dispose();
        }

        /// <summary>Draws the Diagnostics title, capture status and retained record count.</summary>
        private void Header()
        {
            Rect rect = GUILayoutUtility.GetRect(0, 88, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(new Rect(rect.x - 14, rect.y, rect.width + 28, rect.height), DiagnosticsEditorTheme.Panel);
            EditorGUI.DrawRect(new Rect(rect.x - 14, rect.y, 4, rect.height), DiagnosticsEditorTheme.Green);
            GUI.Label(new Rect(rect.x + 2, rect.y + 10, rect.width - 140, 17), "GEURTS  /  GAME FORGE", _theme.Eyebrow);
            GUI.Label(new Rect(rect.x, rect.y + 28, rect.width - 130, 31), "DIAGNOSTICS", _theme.Title);
            string status = _service == null ? "OFFLINE" : _service.DisplayPaused ? "VIEW PAUSED" : "LIVE CAPTURE";
            Rect badge = new Rect(rect.xMax - 116, rect.y + 28, 114, 26);
            EditorGUI.DrawRect(badge, DiagnosticsEditorTheme.Raised);
            Color signal = _service == null ? DiagnosticsEditorTheme.Muted : _service.DisplayPaused ? DiagnosticsEditorTheme.Warning : DiagnosticsEditorTheme.Green;
            EditorGUI.DrawRect(new Rect(badge.x + 9, badge.y + 10, 6, 6), signal);
            GUI.Label(new Rect(badge.x + 22, badge.y + 5, 91, 18), status, _theme.Small);
            string summary = _service == null ? "God-owned diagnostics console" : _service.History.Count.ToString("N0") + " records retained  /  " + (_service.DisplayPaused ? "View paused; capture continues" : "Current application session");
            GUI.Label(new Rect(rect.x + 2, rect.y + 64, rect.width - 4, 19), summary, _theme.Small);
            EditorGUI.DrawRect(new Rect(rect.x - 14, rect.yMax - 1, rect.width + 28, 1), DiagnosticsEditorTheme.Border);
            // Static signal bars add a console silhouette without implying measured telemetry.
            for (int i = 0; i < 7; i++) EditorGUI.DrawRect(new Rect(rect.xMax - 64 + i * 9, rect.y + 12, 5, 3), i < 4 ? DiagnosticsEditorTheme.Green : DiagnosticsEditorTheme.Border);
        }

        /// <summary>Draws the two audience controls and the independent display-pause action.</summary>
        private void Channels()
        {
            GUILayout.Space(10);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("CHANNEL", _theme.Eyebrow, GUILayout.Width(64), GUILayout.Height(30));
                for (int i = 0; i < 2; i++)
                {
                    bool selected = (int)_service.Preferences.LastTab == i;
                    if (GUILayout.Button(i == 0 ? "Player" : "Developer", selected ? _theme.SelectedButton : _theme.Button, GUILayout.Height(30), GUILayout.Width(90)) && !selected)
                    {
                        EndTextSelection();
                        _service.SelectTab((FORGE_AUDIENCE)i); _before = long.MaxValue; _newer.Clear(); _revision = -1; _scroll = Vector2.zero;
                    }
                }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(_service.DisplayPaused ? "Resume logs" : "Pause logs", _service.DisplayPaused ? _theme.SelectedButton : _theme.Button, GUILayout.Height(30), GUILayout.Width(112))) _service.PauseDisplay(!_service.DisplayPaused);
            }
            GUILayout.Space(6);
        }

        /// <summary>Selects the active workflow and shows each tab's observed status.</summary>
        private void Navigation()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < _sections.Length; i++)
                using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
                {
                    if (GUILayout.Button(_sections[i], _section == i ? _theme.SelectedButton : _theme.Button, GUILayout.Height(34)))
                    {
                        if (_section != i) { EndTextSelection(); _scroll = Vector2.zero; }
                        _section = i;
                    }
                    GUILayout.Label(TabSummary(i), _theme.Small, GUILayout.MinHeight(36));
                }
            }
        }

        /// <summary>Draws the owning Odin preference tree with authored settings validation.</summary>
        private void Preferences()
        {
            _theme.Heading("02", "Console preferences", "Independent channel filters. Shared topic colours. Loaded limits never delete retained history.");
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            using (ForgeAuthoringPresentation.Scope(_authoring, _theme))
            {
                var available = GUILayoutUtility.GetRect(0, 0, GUILayout.ExpandWidth(true));
                if (Event.current.type == EventType.Repaint && available.width > 0) _preferencesWidth = available.width;
                Sirenix.Utilities.Editor.GUIHelper.PushLabelWidth(Mathf.Clamp(_preferencesWidth * .48f, 140, 240));
                try
                {
                    EditorGUI.BeginChangeCheck(); _preferences.Draw(false);
                    if (EditorGUI.EndChangeCheck()) { _authoring.Invalidate(); _service.Save(); _revision = -1; }
                }
                finally { Sirenix.Utilities.Editor.GUIHelper.PopLabelWidth(); }
            }
            EditorGUILayout.EndScrollView();
        }
        /// <summary>Draws paging and selection controls and virtualizes records on the loaded page.</summary>
        private void Logs()
        {
            _theme.Heading("01", "Event stream", "Select a record to expand its source, context and details.");
            if (_selectionText == null && _revision != _service.Revision) { _rows = _service.ReadPage(_before); _revision = _service.Revision; }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(_rows.Count == 0 || _rows[0].Record.Sequence <= 1))
                    if (GUILayout.Button(new GUIContent("<  Older", _rows.Count == 0 || _rows[0].Record.Sequence <= 1 ? "No earlier records are available from this section." : "Load the previous section of retained history."), _theme.Button)) { EndTextSelection(); _newer.Push(_before); _before = _rows[0].Record.Sequence; _revision = -1; _scroll.y = 0; }
                using (new EditorGUI.DisabledScope(_newer.Count == 0))
                    if (GUILayout.Button(new GUIContent("Newer  >", _newer.Count == 0 ? "No newer visited section. Use Latest to return to current records." : "Return to the next visited history section."), _theme.Button)) { EndTextSelection(); _before = _newer.Pop(); _revision = -1; _scroll.y = 0; }
                if (GUILayout.Button("Latest", _before == long.MaxValue ? _theme.SelectedButton : _theme.Button)) { EndTextSelection(); _before = long.MaxValue; _newer.Clear(); _revision = -1; _scroll.y = float.MaxValue; }
                using (new EditorGUI.DisabledScope(_rows.Count == 0))
                    if (GUILayout.Button(_selectionText == null ? "Select text" : "Exit selection", _selectionText == null ? _theme.Button : _theme.SelectedButton))
                    {
                        if (_selectionText == null) BeginTextSelection(); else EndTextSelection();
                    }
            }
            GUILayout.Space(6);
            using (var section = new ContentSection(this, "Logs", "Event stream", TabSummary(0)))
            {
            if (!section.Expanded) return;
            if (_selectionText != null) { DrawTextSelection(); return; }
            if (_rows.Count == 0)
            {
                _theme.Notice("No matching records", "Choose topics or severity overrides in Preferences. Player only includes explicitly Player-classified messages.", DiagnosticsEditorTheme.Green);
                if (GUILayout.Button("Configure filters", _theme.Button)) { _section = 1; _scroll = Vector2.zero; }
            }
            // Virtualize drawing inside the loaded disk page; no GUI control is created for offscreen records.
            Rect viewport = GUILayoutUtility.GetRect(0, 10000, 0, 10000, GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(viewport, DiagnosticsEditorTheme.Panel);
            float width = Mathf.Max(100, viewport.width - 20), total = 0;
            var text = new string[_rows.Count]; var heights = new float[_rows.Count];
            for (int i = 0; i < _rows.Count; i++) { text[i] = DiagnosticsConsolePanel.FormatRow(_rows[i], _service, _expanded.Contains(_rows[i].Record.Sequence)); heights[i] = Mathf.Max(40, _logStyle.CalcHeight(new GUIContent(text[i]), width)); total += heights[i] + 2; }
            _scroll = GUI.BeginScrollView(viewport, _scroll, new Rect(0, 0, width, total));
            float top = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (top + heights[i] >= _scroll.y && top < _scroll.y + viewport.height)
                {
                    var rect = new Rect(0, top, width, heights[i]);
                    bool expanded = _expanded.Contains(_rows[i].Record.Sequence);
                    EditorGUI.DrawRect(rect, expanded || rect.Contains(Event.current.mousePosition) ? DiagnosticsEditorTheme.Raised : i % 2 == 0 ? DiagnosticsEditorTheme.Panel : DiagnosticsEditorTheme.Background);
                    var severity = _rows[i].Record.Severity;
                    Color accent = severity == FORGE_SEVERITY.ERROR ? DiagnosticsEditorTheme.Error : severity == FORGE_SEVERITY.WARNING ? DiagnosticsEditorTheme.Warning : Color.white;
                    EditorGUI.DrawRect(new Rect(0, top + 6, 2, heights[i] - 12), accent);
                    if (GUI.Button(rect, text[i], _logStyle)) { long id = _rows[i].Record.Sequence; if (!_expanded.Add(id)) _expanded.Remove(id); Repaint(); }
                }
                top += heights[i] + 2;
            }
            GUI.EndScrollView();
            GUILayout.Space(6);
            GUILayout.Label((_before == long.MaxValue ? "LATEST SECTION" : "HISTORY SECTION") + "  /  " + _rows.Count.ToString("N0") + " visible rows  /  " + (_service.DisplayPaused ? "VIEW PAUSED - CAPTURE CONTINUES" : "LIVE CAPTURE"), _theme.Small);
            }
        }

        /// <summary>Captures the visible page as a stable read-only text selection.</summary>
        private void BeginTextSelection()
        {
            EndTextSelection();
            // Capture only the loaded filtered page. New records never replace a selection in progress.
            _selectionText = DiagnosticsConsoleText.Build(_rows, _expanded);
            _selectionContent = new GUIContent(_selectionText);
            _selectionScope = new DiagnosticsConsoleText.SelectionScope(_service.Preferences);
            _selectionOwner = _service; _selectionBefore = _before;
            _selectionOwner.ResponseReceived += SelectionResponseReceived;
            _selectionScroll = Vector2.zero; _selectionWidth = -1; _focusSelection = true;
        }

        /// <summary>Releases the selection snapshot and its owned response subscription.</summary>
        private void EndTextSelection()
        {
            if (_selectionText == null) return;
            if (_selectionOwner != null) _selectionOwner.ResponseReceived -= SelectionResponseReceived;
            _selectionText = null; _selectionContent = null; _selectionScope = null; _selectionOwner = null; _focusSelection = false;
            _revision = -1;
            // The read-only field is disappearing; do not leave its old text editor focused.
            if (Event.current != null) GUIUtility.keyboardControl = 0;
        }

        /// <summary>Reveals the latest eligible command response without altering display pause.</summary>
        private void SelectionResponseReceived()
        {
            // The service raises this event only for responses visible to the active audience.
            var owner = _selectionOwner;
            EndTextSelection();
            if (!ReferenceEquals(owner, _service) || !ReferenceEquals(owner, DiagnosticsService.Current)) return;
            _section = 0; _before = long.MaxValue; _newer.Clear(); _scroll.y = float.MaxValue;
            Repaint();
        }

        /// <summary>Closes a snapshot when its service, page, audience, filters or view changes.</summary>
        private void ValidateTextSelection()
        {
            if (_selectionText != null && (_section != 0 || !ReferenceEquals(_selectionOwner, _service) || _service == null || _service.IsDisposed ||
                _before != _selectionBefore || !_selectionScope.Matches(_service.Preferences))) EndTextSelection();
        }

        /// <summary>Draws and measures the selectable page text in a separate scroll view.</summary>
        private void DrawTextSelection()
        {
            GUILayout.Label("Read-only snapshot. Drag to select; Ctrl+A selects all and Ctrl+C copies. Paste into an editable field with Ctrl+V. Capture continues.", _theme.Body);
            GUILayout.Space(6);
            _selectionStyle = _selectionStyle ?? new GUIStyle(_theme.Log) { richText = false, wordWrap = true, padding = new RectOffset(10, 10, 8, 8) };
            Rect viewport = GUILayoutUtility.GetRect(0, 10000, 0, 10000, GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(viewport, DiagnosticsEditorTheme.Panel);
            float width = Mathf.Max(100, viewport.width - 20);
            if (Mathf.Abs(width - _selectionWidth) > .5f)
            {
                _selectionWidth = width;
                _selectionHeight = Mathf.Max(40, _selectionStyle.CalcHeight(_selectionContent, width));
            }
            float height = Mathf.Max(_selectionHeight, viewport.height - 4);
            _selectionScroll = GUI.BeginScrollView(viewport, _selectionScroll, new Rect(0, 0, width, height));
            GUI.SetNextControlName(SelectionControlName);
            EditorGUI.SelectableLabel(new Rect(0, 0, width, height), _selectionText, _selectionStyle);
            if (_focusSelection && Event.current.type == EventType.Repaint)
            {
                GUI.FocusControl(SelectionControlName);
                _focusSelection = false;
            }
            GUI.EndScrollView();
            GUILayout.Space(6);
            GUILayout.Label(_rows.Count.ToString("N0") + " rows in snapshot  /  Exit selection to return to the current log display", _theme.Small);
        }

        /// <summary>Shows on-demand Developer checks, their progress and the last owner results.</summary>
        private void Health()
        {
            _theme.Heading("03", "System health", "Run registered checks on demand. Results come from each system's owner.");
            if (_service.Preferences.LastTab != FORGE_AUDIENCE.DEVELOPER) { _theme.Notice("Developer channel required", "Select Developer above to run and inspect system health checks.", DiagnosticsEditorTheme.Green); return; }
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            using (var operations = new ContentSection(this, "Health operations", "Health check controls", TabSummary(2)))
            if (operations.Expanded) using (new EditorGUI.DisabledScope(_service.Checking))
            {
                if (GUILayout.Button("Run overall health checks", _theme.SelectedButton, GUILayout.MinHeight(34))) DiagnosticsSetup.StartChecks();
                foreach (var owner in ForgeDiagnostics.Checks.Select(x => x.Owner).Distinct()) if (GUILayout.Button("Run " + owner, _theme.Button)) DiagnosticsSetup.StartChecks(owner);
                if (GUILayout.Button("Run deep checks", _theme.Button)) DiagnosticsSetup.StartChecks(null, true);
                GUILayout.Label("Gameplay-changing deep checks require enabled cheats.", _theme.Small);
            }
            GUILayout.Space(8);
            if (!string.IsNullOrEmpty(_service.Stage)) _theme.Notice("Check status", _service.Stage, DiagnosticsEditorTheme.Muted);
            using (var results = new ContentSection(this, "Health results", "Last requested results", TabSummary(2)))
            if (results.Expanded)
            {
            if (_service.CheckResults.Count == 0) _theme.Notice("Not checked", "No health results are available. Run the desired checks explicitly; opening this section does not run them.", DiagnosticsEditorTheme.Muted);
            foreach (var result in _service.CheckResults)
                _theme.Notice(result.Status + "  /  " + result.Id, result.Details + (string.IsNullOrEmpty(result.NextStep) ? "" : "\nNext: " + result.NextStep), result.Status == FORGE_CHECK_STATUS.FAIL ? DiagnosticsEditorTheme.Error : result.Status == FORGE_CHECK_STATUS.WARNING ? DiagnosticsEditorTheme.Warning : result.Status == FORGE_CHECK_STATUS.PASS ? DiagnosticsEditorTheme.Green : DiagnosticsEditorTheme.Muted);
            }
            EditorGUILayout.EndScrollView();
        }
        /// <summary>Draws selectable registered values visible to the current audience.</summary>
        private void Inspect()
        {
            _theme.Heading("04", "Live inspection", "Read-only values from registered systems. Select a value to copy it.");
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            bool any = false;
            foreach (var value in ForgeDiagnostics.Values.Where(x => x.Audience == FORGE_AUDIENCE.PLAYER || _service.Preferences.LastTab == FORGE_AUDIENCE.DEVELOPER))
            {
                any = true;
                using (var section = new ContentSection(this, "Inspect." + value.Owner + "." + value.Id, value.Label, TabSummary(3)))
                {
                    if (!section.Expanded) continue;
                    GUILayout.Label(value.Owner, _theme.Small);
                    GUILayout.Label(value.Label, _inspectionTitleStyle);
                    GUILayout.Space(6);
                    string text = DiagnosticsCommands.ReadValue(value);
                    EditorGUILayout.SelectableLabel(text, _inspectionStyle, GUILayout.Height(InspectionHeight(text, _inspectionStyle, position.width - 80)));
                }
            }
            if (!any) _theme.Notice("No inspection values", "No systems have registered read-only values visible to this channel.", DiagnosticsEditorTheme.Green);
            EditorGUILayout.EndScrollView();
        }
        /// <summary>Measures wrapped inspection text with the minimum available width and height.</summary>
        private static float InspectionHeight(string text, GUIStyle style, float width) => Mathf.Max(40, style.CalcHeight(new GUIContent(text), Mathf.Max(100, width)));
        /// <summary>Shows game-owned session state and offers the applicable cheat and testing actions.</summary>
        private void Session()
        {
            _theme.Heading("05", "Gameplay session", "Session boundaries and permissions are owned by the game.");
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            var session = _service.Session;
            using (var details = new ContentSection(this, "Session", "Gameplay session information", TabSummary(4)))
            if (details.Expanded) _theme.Notice(session.Active ? "Active gameplay session" : "No active gameplay session", session.Active ? "Session: " + session.SessionId + "\nPolicy: " + session.Policy + "\nCheats: " + session.CheatsEnabled : "The game begins and ends its session. Scene loading and opening Diagnostics do not start one.", session.CheatsEnabled ? DiagnosticsEditorTheme.Warning : DiagnosticsEditorTheme.Green);
            if (GUILayout.Button("Enable cheats until this gameplay session ends", _theme.Button)) Try(session.EnableCheats);
            if (DiagnosticsSession.TestingAvailable && _service.Preferences.LastTab == FORGE_AUDIENCE.DEVELOPER)
            {
                GUILayout.Space(12);
                if (GUILayout.Button(session.TestingOverride ? "Testing override: ON" : "Testing override: OFF", session.TestingOverride ? _theme.SelectedButton : _theme.Button)) Try(() => session.SetTestingOverride(!session.TestingOverride));
                _theme.Notice("Restricted testing controls", "Editor/GGF_INTERNAL_TESTS only. Allows restricted test zones and never bypasses multiplayer host authority. Ending the session is the only way to clear its cheat flag.", DiagnosticsEditorTheme.Warning);
            }
            EditorGUILayout.EndScrollView();
        }
        /// <summary>Runs a requested session action and exposes any failure in the latest logs.</summary>
        private void Try(Action action) { try { action(); } catch (Exception error) { _service.Response(error.Message, null, FORGE_SEVERITY.ERROR); _section = 0; _before = long.MaxValue; _newer.Clear(); _scroll.y = float.MaxValue; } Repaint(); }
    }
}
