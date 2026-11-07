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
        private readonly List<GameObject> _roots = new List<GameObject>();
        private readonly List<Canvas> _canvases = new List<Canvas>();
        private readonly List<UIDocument> _documents = new List<UIDocument>();
        private readonly List<PanelRenderer> _renderers = new List<PanelRenderer>();
        private readonly Dictionary<Canvas, CanvasState> _owned = new Dictionary<Canvas, CanvasState>();
        private readonly Dictionary<Canvas, bool> _children = new Dictionary<Canvas, bool>();
        private readonly Dictionary<Canvas, int> _gameCanvases = new Dictionary<Canvas, int>();
        private readonly Dictionary<PanelSettings, float> _panels = new Dictionary<PanelSettings, float>();
        private bool _open;
        private Scene _persistentScene;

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
            if (Application.isPlaying && !_persistentScene.IsValid())
            {
                // Unity excludes DontDestroyOnLoad from SceneManager.sceneCount. Resolve its
                // scene once without retaining another runtime service or scanning all Objects.
                var probe = new GameObject("CTRL_ConsoleForegroundSceneProbe") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(probe);
                _persistentScene = probe.scene;
                UnityEngine.Object.Destroy(probe);
            }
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

            // Arbitrary game code can create or reprioritize UI without a notification. A render callback,
            // rather than a timed coroutine, is required for same-frame enforcement. Reuse collection storage
            // and scan only while open; do not perform allocating global Object discovery every frame.
            for (int index = 0; index <= SceneManager.sceneCount; index++)
            {
                Scene scene = index == SceneManager.sceneCount ? _persistentScene : SceneManager.GetSceneAt(index);
                if (!scene.IsValid() || !scene.isLoaded) continue;
                if (_roots.Capacity <= scene.rootCount) _roots.Capacity = scene.rootCount + 1;
                scene.GetRootGameObjects(_roots);
                foreach (GameObject root in _roots)
                {
                    root.GetComponentsInChildren(false, _canvases);
                    foreach (Canvas canvas in _canvases)
                    {
                        if (!canvas.isActiveAndEnabled || canvas == _canvas) continue;
                        if (canvas.transform.IsChildOf(_canvas.transform))
                        {
                            if (!_children.ContainsKey(canvas)) _children.Add(canvas, canvas.overrideSorting);
                            if (canvas.overrideSorting) canvas.overrideSorting = false;
                        }
                        else if (canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay &&
                            canvas.rootCanvas.targetDisplay == _canvas.targetDisplay && canvas.sortingOrder == ConsoleOrder)
                        {
                            _gameCanvases[canvas] = canvas.sortingOrder;
                            canvas.sortingOrder = GameOrder;
                        }
                    }
                    root.GetComponentsInChildren(false, _documents);
                    foreach (UIDocument document in _documents)
                    {
                        if (document.isActiveAndEnabled) ReservePanel(document.panelSettings);
                    }
                    // Unity 6.6's native renderer is independent of the legacy UIDocument component.
                    root.GetComponentsInChildren(false, _renderers);
                    foreach (PanelRenderer renderer in _renderers)
                        if (renderer.enabled) ReservePanel(renderer.panelSettings);
                }
            }
        }

        /// <summary>Temporarily lowers conflicting screen panels shared by either supported Toolkit component.</summary>
        /// <param name="panel">The component's runtime panel settings; other displays and render textures remain untouched.</param>
        private void ReservePanel(PanelSettings panel)
        {
            if (!panel || panel.targetTexture || panel.renderMode != PanelRenderMode.ScreenSpaceOverlay ||
                panel.targetDisplay != _canvas.targetDisplay || panel.sortingOrder < ConsoleOrder) return;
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
