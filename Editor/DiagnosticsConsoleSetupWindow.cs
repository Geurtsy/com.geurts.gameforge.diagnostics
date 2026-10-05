// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Diagnostics.Editor
{
    /// <summary>Explicit Diagnostics console authoring in the saved bootstrap. Opening performs inspection only.</summary>
    public sealed class DiagnosticsConsoleSetupWindow : EditorWindow
    {
        private HelpBox _status;
        private Label _result;
        private Button _implant;
        private string _seenResult;
        private bool _seenBusy;
        [MenuItem("Tools/Geurts Game Forge/Diagnostics Console Setup", priority = 21)]
        public static void Open() { var window = ForgeEditorTheme.OpenWindow<DiagnosticsConsoleSetupWindow>(new Vector2(520, 420)); window.titleContent = new GUIContent("Diagnostics Console Setup"); }
        public void CreateGUI()
        {
            rootVisualElement.Clear(); ForgeEditorTheme.ApplyToolkit(rootVisualElement);
            var scroll = new ScrollView(); rootVisualElement.Add(scroll);
            var page = new VisualElement(); page.AddToClassList("forge-page"); scroll.Add(page);
            page.Add(new Label("Diagnostics · Console setup") { name = "console-heading" });
            var target = new Label("Target: " + BuildForgeSetup.BootScenePath + "\nDiagnostics owns console presentation, input focus, validation and cleanup."); target.style.whiteSpace = WhiteSpace.Normal; page.Add(target);
            _status = new HelpBox("Not checked", HelpBoxMessageType.Info); page.Add(_status);
            page.Add(new Button(Refresh) { text = "Check saved console", name = "check-console" });
            _implant = new Button(DiagnosticsConsoleInstaller.Implant) { text = "Implant or repair console in SCN_BigBang", name = "implant-console" }; page.Add(_implant);
            page.Add(new Button(BuildForgeSetup.ShowBuildForge) { text = "Open God Build Forge" });
            page.Add(new Button(CommandmentsIntegration.OpenWindow) { text = "Open Commandments" });
            _result = new Label(); _result.style.whiteSpace = WhiteSpace.Normal; page.Add(_result);
            Refresh();
        }
        private void OnInspectorUpdate()
        {
            bool busy = DiagnosticsConsoleInstaller.IsBusy;
            string result = DiagnosticsConsoleInstaller.LastResult;
            if (_seenBusy != busy || _seenResult != result) { _seenBusy = busy; _seenResult = result; if (!busy) Refresh(); }
        }
        private void Refresh()
        {
            if (_status == null) return;
            var readiness = CommandmentsIntegration.InspectLocalFoundation();
            var result = readiness.Ready ? DiagnosticsConsoleInstaller.Inspect() : new ForgeSetupAssessment(FORGE_SETUP_STATUS.BLOCKED, readiness.Reason);
            _status.text = result.Status + " · " + result.Detail;
            _status.messageType = result.Status == FORGE_SETUP_STATUS.FAILED ? HelpBoxMessageType.Error : result.Status == FORGE_SETUP_STATUS.READY ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning;
            _implant.SetEnabled(readiness.Ready && !DiagnosticsConsoleInstaller.IsBusy && !EditorApplication.isPlayingOrWillChangePlaymode &&
                !EditorApplication.isCompiling && !EditorApplication.isUpdating && !CommandmentsIntegration.IsBusy &&
                Geurts.GameForge.God.BrickHost.Current?.Find(DiagnosticsBrick.PackageId)?.Status == Geurts.GameForge.God.BRICK_STATUS.RUNNING);
            _result.text = DiagnosticsConsoleInstaller.LastResult;
        }
    }
}
