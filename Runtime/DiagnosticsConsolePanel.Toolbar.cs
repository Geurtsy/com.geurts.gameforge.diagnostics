// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Geurts.GameForge.Diagnostics
{
    public sealed partial class DiagnosticsConsolePanel
    {
        // Runtime colours stay independent of God's Editor-only theme assembly.
        private static readonly Color _accent = new Color32(110, 242, 157, 255);
        private static readonly Color _surface = new Color32(10, 16, 18, 255);
        private static readonly Color _panel = new Color32(18, 28, 30, 255);
        private static readonly Color _raised = new Color32(23, 36, 37, 255);
        private static readonly Color _text = new Color32(222, 236, 231, 255);
        private static readonly Color _muted = new Color32(143, 168, 161, 255);
        private static readonly string[] _channelControls = { "Player", "Developer" };
        private static readonly string[] _viewControls = { "Logs", "Topics", "Health", "Inspect", "Overlay", "History", "Session" };
        private static readonly string[] _logControls = { "Pause/resume", "Older", "Newer", "Latest", "Select text", "Help" };
        private readonly Dictionary<string, GameObject> _selectionMarks = new Dictionary<string, GameObject>();
        private RectTransform _channelGroup, _windowGroup, _viewGroup, _logGroup;
        private TextMeshProUGUI _channelHint, _viewHint;
        private DiagnosticsConsoleFullscreen _fullscreen;
        private float _toolbarWidth = -1, _toolbarHeight;
        private readonly Vector3[] _toolbarCorners = new Vector3[4];
        private Image _containerBackground;
        private Color _containerBackgroundColour;

        /// <summary>Creates the owned console toolbar, its action groups and native fullscreen support.</summary>
        private void BuildToolbar()
        {
            _fullscreen = new DiagnosticsConsoleFullscreen(_container);
            _containerBackground = _scroll.GetComponent<Image>();
            if (_containerBackground) { _containerBackgroundColour = _containerBackground.color; _containerBackground.color = _surface; }
            _console.OnActivate += ConsoleActivated;
            _header = Rect("Diagnostics controls", _scroll.transform);
            _header.anchorMin = new Vector2(0, 1); _header.anchorMax = Vector2.one; _header.pivot = new Vector2(.5f, 1);
            _header.offsetMin = new Vector2(12, -180); _header.offsetMax = new Vector2(-40, -12);
            _header.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Background(_header, _surface).raycastTarget = false;
            var accent = Rect("Green accent", _header); accent.anchorMin = new Vector2(0, 1); accent.anchorMax = Vector2.one;
            accent.offsetMin = new Vector2(0, -2); accent.offsetMax = Vector2.zero; Background(accent, _accent).raycastTarget = false;

            _channelGroup = ToolbarGroup("Channel");
            ToolbarButton(_channelGroup, "Player", "Player", () => Switch(FORGE_AUDIENCE.PLAYER));
            ToolbarButton(_channelGroup, "Developer", "Developer", () => Switch(FORGE_AUDIENCE.DEVELOPER));
            _windowGroup = Rect("Window controls", _header);
            ToolbarButton(_windowGroup, "Fullscreen", "Fullscreen", () => { _fullscreen.Toggle(); _dirty = true; UpdateToolbarState(); });
            _channelHint = Label(_header, ""); _channelHint.name = ObjectName("Channel explanation"); _channelHint.fontSize = 13; _channelHint.color = _muted;

            _viewGroup = ToolbarGroup("Views");
            foreach (string id in _viewControls)
            {
                string view = id;
                ToolbarButton(_viewGroup, id, id == "Topics" ? "Filters" : id == "Overlay" ? "Metrics" : id, () => Show(view));
            }
            _logGroup = ToolbarGroup("Log actions");
            ToolbarButton(_logGroup, "Pause/resume", "Pause logs", () => _service.PauseDisplay(!_service.DisplayPaused));
            ToolbarButton(_logGroup, "Older", "Older", Older);
            ToolbarButton(_logGroup, "Newer", "Newer", Newer);
            ToolbarButton(_logGroup, "Latest", "Latest", () => { Show("Logs"); Latest(); });
            ToolbarButton(_logGroup, "Select text", "Select text", ToggleTextSelection);
            ToolbarButton(_logGroup, "Help", "Help", () => _console.InvokeCommand("GeurtsGameForge.Diagnostics.Help"));
            _viewHint = Label(_header, ""); _viewHint.name = ObjectName("View explanation"); _viewHint.fontSize = 13; _viewHint.color = _text;
            _status = Label(_header, ""); _status.name = ObjectName("Capture status"); _status.fontSize = 12; _status.color = _muted;
            RefreshToolbarLayout(true);
        }

        /// <summary>Creates a toolbar group with its heading and background.</summary>
        /// <param name="name">The description of the group and its controls.</param>
        /// <returns>The new group transform.</returns>
        private RectTransform ToolbarGroup(string name)
        {
            var group = Rect(name, _header); Background(group, _panel).raycastTarget = false;
            var heading = Label(group, name == "Log actions" ? "LOGS" : name.ToUpperInvariant());
            heading.name = ObjectName(name + " heading"); heading.fontSize = 12; heading.color = _muted; heading.fontStyle = FontStyles.Bold;
            Place((RectTransform)heading.transform, 6, 0, 64, 30);
            return group;
        }

        /// <summary>Adds a toolbar action and its active selection marker.</summary>
        /// <param name="group">The parent toolbar group.</param>
        /// <param name="id">The stable control lookup key.</param>
        /// <param name="label">The label shown to the user.</param>
        /// <param name="action">The action invoked when selected.</param>
        private void ToolbarButton(RectTransform group, string id, string label, Action action)
        {
            var button = AddButton(group, id, action); button.GetComponentInChildren<TextMeshProUGUI>().text = label;
            var mark = Rect("Selected", button.transform); mark.anchorMin = Vector2.zero; mark.anchorMax = new Vector2(1, 0);
            mark.offsetMin = new Vector2(1, 0); mark.offsetMax = new Vector2(-1, 3);
            Background(mark, _accent).raycastTarget = false; mark.gameObject.SetActive(false); _selectionMarks[id] = mark.gameObject;
        }

        /// <summary>Builds native button colors for the selected or ordinary toolbar state.</summary>
        /// <param name="selected">Whether the toolbar action is active.</param>
        /// <returns>The color settings for the button.</returns>
        private static ColorBlock ButtonColours(bool selected)
        {
            var colours = ColorBlock.defaultColorBlock;
            colours.normalColor = selected ? new Color32(34, 66, 48, 255) : _raised;
            colours.highlightedColor = new Color32(46, 77, 60, 255);
            colours.pressedColor = new Color32(53, 100, 68, 255);
            colours.selectedColor = new Color32(43, 82, 60, 255);
            colours.disabledColor = new Color32(17, 24, 26, 255);
            colours.fadeDuration = .08f;
            return colours;
        }

        /// <summary>Updates toolbar selection, enabled actions and capture status from the current view.</summary>
        private void UpdateToolbarState()
        {
            if (!_header || _service == null) return;
            var preferences = _service.Preferences;
            foreach (var control in _controls)
            {
                bool selected = control.Key == _view || (_view == "Colour" && control.Key == "Topics") ||
                    string.Equals(control.Key, preferences.LastTab.ToString(), StringComparison.OrdinalIgnoreCase) ||
                    (control.Key == "Fullscreen" && _fullscreen.IsFullscreen) || (control.Key == "Select text" && _selectingText);
                control.Value.colors = ButtonColours(selected);
                var label = control.Value.GetComponentInChildren<TextMeshProUGUI>(); label.color = selected ? _accent : _text;
                label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
                _selectionMarks[control.Key].SetActive(selected);
            }
            _controls["Fullscreen"].GetComponentInChildren<TextMeshProUGUI>().text = _fullscreen.IsFullscreen ? "Restore" : "Fullscreen";
            _controls["Pause/resume"].GetComponentInChildren<TextMeshProUGUI>().text = _service.DisplayPaused ? "Resume logs" : "Pause logs";
            _controls["Select text"].GetComponentInChildren<TextMeshProUGUI>().text = _selectingText ? "Exit selection" : "Select text";
            _controls["Older"].interactable = _view == "Logs" && _first > 1;
            _controls["Newer"].interactable = _view == "Logs" && _newer.Count > 0;
            _channelHint.text = preferences.LastTab == FORGE_AUDIENCE.PLAYER
                ? "Player channel: player messages and commands."
                : "Developer channel: all messages and developer commands.";
            _viewHint.text = _selectingText ? "Select text: drag to highlight; Ctrl+A/C to select all/copy. Paste with Ctrl+V in the command input." : _selectionNotice ?? ViewDescription(_view);
            _status.text = (_service.DisplayPaused ? "Logs paused; still recording" : "Live capture") + " · " + _service.History.Count + " retained" +
                (_selectingText ? " · Selection snapshot; output is read-only" : _view != "Logs" ? " · Paging is available in Logs" : _first == 0 ? " · No matching log pages" : _newer.Count == 0 ? " · Latest page" : " · Older page") +
                (preferences.LoadedHistoryLimit < 0 ? " · UNLIMITED: memory warning" : "") + (_service.StorageError == null ? "" : " · STORAGE FAILED");
            _status.color = _service.StorageError != null ? new Color32(255, 107, 107, 255) :
                _service.DisplayPaused || preferences.LoadedHistoryLimit < 0 ? new Color32(255, 230, 109, 255) : _muted;
            RefreshToolbarLayout(true);
        }

        /// <summary>Describes the selected console view for the toolbar help line.</summary>
        /// <param name="view">The active internal view name.</param>
        /// <returns>A short explanation of that view.</returns>
        private static string ViewDescription(string view)
        {
            switch (view)
            {
                case "Topics": return "Filters: choose topics and severity for this channel.";
                case "Colour": return "Filter colours: shared by Player and Developer.";
                case "Health": return "Health: run system checks and review their results.";
                case "Inspect": return "Inspect: read live values registered by the game.";
                case "Overlay": return "Metrics: choose the performance statistics shown on screen.";
                case "History": return "History: set the loaded log limit and repeat grouping.";
                case "Session": return "Session: gameplay status, cheat controls and simulation pause.";
                default: return "Logs: captured messages. Select a record for details.";
            }
        }

        /// <summary>Fits toolbar groups and log viewport insets to the current console width.</summary>
        /// <param name="force">Whether to lay out controls even when their width is unchanged.</param>
        private void RefreshToolbarLayout(bool force = false)
        {
            if (!_header) return;
            float width = Mathf.Max(120, _header.rect.width);
            if (!force && Mathf.Abs(_toolbarWidth - width) < .5f) return;
            _toolbarWidth = width;
            float top = 6;
            if (width >= 400)
            {
                ArrangeGroup(_channelGroup, _channelControls, 2, width - 116, top);
                Place(_windowGroup, width - 108, top, 108, 30);
                top += 38;
            }
            else
            {
                top = ArrangeGroup(_channelGroup, _channelControls, 2, width, top);
                Place(_windowGroup, width - 108, top, 108, 30); top += 34;
            }
            Place((RectTransform)_controls["Fullscreen"].transform, 0, 0, 108, 30);
            float channelHeight = Mathf.Max(20, _channelHint.GetPreferredValues(_channelHint.text, width - 12, 1000).y + 4);
            Place((RectTransform)_channelHint.transform, 0, top, width, channelHeight); top += channelHeight + 2;
            top = ArrangeGroup(_viewGroup, _viewControls, width >= 760 ? 7 : width >= 360 ? 4 : 3, width, top);
            top = ArrangeGroup(_logGroup, _logControls, width >= 760 ? 6 : 3, width, top);
            float hintHeight = Mathf.Max(20, _viewHint.GetPreferredValues(_viewHint.text, width - 12, 1000).y + 4);
            Place((RectTransform)_viewHint.transform, 0, top, width, hintHeight); top += hintHeight;
            float statusHeight = Mathf.Max(18, _status.GetPreferredValues(_status.text, width - 12, 1000).y + 4);
            Place((RectTransform)_status.transform, 0, top, width, statusHeight); top += statusHeight + 4;
            _header.offsetMin = new Vector2(12, -12 - top);
            _viewportFrame.offsetMax = new Vector2(_oldOffsetMax.x, Mathf.Min(_oldOffsetMax.y, -20 - top));
            _toolbarHeight = top;
        }

        /// <summary>Places a toolbar group and its controls in evenly spaced rows.</summary>
        /// <param name="group">The group to lay out.</param>
        /// <param name="ids">The control keys in display order.</param>
        /// <param name="columns">The number of button columns.</param>
        /// <param name="width">The available group width.</param>
        /// <param name="top">The group's vertical offset.</param>
        /// <returns>The next available vertical offset.</returns>
        private float ArrangeGroup(RectTransform group, string[] ids, int columns, float width, float top)
        {
            const float caption = 70, gap = 4, rowHeight = 30;
            int rows = (ids.Length + columns - 1) / columns;
            Place(group, 0, top, width, rows * (rowHeight + gap));
            float buttonWidth = Mathf.Max(1, (width - caption - gap * (columns + 1)) / columns);
            for (int i = 0; i < ids.Length; i++) Place((RectTransform)_controls[ids[i]].transform,
                caption + gap + (i % columns) * (buttonWidth + gap), (i / columns) * (rowHeight + gap), buttonWidth, rowHeight);
            return top + rows * (rowHeight + gap) + 4;
        }

        /// <summary>Positions a toolbar transform from its top left corner.</summary>
        /// <param name="rect">The transform to position.</param>
        /// <param name="left">The horizontal offset.</param>
        /// <param name="top">The vertical offset.</param>
        /// <param name="width">The assigned width.</param>
        /// <param name="height">The assigned height.</param>
        private static void Place(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(left, -top); rect.sizeDelta = new Vector2(width, height);
        }

        /// <summary>Restores the console surface styling and requests a refresh when the console opens.</summary>
        private void ConsoleActivated()
        {
            if (_containerBackground) _containerBackground.color = _surface;
            _dirty = true;
        }

        /// <summary>Keeps fullscreen, metrics stacking and toolbar bounds in sync with native presentation changes.</summary>
        private void LateUpdate()
        {
            _fullscreen?.Refresh();
            // A manually enlarged metrics overlay must not cover Fullscreen/Restore or channel controls.
            // Keep its saved layout intact; it regains the foreground when the console closes or restores.
            if (_overlay && _overlay.parent is Transform overlayParent)
            {
                int targetIndex = _fullscreen.IsFullscreen && _console.IsActive ? 0 : overlayParent.childCount - 1;
                if (_overlay.GetSiblingIndex() != targetIndex) _overlay.SetSiblingIndex(targetIndex);
            }
            if (_service == null || !_console.IsActive) return;
            RefreshToolbarLayout();
            EnsureHistoryRoom();
            if (_selectingText && !ValidateSelectionSize()) UpdateToolbarState();
        }

        /// <summary>Keeps the history viewport usable around native console controls and zoom.</summary>
        private void EnsureHistoryRoom()
        {
            if (_fullscreen.IsFullscreen || !(_container.parent is RectTransform parent)) return;
            // Old configured scenes allow a 320-unit window. Keep the grouped controls and input
            // usable there, including after QC zoom, without altering the licensed resize component.
            float availableWidth = Mathf.Max(1, parent.rect.width - 16) / Mathf.Max(.0001f, Mathf.Abs(_container.localScale.x));
            float widthGrowth = Mathf.Min(480, availableWidth) - _container.rect.width;
            if (widthGrowth > .5f)
            {
                _container.offsetMax += new Vector2(widthGrowth, 0);
                _container.GetWorldCorners(_toolbarCorners);
                float right = parent.InverseTransformPoint(_toolbarCorners[2]).x;
                if (right > parent.rect.xMax - 8) _container.anchoredPosition -= new Vector2(right - parent.rect.xMax + 8, 0);
                RefreshToolbarLayout(true);
            }
            float scale = Mathf.Max(.0001f, Mathf.Abs(_container.localScale.y));
            float available = Mathf.Max(1, parent.rect.height - 60) / scale;
            float inputHeight = Mathf.Max(40, _container.rect.height - ((RectTransform)_scroll.transform).rect.height);
            float required = Mathf.Min(available, _toolbarHeight + 32 + inputHeight + 64);
            float growth = required - _container.rect.height;
            if (growth <= .5f) return;
            _container.offsetMax += new Vector2(0, growth);
            _container.GetWorldCorners(_toolbarCorners);
            float top = parent.InverseTransformPoint(_toolbarCorners[1]).y;
            float limit = parent.rect.yMax - 52;
            if (top > limit) _container.anchoredPosition -= new Vector2(0, top - limit);
        }

        /// <summary>Disposes fullscreen ownership, restores the background and detaches toolbar events.</summary>
        private void ReleaseToolbar()
        {
            _fullscreen?.Dispose(); _fullscreen = null;
            _console.OnActivate -= ConsoleActivated;
            if (_containerBackground) _containerBackground.color = _containerBackgroundColour;
            _selectionMarks.Clear(); _toolbarWidth = -1;
        }
    }
}
