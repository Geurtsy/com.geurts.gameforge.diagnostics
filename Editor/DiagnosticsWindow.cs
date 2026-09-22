// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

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
        private GUIStyle _logStyle, _inspectionStyle, _inspectionTitleStyle;
        [MenuItem("Tools/Geurts Game Forge/Diagnostics", priority = 20)]
        private static void Open() { GetWindow<DiagnosticsWindow>("Forge Diagnostics").Show(); }
        protected override void OnEnable() { base.OnEnable(); UseScrollView = false; }
        protected override void OnDisable() { _preferences?.Dispose(); _preferences = null; _service = null; base.OnDisable(); }
        private void OnInspectorUpdate() { if (_service != null && (_service.Revision != _revision || _section == 3 || _service.Checking)) Repaint(); }
        /// <summary>Draws the shared service while keeping gameplay/session controls distinct from audience tabs.</summary>
        protected override void DrawEditors()
        {
            var current = DiagnosticsService.Current;
            if (_service != current) { _preferences?.Dispose(); _service = current; _preferences = current == null ? null : PropertyTree.Create(current.Preferences); _revision = -1; }
            if (_service == null)
            {
                EditorGUILayout.HelpBox("Diagnostics is not running. Enable com.geurts.gameforge.diagnostics in God's Brick Manager. This window never starts a separate service.", MessageType.Info); return;
            }
            _logStyle = _logStyle ?? new GUIStyle(EditorStyles.label) { richText = true, wordWrap = true, padding = new RectOffset(8, 8, 5, 5) };
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                int tab = GUILayout.Toolbar((int)_service.Preferences.LastTab, new[] { "Player", "Developer" }, EditorStyles.toolbarButton);
                if (tab != (int)_service.Preferences.LastTab) { _service.SelectTab((FORGE_AUDIENCE)tab); _before = long.MaxValue; _newer.Clear(); }
                if (GUILayout.Button(_service.DisplayPaused ? "Resume logs" : "Pause logs", EditorStyles.toolbarButton)) _service.PauseDisplay(!_service.DisplayPaused);
            }
            EditorGUILayout.LabelField((_service.DisplayPaused ? "Display paused; recording continues. " : "Live. ") + _service.History.Count + " original records retained this application session.");
            if (_service.StorageError != null) EditorGUILayout.HelpBox(_service.StorageError, MessageType.Error);
            if (_service.SettingsError != null) EditorGUILayout.HelpBox(_service.SettingsError, MessageType.Warning);
            if (_service.Session.TestingOverride) EditorGUILayout.HelpBox("TESTING OVERRIDE ACTIVE — host/server authority still applies.", MessageType.Warning);
            _section = GUILayout.Toolbar(_section, new[] { "Logs", "Preferences", "Health", "Inspect", "Gameplay session" });
            switch (_section)
            {
                case 0: Logs(); break;
                case 1:
                    EditorGUILayout.HelpBox("Player and Developer filters are independent. Topic colours are shared. History limits affect loaded records, never retention.", MessageType.Info);
                    if (_service.Preferences.LoadedHistoryLimit == -1) EditorGUILayout.HelpBox("Unlimited loaded history can use substantial memory and reduce performance.", MessageType.Warning);
                    _scroll = EditorGUILayout.BeginScrollView(_scroll); EditorGUI.BeginChangeCheck(); _preferences.Draw(false); if (EditorGUI.EndChangeCheck()) _service.Save(); EditorGUILayout.EndScrollView(); break;
                case 2: Health(); break;
                case 3: Inspect(); break;
                case 4: Session(); break;
            }
        }
        private void Logs()
        {
            if (_revision != _service.Revision) { _rows = _service.ReadPage(_before); _revision = _service.Revision; }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(_rows.Count == 0 || _rows[0].Record.Sequence <= 1))
                    if (GUILayout.Button("Older section")) { _newer.Push(_before); _before = _rows[0].Record.Sequence; _revision = -1; _scroll.y = 0; }
                using (new EditorGUI.DisabledScope(_newer.Count == 0))
                    if (GUILayout.Button("Newer section")) { _before = _newer.Pop(); _revision = -1; _scroll.y = 0; }
                if (GUILayout.Button("Latest")) { _before = long.MaxValue; _newer.Clear(); _revision = -1; _scroll.y = float.MaxValue; }
            }
            if (_rows.Count == 0) EditorGUILayout.HelpBox("No matching records. Choose topics or severity overrides in Preferences. Only explicitly Player-classified messages appear in Player.", MessageType.Info);
            // Virtualize drawing inside the loaded disk page; no GUI control is created for offscreen records.
            Rect viewport = GUILayoutUtility.GetRect(0, 10000, 0, 10000, GUILayout.ExpandHeight(true), GUILayout.ExpandWidth(true));
            float width = Mathf.Max(100, viewport.width - 20), total = 0;
            var text = new string[_rows.Count]; var heights = new float[_rows.Count];
            for (int i = 0; i < _rows.Count; i++) { text[i] = DiagnosticsConsolePanel.FormatRow(_rows[i], _service, _expanded.Contains(_rows[i].Record.Sequence)); heights[i] = Mathf.Max(28, _logStyle.CalcHeight(new GUIContent(text[i]), width)); total += heights[i]; }
            _scroll = GUI.BeginScrollView(viewport, _scroll, new Rect(0, 0, width, total));
            float top = 0;
            for (int i = 0; i < _rows.Count; i++)
            {
                if (top + heights[i] >= _scroll.y && top < _scroll.y + viewport.height)
                {
                    var rect = new Rect(0, top, width, heights[i]);
                    if (GUI.Button(rect, text[i], _logStyle)) { long id = _rows[i].Record.Sequence; if (!_expanded.Add(id)) _expanded.Remove(id); Repaint(); }
                }
                top += heights[i];
            }
            GUI.EndScrollView();
        }
        private void Health()
        {
            if (_service.Preferences.LastTab != FORGE_AUDIENCE.DEVELOPER) { EditorGUILayout.HelpBox("Switch to Developer to run and inspect system health checks.", MessageType.Info); return; }
            using (new EditorGUI.DisabledScope(_service.Checking))
            {
                if (GUILayout.Button("Run overall health checks")) DiagnosticsSetup.StartChecks();
                foreach (var owner in ForgeDiagnostics.Checks.Select(x => x.Owner).Distinct()) if (GUILayout.Button("Run " + owner)) DiagnosticsSetup.StartChecks(owner);
                if (GUILayout.Button("Run deep checks (gameplay-changing checks require enabled cheats)")) DiagnosticsSetup.StartChecks(null, true);
            }
            EditorGUILayout.LabelField(_service.Stage);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var result in _service.CheckResults) EditorGUILayout.HelpBox(result.Id + " — " + result.Status + "\n" + result.Details + (string.IsNullOrEmpty(result.NextStep) ? "" : "\nNext: " + result.NextStep), result.Status == FORGE_CHECK_STATUS.FAIL ? MessageType.Error : result.Status == FORGE_CHECK_STATUS.WARNING ? MessageType.Warning : MessageType.Info);
            EditorGUILayout.EndScrollView();
        }
        private void Inspect()
        {
            _inspectionStyle = _inspectionStyle ?? new GUIStyle(EditorStyles.textArea) { wordWrap = true };
            _inspectionTitleStyle = _inspectionTitleStyle ?? new GUIStyle(EditorStyles.boldLabel) { wordWrap = true };
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var value in ForgeDiagnostics.Values.Where(x => x.Audience == FORGE_AUDIENCE.PLAYER || _service.Preferences.LastTab == FORGE_AUDIENCE.DEVELOPER))
            {
                GUILayout.Label(value.Owner + " / " + value.Label, _inspectionTitleStyle);
                string text = DiagnosticsCommands.ReadValue(value);
                EditorGUILayout.SelectableLabel(text, _inspectionStyle, GUILayout.Height(InspectionHeight(text, _inspectionStyle, position.width - 24)));
            }
            EditorGUILayout.EndScrollView();
        }
        private static float InspectionHeight(string text, GUIStyle style, float width) => Mathf.Max(40, style.CalcHeight(new GUIContent(text), Mathf.Max(100, width)));
        private void Session()
        {
            var session = _service.Session;
            EditorGUILayout.HelpBox(session.Active ? "Session: " + session.SessionId + "\nPolicy: " + session.Policy + "\nCheats: " + session.CheatsEnabled : "No active gameplay session. Session boundaries belong to the game, not scene loading or opening Diagnostics.", MessageType.Info);
            if (GUILayout.Button("Enable cheats until this gameplay session ends")) Try(session.EnableCheats);
            if (DiagnosticsSession.TestingAvailable && _service.Preferences.LastTab == FORGE_AUDIENCE.DEVELOPER)
            {
                bool enabled = EditorGUILayout.Toggle("Testing override", session.TestingOverride);
                if (enabled != session.TestingOverride) Try(() => session.SetTestingOverride(enabled));
                EditorGUILayout.HelpBox("Editor/GGF_INTERNAL_TESTS only. Allows restricted test zones, never bypasses multiplayer host authority. Ending the session is the only way to clear its cheat flag.", MessageType.Warning);
            }
        }
        private void Try(Action action) { try { action(); } catch (Exception error) { _service.Response(error.Message, null, FORGE_SEVERITY.ERROR); _section = 0; _before = long.MaxValue; _newer.Clear(); _scroll.y = float.MaxValue; } Repaint(); }
    }
}
