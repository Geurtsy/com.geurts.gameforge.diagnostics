// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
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
        private Button _implant, _resources;
        private BrickRegistry _registry;
        private string _seenResult;
        private bool _seenBusy;
        /// <summary>Opens the owning Editor tool through its supported route; configuration changes remain explicit.</summary>
        [MenuItem("Tools/Geurts Game Forge/Diagnostics Console Setup", priority = 21)]
        public static void Open() { var window = ForgeEditorTheme.OpenWindow<DiagnosticsConsoleSetupWindow>(new Vector2(520, 420)); window.titleContent = new GUIContent("Diagnostics Console Setup"); }
        /// <summary>Subscribes the console setup window to project, Commandments and play-mode changes.</summary>
        private void OnEnable()
        {
            CommandmentsIntegration.Changed += ScheduleRefresh;
            EditorApplication.projectChanged += ScheduleRefresh;
            EditorApplication.playModeStateChanged += PlayStateChanged;
            BindRegistry();
        }
        /// <summary>Detaches refresh subscriptions and removes the window's pending refresh.</summary>
        private void OnDisable()
        {
            CommandmentsIntegration.Changed -= ScheduleRefresh;
            EditorApplication.projectChanged -= ScheduleRefresh;
            EditorApplication.playModeStateChanged -= PlayStateChanged;
            if (_registry != null) _registry.Changed -= ScheduleRefresh;
            _registry = null; EditorApplication.delayCall -= Refresh;
        }
        /// <summary>Rebinds the refresh callback when the owning God registry changes.</summary>
        private void BindRegistry()
        {
            if (_registry == BrickHost.Current) return;
            if (_registry != null) _registry.Changed -= ScheduleRefresh;
            _registry = BrickHost.Current;
            if (_registry != null) _registry.Changed += ScheduleRefresh;
            ScheduleRefresh();
        }
        /// <summary>Schedules a fresh readiness check after a play-mode transition.</summary>
        /// <param name="_">Unity play-mode event.</param>
        private void PlayStateChanged(PlayModeStateChange _) => ScheduleRefresh();
        /// <summary>Coalesces pending readiness checks into one deferred refresh.</summary>
        private void ScheduleRefresh() { EditorApplication.delayCall -= Refresh; EditorApplication.delayCall += Refresh; }
        /// <summary>Constructs this owner&apos;s Editor controls and binds their supported explicit actions and current status.</summary>
        public void CreateGUI()
        {
            rootVisualElement.Clear(); ForgeEditorTheme.ApplyToolkit(rootVisualElement);
            var scroll = new ScrollView(); rootVisualElement.Add(scroll);
            var page = new VisualElement(); page.AddToClassList("forge-page"); scroll.Add(page);
            page.Add(new Label("Diagnostics · Console setup") { name = "console-heading" });
            var target = new Label("Target: " + BuildForgeSetup.BootScenePath + "\nDiagnostics owns console presentation, input focus, validation and cleanup."); target.style.whiteSpace = WhiteSpace.Normal; page.Add(target);
            var help = new Foldout { text = "Help", value = false, name = "console-setup-help" };
            var instructions = new Label("Enable Diagnostics and acquire compatible Commandments through God. Complete God's bootstrap first. If TMP resources are missing, use the separate import action; existing incomplete resources require the native TextMeshPro repair window. Save SCN_BigBang, then review Implant or repair. Example: add one optional scene-owned console, enter Play from BigBang and press backquote/tilde. Gameplay maps listed on the Diagnostics bridge are suspended only while the console is open. Resolve duplicate consoles or input systems manually; closing this window applies nothing.");
            instructions.style.whiteSpace = WhiteSpace.Normal; help.Add(instructions); page.Add(help);
            _status = new HelpBox("Not checked", HelpBoxMessageType.Info); page.Add(_status);
            page.Add(new Button(Refresh) { text = "Check saved console", name = "check-console" });
            _resources = new Button(DiagnosticsConsoleInstaller.ImportMissingResources) { text = "Import missing TMP Essential Resources", name = "import-console-resources" }; page.Add(_resources);
            _implant = new Button(DiagnosticsConsoleInstaller.Implant) { text = "Implant or repair console in SCN_BigBang", name = "implant-console" }; page.Add(_implant);
            page.Add(new Button(BuildForgeSetup.ShowBuildForge) { text = "Open God Build Forge" });
            page.Add(new Button(CommandmentsIntegration.OpenWindow) { text = "Open Commandments" });
            _result = new Label(); _result.style.whiteSpace = WhiteSpace.Normal; page.Add(_result);
            Refresh();
        }
        /// <summary>Refreshes the setup status when an owning operation completes or its result changes.</summary>
        private void OnInspectorUpdate()
        {
            BindRegistry();
            bool busy = DiagnosticsConsoleInstaller.IsBusy;
            string result = DiagnosticsConsoleInstaller.LastResult;
            if (_seenBusy != busy || _seenResult != result) { _seenBusy = busy; _seenResult = result; if (!busy) Refresh(); }
        }
        /// <summary>Updates the read-only status and enables only the currently available explicit actions.</summary>
        private void Refresh()
        {
            if (_status == null) return;
            if (DiagnosticsConsoleInstaller.IsBusy || EditorApplication.isCompiling || EditorApplication.isUpdating)
            { _implant.SetEnabled(false); _resources.SetEnabled(false); _result.text = DiagnosticsConsoleInstaller.LastResult; return; }
            var readiness = CommandmentsIntegration.InspectLocalFoundation();
            var result = readiness.Ready ? DiagnosticsConsoleInstaller.Inspect() : new ForgeSetupAssessment(FORGE_SETUP_STATUS.BLOCKED, readiness.Reason);
            _status.text = result.Status + " · " + result.Detail;
            _status.messageType = result.Status == FORGE_SETUP_STATUS.FAILED ? HelpBoxMessageType.Error : result.Status == FORGE_SETUP_STATUS.READY ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning;
            string unavailable = DiagnosticsConsoleInstaller.UnavailableReason;
            bool allowed = readiness.Ready && unavailable == null;
            _implant.SetEnabled(allowed && DiagnosticsConsoleInstaller.ResourcesReady);
            _resources.SetEnabled(allowed && !DiagnosticsConsoleInstaller.ResourcesReady);
            _resources.style.display = DiagnosticsConsoleInstaller.ResourcesReady ? DisplayStyle.None : DisplayStyle.Flex;
            if (unavailable != null) _status.text += "\n" + unavailable;
            _result.text = DiagnosticsConsoleInstaller.LastResult;
        }
    }
}
