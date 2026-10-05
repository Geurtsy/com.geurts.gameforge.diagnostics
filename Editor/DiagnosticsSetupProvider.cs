// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Collections.Generic;
using Geurts.GameForge.God.Editor;

namespace Geurts.GameForge.Diagnostics.Editor
{
    /// <summary>Installed Diagnostics contribution. Construction and discovery perform no project operations.</summary>
    public sealed class DiagnosticsSetupProvider : IForgeSetupProvider, IForgeConsoleSetup
    {
        public string OwnerPackageId => DiagnosticsBrick.PackageId;
        public int ContractVersion => 1;
        public string InspectConfiguration(QFSW.QC.QuantumConsole console) => DiagnosticsConsoleAuthoring.Configuration(console);
        public bool Busy => DiagnosticsConsoleInstaller.IsBusy;
        /// <summary>Offers console setup only after the God-owned bootstrap exists.</summary>
        public IEnumerable<ForgeSetupStep> GetSteps()
        {
            yield return new ForgeSetupStep("diagnostics_console", OwnerPackageId, "Developer console in SCN_BigBang", 200, true,
                new[] { "god_bootstrap" }, DiagnosticsConsoleInstaller.Inspect, OpenOwner);
        }
        /// <summary>Opens the read-only owner view; implantation remains an explicit reviewed action.</summary>
        public void OpenOwner() => DiagnosticsConsoleSetupWindow.Open();
    }
}
