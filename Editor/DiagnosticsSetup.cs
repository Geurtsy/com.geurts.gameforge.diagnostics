// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using QFSW.QC;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Geurts.GameForge.Diagnostics.Editor
{
    /// <summary>Exposes the optional console&apos;s guarded, explicit Editor setup through the supported God setup boundary.</summary>
    [InitializeOnLoad]
    public static class DiagnosticsSetup
    {
        private static System.Collections.IEnumerator _checks;
        private static DiagnosticsService _checkOwner;
        /// <summary>Registers the Editor pump and closes Diagnostics work at reload, shutdown or play-mode transitions.</summary>
        static DiagnosticsSetup()
        {
            EditorApplication.update += Pump;
            AssemblyReloadEvents.beforeAssemblyReload += Close;
            EditorApplication.quitting += Close;
            EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode) Close(); };
        }
        /// <summary>Extends the installed QC instance during explicit Build Forge setup using serialized references, never vendor-source edits.</summary>
        /// <param name="console">Caller-supplied QuantumConsole input selecting the console for this operation.</param>
        /// <returns>True when the requested condition or operation succeeds; otherwise false according to the owning operation&apos;s status.</returns>
        public static bool Configure(QuantumConsole console)
        {
            var adapter = console.GetComponent<DiagnosticsConsolePanel>();
            var source = new SerializedObject(console);
            bool resized = false;
            foreach (var resize in console.GetComponentsInChildren<QFSW.QC.UI.ResizableUI>(true))
            {
                var resizeData = new SerializedObject(resize); var minimum = resizeData.FindProperty("_minSize");
                var size = minimum.vector2Value;
                if (size.y < 320) { minimum.vector2Value = new Vector2(size.x, 320); resizeData.ApplyModifiedProperties(); PrefabUtility.RecordPrefabInstancePropertyModifications(resize); resized = true; }
            }
            if (adapter && adapter.Configured && !source.FindProperty("_interceptDebugLogger").boolValue && !source.FindProperty("_collapseSuggestionOverloads").boolValue) return resized;
            if (!adapter) adapter = Undo.AddComponent<DiagnosticsConsolePanel>(console.gameObject);
            adapter.Configure(console, (RectTransform)source.FindProperty("_containerRect").objectReferenceValue,
                (ScrollRect)source.FindProperty("_scrollRect").objectReferenceValue,
                (TextMeshProUGUI)source.FindProperty("_consoleLogText").objectReferenceValue);
            // The coordinated Diagnostics renderer owns captured Unity output while running.
            source.FindProperty("_interceptDebugLogger").boolValue = false;
            source.FindProperty("_collapseSuggestionOverloads").boolValue = false;
            source.ApplyModifiedProperties();
            EditorUtility.SetDirty(adapter); PrefabUtility.RecordPrefabInstancePropertyModifications(adapter);
            return true;
        }
        /// <summary>Starts on-demand health work outside Play Mode without changing scenes.</summary>
        /// <param name="owner">Caller-supplied string input selecting the owner for this operation.</param>
        /// <param name="deep">Caller-supplied bool input selecting the deep for this operation.</param>
        public static void StartChecks(string owner = null, bool deep = false)
        {
            if (EditorApplication.isPlaying) { DiagnosticsRuntime.StartChecks(owner, deep); return; }
            CancelChecks();
            _checkOwner = DiagnosticsService.Current;
            _checks = _checkOwner?.RunChecks(owner, deep);
        }
        /// <summary>Ticks the active Diagnostics service in Edit Mode and advances explicitly requested health checks.</summary>
        private static void Pump()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (_checkOwner != DiagnosticsService.Current || (_checkOwner?.IsDisposed ?? false)) CancelChecks();
            DiagnosticsService.Current?.Tick();
            if (_checks != null && !_checks.MoveNext()) CancelChecks();
        }
        /// <summary>Disposes the current health check iterator and clears its owner.</summary>
        private static void CancelChecks() { (_checks as System.IDisposable)?.Dispose(); _checks = null; _checkOwner = null; }
        /// <summary>Cancels pending health checks and closes the Diagnostics application session.</summary>
        private static void Close() { CancelChecks(); DiagnosticsApplication.Close(); }
    }
}
