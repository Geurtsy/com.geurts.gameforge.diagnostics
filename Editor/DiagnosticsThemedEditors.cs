// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God.Editor;
using System.Collections.Generic;
using UnityEditor;

namespace Geurts.GameForge.Diagnostics.Editor
{
    // These wrappers deliberately preserve inspection of existing legacy serialized assets/components.
#pragma warning disable CS0618
    /// <summary>Exposes legacy Diagnostics settings and their migration status through the Forge inspector.</summary>
    [CustomEditor(typeof(GeurtsDiagnosticsSettings)), CanEditMultipleObjects]
    internal sealed class DiagnosticsSettingsEditor : ForgeThemedEditor
    {
        /// <summary>Reports migration status for each selected legacy settings asset.</summary>
        /// <returns>One result per selected settings asset.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return DiagnosticsAuthoringRules.Legacy((GeurtsDiagnosticsSettings)item); }
    }

    /// <summary>Shows validation for selected Diagnostics console panels through the shared Forge inspector.</summary>
    [CustomEditor(typeof(DiagnosticsConsolePanel)), CanEditMultipleObjects]
    internal sealed class DiagnosticsConsolePanelEditor : ForgeThemedEditor
    {
        /// <summary>Checks the configured references on each selected Diagnostics console panel.</summary>
        /// <returns>One result per selected panel.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return DiagnosticsAuthoringRules.Console((DiagnosticsConsolePanel)item); }
    }

    /// <summary>Surfaces migration guidance for legacy Diagnostics managers through the Forge inspector.</summary>
    [CustomEditor(typeof(GeurtsDiagnosticsManager)), CanEditMultipleObjects]
    internal sealed class DiagnosticsManagerEditor : ForgeThemedEditor
    {
        /// <summary>Reports migration status for each selected legacy Diagnostics manager.</summary>
        /// <returns>One result per selected manager.</returns>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return DiagnosticsAuthoringRules.Legacy((GeurtsDiagnosticsManager)item); }
    }
#pragma warning restore CS0618
}
