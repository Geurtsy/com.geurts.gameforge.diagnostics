// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God.Editor;
using System.Collections.Generic;
using UnityEditor;

namespace Geurts.GameForge.Diagnostics.Editor
{
    // These wrappers deliberately preserve inspection of existing legacy serialized assets/components.
#pragma warning disable CS0618
    [CustomEditor(typeof(GeurtsDiagnosticsSettings)), CanEditMultipleObjects]
    internal sealed class DiagnosticsSettingsEditor : ForgeThemedEditor
    { protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return DiagnosticsAuthoringRules.Legacy((GeurtsDiagnosticsSettings)item); } }

    [CustomEditor(typeof(DiagnosticsConsolePanel)), CanEditMultipleObjects]
    internal sealed class DiagnosticsConsolePanelEditor : ForgeThemedEditor
    { protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return DiagnosticsAuthoringRules.Console((DiagnosticsConsolePanel)item); } }

    [CustomEditor(typeof(GeurtsDiagnosticsManager)), CanEditMultipleObjects]
    internal sealed class DiagnosticsManagerEditor : ForgeThemedEditor
    { protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring() { foreach (var item in targets) yield return DiagnosticsAuthoringRules.Legacy((GeurtsDiagnosticsManager)item); } }
#pragma warning restore CS0618
}
