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
