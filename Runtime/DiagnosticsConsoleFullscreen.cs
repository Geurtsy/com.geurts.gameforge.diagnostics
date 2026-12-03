// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using QFSW.QC.UI;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Expands the existing QC container without changing the application's screen mode or vendor assets.</summary>
    internal sealed class DiagnosticsConsoleFullscreen : IDisposable
    {
        private readonly RectTransform _container;
        private readonly List<InteractionState> _interactions = new List<InteractionState>();
        private readonly Vector3[] _corners = new Vector3[4];
        private Geometry _windowed;
        private bool _disposed;

        private struct InteractionState { public Behaviour Component; public bool Enabled; }
        private struct Geometry
        {
            public Vector2 AnchorMin, AnchorMax, Pivot, OffsetMin, OffsetMax, Size;
            public Vector3 Scale;
        }

        /// <summary>Retains the exact native window controlled by the fullscreen owner.</summary>
        /// <param name="container">The authored console window transform.</param>
        internal DiagnosticsConsoleFullscreen(RectTransform container) { _container = container; }
        internal bool IsFullscreen { get; private set; }

        /// <summary>Expands the console or restores the user's last windowed layout.</summary>
        internal void Toggle()
        {
            if (_disposed || !_container || !(_container.parent is RectTransform)) return;
            if (IsFullscreen) { Restore(true); return; }
            _windowed = new Geometry
            {
                AnchorMin = _container.anchorMin, AnchorMax = _container.anchorMax, Pivot = _container.pivot,
                OffsetMin = _container.offsetMin, OffsetMax = _container.offsetMax, Scale = _container.localScale, Size = _container.rect.size
            };
            // These native controls move the same QC container. Keep zoom active; Refresh follows its canvas update.
            foreach (var drag in _container.GetComponentsInChildren<DraggableUI>(true))
            {
                if (drag.enabled) drag.OnPointerUp(null); // Finish an in-progress drag before suspending it.
                Suspend(drag);
            }
            foreach (var resize in _container.GetComponentsInChildren<ResizableUI>(true)) Suspend(resize);
            IsFullscreen = true;
            Refresh();
        }

        /// <summary>Runs after QC's update so resizing the display or changing zoom keeps the console reachable.</summary>
        internal void Refresh()
        {
            if (!IsFullscreen || !_container || !(_container.parent is RectTransform parent)) return;
            Rect parentBounds = parent.rect;
            Rect bounds = AvailableRect(parentBounds);
            Vector3 scale = _container.localScale;
            Vector2 pivot = _container.pivot;
            Vector2 physicalPivot = new Vector2(scale.x < 0 ? 1 - pivot.x : pivot.x, scale.y < 0 ? 1 - pivot.y : pivot.y);
            Vector2 size = new Vector2(bounds.width / Mathf.Max(.0001f, Mathf.Abs(scale.x)),
                bounds.height / Mathf.Max(.0001f, Mathf.Abs(scale.y))) - parentBounds.size;
            Vector2 position = bounds.min + Vector2.Scale(bounds.size, physicalPivot) - parentBounds.min - Vector2.Scale(parentBounds.size, pivot);

            if (!_container.anchorMin.Equals(Vector2.zero)) _container.anchorMin = Vector2.zero;
            if (!_container.anchorMax.Equals(Vector2.one)) _container.anchorMax = Vector2.one;
            if (!_container.sizeDelta.Equals(size)) _container.sizeDelta = size;
            if (!_container.anchoredPosition.Equals(position)) _container.anchoredPosition = position;
        }

        /// <summary>Captures one native interaction state before disabling it for fullscreen.</summary>
        /// <param name="component">The native drag or resize behavior being suspended.</param>
        private void Suspend(Behaviour component)
        {
            _interactions.Add(new InteractionState { Component = component, Enabled = component.enabled });
            component.enabled = false;
        }

        /// <summary>Restores the captured window and native interaction states after fullscreen.</summary>
        /// <param name="keepReachable">Whether to fit the restored window to a changed parent area.</param>
        private void Restore(bool keepReachable)
        {
            if (_container)
            {
                _container.anchorMin = _windowed.AnchorMin;
                _container.anchorMax = _windowed.AnchorMax;
                _container.pivot = _windowed.Pivot;
                _container.localScale = _windowed.Scale;
                _container.offsetMin = _windowed.OffsetMin;
                _container.offsetMax = _windowed.OffsetMax;
                if (keepReachable && _container.parent is RectTransform parent) KeepReachable(parent);
            }
            foreach (var state in _interactions) if (state.Component) state.Component.enabled = state.Enabled;
            _interactions.Clear();
            IsFullscreen = false;
        }

        /// <summary>Computes a reachable region that leaves room for the native console controls.</summary>
        /// <param name="rect">The parent canvas bounds in local coordinates.</param>
        /// <returns>The usable rectangle in parent coordinates.</returns>
        private static Rect AvailableRect(Rect rect)
        {
            float horizontal = Mathf.Min(8, Mathf.Max(0, (rect.width - 1) / 2));
            float bottom = Mathf.Min(8, Mathf.Max(0, (rect.height - 1) / 2));
            // QC's native zoom tab extends 43 canvas units above the container.
            float top = Mathf.Min(52, Mathf.Max(0, rect.height - bottom - 1));
            return Rect.MinMaxRect(rect.xMin + horizontal, rect.yMin + bottom, rect.xMax - horizontal, rect.yMax - top);
        }

        /// <summary>Measures the current console bounds in its parent's coordinate space.</summary>
        /// <param name="parent">The viewport transform used to measure the bounds.</param>
        /// <returns>The enclosing parent-local rectangle.</returns>
        private Rect BoundsIn(RectTransform parent)
        {
            _container.GetWorldCorners(_corners);
            Vector2 min = parent.InverseTransformPoint(_corners[0]), max = min;
            for (int i = 1; i < _corners.Length; i++)
            {
                Vector2 point = parent.InverseTransformPoint(_corners[i]);
                min = Vector2.Min(min, point); max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>Fits a restored console window within the current parent while retaining its size when possible.</summary>
        /// <param name="parent">The viewport whose available area bounds the window.</param>
        private void KeepReachable(RectTransform parent)
        {
            // Stretched anchors with saved insets can produce an inverted rect on a much smaller display.
            if (_container.rect.width <= 0) _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(1, _windowed.Size.x));
            if (_container.rect.height <= 0) _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(1, _windowed.Size.y));
            Rect available = AvailableRect(parent.rect), current = BoundsIn(parent);
            if (current.width > available.width || current.height > available.height)
            {
                // Preserve the previous size whenever it fits; only shrink dimensions made impossible by a smaller display.
                float ratio = Mathf.Min(1, available.width / Mathf.Max(.0001f, current.width), available.height / Mathf.Max(.0001f, current.height));
                Vector2 size = _container.rect.size * ratio;
                _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
                _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
                current = BoundsIn(parent);
            }
            Vector2 delta = new Vector2(
                current.xMin < available.xMin ? available.xMin - current.xMin : current.xMax > available.xMax ? available.xMax - current.xMax : 0,
                current.yMin < available.yMin ? available.yMin - current.yMin : current.yMax > available.yMax ? available.yMax - current.yMax : 0);
            if (delta != Vector2.zero) _container.anchoredPosition += delta;
        }

        /// <summary>Detaching Diagnostics restores the exact native geometry and original control enabled states.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            if (IsFullscreen) Restore(false);
            _disposed = true;
        }
    }
}
