// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using QFSW.QC;
using UnityEditor;
using UnityEditor.SceneManagement;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.Diagnostics.Editor
{
    /// <summary>Explicitly instantiates the installed commercial prefab; no vendor assets are bundled with God.</summary>
    public static class DiagnosticsConsoleInstaller
    {
        private static bool _adding;
        internal static bool Busy => _adding || ConsoleSetupConfirmation.IsBusy;
        public static string LastResult { get; private set; } = "Console setup runs only when explicitly requested.";
        public static bool Failed { get; private set; }
        public static bool IsBusy => Busy;
        public static string UnavailableReason => CanAdd() ? null : "Enable Diagnostics, exit Play Mode and wait for other Unity or Forge operations to finish.";
        public static bool ResourcesReady => Resources.Load<TMPro.TMP_Settings>("TMP Settings") != null;
        /// <summary>Requires a running Diagnostics brick and an idle Editor before console setup can change the project.</summary>
        /// <returns>True when the owning operation may begin.</returns>
        private static bool CanAdd() => !Busy && ForgeEditorOperations.UnavailableReason == null && !BuildForgeSetup.Busy && !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !EditorApplication.isUpdating && !EditorUtility.scriptCompilationFailed &&
            !BuildPipeline.isBuildingPlayer && !CommandmentsIntegration.IsBusy &&
            BrickHost.Current?.Find(DiagnosticsBrick.PackageId)?.Status == BRICK_STATUS.RUNNING;

        /// <summary>Offers one cancel-default review before configuring the saved SCN_BigBang scene and owned console resources.</summary>
        public static async void Implant() { await ImplantWithResultAsync(new ForgeOperationRequest(DiagnosticsBrick.PackageId, "install_console")); }
        /// <summary>Offers the existing exact cancel-default review and awaits console setup with structured completion evidence.</summary>
        /// <param name="request">Explicit selected inputs and arguments for this operation; no implicit project-wide scope is added.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        public static async Task<ForgeOperationResult> ImplantWithResultAsync(ForgeOperationRequest request)
{
            if (!CanAdd()) { LastResult = "Enable Diagnostics and wait for Unity and Forge operations to finish, then exit Play Mode."; Failed = true; return ForgeOperationResult.For(request, FORGE_OPERATION_STATUS.BLOCKED, LastResult); }
            try
            {
                var foundation = CommandmentsIntegration.InspectLocalFoundation();
                if (!foundation.Ready) throw new InvalidOperationException(foundation.Reason);
                var bootstrap = BuildForgeSetup.InspectBootstrap();
                if (bootstrap.Status != FORGE_SETUP_STATUS.READY) throw new InvalidOperationException(bootstrap.Detail + " Complete God's bootstrap step first.");
                FindPrefab(); RequireResources();
                ValidateOtherLoadedScenes();
                byte[] reviewedScene = File.ReadAllBytes(ForgeProjectPaths.RequireRegularTarget(Path.GetDirectoryName(Application.dataPath), BuildForgeSetup.BootScenePath, false));
                byte[] reviewedMeta = File.ReadAllBytes(ForgeProjectPaths.RequireRegularTarget(Path.GetDirectoryName(Application.dataPath), BuildForgeSetup.BootScenePath + ".meta", false));
                var reviewedKeys = _keyPaths.Select(key => Snapshot(Path.GetDirectoryName(Application.dataPath), key)).ToArray();
                if (!await ConsoleSetupConfirmation.ConfirmAsync("Configure the developer console in:\n" + BuildForgeSetup.BootScenePath +
                    "\n\nThis creates or repairs its Quantum Console instance, Diagnostics panel/input bridge, scene-owned Input System EventSystem, generated console key asset (Assets/_Generated/GeurtsGameForge/DATA_Diagnostics_ConsoleKeys.asset, or the retained ForgeConsoleKeys.asset). Existing authored gameplay-input references are retained. The active scene is preserved. Partial failures are reported for review; no automatic rollback is performed."))
                { LastResult = "Console setup cancelled; no changes made."; Failed = false; return ForgeOperationResult.For(request, FORGE_OPERATION_STATUS.CANCELLED, LastResult, FORGE_VERIFICATION.NOT_APPLICABLE); }
                LastResult = await ImplantAsync(reviewedScene, reviewedKeys, reviewedMeta); Failed = false;
                var state = Inspect();
                return new ForgeOperationResult(DiagnosticsBrick.PackageId, request.OperationId, state.Status == FORGE_SETUP_STATUS.READY ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.PARTIAL,
                    LastResult, new[] { ForgeTarget.File(BuildForgeSetup.BootScenePath) }, state.Status == FORGE_SETUP_STATUS.READY ? FORGE_VERIFICATION.VERIFIED : FORGE_VERIFICATION.UNKNOWN);
            }
            catch (Exception error) { Failed = true; LastResult = "Console setup stopped: " + error.Message + " Review any reported scene/resource changes before retrying."; return ForgeOperationResult.For(request, FORGE_OPERATION_STATUS.FAILED, LastResult); }
        }

        /// <summary>Revalidates the reviewed bootstrap and console keys before applying and saving the optional console.</summary>
        /// <param name="reviewedScene">Previously reviewed saved scene bytes, if supplied.</param>
        /// <param name="reviewedKeys">Previously reviewed key asset and sidecar bytes, if supplied.</param>
        /// <param name="reviewedMeta">Previously reviewed scene metadata bytes, if supplied.</param>
        /// <returns>A completed task describing the saved change or an already configured scene.</returns>
        internal static Task<string> ImplantAsync(byte[] reviewedScene = null, byte[][][] reviewedKeys = null, byte[] reviewedMeta = null)
        {
            if (!CanAdd()) throw new InvalidOperationException("Diagnostics console setup is currently unavailable.");
            string root = Path.GetDirectoryName(Application.dataPath);
            string path = ForgeProjectPaths.RequireRegularTarget(root, BuildForgeSetup.BootScenePath, false);
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(BuildForgeSetup.BootScenePath)) throw new InvalidOperationException("Create the saved bootstrap through God first.");
            byte[] expected = File.ReadAllBytes(path);
            if (reviewedScene != null && !expected.SequenceEqual(reviewedScene)) throw new IOException("SCN_BigBang changed after review. Recheck before implanting; existing bytes were preserved.");
            if (reviewedMeta != null && !File.ReadAllBytes(ForgeProjectPaths.RequireRegularTarget(root, BuildForgeSetup.BootScenePath + ".meta", false)).SequenceEqual(reviewedMeta)) throw new IOException("SCN_BigBang metadata changed after review; its identity was preserved.");
            RequireResources(); ValidateOtherLoadedScenes();
            var keySnapshots = _keyPaths.Select(key => Snapshot(root, key)).ToArray();
            if (reviewedKeys != null && Enumerable.Range(0, _keyPaths.Length).Any(index => !SameSnapshot(reviewedKeys[index], keySnapshots[index]))) throw new IOException("Console keys changed after review. Recheck before implanting; existing bytes were preserved.");
            var boot = SceneManager.GetSceneByPath(BuildForgeSetup.BootScenePath);
            if (boot.isLoaded && boot.isDirty) throw new InvalidOperationException("Save your SCN_BigBang edits before console setup.");
            var active = SceneManager.GetActiveScene(); var selection = Selection.objects;
            bool wasLoaded = boot.isLoaded, wasPresent = boot.IsValid();
            _adding = true;
            try
            {
                if (!wasLoaded) boot = EditorSceneManager.OpenScene(BuildForgeSetup.BootScenePath, OpenSceneMode.Additive);
                ValidateScene(boot); var prefab = FindPrefab(); RequireResources(); ValidateOtherLoadedScenes();
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || !boot.isLoaded || boot.isDirty ||
                    !File.ReadAllBytes(ForgeProjectPaths.SafePath(root, BuildForgeSetup.BootScenePath)).SequenceEqual(expected))
                    throw new InvalidOperationException("The bootstrap or Editor state changed during resource setup. Existing edits were preserved.");
                for (int index = 0; index < _keyPaths.Length; index++)
                    if (!SameSnapshot(keySnapshots[index], Snapshot(root, _keyPaths[index]))) throw new IOException("Console key bytes changed during resource setup. Review again: " + _keyPaths[index]);
                ValidateScene(boot);
                if (!AssetDatabase.IsOpenForEdit(BuildForgeSetup.BootScenePath) || (File.GetAttributes(path) & FileAttributes.ReadOnly) != 0)
                    throw new IOException("Make SCN_BigBang writable before console setup.");
                SceneManager.SetActiveScene(boot);
                bool changed = EnsureInScene(boot, prefab);
                if (changed && !EditorSceneManager.SaveScene(boot, BuildForgeSetup.BootScenePath)) throw new IOException("Unity could not save console changes; SCN_BigBang remains open for review.");
                return Task.FromResult(changed ? "Diagnostics console configured and saved in SCN_BigBang. Original active scene and selection preserved." : "SCN_BigBang console already configured; no scene change.");
            }
            finally
            {
                _adding = false;
                if (!wasLoaded && boot.isLoaded && !boot.isDirty) EditorSceneManager.CloseScene(boot, !wasPresent);
                if (active.isLoaded) SceneManager.SetActiveScene(active);
                Selection.objects = selection;
            }
        }

        /// <summary>Checks the saved target in an isolated preview without writing or opening a project scene.</summary>
        /// <returns>The ForgeSetupAssessment result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeSetupAssessment Inspect()
        {
            Scene preview = default;
            try
            {
                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(BuildForgeSetup.BootScenePath)) return new ForgeSetupAssessment(FORGE_SETUP_STATUS.BLOCKED, "Complete God's BigBang bootstrap first.");
                var loaded = SceneManager.GetSceneByPath(BuildForgeSetup.BootScenePath);
                if (loaded.isLoaded && loaded.isDirty) return new ForgeSetupAssessment(FORGE_SETUP_STATUS.BLOCKED, "Save SCN_BigBang before checking its console.");
                preview = EditorSceneManager.OpenPreviewScene(BuildForgeSetup.BootScenePath); ValidateScene(preview);
                var console = Components<QuantumConsole>(preview).SingleOrDefault();
                var bridge = Components<DiagnosticsConsoleBridge>(preview).SingleOrDefault();
                var panel = console ? console.GetComponent<DiagnosticsConsolePanel>() : null;
                var events = Components<EventSystem>(preview).SingleOrDefault();
                if (!console || !bridge || bridge.Console != console || !bridge.isActiveAndEnabled || !panel || !panel.Configured ||
                    !console.isActiveAndEnabled || !events || !events.isActiveAndEnabled || !events.GetComponent<InputSystemUIInputModule>() ||
                    !ResourcesReady)
                    return new ForgeSetupAssessment(FORGE_SETUP_STATUS.NEEDS_ACTION, "Implant or repair the optional Diagnostics console in SCN_BigBang. Existing God bridge references are migrated by the explicit action.");
                var data = new SerializedObject(console);
                if (data.FindProperty("_singletonMode").boolValue || data.FindProperty("_interceptDebugLogger").boolValue ||
                    data.FindProperty("_activateOnStartup").boolValue || !data.FindProperty("_initialiseOnStartup").boolValue ||
                    data.FindProperty("_supportedState").intValue != (int)SupportedState.Always || !console.KeyConfig || console.KeyConfig.ToggleConsoleVisibilityKey.Key != KeyCode.BackQuote)
                    return new ForgeSetupAssessment(FORGE_SETUP_STATUS.NEEDS_ACTION, "Review the scene-owned console configuration through Diagnostics.");
                return new ForgeSetupAssessment(FORGE_SETUP_STATUS.READY, "Saved SCN_BigBang console, Diagnostics panel and Input System connections verified. Runtime and rendered behavior are checked separately.");
            }
            catch (Exception error) { return new ForgeSetupAssessment(FORGE_SETUP_STATUS.FAILED, error.Message); }
            finally { if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview); }
        }

        /// <summary>Selects the unique installed Quantum Console prefab for the active render pipeline.</summary>
        /// <returns>The verified prefab containing exactly one Quantum Console component.</returns>
        internal static GameObject FindPrefab()
        {
            bool srp = GraphicsSettings.currentRenderPipeline != null;
            string expected = srp ? "Quantum Console (SRP).prefab" : "Quantum Console.prefab";
            var paths = AssetDatabase.FindAssets("Quantum Console t:Prefab").Select(AssetDatabase.GUIDToAssetPath)
                .Where(item => item.EndsWith("/" + expected, StringComparison.Ordinal)).ToArray();
            if (paths.Length != 1) throw new InvalidOperationException("Expected exactly one installed " + expected + ". Import Quantum Console through your licensed distribution, or resolve duplicate prefabs.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[0]);
            if (!prefab || prefab.GetComponentsInChildren<QuantumConsole>(true).Length != 1)
                throw new InvalidOperationException("The installed Quantum Console prefab is incomplete: " + paths[0]);
            return prefab;
        }

        private static string ResourcesPackage => Path.Combine(
            UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMPro.TMP_Settings).Assembly).resolvedPath,
            "Package Resources/TMP Essential Resources.unitypackage");

        /// <summary>Checks that Text Mesh Pro settings are installed or the missing resources can be imported separately.</summary>
        internal static void ValidateResources()
        {
            if (Resources.Load<TMPro.TMP_Settings>("TMP Settings")) return;
            if (Directory.Exists("Assets/TextMesh Pro") || File.Exists("Assets/TextMesh Pro"))
                throw new InvalidOperationException("TextMesh Pro resources are incomplete. Use Window > TextMeshPro > Import TMP Essential Resources to review and repair the existing assets before Diagnostics console setup.");
            if (!File.Exists(ResourcesPackage)) throw new InvalidOperationException("The installed Unity UI package is missing TMP Essential Resources. Repair that package before Diagnostics console setup.");
        }

        /// <summary>Requires installed Text Mesh Pro resources before any console setup changes.</summary>
        private static void RequireResources()
        {
            ValidateResources();
            if (!ResourcesReady) throw new InvalidOperationException("Import missing TMP Essential Resources using the separate Diagnostics prerequisite action, then review console implantation.");
        }

        /// <summary>Imports only missing TMP Essential Resources after a separate cancel-default review. Existing incomplete resources require the native repair path.</summary>
        public static async void ImportMissingResources()
        {
            if (!CanAdd()) { LastResult = UnavailableReason; Failed = true; return; }
            try
            {
                var foundation = CommandmentsIntegration.InspectLocalFoundation();
                if (!foundation.Ready) throw new InvalidOperationException(foundation.Reason);
                ValidateResources();
                if (ResourcesReady) { LastResult = "TMP Essential Resources already available; no import performed."; Failed = false; return; }
                if (!await ConsoleSetupConfirmation.ConfirmAsync("Import only TMP Essential Resources from the installed Unity UI package into Assets/TextMesh Pro. This is a separate prerequisite; no scene or console is changed. Existing incomplete resources must be reviewed through Window > TextMeshPro > Import TMP Essential Resources.", "Import TMP Essential Resources"))
                { LastResult = "TMP resource import cancelled; no changes made."; Failed = false; return; }
                if (!CanAdd()) throw new InvalidOperationException(UnavailableReason);
                ValidateResources();
                _adding = true;
                await EnsureResources();
                LastResult = "TMP Essential Resources imported. Review and implant the console separately."; Failed = false;
            }
            catch (Exception error) { LastResult = "TMP resource import stopped: " + error.Message; Failed = true; }
            finally { _adding = false; }
        }

        /// <summary>Rejects consoles or EventSystems in other loaded scenes before changing the bootstrap.</summary>
        /// <param name="scenes">Optional scene list for an isolated check.</param>
        internal static void ValidateOtherLoadedScenes(IEnumerable<Scene> scenes = null)
        {
            foreach (var scene in scenes ?? Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt))
            {
                if (!scene.isLoaded || scene.path == BuildForgeSetup.BootScenePath) continue;
                if (Components<QuantumConsole>(scene).Length > 0 || Components<EventSystem>(scene).Length > 0)
                    throw new InvalidOperationException("Review the existing console/EventSystem in loaded scene " + scene.name + " before implanting a bootstrap console. Its authored objects were preserved.");
            }
        }

        /// <summary>Imports the missing Text Mesh Pro resource package and releases its callbacks after completion.</summary>
        /// <returns>A task that completes after settings are available or fails when import stops.</returns>
        internal static async Task EnsureResources()
        {
            if (Resources.Load<TMPro.TMP_Settings>("TMP Settings")) return;
            var completion = new TaskCompletionSource<bool>();
            void Completed(string name) { if (name == "TMP Essential Resources") completion.TrySetResult(true); }
            void Failed(string name, string error) { if (name == "TMP Essential Resources") completion.TrySetException(new InvalidOperationException("TMP resource import failed: " + error)); }
            void Cancelled(string name) { if (name == "TMP Essential Resources") completion.TrySetException(new InvalidOperationException("TMP resource import was cancelled. Review resources through Diagnostics again when ready.")); }
            AssetDatabase.importPackageCompleted += Completed;
            AssetDatabase.importPackageFailed += Failed;
            AssetDatabase.importPackageCancelled += Cancelled;
            try
            {
                UnityEditor.AssetPackage.Package.Import(ResourcesPackage, false);
                await completion.Task;
            }
            finally
            {
                AssetDatabase.importPackageCompleted -= Completed;
                AssetDatabase.importPackageFailed -= Failed;
                AssetDatabase.importPackageCancelled -= Cancelled;
            }
            if (!Resources.Load<TMPro.TMP_Settings>("TMP Settings"))
                throw new InvalidOperationException("TMP Essential Resources did not import successfully. Check Unity's import messages, then run Diagnostics console setup again.");
        }

        private static readonly string[] _keyPaths = { "Assets/_Generated/GeurtsGameForge/ForgeConsoleKeys.asset", "Assets/_Generated/GeurtsGameForge/DATA_Diagnostics_ConsoleKeys.asset" };
        /// <summary>Reads the reserved console key asset and metadata from regular paths for preservation checks.</summary>
        /// <param name="root">Unity project root.</param>
        /// <param name="key">Project-relative key asset path.</param>
        /// <returns>Asset and sidecar bytes, with null for an absent member.</returns>
        private static byte[][] Snapshot(string root, string key)
        {
            var result = new byte[2][];
            for (int index = 0; index < 2; index++)
            {
                string path = ForgeProjectPaths.RequireRegularTarget(root, key + (index == 0 ? "" : ".meta"), false);
                if (File.Exists(path)) { if (new FileInfo(path).Length > 4 * 1024 * 1024) throw new IOException("Console key target exceeds 4 MiB: " + key); result[index] = File.ReadAllBytes(path); }
            }
            return result;
        }
        /// <summary>Compares both key snapshot members, including absent files.</summary>
        /// <param name="left">Original key snapshot.</param>
        /// <param name="right">Observed key snapshot.</param>
        /// <returns>True when both snapshots record the same files and bytes.</returns>
        private static bool SameSnapshot(byte[][] left, byte[][] right) => Enumerable.Range(0, 2).All(index => left[index] == null ? right[index] == null : right[index] != null && left[index].SequenceEqual(right[index]));
        /// <summary>Collects components of the requested type from all scene roots, including inactive children.</summary>
        /// <typeparam name="T">Unity component type to collect.</typeparam>
        /// <param name="scene">Scene whose roots are inspected.</param>
        /// <returns>The components found under that scene.</returns>
        internal static T[] Components<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        /// <summary>Rejects duplicate, disabled or incompatible console and input components before setup.</summary>
        /// <param name="scene">Loaded bootstrap or preview scene being inspected.</param>
        internal static void ValidateScene(Scene scene)
        {
            if (Components<QuantumConsole>(scene).Length > 1 || Components<EventSystem>(scene).Length > 1)
                throw new InvalidOperationException("Resolve duplicate Quantum Consoles or EventSystems in " + scene.name + " before setup.");
            if (Components<DeveloperConsoleBridge>(scene).Length > 1 || Components<DiagnosticsConsoleBridge>(scene).Length > 1)
                throw new InvalidOperationException("Resolve duplicate Developer Console Bridges in " + scene.name + " before setup.");
            if (Components<QuantumConsole>(scene).Any(item => !item.isActiveAndEnabled) ||
                Components<DiagnosticsConsoleBridge>(scene).Any(item => !item.isActiveAndEnabled))
                throw new InvalidOperationException("Enable the existing authored console/Diagnostics bridge in " + scene.name + " before implanting; its disabled state was preserved.");
            var events = Components<EventSystem>(scene).FirstOrDefault();
            if (events && (!events.isActiveAndEnabled || events.GetComponents<InputSystemUIInputModule>().Any(module => !module.isActiveAndEnabled)))
                throw new InvalidOperationException("Enable the existing authored Input System EventSystem and UI module in " + scene.name + " before implanting; their disabled state was preserved.");
            if (events && events.GetComponents<BaseInputModule>().Any(module => !(module is InputSystemUIInputModule)))
                throw new InvalidOperationException("The EventSystem in " + scene.name + " uses another input module. Configure it with InputSystemUIInputModule before setup.");
        }

        /// <summary>Adds or configures the scene-owned console, bridge, input module and reserved key asset.</summary>
        /// <param name="scene">Saved bootstrap opened for editing.</param>
        /// <param name="prefab">Validated Quantum Console prefab to use if the scene lacks one.</param>
        /// <returns>True when setup changed scene content or its console configuration.</returns>
        internal static bool EnsureInScene(Scene scene, GameObject prefab)
        {
            bool changed = false;
            var console = Components<QuantumConsole>(scene).FirstOrDefault();
            if (!console)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                Undo.RegisterCreatedObjectUndo(instance, "Add Geurts developer console");
                console = instance.GetComponentInChildren<QuantumConsole>(true);
                var serialized = new SerializedObject(console);
                serialized.FindProperty("_supportedState").intValue = (int)SupportedState.Always;
                serialized.FindProperty("_interceptDebugLogger").boolValue = false;
                serialized.FindProperty("_interceptWhilstInactive").boolValue = true;
                serialized.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(console);
                changed = true;
            }
            Undo.RecordObject(console, "Configure Diagnostics console");
            var configuration = new SerializedObject(console);
            if (configuration.FindProperty("_interceptDebugLogger").boolValue)
            { configuration.FindProperty("_interceptDebugLogger").boolValue = false; configuration.ApplyModifiedProperties(); changed = true; }
            if (configuration.FindProperty("_supportedState").intValue != (int)SupportedState.Always ||
                configuration.FindProperty("_singletonMode").boolValue || configuration.FindProperty("_activateOnStartup").boolValue || !configuration.FindProperty("_initialiseOnStartup").boolValue)
            {
                Undo.RecordObject(console, "Configure bootstrap-owned Forge console");
                configuration.FindProperty("_supportedState").intValue = (int)SupportedState.Always;
                configuration.FindProperty("_singletonMode").boolValue = false;
                configuration.FindProperty("_activateOnStartup").boolValue = false;
                configuration.FindProperty("_initialiseOnStartup").boolValue = true;
                configuration.ApplyModifiedProperties(); changed = true;
            }
            if (console.KeyConfig == null || console.KeyConfig.ToggleConsoleVisibilityKey.Key != KeyCode.BackQuote)
            {
                const string legacyKeyPath = "Assets/_Generated/GeurtsGameForge/ForgeConsoleKeys.asset";
                string keyPath = File.Exists(legacyKeyPath) || File.Exists(legacyKeyPath + ".meta") || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(legacyKeyPath))
                    ? legacyKeyPath : "Assets/_Generated/GeurtsGameForge/DATA_Diagnostics_ConsoleKeys.asset";
                ForgeProjectPaths.RequireRegularTarget(Path.GetDirectoryName(Application.dataPath), "Assets/_Generated/GeurtsGameForge", true);
                ForgeProjectPaths.RequireRegularTarget(Path.GetDirectoryName(Application.dataPath), keyPath, false);
                Directory.CreateDirectory("Assets/_Generated/GeurtsGameForge"); AssetDatabase.Refresh();
                var keys = AssetDatabase.LoadAssetAtPath<QuantumKeyConfig>(keyPath);
                if (!keys)
                {
                    if (File.Exists(keyPath) || File.Exists(keyPath + ".meta") || AssetDatabase.LoadMainAssetAtPath(keyPath))
                        throw new InvalidOperationException("The generated console key destination is occupied by unrelated content: " + keyPath);
                    keys = console.KeyConfig ? UnityEngine.Object.Instantiate(console.KeyConfig) : ScriptableObject.CreateInstance<QuantumKeyConfig>();
                    keys.name = "DATA_Diagnostics_ConsoleKeys";
                    AssetDatabase.CreateAsset(keys, keyPath);
                }
                if (!AssetDatabase.IsOpenForEdit(keyPath) || (File.GetAttributes(keyPath) & FileAttributes.ReadOnly) != 0 ||
                    (keys.name != "ForgeConsoleKeys" && keys.name != "DATA_Diagnostics_ConsoleKeys")) throw new IOException("The reserved key asset is read-only or belongs to unrelated content: " + keyPath);
                keys.ToggleConsoleVisibilityKey = KeyCode.BackQuote; keys.ShowConsoleKey = KeyCode.None; keys.HideConsoleKey = KeyCode.None;
                EditorUtility.SetDirty(keys);
                Undo.RecordObject(console, "Assign Forge console keys"); console.KeyConfig = keys; changed = true;
            }
            var legacy = Components<DeveloperConsoleBridge>(scene).SingleOrDefault();
            var bridge = Components<DiagnosticsConsoleBridge>(scene).SingleOrDefault();
            if (!bridge) { bridge = Undo.AddComponent<DiagnosticsConsoleBridge>(console.gameObject); changed = true; }
            if (bridge.Console != console)
            {
                Undo.RecordObject(bridge, "Connect Diagnostics console bridge");
                bridge.Configure(console, legacy ? legacy.GameplayInput : bridge.GameplayInput);
                EditorUtility.SetDirty(bridge);
                if (PrefabUtility.IsPartOfPrefabInstance(bridge)) PrefabUtility.RecordPrefabInstancePropertyModifications(bridge);
                changed = true;
            }
            var events = Components<EventSystem>(scene).FirstOrDefault();
            if (!events)
            {
                var instance = new GameObject("UI_Diagnostics_ConsoleInput", typeof(EventSystem), typeof(InputSystemUIInputModule));
                SceneManager.MoveGameObjectToScene(instance, scene);
                Undo.RegisterCreatedObjectUndo(instance, "Add developer console EventSystem");
                changed = true;
            }
            else if (!events.GetComponent<InputSystemUIInputModule>())
            {
                Undo.AddComponent<InputSystemUIInputModule>(events.gameObject);
                changed = true;
            }
            changed |= DiagnosticsSetup.Configure(console);
            changed |= DeveloperConsoleSetup.ApplyLegacyExtensions(console);
            if (changed) { EditorUtility.SetDirty(console); PrefabUtility.RecordPrefabInstancePropertyModifications(console); }
            return changed;
        }
    }
}
