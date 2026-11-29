// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Reserves the frontmost screen UI slot for the bootstrap console while it is open, restoring temporary changes on close.</summary>
    internal sealed class DiagnosticsConsoleForeground : IDisposable
    {
        // Canvas orders are signed 16-bit values. Leave one strictly lower slot for conflicting game UI.
        internal const int ConsoleOrder = short.MaxValue;
        private const int GameOrder = ConsoleOrder - 1;
        private const string LegacyPersistencePath = "DontDestroyOnLoad";
        private readonly Canvas _canvas;
        private readonly Transform _consoleTransform;
        private readonly int _layer;
        private readonly List<Scene> _loadedScenes = new List<Scene>();
        private readonly List<GameObject> _roots = new List<GameObject>();
        private readonly List<Canvas> _canvases = new List<Canvas>();
        private readonly List<UIDocument> _documents = new List<UIDocument>();
        private readonly List<PanelRenderer> _renderers = new List<PanelRenderer>();
        private readonly Dictionary<Canvas, CanvasState> _owned = new Dictionary<Canvas, CanvasState>();
        private readonly Dictionary<Canvas, bool> _children = new Dictionary<Canvas, bool>();
        private readonly Dictionary<Canvas, int> _gameCanvases = new Dictionary<Canvas, int>();
        private readonly Dictionary<PanelSettings, float> _panels = new Dictionary<PanelSettings, float>();
        private bool _open;
        private Scene _legacyScene;

        /// <summary>Remembers the existing console canvas without creating another UI or changing serialized assets.</summary>
        /// <param name="canvas">The existing Quantum Console root canvas in the retained bootstrap scene.</param>
        internal DiagnosticsConsoleForeground(Canvas canvas)
        {
            _canvas = canvas;
            _consoleTransform = canvas.transform;
            int highest = int.MinValue;
            foreach (SortingLayer layer in SortingLayer.layers)
                if (layer.value > highest) { highest = layer.value; _layer = layer.id; }
        }

        /// <summary>Acquires render-time enforcement and immediately raises an already visible console.</summary>
        internal void Open()
        {
            if (_open || !_canvas) return;
            _open = true;
            Canvas.preWillRenderCanvases += Refresh;
            Refresh();
        }

        /// <summary>Rechecks active scene UI before each render so later spawns, reactivation and order changes cannot cover the console.</summary>
        internal void Refresh()
        {
            if (!_open || !_canvas) return;
            Remember(_canvas);
            if (_canvas.renderMode != RenderMode.ScreenSpaceOverlay) _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (!_canvas.overrideSorting) _canvas.overrideSorting = true;
            if (_canvas.sortingLayerID != _layer) _canvas.sortingLayerID = _layer;
            if (_canvas.sortingOrder != ConsoleOrder) _canvas.sortingOrder = ConsoleOrder;

            int sceneCount = SceneManager.sceneCount;
            bool legacySceneLoaded = _legacyScene.IsValid() && _legacyScene.isLoaded;
            if (Application.isPlaying && !legacySceneLoaded)
            {
                ObservePlayingScenes(sceneCount);
                return;
            }

            for (int index = 0; index < sceneCount; index++) RefreshScene(SceneManager.GetSceneAt(index));
            if (legacySceneLoaded) RefreshScene(_legacyScene);
        }

        /// <summary>Finds same-frame foreground conflicts while Unity's legacy scene has no observed handle.</summary>
        /// <param name="sceneCount">The number of ordinary scenes reported for this render callback.</param>
        private void ObservePlayingScenes(int sceneCount)
        {
            _loadedScenes.Clear();
            for (int index = 0; index < sceneCount; index++)
            {
                Scene scene = SceneManager.GetSceneAt(index);
                if (scene.isLoaded) _loadedScenes.Add(scene);
            }

            // Unity does not report the legacy scene in the ordinary scene list. Existing objects
            // can reveal it without creating anything there. Query only UI component types, only
            // while open, and use reusable hierarchy lists once the legacy scene is known.
            // The type-based overload returns the engine array without a second typed copy.
            foreach (Canvas canvas in Resources.FindObjectsOfTypeAll(typeof(Canvas)))
                if (canvas.isActiveAndEnabled && ObserveScene(canvas.gameObject.scene)) ReserveCanvas(canvas);
            foreach (UIDocument document in Resources.FindObjectsOfTypeAll(typeof(UIDocument)))
                if (document.isActiveAndEnabled && ObserveScene(document.gameObject.scene)) ReservePanel(document.panelSettings);
            foreach (PanelRenderer renderer in Resources.FindObjectsOfTypeAll(typeof(PanelRenderer)))
                if (renderer.enabled && renderer.gameObject.activeInHierarchy && ObserveScene(renderer.gameObject.scene))
                    ReservePanel(renderer.panelSettings);
        }

        /// <summary>Admits ordinary loaded scenes and observes, without modifying it, the scene of legacy UI.</summary>
        /// <param name="scene">The already existing UI component's scene.</param>
        /// <returns>Whether the component is in the loaded game UI scope.</returns>
        private bool ObserveScene(Scene scene)
        {
            // Compare scene handles directly so Unity's object-based Scene.Equals does not
            // box a scene for each component in the discovery path.
            foreach (Scene loadedScene in _loadedScenes)
                if (scene == loadedScene) return true;
            if (!scene.IsValid() || !scene.isLoaded) return false;
            if (scene == _legacyScene) return true;
            // A real authored scene with this name has already been classified by its scene identity.
            if (!string.Equals(scene.path, LegacyPersistencePath, StringComparison.Ordinal)) return false;
            _legacyScene = scene;
            return true;
        }

        /// <summary>Rechecks UI in one observed scene using retained traversal lists.</summary>
        /// <param name="scene">The ordinary loaded scene or already observed legacy scene.</param>
        private void RefreshScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            int rootCount = scene.rootCount;
            if (rootCount == 0) return;
            if (_roots.Capacity <= rootCount) _roots.Capacity = rootCount + 1;
            scene.GetRootGameObjects(_roots);
            foreach (GameObject root in _roots)
            {
                root.GetComponentsInChildren(false, _canvases);
                foreach (Canvas canvas in _canvases)
                    if (canvas.isActiveAndEnabled) ReserveCanvas(canvas);
                root.GetComponentsInChildren(false, _documents);
                foreach (UIDocument document in _documents)
                    if (document.isActiveAndEnabled) ReservePanel(document.panelSettings);
                // Unity 6.6 native renderers are independent of the legacy UIDocument.
                root.GetComponentsInChildren(false, _renderers);
                foreach (PanelRenderer renderer in _renderers)
                    if (renderer.enabled && renderer.gameObject.activeInHierarchy) ReservePanel(renderer.panelSettings);
            }
        }

        /// <summary>Preserves the console's nested presentation and lowers only conflicting game canvases.</summary>
        /// <param name="canvas">An active canvas from the current rendering scope.</param>
        private void ReserveCanvas(Canvas canvas)
        {
            if (canvas == _canvas) return;
            if (canvas.transform.IsChildOf(_consoleTransform))
            {
                if (!_children.ContainsKey(canvas)) _children.Add(canvas, canvas.overrideSorting);
                if (canvas.overrideSorting) canvas.overrideSorting = false;
                return;
            }
            if (canvas.sortingOrder != ConsoleOrder) return;
            Canvas root = canvas.rootCanvas;
            if (root.renderMode != RenderMode.ScreenSpaceOverlay || root.targetDisplay != _canvas.targetDisplay) return;
            _gameCanvases[canvas] = ConsoleOrder;
            canvas.sortingOrder = GameOrder;
        }

        /// <summary>Temporarily lowers conflicting screen panels shared by either supported Toolkit component.</summary>
        /// <param name="panel">The component's runtime panel settings; other displays and render textures remain untouched.</param>
        private void ReservePanel(PanelSettings panel)
        {
            if (!panel) return;
            float sortOrder = panel.sortingOrder;
            if (sortOrder < ConsoleOrder || panel.targetTexture || panel.renderMode != PanelRenderMode.ScreenSpaceOverlay ||
                panel.targetDisplay != _canvas.targetDisplay) return;
            _panels[panel] = sortOrder;
            // This is a temporary in-memory property change, never SetDirty or an asset save.
            panel.sortingOrder = GameOrder;
        }

        /// <summary>Captures each console canvas once before changing its runtime render properties.</summary>
        /// <param name="canvas">An existing canvas owned by the configured console.</param>
        private void Remember(Canvas canvas)
        {
            if (!_owned.ContainsKey(canvas)) _owned.Add(canvas, new CanvasState(canvas));
        }

        /// <summary>Releases render callbacks and restores surviving runtime objects without saving scenes or panel assets.</summary>
        public void Dispose()
        {
            _open = false;
            Canvas.preWillRenderCanvases -= Refresh;
            foreach (var pair in _children) if (pair.Key) pair.Key.overrideSorting = pair.Value;
            foreach (var pair in _owned) if (pair.Key) pair.Value.Restore(pair.Key);
            // Preserve a game-authored change made after our last enforcement instead of overwriting it at close.
            foreach (var pair in _gameCanvases) if (pair.Key && pair.Key.sortingOrder == GameOrder) pair.Key.sortingOrder = pair.Value;
            foreach (var pair in _panels) if (pair.Key && pair.Key.sortingOrder == GameOrder) pair.Key.sortingOrder = pair.Value;
            _owned.Clear(); _children.Clear(); _gameCanvases.Clear(); _panels.Clear();
            _loadedScenes.Clear(); _legacyScene = default;
            _roots.Clear(); _canvases.Clear(); _documents.Clear(); _renderers.Clear();
        }

        /// <summary>Original console render settings restored when its foreground lease ends.</summary>
        private readonly struct CanvasState
        {
            private readonly RenderMode _mode;
            private readonly int _layer, _order;
            private readonly bool _override;
            /// <summary>Captures only render properties this lease may change.</summary>
            /// <param name="canvas">The existing owned console canvas.</param>
            internal CanvasState(Canvas canvas)
            { _mode = canvas.renderMode; _layer = canvas.sortingLayerID; _order = canvas.sortingOrder; _override = canvas.overrideSorting; }
            /// <summary>Restores the captured render properties without changing layout, cameras or display selection.</summary>
            /// <param name="canvas">The surviving owned console canvas.</param>
            internal void Restore(Canvas canvas)
            { canvas.renderMode = _mode; canvas.sortingLayerID = _layer; canvas.sortingOrder = _order; canvas.overrideSorting = _override; }
        }
    }
}
