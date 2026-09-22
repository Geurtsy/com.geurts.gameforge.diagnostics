// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>Forwards runtime pointer drags from a generated overlay handle without owning settings or layout policy.</summary>
    internal sealed class DiagnosticsOverlayHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private Action<Vector2> _drag;
        private Action _begin, _end;

        /// <summary>Connects this generated handle to its owning Diagnostics panel.</summary>
        public void Configure(Action begin, Action<Vector2> drag, Action end)
        {
            _begin = begin;
            _drag = drag;
            _end = end;
        }

        /// <summary>Begins a move or resize gesture.</summary>
        public void OnBeginDrag(PointerEventData eventData) => _begin?.Invoke();

        /// <summary>Forwards the pointer delta in canvas pixels.</summary>
        public void OnDrag(PointerEventData eventData)
        {
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas && canvas.scaleFactor > 0 ? canvas.scaleFactor : 1;
            _drag?.Invoke(eventData.delta / scale);
        }

        /// <summary>Commits the adjusted layout when the pointer is released.</summary>
        public void OnEndDrag(PointerEventData eventData) => _end?.Invoke();
    }
}
