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
        private readonly Canvas _canvas;
        private readonly int _layer;
        private const string LegacySceneName = "DontDestroyOnLoad";
        private readonly HashSet<Scene> _loadedScenes = new HashSet<Scene>();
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

            // UI can be created or reprioritized without a scene event. Query the three UI
            // component types directly instead of traversing every gameplay root three times.
            _loadedScenes.Clear();
            int count = SceneManager.sceneCount;
            for (int index = 0; index < count; index++)
            {
                Scene scene = SceneManager.GetSceneAt(index);
                if (scene.isLoaded) _loadedScenes.Add(scene);
            }
            bool playing = Application.isPlaying;
            int display = _canvas.targetDisplay;

            foreach (Canvas canvas in Resources.FindObjectsOfTypeAll(typeof(Canvas)))
            {
                if (!canvas.isActiveAndEnabled || canvas == _canvas) continue;
                if (canvas.transform.IsChildOf(_canvas.transform))
                {
                    if (!_children.ContainsKey(canvas)) _children.Add(canvas, canvas.overrideSorting);
                    if (canvas.overrideSorting) canvas.overrideSorting = false;
                }
                else if (canvas.sortingOrder == ConsoleOrder)
                {
                    if (!IsLoadedUi(canvas, playing)) continue;
                    Canvas root = canvas.rootCanvas;
                    if (!root || root.renderMode != RenderMode.ScreenSpaceOverlay || root.targetDisplay != display) continue;
                    _gameCanvases[canvas] = canvas.sortingOrder;
                    canvas.sortingOrder = GameOrder;
                }
            }
            foreach (UIDocument document in Resources.FindObjectsOfTypeAll(typeof(UIDocument)))
                if (document.isActiveAndEnabled) ReservePanel(document, document.panelSettings, display, playing);
            foreach (PanelRenderer renderer in Resources.FindObjectsOfTypeAll(typeof(PanelRenderer)))
                if (renderer.enabled && renderer.gameObject.activeInHierarchy)
                    ReservePanel(renderer, renderer.panelSettings, display, playing);
        }

        /// <summary>Admits loaded UI and recognizes an existing legacy vendor scene without changing ownership.</summary>
        /// <param name="component">The active UI component to consider.</param>
        /// <param name="playing">Whether the current runtime permits legacy vendor UI.</param>
        /// <returns>Whether the component is part of the active application.</returns>
        private bool IsLoadedUi(Component component, bool playing)
        {
            Scene scene = component.gameObject.scene;
            if (_loadedScenes.Contains(scene)) return true;
            // The legacy scene is omitted from SceneManager's ordinary list. Detect it
            // only through an actual loaded UI component, including one created after Open.
            if (!playing || !scene.IsValid() || !scene.isLoaded) return false;
            if (_legacyScene == scene) return true;
            if (!string.IsNullOrEmpty(scene.path) || scene.name != LegacySceneName) return false;
            _legacyScene = scene;
            return true;
        }

        /// <summary>Temporarily lowers conflicting screen panels shared by either supported Toolkit component.</summary>
        /// <param name="component">The active Toolkit component which owns the panel.</param>
        /// <param name="panel">Its runtime settings; other displays and render textures remain untouched.</param>
        /// <param name="display">The display used by the console.</param>
        /// <param name="playing">Whether the current runtime permits legacy vendor UI.</param>
        private void ReservePanel(Component component, PanelSettings panel, int display, bool playing)
        {
            if (!panel || panel.sortingOrder < ConsoleOrder || panel.targetTexture ||
                panel.renderMode != PanelRenderMode.ScreenSpaceOverlay || panel.targetDisplay != display ||
                !IsLoadedUi(component, playing)) return;
            _panels[panel] = panel.sortingOrder;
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
            _loadedScenes.Clear();
            _legacyScene = default;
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
