// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections.Generic;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Diagnostics.Editor
{
    /// <summary>Diagnostics-owned source inspection and the existing explicit console setup action.</summary>
    public sealed class DiagnosticsAutomationProvider : ForgeAutomationProvider
    {
        public override string OwnerPackageId => DiagnosticsBrick.PackageId;
        /// <summary>Reads console source references; capture, performance and deep health execution remain separate.</summary>
        /// <param name="targets">Caller-supplied IEnumerable&lt;Object&gt; input selecting the targets for this operation.</param>
        /// <returns>The IEnumerable&lt;ForgeAuthoringObjectResult&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public override IEnumerable<ForgeAuthoringObjectResult> Inspect(IEnumerable<Object> targets)
        {
            foreach (var value in ForgeAutomationUtility.Targets<DiagnosticsConsolePanel>(targets)) yield return Owned(DiagnosticsAuthoringRules.Console(value));
#pragma warning disable CS0618
            foreach (var value in ForgeAutomationUtility.Targets<GeurtsDiagnosticsSettings>(targets)) yield return Owned(DiagnosticsAuthoringRules.Legacy(value));
            foreach (var value in ForgeAutomationUtility.Targets<GeurtsDiagnosticsManager>(targets)) yield return Owned(DiagnosticsAuthoringRules.Legacy(value));
#pragma warning restore CS0618
            if (targets == null) yield return Owned(DiagnosticsAuthoringRules.Preferences((BrickHost.Current?.Find(OwnerPackageId)?.Brick as IBrickSettingsEditor)?.Settings as DiagnosticsPreferences));
        }
        /// <summary>Exposes the reviewed console installation operation with its read-only inspection and confirmed execution.</summary>
        /// <returns>The single operation owned by Diagnostics.</returns>
        protected override IEnumerable<ForgeOperation> Actions()
        {
            yield return new ForgeOperation("install_console", "Review and configure the saved bootstrap developer console through Diagnostics.",
                request => { var status = DiagnosticsConsoleInstaller.Inspect(); return ForgeOperationResult.For(request, status.Status == FORGE_SETUP_STATUS.BLOCKED ? FORGE_OPERATION_STATUS.BLOCKED : FORGE_OPERATION_STATUS.SUCCEEDED, status.Detail, FORGE_VERIFICATION.NOT_APPLICABLE); },
                DiagnosticsConsoleInstaller.ImplantWithResultAsync, true);
        }
    }
}
