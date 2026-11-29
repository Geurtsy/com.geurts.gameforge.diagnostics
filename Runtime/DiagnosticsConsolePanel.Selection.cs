// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Geurts.GameForge.Diagnostics
{
    public sealed partial class DiagnosticsConsolePanel
    {
        private RectTransform _selectionRoot;
        private TMP_InputField _selectionInput;
        private DiagnosticsConsoleText.SelectionScope _selectionScope;
        private bool _selectingText, _scrollWasEnabled, _scrollbarWasActive;
        private Vector2 _historyScrollPosition;
        private string _selectionNotice;
        private Vector2 _selectionViewportSize, _selectionContainerSize;
        internal const int MaximumSelectionLines = 12000;

        /// <summary>Switches between virtualized log rows and the selectable text view for the current page.</summary>
        private void ToggleTextSelection()
        {
            if (_selectingText) { EndTextSelection(true); return; }
            _selectionNotice = null;
            if (_view != "Logs") Show("Logs");
            var rows = _service.ReadPage(_before);
            _first = rows.Count == 0 ? 0 : rows[0].Record.Sequence;
            _selectionScope = new DiagnosticsConsoleText.SelectionScope(_service.Preferences);
            _historyScrollPosition = _content.anchoredPosition;
            _scrollWasEnabled = _scroll.enabled;
            _scrollbarWasActive = _scroll.verticalScrollbar && _scroll.verticalScrollbar.gameObject.activeSelf;
            _scroll.StopMovement(); _scroll.enabled = false;
            if (_scroll.verticalScrollbar) _scroll.verticalScrollbar.gameObject.SetActive(false);
            _content.gameObject.SetActive(false);
            if (!_selectionRoot) BuildSelectionInput();
            _selectionRoot.gameObject.SetActive(true);
            _selectionInput.SetTextWithoutNotify(DiagnosticsConsoleText.Build(rows, _expanded));
            _selectingText = true;
            _selectionViewportSize = _selectionContainerSize = -Vector2.one;
            if (!ValidateSelectionSize()) { UpdateToolbarState(); return; }
            _selectionInput.Select(); _selectionInput.ActivateInputField();
            _selectionInput.stringPosition = 0;
            _selectionInput.ForceLabelUpdate();
            UpdateToolbarState();
        }

        /// <summary>Creates the read-only text field and its selection controls for the current history page.</summary>
        private void BuildSelectionInput()
        {
            _selectionRoot = Rect("Diagnostics selectable output", _scroll.viewport);
            // TMP initializes the selection mesh and clipping references in OnEnable.
            _selectionRoot.gameObject.SetActive(false);
            _selectionRoot.anchorMin = Vector2.zero; _selectionRoot.anchorMax = Vector2.one;
            _selectionRoot.offsetMin = Vector2.zero; _selectionRoot.offsetMax = Vector2.zero;
            Background(_selectionRoot, _panel);
            var viewport = Rect("Selection viewport", _selectionRoot);
            viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(8, 4); viewport.offsetMax = new Vector2(-24, -4);
            viewport.gameObject.AddComponent<RectMask2D>();
            var text = Label(viewport, ""); text.name = ObjectName("Selectable log text"); text.fontSize = 18; text.richText = false;
            text.alignment = TextAlignmentOptions.TopLeft; text.overflowMode = TextOverflowModes.Overflow;
            var textRect = (RectTransform)text.transform; textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            _selectionInput = _selectionRoot.gameObject.AddComponent<TMP_InputField>();
            _selectionInput.textViewport = viewport; _selectionInput.textComponent = text;
            _selectionInput.readOnly = true; _selectionInput.richText = false;
            _selectionInput.lineType = TMP_InputField.LineType.MultiLineNewline;
            _selectionInput.characterLimit = 0; _selectionInput.lineLimit = 0;
            _selectionInput.onFocusSelectAll = false; _selectionInput.resetOnDeActivation = false;
            _selectionInput.selectionColor = new Color(_accent.r, _accent.g, _accent.b, .35f);
            _selectionInput.customCaretColor = true; _selectionInput.caretColor = _accent;
            _selectionInput.scrollSensitivity = 8;
            _selectionRoot.gameObject.AddComponent<DiagnosticsSelectionFocus>().Configure(_console);

            var bar = Rect("Selection scrollbar", _selectionRoot);
            bar.anchorMin = new Vector2(1, 0); bar.anchorMax = Vector2.one;
            bar.offsetMin = new Vector2(-18, 2); bar.offsetMax = new Vector2(-2, -2);
            Background(bar, _surface);
            var handle = Rect("Handle", bar); handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.one; handle.offsetMin = handle.offsetMax = Vector2.zero;
            var graphic = Background(handle, _muted);
            var scrollbar = bar.gameObject.AddComponent<Scrollbar>(); scrollbar.handleRect = handle;
            scrollbar.targetGraphic = graphic; scrollbar.direction = Scrollbar.Direction.TopToBottom;
            // Pointer scrolling must preserve TMP keyboard focus and the user's selected range.
            scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
            _selectionInput.verticalScrollbar = scrollbar;
        }

        /// <summary>Releases text selection and optionally returns input to the command entry.</summary>
        /// <param name="focusCommand">Whether to restore command-field focus.</param>
        private void EndTextSelection(bool focusCommand)
        {
            if (!_selectingText) return;
            _selectingText = false; _selectionScope = null;
            if (_selectionRoot)
            {
                if (EventSystem.current && EventSystem.current.currentSelectedGameObject == _selectionRoot.gameObject)
                    EventSystem.current.SetSelectedGameObject(null);
                _selectionRoot.gameObject.SetActive(false);
                _selectionInput.SetTextWithoutNotify("");
            }
            if (_content) { _content.gameObject.SetActive(true); _content.anchoredPosition = _historyScrollPosition; }
            _scroll.enabled = _scrollWasEnabled;
            if (_scroll.verticalScrollbar) _scroll.verticalScrollbar.gameObject.SetActive(_scrollbarWasActive);
            _dirty = true;
            if (focusCommand && _console.IsActive) _console.FocusConsoleInput();
        }

        /// <summary>Closes text selection when Quantum Console deactivates.</summary>
        private void ConsoleDeactivated() { EndTextSelection(false); }

        /// <summary>Checks whether the currently loaded page can be copied within the selection limits.</summary>
        /// <returns>Whether text selection can proceed.</returns>
        private bool ValidateSelectionSize()
        {
            if (!_selectingText) return false;
            // QC's native layout group drives viewport dimensions during the canvas layout pass.
            // Resolve a resized container now so TMP never renders a stale-capacity highlight
            // or resizes its scrollbar from inside the later graphic rebuild loop.
            Vector2 containerSize = _container.rect.size;
            if (!containerSize.Equals(_selectionContainerSize))
            {
                _selectionContainerSize = containerSize;
                LayoutRebuilder.ForceRebuildLayoutImmediate(_container);
            }
            Vector2 viewportSize = _selectionInput.textViewport.rect.size;
            if (viewportSize.Equals(_selectionViewportSize)) return true;
            _selectionViewportSize = viewportSize;
            _selectionInput.ForceLabelUpdate();
            _selectionInput.textComponent.ForceMeshUpdate();
            // TMP selection uses four vertices per visual line in one 16-bit highlight mesh.
            // Reject oversized snapshots instead of losing output or overflowing that mesh.
            if (_selectionInput.textComponent.textInfo.lineCount <= MaximumSelectionLines) return true;
            EndTextSelection(false);
            _selectionNotice = "Too much text for one selection. In History, lower the loaded log limit, or collapse expanded records and try again.";
            return false;
        }
    }
}
