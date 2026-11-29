// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using QFSW.QC;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Temporarily gives text selection ownership of editing shortcuts without changing the licensed console or its assets.</summary>
    public sealed class DiagnosticsSelectionFocus : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        private QuantumConsole _console;
        private QuantumKeyConfig _original, _owned;
        /// <summary>Connects this owned input to the existing console's public key configuration.</summary>
        /// <param name="console">Caller-supplied QuantumConsole input selecting the console for this operation.</param>
        public void Configure(QuantumConsole console) { _console = console; }
        /// <summary>Suppresses command editing and action cancellation while the output owns focus; visibility shortcuts remain intact.</summary>
        /// <param name="eventData">Caller-supplied BaseEventData input selecting the event data for this operation.</param>
        public void OnSelect(BaseEventData eventData)
        {
            if (!_console || _owned || !_console.KeyConfig) return;
            _original = _console.KeyConfig;
            _owned = Instantiate(_original); _owned.name = "DATA_Diagnostics_TextSelectionKeys"; _owned.hideFlags = HideFlags.HideAndDontSave;
            _owned.SubmitCommandKey = _owned.NextCommandKey = _owned.PreviousCommandKey = KeyCode.None;
            _owned.SelectNextSuggestionKey = _owned.SelectPreviousSuggestionKey = _owned.DeleteWordBeforeCursorKey = KeyCode.None;
            _owned.CancelActionsKey = KeyCode.None;
            _owned.DragConsoleKey = KeyCode.None;
            _console.KeyConfig = _owned;
        }
        /// <summary>Restores the exact prior key configuration without replacing a configuration supplied meanwhile by another owner.</summary>
        /// <param name="eventData">Caller-supplied BaseEventData input selecting the event data for this operation.</param>
        public void OnDeselect(BaseEventData eventData) { Release(); }
        /// <summary>Releases the temporary console key configuration when the selection component is disabled.</summary>
        private void OnDisable() { Release(); }
        /// <summary>Releases the temporary console key configuration when the selection component is destroyed.</summary>
        private void OnDestroy() { Release(); }
        /// <summary>Restores the original console key configuration if still owned and destroys the temporary copy.</summary>
        private void Release()
        {
            if (!_owned) return;
            if (_console && _console.KeyConfig == _owned) _console.KeyConfig = _original;
            Destroy(_owned); _owned = null; _original = null;
        }
    }
}
