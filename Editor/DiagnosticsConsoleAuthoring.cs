// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections.Generic;
using Geurts.GameForge.God.Editor;
using QFSW.QC;
using UnityEditor;
using UnityEngine;
namespace Geurts.GameForge.Diagnostics.Editor
{
    /// <summary>Inspects the authored console and applies only explicitly reviewed Diagnostics presentation configuration.</summary>
    public static class DiagnosticsConsoleAuthoring
    {
        /// <summary>Returns a read-only explanation of the selected vendor console configuration.</summary>
        /// <param name="console">Caller-supplied QuantumConsole input selecting the console for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static string Configuration(QuantumConsole console)
        {
            if (!console) return "Assign the licensed Quantum Console instance from the retained bootstrap.";
            var data = new SerializedObject(console);
            if (data.FindProperty("_singletonMode").boolValue) return "Disable Quantum Console Singleton Mode through Diagnostics console setup; the ordinary retained bootstrap owns its lifetime.";
            if (data.FindProperty("_interceptDebugLogger").boolValue) return "Disable the vendor debug-log interceptor through Diagnostics console setup to preserve Forge's single capture route.";
            if (data.FindProperty("_supportedState").intValue != (int)SupportedState.Always) return "Use supported state Always so the authored developer console remains available in release players.";
            if (!console.KeyConfig || console.KeyConfig.ToggleConsoleVisibilityKey.Key != KeyCode.BackQuote) return "Assign the configured backquote/tilde key binding through Diagnostics console setup.";
            return null;
        }
    }
    /// <summary>Validates scene ownership and authored input references for selected console bridges.</summary>
    [CustomEditor(typeof(DiagnosticsConsoleBridge)), CanEditMultipleObjects]
    internal sealed class DiagnosticsConsoleBridgeEditor : ForgeThemedEditor
    {
        /// <summary>Checks each selected bridge for a usable console, matching ownership scene, and assigned input references.</summary>
        /// <returns>One authoring result per selected bridge.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            foreach (DiagnosticsConsoleBridge bridge in targets)
            {
                var findings = new List<ForgeAuthoringFinding>();
                string error = DiagnosticsConsoleAuthoring.Configuration(bridge.Console);
                if (error != null) findings.Add(new ForgeAuthoringFinding("Console", "Console", error));
                if (bridge.Console && bridge.Console.gameObject.scene != bridge.gameObject.scene) findings.Add(new ForgeAuthoringFinding("Console", "Console", "Keep the bridge and console in the same SCN_BigBang ownership scene."));
                foreach (var asset in bridge.GameplayInput) if (!asset) findings.Add(new ForgeAuthoringFinding("Gameplay input", "Additional maps", "Remove or assign the empty gameplay input reference.", FORGE_AUTHORING_SEVERITY.WARNING));
                yield return ForgeAuthoringObjectResult.Checked(bridge, findings.ToArray());
            }
        }
    }
}
