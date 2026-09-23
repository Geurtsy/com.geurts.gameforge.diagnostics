// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God.Editor;
using UnityEditor;

namespace Geurts.GameForge.Diagnostics.Editor
{
    // These wrappers deliberately preserve inspection of existing legacy serialized assets/components.
#pragma warning disable CS0618
    [CustomEditor(typeof(GeurtsDiagnosticsSettings)), CanEditMultipleObjects]
    internal sealed class DiagnosticsSettingsEditor : ForgeThemedEditor { }

    [CustomEditor(typeof(DiagnosticsConsolePanel)), CanEditMultipleObjects]
    internal sealed class DiagnosticsConsolePanelEditor : ForgeThemedEditor { }

    [CustomEditor(typeof(GeurtsDiagnosticsManager)), CanEditMultipleObjects]
    internal sealed class DiagnosticsManagerEditor : ForgeThemedEditor { }
#pragma warning restore CS0618
}
