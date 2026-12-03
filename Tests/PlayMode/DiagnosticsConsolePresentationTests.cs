// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.God;
using NUnit.Framework;
using QFSW.QC;
using QFSW.QC.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Diagnostics.Tests
{
    /// <summary>Exercises the installed commercial prefab with real canvas frames in an isolated test scene.</summary>
    public sealed class DiagnosticsConsolePresentationTests
    {
        private GameObject _fixture, _eventSystem;
        private QuantumConsole _console;
        private DiagnosticsConsolePanel _panel;
        private DiagnosticsService _service;
        private DiagnosticsHistory _history;
        private string _directory;
        private RectTransform _container, _canvas, _viewportFrame, _nativeContent;
        private ScrollRect _scroll;
        private TMP_InputField _input;
        private TextMeshProUGUI _nativeText;
        private Vector2 _viewportMin, _viewportMax;
        private bool _nativeContentActive;
        private Dictionary<Image, Color> _nativeSurfaceColours;

        /// <summary>Checks the real console stays visible and receives pointer events above UI added later, then restores ordering.</summary>
        /// <returns>The real-frame foreground, input-routing and additive-unload regression routine.</returns>
        [UnityTest]
        public IEnumerator ForegroundWinsLateGameUiRaycastsAndReleasesOnClose()
        {
            var originalScene = _console.gameObject.scene;
            var canvas = _console.GetComponentInParent<Canvas>(true).rootCanvas;
            var originalMode = canvas.renderMode;
            int originalOrder = canvas.sortingOrder;
            var content = UnityEngine.SceneManagement.SceneManager.CreateScene("SCN_Validation_Content");
            var game = new GameObject("UI_Validation_GameCanvas", typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(game, content);
            var rival = game.GetComponent<Canvas>(); rival.renderMode = RenderMode.ScreenSpaceOverlay; rival.sortingOrder = short.MaxValue;
            game.GetComponent<Image>().color = Color.red;
            var panelSettings = ScriptableObject.CreateInstance<UnityEngine.UIElements.PanelSettings>(); panelSettings.sortingOrder = 50000;
            var theme = ScriptableObject.CreateInstance<UnityEngine.UIElements.ThemeStyleSheet>(); panelSettings.themeStyleSheet = theme;
            var toolkit = new GameObject("UI_Validation_GameToolkit"); toolkit.SetActive(false);
            // Keep this competitor in the fixture's retained scene while the additive canvas unloads.
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(toolkit, originalScene);
            toolkit.AddComponent<UnityEngine.UIElements.UIDocument>().panelSettings = panelSettings;
            var connection = new DiagnosticsConsoleConnection(_console, null);
            try
            {
                toolkit.SetActive(true);
                Assert.That(toolkit.scene, Is.EqualTo(originalScene));
                Assert.That(game.scene, Is.EqualTo(content));
                yield return Settle();
                // This fixture starts with a fixed 1000x600 world-space window; fit it to the
                // actual batch Game view before testing a screen-space pointer target.
                Control("Fullscreen").onClick.Invoke();
                yield return Settle();
                Assert.That(canvas.renderOrder, Is.GreaterThan(rival.renderOrder));
                Assert.That(panelSettings.sortingOrder, Is.LessThan(canvas.sortingOrder));
                var button = Control("Developer");
                var rectangle = (RectTransform)button.transform;
                var pointer = new PointerEventData(_eventSystem.GetComponent<EventSystem>())
                { button = PointerEventData.InputButton.Left, position = RectTransformUtility.WorldToScreenPoint(null, rectangle.TransformPoint(rectangle.rect.center)) };
                var hits = new List<RaycastResult>();
                _eventSystem.GetComponent<EventSystem>().RaycastAll(pointer, hits);
                Assert.That(hits, Is.Not.Empty, "Pointer " + pointer.position + "; screen " + Screen.width + "x" + Screen.height +
                    "; canvas " + ((RectTransform)canvas.transform).rect + "; button " + rectangle.rect +
                    "; raycasters " + canvas.GetComponentsInChildren<GraphicRaycaster>().Length + "; root parent " + canvas.transform.parent);
                Assert.That(hits[0].gameObject.transform.IsChildOf(_console.transform), Is.True, "Game UI must not intercept the console's pointer target.");
                ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
                Assert.That(_service.Preferences.LastTab, Is.EqualTo(FORGE_AUDIENCE.DEVELOPER));
                _console.Deactivate();
                yield return Settle();
                Assert.That(canvas.renderMode, Is.EqualTo(originalMode)); Assert.That(canvas.sortingOrder, Is.EqualTo(originalOrder));
                Assert.That(rival.sortingOrder, Is.EqualTo(short.MaxValue)); Assert.That(panelSettings.sortingOrder, Is.EqualTo(50000));
                _console.Activate(false);
                yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(content);
                yield return Settle();
                Assert.That(_console.gameObject.scene, Is.EqualTo(originalScene));
                Assert.That(game == null, Is.True, "The outgoing scene owns the rival canvas.");
                Assert.That(toolkit.scene, Is.EqualTo(originalScene));
                Assert.That(canvas.sortingOrder, Is.EqualTo(short.MaxValue));
                Assert.That(panelSettings.sortingOrder, Is.LessThan(canvas.sortingOrder));
                connection.Dispose();
                yield return Settle();
                Assert.That(canvas.sortingOrder, Is.EqualTo(originalOrder));
                Assert.That(panelSettings.sortingOrder, Is.EqualTo(50000));
            }
            finally
            {
                connection.Dispose();
                if (content.IsValid() && content.isLoaded) UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(content);
                Object.Destroy(game);
                Object.Destroy(toolkit);
                Object.Destroy(panelSettings);
                Object.Destroy(theme);
            }
        }

        /// <summary>Loads only the host's licensed prefab; no vendor fixture is copied into the package.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if !UNITY_EDITOR
            Assert.Ignore("This prefab-loading fixture runs in Editor Play Mode. Standalone validation uses an explicitly prepared licensed scene.");
            yield break;
#else
            BrickHost.Shutdown();
            yield return null;
            Assert.That(Object.FindObjectsByType<QuantumConsole>(FindObjectsInactive.Include), Is.Empty,
                "Run this fixture in the test runner's empty scene, not a user bootstrap scene.");
            string path = AssetDatabase.FindAssets("t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(item => Path.GetFileName(item) == "Quantum Console (SRP).prefab");
            Assert.That(path, Is.Not.Null, "The licensed Quantum Console SRP prefab must be installed for integration coverage.");

            _fixture = new GameObject("Diagnostics console presentation fixture");
            _fixture.SetActive(false);
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), _fixture.transform);
            _console = instance.GetComponent<QuantumConsole>();
            Assert.That(_console, Is.Not.Null);
            var data = new SerializedObject(_console);
            foreach (string field in new[] { "_singletonMode", "_activateOnStartup", "_initialiseOnStartup", "_interceptDebugLogger", "_showInitLogs", "_storeCommandHistory" })
                data.FindProperty(field).boolValue = false;
            data.ApplyModifiedPropertiesWithoutUndo();
            _container = (RectTransform)data.FindProperty("_containerRect").objectReferenceValue;
            _scroll = (ScrollRect)data.FindProperty("_scrollRect").objectReferenceValue;
            _nativeText = (TextMeshProUGUI)data.FindProperty("_consoleLogText").objectReferenceValue;
            _input = (TMP_InputField)data.FindProperty("_consoleInput").objectReferenceValue;

            // A controlled world-space canvas keeps the real prefab/layout while avoiding dependence on
            // the test runner's Game view pixel size or the batch renderer's display resolution.
            var canvas = instance.GetComponentInChildren<Canvas>(true);
            Assert.That(canvas, Is.Not.Null);
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler) scaler.enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            _canvas = (RectTransform)canvas.transform;
            _canvas.sizeDelta = new Vector2(1280, 720);
            _canvas.localScale = Vector3.one;
            _container.anchorMin = _container.anchorMax = new Vector2(.5f, .5f);
            _container.pivot = new Vector2(.5f, .5f);
            _container.sizeDelta = new Vector2(1000, 600);
            _container.anchoredPosition = Vector2.zero;

            _directory = Path.Combine(Path.GetTempPath(), "GGF-ConsolePresentation-" + Guid.NewGuid().ToString("N"));
            _history = new DiagnosticsHistory(_directory);
            _service = new DiagnosticsService(new BrickSettingsStore(_directory), _history);
            DiagnosticsService.Current = _service;
            _panel = instance.AddComponent<DiagnosticsConsolePanel>();
            _panel.Configure(_console, _container, _scroll, _nativeText);
            _eventSystem = new GameObject("Diagnostics test input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            QuantumConsoleProcessor.GenerateCommandTable();
            _fixture.SetActive(true);
            _console.Activate(false);
            yield return null;
            Canvas.ForceUpdateCanvases();

            _viewportFrame = (RectTransform)_scroll.viewport.parent;
            _viewportMin = _viewportFrame.offsetMin;
            _viewportMax = _viewportFrame.offsetMax;
            _nativeContent = _scroll.content;
            _nativeContentActive = _nativeContent.gameObject.activeSelf;
            _nativeSurfaceColours = new[] { _container.GetComponent<Image>(), _scroll.GetComponent<Image>() }
                .Where(item => item).Distinct().ToDictionary(item => item, item => item.color);
            _panel.Attach(_service);
            yield return Settle();
            foreach (string field in new[] { "_header", "_content", "_overlay" })
                foreach (var item in Field<RectTransform>(field).GetComponentsInChildren<Transform>(true))
                    Assert.That(item.name, Does.Match("^UI_Diagnostics_[A-Z][A-Za-z0-9]*$"), "Every newly owned hierarchy child uses its UI role; native vendor children are preserved.");
            AssertOwnedSiblingNames();
#endif
        }

        /// <summary>Checks that Diagnostics-owned controls keep distinct names within each parent.</summary>
        private void AssertOwnedSiblingNames()
        {
            var owned = _console.GetComponentsInChildren<Transform>(true).Where(item => item.name.StartsWith("UI_Diagnostics_", StringComparison.Ordinal));
            foreach (var group in owned.GroupBy(item => item.parent))
                Assert.That(group.Select(item => item.name).Distinct().Count(), Is.EqualTo(group.Count()), "New owned siblings have distinguishable names; vendor identities remain intact.");
        }

        /// <summary>Multiple actual captured records allocate distinct owned virtual rows without changing display text.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator GeneratedVirtualRowsHaveDistinctNumericNames()
        {
            _service.Capture(new ForgeLogMessage("first naming record", FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Naming" }));
            _service.Capture(new ForgeLogMessage("second naming record", FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Naming" }));
            _service.Tick();
            yield return Settle();
            var rows = Field<RectTransform>("_content").GetComponentsInChildren<Button>(true).Where(item => item.name.StartsWith("UI_Diagnostics_VirtualRow", StringComparison.Ordinal)).ToArray();
            Assert.That(rows.Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(rows.Select(item => item.name), Does.Contain("UI_Diagnostics_VirtualRow01"));
            Assert.That(rows.Select(item => item.name), Does.Contain("UI_Diagnostics_VirtualRow02"));
            var pool = Field<List<Button>>("_pool"); var first = pool[0];
            var create = typeof(DiagnosticsConsolePanel).GetMethod("CreateVirtualRow", BindingFlags.Instance | BindingFlags.NonPublic);
            while (pool.Count < 100) pool.Add((Button)create.Invoke(_panel, null));
            Assert.That(first.name, Is.EqualTo("UI_Diagnostics_VirtualRow001"));
            Assert.That(pool[99].name, Is.EqualTo("UI_Diagnostics_VirtualRow100"));
            Assert.That(pool[0], Is.SameAs(first));
            AssertOwnedSiblingNames();
        }

        /// <summary>Releases only test-owned objects and its fresh temporary settings/history directory.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_panel) _panel.Detach();
            yield return null;
            if (_fixture) Object.Destroy(_fixture);
            if (_eventSystem) Object.Destroy(_eventSystem);
            _service?.Dispose();
            DiagnosticsService.Current = null;
            _history?.Dispose();
            BrickHost.Shutdown();
            DiagnosticsApplication.Close();
            yield return null;
            if (_directory != null && Directory.Exists(_directory))
            {
                string full = Path.GetFullPath(_directory);
                Assert.That(full.StartsWith(Path.Combine(Path.GetTempPath(), "GGF-ConsolePresentation-"), StringComparison.OrdinalIgnoreCase), Is.True);
                Directory.Delete(full, true);
            }
        }

        /// <summary>Checks grouped controls drive real independent channel filters and allowed paused responses.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator GroupsChannelsAndActionsPreserveServiceBehavior()
        {
            AssertGroup("Channel", "Player", "Developer");
            AssertGroup("Window controls", "Fullscreen");
            Assert.That(Control("Player").transform.parent.GetComponentsInChildren<Button>().Length, Is.EqualTo(2),
                "The channel group contains only the two audience choices.");
            AssertGroup("Views", "Logs", "Topics", "Health", "Inspect", "Overlay", "History", "Session");
            AssertGroup("Log actions", "Pause/resume", "Older", "Newer", "Latest", "Select text", "Help");
            Assert.That(Control("Older").interactable, Is.False, "Older must not promise a previous page when no page exists.");
            Assert.That(Control("Newer").interactable, Is.False);
            Assert.That(Control("Topics").GetComponentInChildren<TextMeshProUGUI>().text, Does.Contain("Filters"));
            Assert.That(Control("Overlay").GetComponentInChildren<TextMeshProUGUI>().text, Does.Contain("Metrics"));

            _service.Capture(new ForgeLogMessage("player fixture", FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Presentation" }));
            _service.Capture(new ForgeLogMessage("developer fixture", FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.DEVELOPER, new[] { "Presentation" }));
            _service.Tick();
            yield return Settle();
            Assert.That(_service.ReadPage().Any(row => row.Record.Message == "player fixture"), Is.True);
            Assert.That(_service.ReadPage().Any(row => row.Record.Message == "developer fixture"), Is.False);
            AssertGreenSelection(Control("Player"));

            _service.Preferences.Player.Topics.Add("Player choice");
            Control("Developer").onClick.Invoke();
            yield return Settle();
            Assert.That(_service.Preferences.LastTab, Is.EqualTo(FORGE_AUDIENCE.DEVELOPER));
            Assert.That(_service.Preferences.Filter.Topics, Does.Not.Contain("Player choice"));
            Assert.That(_service.ReadPage().Any(row => row.Record.Message == "developer fixture"), Is.True);
            AssertGreenSelection(Control("Developer"));
            Control("Player").onClick.Invoke();
            yield return Settle();
            Assert.That(_service.Preferences.Filter.Topics, Does.Contain("Player choice"));

            Control("Pause/resume").onClick.Invoke();
            Control("Overlay").onClick.Invoke();
            yield return Settle();
            Assert.That(_service.DisplayPaused, Is.True);
            Control("Help").onClick.Invoke();
            yield return Settle();
            Assert.That(_service.DisplayPaused, Is.True, "Help must not resume ordinary logs as a side effect.");
            Assert.That(Field<string>("_view"), Is.EqualTo("Logs"));
            Assert.That(_service.ReadPage().Any(row => row.Record.Response && row.Record.Audience == FORGE_AUDIENCE.PLAYER), Is.True,
                "The real QC Help action remains visible despite pause and unselected response topics.");
            AssertGreenSelection(Control("Logs"));
        }

        /// <summary>Checks real canvas geometry at ordinary, narrow, and fullscreen sizes without obscuring input.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator ResponsiveHeaderAndFullscreenKeepControlsReachable()
        {
            foreach (Vector2 size in new[] { new Vector2(1000, 600), new Vector2(640, 480), new Vector2(480, 420), new Vector2(500, 320) })
            {
                _container.sizeDelta = size;
                yield return Settle();
                AssertUsableLayout();
            }
            AssertOverlayLayer(false);
            Control("Fullscreen").onClick.Invoke();
            yield return Settle();
            AssertOverlayLayer(true);
            var overlay = Field<RectTransform>("_overlay");
            overlay.SetAsLastSibling();
            AssertOverlayLayer(false);
            yield return Settle();
            AssertOverlayLayer(true);
            Assert.That(Control("Fullscreen").GetComponentInChildren<TextMeshProUGUI>().text, Does.Contain("Restore"));
            AssertUsableLayout();
            AssertInside(_container, _canvas, "Fullscreen console");
            var expanded = Bounds(_container, _canvas);
            Assert.That(expanded.width, Is.GreaterThan(_canvas.rect.width * .9f));
            Assert.That(expanded.height, Is.GreaterThan(_canvas.rect.height * .8f));
            _canvas.sizeDelta = new Vector2(900, 600);
            yield return Settle();
            AssertInside(_container, _canvas, "Fullscreen console after parent resize");
            AssertUsableLayout();
            _console.Deactivate();
            yield return null;
            AssertOverlayLayer(false);
            overlay.SetAsFirstSibling();
            AssertOverlayLayer(true);
            yield return Settle();
            AssertOverlayLayer(false);
            _console.Activate(false);
            yield return Settle();
            AssertOverlayLayer(true);
            AssertUsableLayout();
            Control("Fullscreen").onClick.Invoke();
            yield return Settle();
            AssertOverlayLayer(false);
        }

        /// <summary>Checks repeated detach from fullscreen restores QC's original content, geometry and native controls.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator DetachRestoresNativePresentationAcrossRepeatedAttachment()
        {
            for (int cycle = 0; cycle < 2; cycle++)
            {
                var geometry = new Geometry(_container);
                var controls = _container.GetComponentsInChildren<Behaviour>(true)
                    .Where(item => item is DraggableUI || item is ResizableUI).ToDictionary(item => item, item => item.enabled);
                Control("Fullscreen").onClick.Invoke();
                yield return Settle();
                Assert.That(controls.Keys.All(item => !item.enabled), Is.True);
                _panel.Detach();
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.That(_panel.Connected, Is.False);
                Assert.That(_scroll.content, Is.SameAs(_nativeContent));
                Assert.That(_nativeContent.gameObject.activeSelf, Is.EqualTo(_nativeContentActive));
                Assert.That(_viewportFrame.offsetMin, Is.EqualTo(_viewportMin));
                Assert.That(_viewportFrame.offsetMax, Is.EqualTo(_viewportMax));
                foreach (var surface in _nativeSurfaceColours) Assert.That(surface.Key.color, Is.EqualTo(surface.Value), "Detach restores the native shell colour.");
                geometry.AssertRestored(_container);
                foreach (var item in controls) Assert.That(item.Key.enabled, Is.EqualTo(item.Value));
                Assert.That(_console.GetComponentsInChildren<Transform>(true).Any(item => item.name == "UI_Diagnostics_DiagnosticsControls" || item.name == "UI_Diagnostics_DiagnosticsVirtualHistory"), Is.False);
                _panel.Attach(_service);
                yield return Settle();
                Assert.That(_panel.Connected, Is.True);
                Assert.That(_console.GetComponentsInChildren<Transform>(true).Count(item => item.name == "UI_Diagnostics_DiagnosticsControls"), Is.EqualTo(1));
            }
        }

        /// <summary>The real uGUI slider supports pointer dragging and keyboard navigation without fading metric text or handles.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator MetricsTransparencySliderChangesOnlyBackgroundWithPointerAndKeyboard()
        {
            Control("Overlay").onClick.Invoke();
            yield return Settle();
            var slider = TransparencySlider();
            var row = (RectTransform)slider.transform.parent;
            Assert.That(row.name, Is.EqualTo("UI_Diagnostics_OverlayTransparencyControls"));
            Assert.That(row.parent, Is.SameAs(Field<RectTransform>("_content")));
            Assert.That(row.anchoredPosition.y, Is.EqualTo(0).Within(.01f), "The slider is the first Metrics entry.");
            Assert.That(slider.minValue, Is.EqualTo(0)); Assert.That(slider.maxValue, Is.EqualTo(100)); Assert.That(slider.wholeNumbers, Is.True);
            Assert.That(slider.gameObject.activeInHierarchy && slider.interactable, Is.True);
            var overlay = Field<RectTransform>("_overlay");
            var colours = overlay.GetComponentsInChildren<Graphic>(true).Where(graphic => graphic.transform != overlay).ToDictionary(graphic => graphic, graphic => graphic.color);
            Assert.That(colours.Keys.OfType<TextMeshProUGUI>(), Is.Not.Empty, "The preservation assertion must include actual metric text.");
            Assert.That(colours.Keys.OfType<Image>().Count(), Is.GreaterThanOrEqualTo(2), "Both overlay handles must be included.");
            Assert.That(overlay.GetComponent<Image>().color.a, Is.EqualTo(.88f).Within(.0001f));

            DragTransparency(slider, 1);
            AssertTransparency(100, colours);
            DragTransparency(slider, 0);
            AssertTransparency(0, colours);
            DragTransparency(slider, .75f);
            AssertTransparency(75, colours);
            int revision = _service.Revision;
            MoveTransparency(slider, MoveDirection.Left);
            AssertTransparency(74, colours);
            Assert.That(_service.Revision, Is.EqualTo(revision + 1), "One keyboard step saves once through the existing service.");

            Control("Logs").onClick.Invoke();
            yield return Settle();
            Assert.That(slider.gameObject.activeInHierarchy, Is.False, "The Metrics slider must not overlay another view.");
            Control("Overlay").onClick.Invoke();
            yield return Settle();
            Assert.That(TransparencySlider(), Is.SameAs(slider));
            Assert.That(slider.gameObject.activeInHierarchy, Is.True);
            AssertTransparency(74, colours);

            _service.Preferences.OverlayAutoSize = false;
            _service.Preferences.OverlayPosition = new Vector2(-120, -80);
            _service.Save();
            yield return Settle();
            _scroll.verticalNormalizedPosition = 0;
            yield return Settle();
            var reset = _panel.GetComponentsInChildren<Button>().Single(button =>
                button.GetComponentInChildren<TextMeshProUGUI>()?.text == "Reset performance box size and position");
            reset.onClick.Invoke();
            Assert.That(_service.Preferences.OverlayAutoSize, Is.True);
            AssertTransparency(74, colours);
        }

        /// <summary>Repeated ownership changes recreate one slider, retain saved transparency and release its old UI.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator TransparencySurvivesDetachAndReattachWithoutDuplicateControls()
        {
            Control("Overlay").onClick.Invoke();
            yield return Settle();
            DragTransparency(TransparencySlider(), .63f);
            for (int cycle = 0; cycle < 2; cycle++)
            {
                var oldSlider = TransparencySlider();
                _panel.Detach();
                yield return null;
                Assert.That(oldSlider == null, Is.True, "Detaching destroys the owned slider.");
                Assert.That(_panel.GetComponentsInChildren<Slider>(true).Any(item => item.name == "UI_Diagnostics_BackgroundTransparency"), Is.False);
                Assert.That(new BrickSettingsStore(_directory).Load<DiagnosticsPreferences>(DiagnosticsBrick.PackageId).OverlayBackgroundTransparency, Is.EqualTo(63));
                _panel.Attach(_service);
                Control("Overlay").onClick.Invoke();
                yield return Settle();
                var slider = TransparencySlider();
                Assert.That(slider.value, Is.EqualTo(63));
                Assert.That(Field<RectTransform>("_overlay").GetComponent<Image>().color.a, Is.EqualTo(.37f).Within(.0001f));
                Assert.That(_panel.GetComponentsInChildren<Transform>(true).Count(item => item.name == "UI_Diagnostics_OverlayTransparencyControls"), Is.EqualTo(1));
                int revision = _service.Revision;
                MoveTransparency(slider, MoveDirection.Right);
                Assert.That(slider.value, Is.EqualTo(64));
                Assert.That(_service.Revision, Is.EqualTo(revision + 1), "Reattachment must not duplicate the save listener.");
                MoveTransparency(slider, MoveDirection.Left);
                Assert.That(slider.value, Is.EqualTo(63));
            }
        }

        /// <summary>Uses TMP's actual pointer and keyboard paths to copy literal output and paste into the existing command input.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator TextSelectionCopiesLiteralOutputWithoutEditingOrExecutingCommands()
        {
            string clipboard = GUIUtility.systemCopyBuffer;
            int invocations = 0;
            Action<string> invoked = _ => invocations++;
            _console.OnInvoke += invoked;
            try
            {
                string message = "drag-copy\n<b>literal tags</b>\n" + new string('x', 20000) + "\nlast line";
                _service.Capture(new ForgeLogMessage(message, FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Selection" }));
                _service.Capture(new ForgeLogMessage("hidden developer record", FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.DEVELOPER, new[] { "Selection" }));
                _service.Tick();
                yield return Settle();
                _console.OverrideConsoleInput("existing command draft", false);
                var originalKeys = _console.KeyConfig;
                Control("Select text").onClick.Invoke();
                yield return Settle();
                var output = SelectionInput();
                string snapshot = output.text;
                Assert.That(snapshot, Does.Contain(message));
                Assert.That(snapshot, Does.Not.Contain("hidden developer record"));
                Assert.That(snapshot.Length, Is.GreaterThan(16383), "The fixture crosses TMP's first glyph submesh boundary.");
                Assert.That(output.readOnly && !output.richText && !output.textComponent.richText, Is.True);
                Assert.That(output.isFocused, Is.True);
                Assert.That(output.GetComponentInChildren<TMP_SelectionCaret>(true), Is.Not.Null,
                    "First use must initialize the real selection renderer before text is highlighted.");
                AssertSelectionKeysMasked(originalKeys);
                Assert.That(_scroll.enabled, Is.False);
                Assert.That(Field<RectTransform>("_content").gameObject.activeSelf, Is.False);

                DragSelection(output, snapshot.IndexOf("drag-copy", StringComparison.Ordinal), "drag-copy".Length);
                output.ProcessEvent(Event.KeyboardEvent("^c"));
                Assert.That(GUIUtility.systemCopyBuffer, Is.EqualTo("drag-copy"), "Pointer dragging must select the intended source substring.");
                yield return null;
                Canvas.ForceUpdateCanvases();
                var highlightMesh = output.GetComponentInChildren<TMP_SelectionCaret>(true).canvasRenderer.GetMesh();
                Assert.That(highlightMesh, Is.Not.Null);
                Assert.That(highlightMesh.vertexCount, Is.GreaterThan(0), "A copied range must also have a visible selection highlight.");

                // Scrollbar pointer input must leave TMP selected; otherwise Ctrl+C becomes QC's cancel shortcut.
                var bar = output.verticalScrollbar;
                var raycaster = bar.GetComponentInParent<GraphicRaycaster>();
                Vector2 barStart = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera, bar.handleRect.TransformPoint(bar.handleRect.rect.center));
                var barPointer = new PointerEventData(_eventSystem.GetComponent<EventSystem>())
                {
                    button = PointerEventData.InputButton.Left, position = barStart,
                    pointerPressRaycast = new RaycastResult { gameObject = bar.gameObject, module = raycaster, screenPosition = barStart }
                };
                ExecuteEvents.Execute(bar.gameObject, barPointer, ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(bar.gameObject, barPointer, ExecuteEvents.initializePotentialDrag);
                ExecuteEvents.Execute(bar.gameObject, barPointer, ExecuteEvents.beginDragHandler);
                barPointer.position += Vector2.down * 30;
                ExecuteEvents.Execute(bar.gameObject, barPointer, ExecuteEvents.dragHandler);
                ExecuteEvents.Execute(bar.gameObject, barPointer, ExecuteEvents.endDragHandler);
                ExecuteEvents.Execute(bar.gameObject, barPointer, ExecuteEvents.pointerUpHandler);
                yield return Settle();
                Assert.That(_eventSystem.GetComponent<EventSystem>().currentSelectedGameObject, Is.SameAs(output.gameObject));
                Assert.That(output.isFocused, Is.True);
                AssertSelectionKeysMasked(originalKeys);
                GUIUtility.systemCopyBuffer = "scrollbar must preserve the selected range";
                output.ProcessEvent(Event.KeyboardEvent("^c"));
                Assert.That(GUIUtility.systemCopyBuffer, Is.EqualTo("drag-copy"));

                output.ProcessEvent(Event.KeyboardEvent("^a"));
                output.ProcessEvent(Event.KeyboardEvent("^c"));
                Assert.That(GUIUtility.systemCopyBuffer, Is.EqualTo(snapshot));
                foreach (string key in new[] { "x", "backspace", "delete", "^v", "^x", "up", "down", "tab", "return" })
                    output.ProcessEvent(Event.KeyboardEvent(key));
                yield return Settle();
                Assert.That(output.text, Is.EqualTo(snapshot), "Typing, cut, paste, deletion and navigation cannot edit read-only output.");
                Assert.That(_input.text, Is.EqualTo("existing command draft"));
                Assert.That(invocations, Is.Zero);
                AssertSelectionKeysMasked(originalKeys);

                _console.FocusConsoleInput();
                yield return Settle();
                Assert.That(_console.KeyConfig, Is.SameAs(originalKeys), "Returning to the native input restores its exact key configuration.");
                GUIUtility.systemCopyBuffer = "GeurtsGameForge.Diagnostics.Help";
                _input.ProcessEvent(Event.KeyboardEvent("^a"));
                _input.ProcessEvent(Event.KeyboardEvent("^v"));
                yield return Settle();
                Assert.That(_input.text, Is.EqualTo(GUIUtility.systemCopyBuffer));
                Assert.That(invocations, Is.Zero, "Pasting a command must leave it as an unsubmitted native draft.");
                Assert.That(output.text, Is.EqualTo(snapshot));
                Control("Select text").onClick.Invoke();
                yield return Settle();
                AssertSelectionEnded(originalKeys);
                Assert.That(_input.text, Is.EqualTo("GeurtsGameForge.Diagnostics.Help"));
            }
            finally
            {
                GUIUtility.systemCopyBuffer = clipboard;
                _console.OnInvoke -= invoked;
            }
        }

        /// <summary>New capture and pause preserve a stable snapshot; only visible scope changes or allowed responses dismiss it.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator TextSelectionSnapshotTracksVisibleScopeWithoutFreezingCapture()
        {
            _service.Capture(new ForgeLogMessage("snapshot original", FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Selection" }));
            _service.Tick();
            yield return Settle();
            var originalKeys = _console.KeyConfig;
            Control("Select text").onClick.Invoke();
            yield return Settle();
            var output = SelectionInput();
            string snapshot = output.text;
            _service.Capture(new ForgeLogMessage("captured while selecting", FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Selection" }));
            _service.Tick();
            yield return Settle();
            Assert.That(output.text, Is.EqualTo(snapshot));
            Assert.That(_service.ReadPage().Any(row => row.Record.Message == "captured while selecting"), Is.True);
            _service.PauseDisplay(true);
            _service.Response("hidden developer response", FORGE_AUDIENCE.DEVELOPER);
            yield return Settle();
            Assert.That(Field<bool>("_selectingText"), Is.True);
            Assert.That(output.text, Is.EqualTo(snapshot));
            Assert.That(_service.DisplayPaused, Is.True);
            _service.Response("allowed player response", FORGE_AUDIENCE.PLAYER);
            yield return Settle();
            AssertSelectionEnded(originalKeys);
            Assert.That(_service.DisplayPaused, Is.True, "Showing an allowed response must not resume ordinary log display.");
            Assert.That(_service.ReadPage().Any(row => row.Record.Message == "allowed player response"), Is.True);

            Control("Select text").onClick.Invoke();
            yield return Settle();
            _service.Preferences.Player.Warning = false;
            _service.Save();
            yield return Settle();
            AssertSelectionEnded(originalKeys);
            Control("Select text").onClick.Invoke();
            yield return Settle();
            Control("Developer").onClick.Invoke();
            yield return Settle();
            AssertSelectionEnded(originalKeys);
            Assert.That(_service.Preferences.LastTab, Is.EqualTo(FORGE_AUDIENCE.DEVELOPER));
        }

        /// <summary>Paging, close and teardown release selection ownership without duplicating input fields or retaining key overrides.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator TextSelectionPagingCloseAndDetachRestoreNativeOwnership()
        {
            _service.SetHistoryLimit(1);
            foreach (string message in new[] { "older selection page", "newer selection page" })
                _service.Capture(new ForgeLogMessage(message, FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Selection" }));
            _service.Tick();
            yield return Settle();
            var originalKeys = _console.KeyConfig;
            Control("Select text").onClick.Invoke();
            yield return Settle();
            Assert.That(SelectionInput().text, Does.Contain("newer selection page"));
            Control("Older").onClick.Invoke();
            yield return Settle();
            AssertSelectionEnded(originalKeys);
            Control("Select text").onClick.Invoke();
            yield return Settle();
            Assert.That(SelectionInput().text, Does.Contain("older selection page"));
            Control("Latest").onClick.Invoke();
            yield return Settle();
            AssertSelectionEnded(originalKeys);

            Control("Select text").onClick.Invoke();
            yield return Settle();
            _console.Deactivate();
            yield return null;
            Assert.That(_console.KeyConfig, Is.SameAs(originalKeys));
            Assert.That(Field<bool>("_selectingText"), Is.False);
            _console.Activate(false);
            yield return Settle();
            AssertSelectionEnded(originalKeys);
            for (int cycle = 0; cycle < 2; cycle++)
            {
                Control("Select text").onClick.Invoke();
                yield return Settle();
                var oldOutput = SelectionInput();
                AssertSelectionKeysMasked(originalKeys);
                _panel.Detach();
                yield return null;
                Assert.That(_console.KeyConfig, Is.SameAs(originalKeys));
                Assert.That(oldOutput == null, Is.True, "The owned snapshot input must be destroyed on detach.");
                Assert.That(_scroll.enabled, Is.True);
                Assert.That(_scroll.content, Is.SameAs(_nativeContent));
                _panel.Attach(_service);
                yield return Settle();
                Control("Select text").onClick.Invoke();
                yield return Settle();
                Assert.That(_panel.GetComponentsInChildren<TMP_InputField>(true).Count(item => item.name == "UI_Diagnostics_DiagnosticsSelectableOutput"), Is.EqualTo(1));
                Control("Select text").onClick.Invoke();
                yield return Settle();
                AssertSelectionEnded(originalKeys);
            }
        }

        /// <summary>Rejects a TMP highlight mesh beyond its safe capacity with visible recovery guidance instead of truncated text.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator OversizedSelectionExplainsRecoveryAndRestoresHistory()
        {
            _service.SetHistoryLimit(1);
            string message = string.Concat(Enumerable.Repeat("selection line\n", 12001));
            _service.Capture(new ForgeLogMessage(message, FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Selection" }));
            _service.Tick();
            yield return Settle();
            var originalKeys = _console.KeyConfig;
            Control("Select text").onClick.Invoke();
            yield return Settle();
            AssertSelectionEnded(originalKeys);
            Assert.That(Field<TextMeshProUGUI>("_viewHint").text, Does.Contain("lower the loaded log limit"));
            Assert.That(_service.ReadPage().Single().Record.Message, Is.EqualTo(message), "The selection guard must never truncate retained output.");
            _service.Capture(new ForgeLogMessage("smaller page", FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Selection" }));
            _service.Tick();
            yield return Settle();
            Control("Select text").onClick.Invoke();
            yield return Settle();
            Assert.That(Field<bool>("_selectingText"), Is.True, "The user can retry with a smaller page.");
            Assert.That(SelectionInput().text, Does.Contain("smaller page"));
        }

        /// <summary>Wrapping after a narrower window must recheck the highlight-mesh capacity before selection renders.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest]
        public IEnumerator NarrowingSelectedOutputRechecksRenderedLineCapacity()
        {
            _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 1100);
            _service.SetHistoryLimit(1);
            string message = string.Concat(Enumerable.Repeat(new string('m', 45) + "\n", 6500));
            _service.Capture(new ForgeLogMessage(message, FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "Selection" }));
            _service.Tick();
            yield return Settle();
            var originalKeys = _console.KeyConfig;
            Control("Select text").onClick.Invoke();
            yield return Settle();
            Assert.That(Field<bool>("_selectingText"), Is.True, "The wide snapshot must begin below the rendered-line limit.");
            SelectionInput().ProcessEvent(Event.KeyboardEvent("^a"));
            SelectionInput().ForceLabelUpdate();
            yield return null;
            _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 520);
            yield return null;
            yield return Settle();
            Assert.That(Field<bool>("_selectingText"), Is.True, "Height-only resizing keeps the valid selected page without scrollbar rebuild errors.");
            _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 480);
            // Allow normal LateUpdate capacity handling before forcing any canvas render.
            yield return null;
            yield return Settle();
            AssertSelectionEnded(originalKeys);
            Assert.That(Field<TextMeshProUGUI>("_viewHint").text, Does.Contain("lower the loaded log limit"));
            Assert.That(_service.ReadPage().Single().Record.Message, Is.EqualTo(message));
        }

        /// <summary>Locates the Diagnostics selectable output in the fixture panel.</summary>
        /// <returns>The selectable output field.</returns>
        private TMP_InputField SelectionInput() => _panel.GetComponentsInChildren<TMP_InputField>(true).Single(item => item.name == "UI_Diagnostics_DiagnosticsSelectableOutput");

        /// <summary>Checks that selection cleared and original keys, scrolling and output were restored.</summary>
        /// <param name="originalKeys">Native key configuration before selection.</param>
        private void AssertSelectionEnded(QuantumKeyConfig originalKeys)
        {
            Assert.That(Field<bool>("_selectingText"), Is.False);
            Assert.That(SelectionInput().gameObject.activeSelf, Is.False);
            Assert.That(_console.KeyConfig, Is.SameAs(originalKeys));
            Assert.That(_scroll.enabled, Is.True);
            Assert.That(Field<RectTransform>("_content").gameObject.activeSelf, Is.True);
        }

        /// <summary>Checks that text selection masks native command keys while retaining window shortcuts.</summary>
        /// <param name="originalKeys">Native key configuration before selection.</param>
        private void AssertSelectionKeysMasked(QuantumKeyConfig originalKeys)
        {
            var keys = _console.KeyConfig;
            Assert.That(keys, Is.Not.SameAs(originalKeys));
            Assert.That(keys.SubmitCommandKey, Is.EqualTo(KeyCode.None));
            Assert.That(keys.NextCommandKey, Is.EqualTo(KeyCode.None));
            Assert.That(keys.PreviousCommandKey, Is.EqualTo(KeyCode.None));
            Assert.That(keys.SelectNextSuggestionKey.Key, Is.EqualTo(KeyCode.None));
            Assert.That(keys.SelectPreviousSuggestionKey.Key, Is.EqualTo(KeyCode.None));
            Assert.That(keys.DeleteWordBeforeCursorKey.Key, Is.EqualTo(KeyCode.None));
            Assert.That(keys.CancelActionsKey.Key, Is.EqualTo(KeyCode.None), "Ctrl+C must copy without cancelling native command actions.");
            Assert.That(keys.ShowConsoleKey, Is.EqualTo(originalKeys.ShowConsoleKey));
            Assert.That(keys.HideConsoleKey, Is.EqualTo(originalKeys.HideConsoleKey));
            Assert.That(keys.ToggleConsoleVisibilityKey, Is.EqualTo(originalKeys.ToggleConsoleVisibilityKey));
            Assert.That(keys.ZoomInKey, Is.EqualTo(originalKeys.ZoomInKey));
            Assert.That(keys.ZoomOutKey, Is.EqualTo(originalKeys.ZoomOutKey));
        }

        /// <summary>Dispatches a pointer drag between two character positions in the selectable output.</summary>
        /// <param name="output">Selectable text field.</param>
        /// <param name="startIndex">Source index of the first character.</param>
        /// <param name="length">Number of characters in the requested range.</param>
        private void DragSelection(TMP_InputField output, int startIndex, int length)
        {
            var text = output.textComponent;
            text.ForceMeshUpdate();
            var first = text.textInfo.characterInfo.First(item => item.index == startIndex);
            var last = text.textInfo.characterInfo.First(item => item.index == startIndex + length - 1);
            var raycaster = output.GetComponentInParent<GraphicRaycaster>();
            Vector2 start = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera, text.transform.TransformPoint(
                new Vector3(Mathf.Lerp(first.origin, first.xAdvance, .1f), (first.ascender + first.descender) * .5f, 0)));
            Vector2 end = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera, text.transform.TransformPoint(
                new Vector3(Mathf.Lerp(last.origin, last.xAdvance, .9f), (last.ascender + last.descender) * .5f, 0)));
            var pointer = new PointerEventData(_eventSystem.GetComponent<EventSystem>())
            {
                button = PointerEventData.InputButton.Left, position = start,
                pointerPressRaycast = new RaycastResult { gameObject = output.gameObject, module = raycaster, screenPosition = start },
                pointerCurrentRaycast = new RaycastResult { gameObject = output.gameObject, module = raycaster, screenPosition = start }
            };
            Assert.That(ExecuteEvents.ExecuteHierarchy(text.gameObject, pointer, ExecuteEvents.pointerDownHandler), Is.SameAs(output.gameObject));
            Assert.That(ExecuteEvents.GetEventHandler<IDragHandler>(text.gameObject), Is.SameAs(output.gameObject),
                "Text dragging must reach TMP instead of the native parent ScrollRect.");
            ExecuteEvents.Execute(output.gameObject, pointer, ExecuteEvents.beginDragHandler);
            pointer.delta = end - start; pointer.position = end;
            Assert.That(ExecuteEvents.Execute(output.gameObject, pointer, ExecuteEvents.dragHandler), Is.True);
            ExecuteEvents.Execute(output.gameObject, pointer, ExecuteEvents.endDragHandler);
            ExecuteEvents.Execute(output.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        }

        /// <summary>Locates the owning Diagnostics background transparency control.</summary>
        /// <returns>The background transparency slider.</returns>
        private Slider TransparencySlider() => _panel.GetComponentsInChildren<Slider>(true).Single(item => item.name == "UI_Diagnostics_BackgroundTransparency");

        /// <summary>Checks stored transparency, immediate alpha, and unchanged colours of other controls.</summary>
        /// <param name="value">Expected percentage.</param>
        /// <param name="colours">Original colours of the controls under comparison.</param>
        private void AssertTransparency(float value, Dictionary<Graphic, Color> colours)
        {
            Assert.That(_service.Preferences.OverlayBackgroundTransparency, Is.EqualTo(value));
            Assert.That(Field<RectTransform>("_overlay").GetComponent<Image>().color.a, Is.EqualTo(1 - value / 100).Within(.0001f), "Background alpha changes immediately, without waiting for a refresh frame.");
            foreach (var colour in colours) Assert.That(colour.Key.color, Is.EqualTo(colour.Value), colour.Key.name + " must retain its text/handle colour.");
            Assert.That(new BrickSettingsStore(_directory).Load<DiagnosticsPreferences>(DiagnosticsBrick.PackageId).OverlayBackgroundTransparency, Is.EqualTo(value), "The slider must persist through the shared settings store.");
            Assert.That(TransparencySlider().transform.parent.GetComponentsInChildren<TextMeshProUGUI>(true).Any(label => label.text.Contains(value.ToString("0") + "%")), Is.True);
        }

        /// <summary>Dispatches a pointer drag to the requested position on the slider track.</summary>
        /// <param name="slider">Background transparency control.</param>
        /// <param name="fraction">Target fraction of the track.</param>
        private void DragTransparency(Slider slider, float fraction)
        {
            var track = (RectTransform)slider.handleRect.parent;
            var raycaster = slider.GetComponentInParent<GraphicRaycaster>();
            var camera = raycaster.eventCamera;
            Vector2 start = RectTransformUtility.WorldToScreenPoint(camera, slider.handleRect.TransformPoint(slider.handleRect.rect.center));
            Vector2 end = RectTransformUtility.WorldToScreenPoint(camera, track.TransformPoint(new Vector3(Mathf.Lerp(track.rect.xMin, track.rect.xMax, fraction), track.rect.center.y, 0)));
            var pointer = new PointerEventData(_eventSystem.GetComponent<EventSystem>())
            {
                button = PointerEventData.InputButton.Left, position = start,
                pointerPressRaycast = new RaycastResult { gameObject = slider.gameObject, module = raycaster, screenPosition = start },
                pointerCurrentRaycast = new RaycastResult { gameObject = slider.gameObject, module = raycaster, screenPosition = start }
            };
            Assert.That(ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.pointerDownHandler), Is.True);
            ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.initializePotentialDrag);
            pointer.delta = end - start; pointer.position = end;
            Assert.That(ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.dragHandler), Is.True);
            ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        }

        /// <summary>Dispatches a directional move through the selected slider's EventSystem handler.</summary>
        /// <param name="slider">Background transparency control.</param>
        /// <param name="direction">Requested navigation direction.</param>
        private void MoveTransparency(Slider slider, MoveDirection direction)
        {
            var system = _eventSystem.GetComponent<EventSystem>();
            system.SetSelectedGameObject(slider.gameObject);
            var move = new AxisEventData(system) { moveDir = direction, moveVector = direction == MoveDirection.Left ? Vector2.left : Vector2.right };
            Assert.That(ExecuteEvents.Execute(system.currentSelectedGameObject, move, ExecuteEvents.moveHandler), Is.True);
        }

        /// <summary>Lets normal frame work and canvas layout settle before assertions.</summary>
        /// <returns>A coroutine yielding through the fixture's settling interval.</returns>
        private static IEnumerator Settle()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return new WaitForSecondsRealtime(.25f);
            Canvas.ForceUpdateCanvases();
            yield return null;
        }

        /// <summary>Reads a private field from the owned Diagnostics panel for an assertion.</summary>
        /// <typeparam name="T">Expected field type.</typeparam>
        /// <param name="name">Exact field name.</param>
        /// <returns>The current field value.</returns>
        private T Field<T>(string name) => (T)typeof(DiagnosticsConsolePanel).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_panel);
        /// <summary>Looks up a Diagnostics button by its registered key.</summary>
        /// <param name="key">Control key used by the fixture.</param>
        /// <returns>The registered button.</returns>
        private Button Control(string key) => Field<Dictionary<string, Button>>("_controls")[key];
        /// <summary>Checks overlay order relative to the console under their shared parent.</summary>
        /// <param name="behind">Whether the overlay should be behind the console.</param>
        private void AssertOverlayLayer(bool behind)
        {
            var overlay = Field<RectTransform>("_overlay");
            Assert.That(overlay.parent, Is.SameAs(_container.parent));
            Assert.That(overlay.GetSiblingIndex() < _container.GetSiblingIndex(), Is.EqualTo(behind),
                behind ? "The fullscreen console must cover the performance overlay so saved oversized overlays cannot obstruct its controls."
                    : "Windowed or closed QC must leave the performance overlay and its handles above the container.");
        }
        /// <summary>Checks that each control is a descendant of its required Diagnostics group.</summary>
        /// <param name="group">Expected owner group.</param>
        /// <param name="keys">Controls to check.</param>
        private void AssertGroup(string group, params string[] keys)
        {
            foreach (string key in keys)
                Assert.That(Control(key).GetComponentsInParent<RectTransform>(true).Any(item => item.name == "UI_Diagnostics_" + string.Concat(System.Text.RegularExpressions.Regex.Split(group, "[^A-Za-z0-9]+").Where(word => word.Length > 0).Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1)))), Is.True, key + " belongs under " + group);
        }
        /// <summary>Checks the selected button's label colour through its Text Mesh Pro component.</summary>
        /// <param name="button">Selected control under test.</param>
        private static void AssertGreenSelection(Button button)
        {
            Color color = button.GetComponentInChildren<TextMeshProUGUI>().color;
            Assert.That(color.g, Is.GreaterThan(color.r + .1f), button.name + " selection should have a visible green accent.");
            Assert.That(color.g, Is.GreaterThan(color.b + .1f));
        }
        /// <summary>Checks usable viewport height, complete labels, and nonoverlapping control rectangles.</summary>
        private void AssertUsableLayout()
        {
            var header = Field<RectTransform>("_header");
            var buttons = Field<Dictionary<string, Button>>("_controls").Values.ToArray();
            Assert.That(header.GetComponent<LayoutElement>().ignoreLayout, Is.True);
            Assert.That(_scroll.viewport.rect.height, Is.GreaterThan(30), "A usable log viewport must remain below the toolbar.");
            AssertInside(header, _container, "Header");
            AssertInside((RectTransform)_input.transform, _container, "Native command input");
            AssertDisjoint(header, _scroll.viewport, "Header and log viewport");
            AssertDisjoint(header, (RectTransform)_input.transform, "Header and command input");
            AssertDisjoint(_scroll.viewport, (RectTransform)_input.transform, "Log viewport and command input");
            if (_scroll.verticalScrollbar)
            {
                var scrollbar = (RectTransform)_scroll.verticalScrollbar.transform;
                AssertInside(scrollbar, _container, "Native scrollbar");
                AssertDisjoint(header, scrollbar, "Header and native scrollbar");
            }
            foreach (Button button in buttons)
            {
                AssertInside((RectTransform)button.transform, header, button.name);
                Assert.That(((RectTransform)button.transform).rect.height, Is.GreaterThanOrEqualTo(20), button.name + " remains clickable.");
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                label.ForceMeshUpdate();
                Assert.That(label.isTextOverflowing, Is.False, button.name + " must show its complete control label.");
            }
            foreach (var label in header.GetComponentsInChildren<TextMeshProUGUI>())
            {
                label.ForceMeshUpdate();
                AssertInside((RectTransform)label.transform, header, label.name);
                Assert.That(label.isTextOverflowing, Is.False, label.name + " must show its complete explanation.");
            }
            for (int first = 0; first < buttons.Length; first++)
                for (int second = first + 1; second < buttons.Length; second++)
                    AssertDisjoint((RectTransform)buttons[first].transform, (RectTransform)buttons[second].transform,
                        buttons[first].name + " and " + buttons[second].name);
        }
        /// <summary>Checks that the two controls do not overlap in canvas coordinates.</summary>
        /// <param name="first">First control rectangle.</param>
        /// <param name="second">Second control rectangle.</param>
        /// <param name="message">Failure context for the pair.</param>
        private void AssertDisjoint(RectTransform first, RectTransform second, string message)
        {
            Rect a = Bounds(first, _canvas), b = Bounds(second, _canvas);
            float x = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float y = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            Assert.That(x <= .5f || y <= .5f, Is.True, message + " overlap: " + a + " / " + b);
        }
        /// <summary>Checks that the item stays inside the parent's bounds.</summary>
        /// <param name="item">Control rectangle under test.</param>
        /// <param name="parent">Expected containing rectangle.</param>
        /// <param name="message">Failure context for the control.</param>
        private static void AssertInside(RectTransform item, RectTransform parent, string message)
        {
            Rect bounds = Bounds(item, parent), allowed = parent.rect;
            Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(allowed.xMin - 1), message);
            Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(allowed.yMin - 1), message);
            Assert.That(bounds.xMax, Is.LessThanOrEqualTo(allowed.xMax + 1), message);
            Assert.That(bounds.yMax, Is.LessThanOrEqualTo(allowed.yMax + 1), message);
        }
        /// <summary>Projects the control's corners into the reference transform's coordinates.</summary>
        /// <param name="item">Control to measure.</param>
        /// <param name="relativeTo">Coordinate reference.</param>
        /// <returns>The enclosing bounds in the reference coordinates.</returns>
        private static Rect Bounds(RectTransform item, RectTransform relativeTo)
        {
            var corners = new Vector3[4];
            item.GetWorldCorners(corners);
            Vector2 min = relativeTo.InverseTransformPoint(corners[0]), max = min;
            foreach (Vector3 corner in corners)
            {
                Vector2 point = relativeTo.InverseTransformPoint(corner);
                min = Vector2.Min(min, point); max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        private readonly struct Geometry
        {
            private readonly Vector2 _min, _max, _pivot, _offsetMin, _offsetMax;
            private readonly Vector3 _scale;
            /// <summary>Captures anchors, pivot, offsets and scale before the fixture changes geometry.</summary>
            /// <param name="rect">Rectangle whose geometry is recorded.</param>
            internal Geometry(RectTransform rect)
            { _min = rect.anchorMin; _max = rect.anchorMax; _pivot = rect.pivot; _offsetMin = rect.offsetMin; _offsetMax = rect.offsetMax; _scale = rect.localScale; }
            /// <summary>Checks that a rectangle returns to its captured anchors, pivot, offsets and scale.</summary>
            /// <param name="rect">Rectangle after the restore action.</param>
            internal void AssertRestored(RectTransform rect)
            {
                Assert.That(rect.anchorMin, Is.EqualTo(_min)); Assert.That(rect.anchorMax, Is.EqualTo(_max));
                Assert.That(rect.pivot, Is.EqualTo(_pivot)); Assert.That(rect.offsetMin, Is.EqualTo(_offsetMin));
                Assert.That(rect.offsetMax, Is.EqualTo(_offsetMax)); Assert.That(rect.localScale, Is.EqualTo(_scale));
            }
        }
    }
}
