// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Geurts.GameForge.God;
using QFSW.QC;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;
using UnityEngine.UI;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Diagnostics.Validation
{
    /// <summary>Runs explicit, silent disposable-player acceptance against the real bootstrap console and later-created game UI.</summary>
    [Preserve]
    public sealed class ConsoleForegroundPlayerProbe : MonoBehaviour
    {
        private string _reportPath;
        private readonly List<string> _completed = new List<string>();
        private Vector2 _pointerPosition;
        private VisualElement _nativeRoot;

        /// <summary>Read-only attributed command used to verify actual discovery, parsing and command-policy integration in a stripped player.</summary>
        /// <param name="first">The first integer to add.</param>
        /// <param name="second">The second integer to add.</param>
        /// <returns>The exact sum without changing gameplay.</returns>
        [Command("Foreground.ValidationAdd"), ForgeCommand(FORGE_AUDIENCE.PLAYER), Preserve]
        public static int Add(int first, int second) => first + second;

        /// <summary>Drives validation with explicit exception reporting; normal games never import or execute this hidden tooling source.</summary>
        /// <returns>The player acceptance coroutine, ending with a machine-readable result and process exit.</returns>
        private IEnumerator Start()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "--foreground-report");
            if (index < 0 || index + 1 >= arguments.Length) { Application.Quit(3); yield break; }
            _reportPath = Path.GetFullPath(arguments[index + 1]);
            Directory.CreateDirectory(Path.GetDirectoryName(_reportPath));
            IEnumerator validation = Validate();
            // Drive this routine directly so a failed assertion becomes a durable report instead of a hung player.
            while (true)
            {
                bool next; object yielded;
                try { next = validation.MoveNext(); yielded = next ? validation.Current : null; }
                catch (Exception error) { Report(false, error.ToString()); Application.Quit(1); yield break; }
                if (!next) break;
                yield return yielded;
            }
            Report(true, ""); Application.Quit(0);
        }

        /// <summary>Exercises console activation, same-frame UI priority, actual raycasting, additive unloading, restoration and release-mode access.</summary>
        /// <returns>Frame and scene operations needed for real engine and renderer acceptance.</returns>
        private IEnumerator Validate()
        {
            QuantumConsole console = null;
            for (int frame = 0; frame < 600; frame++)
            {
                console = DeveloperConsoleBridge.CurrentConsole;
                if (console && console.GetComponent<DiagnosticsConsolePanel>().Connected) break;
                yield return null;
            }
            Require(console && console.GetComponent<DiagnosticsConsolePanel>().Connected, "Bootstrap Diagnostics console did not become ready.");
            Require(console.gameObject.scene.name == "SCN_BigBang", "Console is not owned by retained SCN_BigBang.");
            var canvas = console.GetComponentInParent<Canvas>(true).rootCanvas;
            int originalOrder = canvas.sortingOrder;
            var actions = ScriptableObject.CreateInstance<InputActionAsset>();
            var gameplay = new InputActionMap("ForegroundValidationGameplay"); gameplay.AddAction("Move", binding: "<Keyboard>/space");
            actions.AddActionMap(gameplay); gameplay.Enable();
            console.GetComponent<DiagnosticsConsoleBridge>().Configure(console, new[] { actions });
            console.Activate(false);
            for (int frame = 0; frame < 30; frame++) yield return null;
            Require(console.IsActive && !gameplay.enabled, "The real console did not acquire gameplay input.");
            _completed.Add("bootstrap-ready-and-input-suspended");

            var parser = new QuantumParser();
            Require(parser.Parse<int>("42") == 42 && parser.Parse<Vector3>("(1, 2, 3)") == new Vector3(1, 2, 3), "QC parser injection failed.");
            QuantumConsoleProcessor.GenerateCommandTable(false, true);
            Require((int)DiagnosticsCommandRouter.InvokeForResult("Foreground.ValidationAdd 9 13") == 22, "QC assembly/command discovery or classified invocation failed.");
            _completed.Add("quantum-console-parser-and-classified-command");

            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Test/SCN_DevPlayground.unity", LoadSceneMode.Additive);
            Scene content = SceneManager.GetSceneByName("SCN_DevPlayground");
            Require(content.isLoaded, "Additive content did not load.");
            var game = new GameObject("UI_Validation_GameCanvas", typeof(Canvas), typeof(GraphicRaycaster), typeof(UnityEngine.UI.Image));
            SceneManager.MoveGameObjectToScene(game, content);
            var rival = game.GetComponent<Canvas>(); rival.renderMode = RenderMode.ScreenSpaceOverlay; rival.sortingOrder = short.MaxValue;
            rival.sortingLayerID = canvas.sortingLayerID; game.GetComponent<UnityEngine.UI.Image>().color = Color.red;
            var panelSettings = ScriptableObject.CreateInstance<PanelSettings>(); panelSettings.sortingOrder = 50000;
            var theme = ScriptableObject.CreateInstance<ThemeStyleSheet>(); panelSettings.themeStyleSheet = theme;
            var toolkit = new GameObject("UI_Validation_GameToolkit"); toolkit.SetActive(false); SceneManager.MoveGameObjectToScene(toolkit, content);
            var document = toolkit.AddComponent<UIDocument>(); document.panelSettings = panelSettings; toolkit.SetActive(true);
            UnityEngine.Object.DontDestroyOnLoad(toolkit);
            document.rootVisualElement.style.position = Position.Absolute;
            document.rootVisualElement.style.left = document.rootVisualElement.style.right =
                document.rootVisualElement.style.top = document.rootVisualElement.style.bottom = 0;
            var cover = new VisualElement(); cover.style.position = Position.Absolute;
            cover.style.left = cover.style.right = cover.style.top = cover.style.bottom = 0;
            cover.style.backgroundColor = Color.blue; document.rootVisualElement.Add(cover);
            for (int frame = 0; frame < 30; frame++) yield return null;
            Require(document.rootVisualElement.worldBound.width > 100 && document.rootVisualElement.worldBound.height > 100,
                "UI Toolkit acceptance panel has no rendered surface: " + document.rootVisualElement.worldBound);
            Canvas.ForceUpdateCanvases();
            Require(canvas.sortingOrder == short.MaxValue && rival.sortingOrder < canvas.sortingOrder && panelSettings.sortingOrder < canvas.sortingOrder,
                "Later-created game UI exceeded console priority.");
            Require(canvas.renderOrder > rival.renderOrder, "Native canvas render ordering disagrees with foreground priority.");
            UnityEngine.UI.Button developer = FindButton(console, "Developer");
            var rectangle = (RectTransform)developer.transform;
            _pointerPosition = RectTransformUtility.WorldToScreenPoint(null, rectangle.TransformPoint(rectangle.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = _pointerPosition, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
            Require(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(console.transform), "Game UI intercepted the console's pointer target.");
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Require(DiagnosticsService.Current.Preferences.LastTab == FORGE_AUDIENCE.DEVELOPER, "Pointer dispatch did not operate the real console control.");
            _completed.Add("late-game-canvas-toolkit-and-pointer-routing");

            string screenshot = Path.Combine(Path.GetDirectoryName(_reportPath), "ConsoleForeground.png");
            ScreenCapture.CaptureScreenshot(screenshot);
            for (int frame = 0; frame < 180 && !File.Exists(screenshot); frame++) yield return null;
            Require(File.Exists(screenshot), "Renderer did not produce the acceptance screenshot.");
            Color pixel = ReadPixel(screenshot);
            Require(!(pixel.b > .95f && pixel.r < .05f && pixel.g < .05f), "The opaque blue UI Toolkit game panel is still drawn over the console control.");
            _completed.Add("rendered-console-above-opaque-game-ui");

            console.Deactivate(); yield return null;
            Require(gameplay.enabled && canvas.sortingOrder == originalOrder && rival.sortingOrder == short.MaxValue && panelSettings.sortingOrder == 50000,
                "Close did not restore gameplay input and temporary UI priorities.");
            string closedScreenshot = Path.Combine(Path.GetDirectoryName(_reportPath), "GameUiAfterConsoleClose.png");
            ScreenCapture.CaptureScreenshot(closedScreenshot);
            for (int frame = 0; frame < 180 && !File.Exists(closedScreenshot); frame++) yield return null;
            Require(File.Exists(closedScreenshot), "Renderer did not produce the closed-console comparison.");
            Color background = ReadPixel(closedScreenshot);
            Require(background.b > .95f && background.r < .05f && background.g < .05f,
                "Closed-console comparison did not show the known opaque blue UI Toolkit game panel: " + background + "; " + document.rootVisualElement.worldBound);
            console.Activate(false); yield return null;
            var nativeSettings = ScriptableObject.CreateInstance<PanelSettings>(); nativeSettings.sortingOrder = 60000;
            nativeSettings.themeStyleSheet = theme;
            var native = ForgeBootstrap.CreateRuntimeHost("UI_Validation_NativeToolkit"); native.SetActive(false);
            var renderer = native.AddComponent<PanelRenderer>(); renderer.RegisterUIReloadCallback(NativeReloaded);
            renderer.panelSettings = nativeSettings; native.SetActive(true);
            for (int frame = 0; frame < 30; frame++) yield return null;
            Require(native.GetComponent<UIDocument>() == null && _nativeRoot != null && _nativeRoot.worldBound.width > 100,
                "The native PanelRenderer acceptance surface must be independent of UIDocument and actually rendered.");
            Require(nativeSettings.sortingOrder < canvas.sortingOrder, "Later native PanelRenderer exceeded console priority.");
            hits.Clear(); EventSystem.current.RaycastAll(pointer, hits);
            Require(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(console.transform), "Native Toolkit intercepted the console pointer.");
            DiagnosticsService.Current.SelectTab(FORGE_AUDIENCE.PLAYER);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Require(DiagnosticsService.Current.Preferences.LastTab == FORGE_AUDIENCE.DEVELOPER, "Native-panel pointer dispatch missed the actual toolbar.");
            string nativeScreenshot = Path.Combine(Path.GetDirectoryName(_reportPath), "NativePanelConsoleForeground.png");
            ScreenCapture.CaptureScreenshot(nativeScreenshot);
            for (int frame = 0; frame < 180 && !File.Exists(nativeScreenshot); frame++) yield return null;
            Require(File.Exists(nativeScreenshot), "Renderer did not produce the native-panel screenshot.");
            Require(!IsGreen(ReadPixel(nativeScreenshot)), "The opaque green native panel still covers the console control.");
            _completed.Add("native-panelrenderer-rendered-priority-and-pointer-routing");
            console.Deactivate(); yield return null;
            Require(nativeSettings.sortingOrder == 60000 && panelSettings.sortingOrder == 50000,
                "Close did not restore native and legacy panel priorities.");
            string nativeClosed = Path.Combine(Path.GetDirectoryName(_reportPath), "NativePanelAfterConsoleClose.png");
            ScreenCapture.CaptureScreenshot(nativeClosed);
            for (int frame = 0; frame < 180 && !File.Exists(nativeClosed); frame++) yield return null;
            Require(File.Exists(nativeClosed) && IsGreen(ReadPixel(nativeClosed)), "Closed comparison did not show the opaque green native panel.");
            _completed.Add("native-panelrenderer-close-restoration-and-rendered-comparison");
            console.Activate(false); yield return null;
            yield return SceneManager.UnloadSceneAsync(content);
            for (int frame = 0; frame < 5; frame++) yield return null;
            Require(console && console.IsActive && canvas.sortingOrder == short.MaxValue && !gameplay.enabled, "Content unload lost bootstrap console priority or input ownership.");
            Require(UnityEngine.Object.FindObjectsByType<QuantumConsole>().Length == 1 && UnityEngine.Object.FindObjectsByType<EventSystem>().Length == 1,
                "Scene transitions duplicated console or EventSystem ownership.");
            _completed.Add("close-reopen-and-additive-content-unload");
            console.Deactivate(); yield return null;
            Require(gameplay.enabled && canvas.sortingOrder == originalOrder, "Final close did not release owned state.");
            Destroy(native); Destroy(nativeSettings); Destroy(toolkit); Destroy(actions); Destroy(panelSettings); Destroy(theme);
        }

        /// <summary>Fills a real native Toolkit surface after Unity builds or reloads its visual tree.</summary>
        /// <param name="renderer">The native component under acceptance.</param><param name="root">Its current real visual root.</param>
        /// <param name="version">The native UI reload generation.</param>
        private void NativeReloaded(PanelRenderer renderer, VisualElement root, int version)
        {
            _nativeRoot = root; root.style.position = Position.Absolute;
            root.style.left = root.style.right = root.style.top = root.style.bottom = 0;
            root.style.backgroundColor = Color.green;
        }

        /// <summary>Recognizes the known opaque native-panel comparison color.</summary>
        /// <param name="pixel">The actual rendered pixel at the console control.</param><returns>Whether the native green panel is visible.</returns>
        private static bool IsGreen(Color pixel) => pixel.g > .95f && pixel.r < .05f && pixel.b < .05f;

        /// <summary>Finds one real visible Diagnostics control by its label for the scripted pointer acceptance step.</summary>
        /// <param name="console">The actual connected vendor console.</param>
        /// <param name="label">The complete displayed button label.</param>
        /// <returns>The matching active console button.</returns>
        private static UnityEngine.UI.Button FindButton(QuantumConsole console, string label)
        {
            foreach (var button in console.GetComponentsInChildren<UnityEngine.UI.Button>())
            { var text = button.GetComponentInChildren<TextMeshProUGUI>(); if (text && text.text == label) return button; }
            throw new InvalidOperationException("Missing console control: " + label);
        }

        /// <summary>Fails the current acceptance step with an explicit reason.</summary>
        /// <param name="condition">The real observed condition.</param>
        /// <param name="message">The actionable failure explanation.</param>
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

        /// <summary>Reads the actual rendered pixel at the console-control pointer coordinate, retaining both PNGs as evidence.</summary>
        /// <param name="path">The completed engine screenshot.</param>
        /// <returns>The decoded color at the previously tested pointer coordinate.</returns>
        private Color ReadPixel(string path)
        {
            var image = new Texture2D(2, 2);
            try
            {
                Require(image.LoadImage(File.ReadAllBytes(path)), "Rendered screenshot could not be read.");
                return image.GetPixel(Mathf.Clamp((int)_pointerPosition.x, 0, image.width - 1), Mathf.Clamp((int)_pointerPosition.y, 0, image.height - 1));
            }
            finally { Destroy(image); }
        }

        /// <summary>Writes the actual completed steps and selected backend/development evidence before process exit.</summary>
        /// <param name="passed">Whether all required acceptance steps finished.</param>
        /// <param name="failure">The actual exception, or an empty success detail.</param>
        private void Report(bool passed, string failure)
        { File.WriteAllText(_reportPath, JsonUtility.ToJson(new Result { Passed = passed, Failure = failure, Completed = _completed.ToArray(), Development = Debug.isDebugBuild, Unity = Application.unityVersion }, true)); }

        /// <summary>Serializable standalone acceptance evidence; no gameplay or account data is collected.</summary>
        [Serializable]
        private sealed class Result
        {
            public bool Passed, Development;
            public string Failure, Unity;
            public string[] Completed;
        }
    }
}
