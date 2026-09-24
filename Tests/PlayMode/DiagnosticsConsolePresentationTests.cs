// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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

        /// <summary>Loads only the host's licensed prefab; no vendor fixture is copied into the package.</summary>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if !UNITY_EDITOR
            Assert.Ignore("This prefab-loading fixture runs in Editor Play Mode. Standalone validation uses an explicitly prepared licensed scene.");
            yield break;
#else
            BrickHost.Shutdown();
            yield return null;
            Assert.That(Object.FindObjectsByType<QuantumConsole>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty,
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
#endif
        }

        /// <summary>Releases only test-owned objects and its fresh temporary settings/history directory.</summary>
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
        [UnityTest]
        public IEnumerator GroupsChannelsAndActionsPreserveServiceBehavior()
        {
            AssertGroup("Channel", "Player", "Developer");
            AssertGroup("Window controls", "Fullscreen");
            Assert.That(Control("Player").transform.parent.GetComponentsInChildren<Button>().Length, Is.EqualTo(2),
                "The channel group contains only the two audience choices.");
            AssertGroup("Views", "Logs", "Topics", "Health", "Inspect", "Overlay", "History", "Session");
            AssertGroup("Log actions", "Pause/resume", "Older", "Newer", "Latest", "Help");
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
            _console.Activate(false);
            yield return Settle();
            AssertOverlayLayer(true);
            AssertUsableLayout();
            Control("Fullscreen").onClick.Invoke();
            yield return Settle();
            AssertOverlayLayer(false);
        }

        /// <summary>Checks repeated detach from fullscreen restores QC's original content, geometry and native controls.</summary>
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
                Assert.That(_console.GetComponentsInChildren<Transform>(true).Any(item => item.name == "Diagnostics controls" || item.name == "Diagnostics virtual history"), Is.False);
                _panel.Attach(_service);
                yield return Settle();
                Assert.That(_panel.Connected, Is.True);
                Assert.That(_console.GetComponentsInChildren<Transform>(true).Count(item => item.name == "Diagnostics controls"), Is.EqualTo(1));
            }
        }

        /// <summary>The real uGUI slider supports pointer dragging and keyboard navigation without fading metric text or handles.</summary>
        [UnityTest]
        public IEnumerator MetricsTransparencySliderChangesOnlyBackgroundWithPointerAndKeyboard()
        {
            Control("Overlay").onClick.Invoke();
            yield return Settle();
            var slider = TransparencySlider();
            var row = (RectTransform)slider.transform.parent;
            Assert.That(row.name, Is.EqualTo("Overlay transparency controls"));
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
                Assert.That(_panel.GetComponentsInChildren<Slider>(true).Any(item => item.name == "Background transparency"), Is.False);
                Assert.That(new BrickSettingsStore(_directory).Load<DiagnosticsPreferences>(DiagnosticsBrick.PackageId).OverlayBackgroundTransparency, Is.EqualTo(63));
                _panel.Attach(_service);
                Control("Overlay").onClick.Invoke();
                yield return Settle();
                var slider = TransparencySlider();
                Assert.That(slider.value, Is.EqualTo(63));
                Assert.That(Field<RectTransform>("_overlay").GetComponent<Image>().color.a, Is.EqualTo(.37f).Within(.0001f));
                Assert.That(_panel.GetComponentsInChildren<Transform>(true).Count(item => item.name == "Overlay transparency controls"), Is.EqualTo(1));
                int revision = _service.Revision;
                MoveTransparency(slider, MoveDirection.Right);
                Assert.That(slider.value, Is.EqualTo(64));
                Assert.That(_service.Revision, Is.EqualTo(revision + 1), "Reattachment must not duplicate the save listener.");
                MoveTransparency(slider, MoveDirection.Left);
                Assert.That(slider.value, Is.EqualTo(63));
            }
        }

        private Slider TransparencySlider() => _panel.GetComponentsInChildren<Slider>(true).Single(item => item.name == "Background transparency");

        private void AssertTransparency(float value, Dictionary<Graphic, Color> colours)
        {
            Assert.That(_service.Preferences.OverlayBackgroundTransparency, Is.EqualTo(value));
            Assert.That(Field<RectTransform>("_overlay").GetComponent<Image>().color.a, Is.EqualTo(1 - value / 100).Within(.0001f), "Background alpha changes immediately, without waiting for a refresh frame.");
            foreach (var colour in colours) Assert.That(colour.Key.color, Is.EqualTo(colour.Value), colour.Key.name + " must retain its text/handle colour.");
            Assert.That(new BrickSettingsStore(_directory).Load<DiagnosticsPreferences>(DiagnosticsBrick.PackageId).OverlayBackgroundTransparency, Is.EqualTo(value), "The slider must persist through the shared settings store.");
            Assert.That(TransparencySlider().transform.parent.GetComponentsInChildren<TextMeshProUGUI>(true).Any(label => label.text.Contains(value.ToString("0") + "%")), Is.True);
        }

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

        private void MoveTransparency(Slider slider, MoveDirection direction)
        {
            var system = _eventSystem.GetComponent<EventSystem>();
            system.SetSelectedGameObject(slider.gameObject);
            var move = new AxisEventData(system) { moveDir = direction, moveVector = direction == MoveDirection.Left ? Vector2.left : Vector2.right };
            Assert.That(ExecuteEvents.Execute(system.currentSelectedGameObject, move, ExecuteEvents.moveHandler), Is.True);
        }

        private static IEnumerator Settle()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return new WaitForSecondsRealtime(.25f);
            Canvas.ForceUpdateCanvases();
            yield return null;
        }

        private T Field<T>(string name) => (T)typeof(DiagnosticsConsolePanel).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_panel);
        private Button Control(string key) => Field<Dictionary<string, Button>>("_controls")[key];
        private void AssertOverlayLayer(bool behind)
        {
            var overlay = Field<RectTransform>("_overlay");
            Assert.That(overlay.parent, Is.SameAs(_container.parent));
            Assert.That(overlay.GetSiblingIndex() < _container.GetSiblingIndex(), Is.EqualTo(behind),
                behind ? "The fullscreen console must cover the performance overlay so saved oversized overlays cannot obstruct its controls."
                    : "Windowed or closed QC must leave the performance overlay and its handles above the container.");
        }
        private void AssertGroup(string group, params string[] keys)
        {
            foreach (string key in keys)
                Assert.That(Control(key).GetComponentsInParent<RectTransform>(true).Any(item => item.name == group), Is.True, key + " belongs under " + group);
        }
        private static void AssertGreenSelection(Button button)
        {
            Color color = button.GetComponentInChildren<TextMeshProUGUI>().color;
            Assert.That(color.g, Is.GreaterThan(color.r + .1f), button.name + " selection should have a visible green accent.");
            Assert.That(color.g, Is.GreaterThan(color.b + .1f));
        }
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
        private void AssertDisjoint(RectTransform first, RectTransform second, string message)
        {
            Rect a = Bounds(first, _canvas), b = Bounds(second, _canvas);
            float x = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float y = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            Assert.That(x <= .5f || y <= .5f, Is.True, message + " overlap: " + a + " / " + b);
        }
        private static void AssertInside(RectTransform item, RectTransform parent, string message)
        {
            Rect bounds = Bounds(item, parent), allowed = parent.rect;
            Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(allowed.xMin - 1), message);
            Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(allowed.yMin - 1), message);
            Assert.That(bounds.xMax, Is.LessThanOrEqualTo(allowed.xMax + 1), message);
            Assert.That(bounds.yMax, Is.LessThanOrEqualTo(allowed.yMax + 1), message);
        }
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
            internal Geometry(RectTransform rect)
            { _min = rect.anchorMin; _max = rect.anchorMax; _pivot = rect.pivot; _offsetMin = rect.offsetMin; _offsetMax = rect.offsetMax; _scale = rect.localScale; }
            internal void AssertRestored(RectTransform rect)
            {
                Assert.That(rect.anchorMin, Is.EqualTo(_min)); Assert.That(rect.anchorMax, Is.EqualTo(_max));
                Assert.That(rect.pivot, Is.EqualTo(_pivot)); Assert.That(rect.offsetMin, Is.EqualTo(_offsetMin));
                Assert.That(rect.offsetMax, Is.EqualTo(_offsetMax)); Assert.That(rect.localScale, Is.EqualTo(_scale));
            }
        }
    }
}
