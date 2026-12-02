// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using NUnit.Framework;
using QFSW.QC.UI;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics.Tests
{
    /// <summary>Exercises Diagnostics Console Fullscreen behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class DiagnosticsConsoleFullscreenTests
    {
        private RectTransform _parent, _container;
        private DiagnosticsConsoleFullscreen _fullscreen;

        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp] public void Setup()
        {
            _parent = new GameObject("Fullscreen test canvas", typeof(RectTransform)).GetComponent<RectTransform>();
            _parent.sizeDelta = new Vector2(1600, 900); _parent.pivot = new Vector2(.2f, .7f);
            _container = Child("Existing Quantum Console", _parent);
            _container.anchorMin = new Vector2(.2f, .15f); _container.anchorMax = new Vector2(.7f, .75f);
            _container.pivot = new Vector2(.35f, .6f); _container.offsetMin = new Vector2(40, 30); _container.offsetMax = new Vector2(-200, -120);
            _container.localScale = new Vector3(1.1f, .8f, 1);
            _fullscreen = new DiagnosticsConsoleFullscreen(_container);
        }

        /// <summary>Restores the fixture's prior state and disposes only resources created by this test.</summary>
        [TearDown] public void Teardown()
        {
            _fullscreen?.Dispose();
            if (_parent) Object.DestroyImmediate(_parent.gameObject);
        }

        /// <summary>Asserts fullscreen Fits Scaled Container And Restores User Layout And Native Controls using isolated fixture state.</summary>
        [Test] public void FullscreenFitsScaledContainerAndRestoresUserLayoutAndNativeControls()
        {
            var drag = Child("Native drag", _container).gameObject.AddComponent<DraggableUI>();
            var resize = Child("Native resize", _container).gameObject.AddComponent<ResizableUI>();
            var disabled = Child("Disabled native resize", _container).gameObject.AddComponent<ResizableUI>(); disabled.enabled = false;
            var zoom = Child("Native zoom", _container).gameObject.AddComponent<ZoomUIController>();
            var outside = Child("Unrelated drag", _parent).gameObject.AddComponent<DraggableUI>();
            Vector2 anchorMin = _container.anchorMin, anchorMax = _container.anchorMax, pivot = _container.pivot;
            Vector2 offsetMin = _container.offsetMin, offsetMax = _container.offsetMax;
            Vector3 scale = _container.localScale;

            _fullscreen.Toggle();

            Assert.That(_fullscreen.IsFullscreen, Is.True);
            AssertFits(true);
            Assert.That(drag.enabled || resize.enabled || disabled.enabled, Is.False);
            Assert.That(zoom.enabled && outside.enabled, Is.True, "Fullscreen must not suspend zoom or controls outside this console.");
            Assert.That(_container.localScale, Is.EqualTo(scale));

            _fullscreen.Toggle();

            Assert.That(_fullscreen.IsFullscreen, Is.False);
            AssertVector(_container.anchorMin, anchorMin); AssertVector(_container.anchorMax, anchorMax); AssertVector(_container.pivot, pivot);
            AssertVector(_container.offsetMin, offsetMin); AssertVector(_container.offsetMax, offsetMax);
            Assert.That(_container.localScale, Is.EqualTo(scale));
            Assert.That(drag.enabled && resize.enabled, Is.True);
            Assert.That(disabled.enabled, Is.False, "A previously disabled native control must remain disabled.");
        }

        /// <summary>Asserts refresh Fits After Display Resize And Native Zoom Offset Changes using isolated fixture state.</summary>
        [Test] public void RefreshFitsAfterDisplayResizeAndNativeZoomOffsetChanges()
        {
            _fullscreen.Toggle();
            _parent.sizeDelta = new Vector2(830, 460);
            _container.offsetMin *= .7f; _container.offsetMax *= .7f;
            _container.localScale = new Vector3(.75f, 1.3f, 1);

            _fullscreen.Refresh();

            AssertFits(true);
            _parent.sizeDelta = new Vector2(2300, 1100);
            _fullscreen.Refresh();
            AssertFits(true);
        }

        /// <summary>Asserts restore Keeps Window Reachable When Display Became Smaller using isolated fixture state.</summary>
        [Test] public void RestoreKeepsWindowReachableWhenDisplayBecameSmaller()
        {
            _container.anchorMin = _container.anchorMax = Vector2.zero;
            _container.pivot = Vector2.zero;
            _container.anchoredPosition = new Vector2(700, 300);
            _container.sizeDelta = new Vector2(700, 450);
            _fullscreen.Toggle();
            _parent.sizeDelta = new Vector2(500, 300);

            _fullscreen.Toggle();

            Assert.That(_fullscreen.IsFullscreen, Is.False);
            AssertFits(false);
            Assert.That(_container.rect.width, Is.GreaterThan(0)); Assert.That(_container.rect.height, Is.GreaterThan(0));
        }

        /// <summary>Asserts dispose Restores Exact Snapshot Even After Display Shrinks And Is Idempotent using isolated fixture state.</summary>
        [Test] public void DisposeRestoresExactSnapshotEvenAfterDisplayShrinksAndIsIdempotent()
        {
            var resize = Child("Native resize", _container).gameObject.AddComponent<ResizableUI>();
            Vector2 anchorMin = _container.anchorMin, anchorMax = _container.anchorMax, pivot = _container.pivot;
            Vector2 offsetMin = _container.offsetMin, offsetMax = _container.offsetMax;
            Vector3 scale = _container.localScale;
            _fullscreen.Toggle();
            _parent.sizeDelta = new Vector2(400, 250);
            _container.localScale = Vector3.one * 2;
            _fullscreen.Refresh();

            _fullscreen.Dispose(); _fullscreen.Dispose(); _fullscreen.Toggle(); _fullscreen.Refresh();

            Assert.That(_fullscreen.IsFullscreen, Is.False);
            AssertVector(_container.anchorMin, anchorMin); AssertVector(_container.anchorMax, anchorMax); AssertVector(_container.pivot, pivot);
            AssertVector(_container.offsetMin, offsetMin); AssertVector(_container.offsetMax, offsetMax);
            Assert.That(_container.localScale, Is.EqualTo(scale)); Assert.That(resize.enabled, Is.True);
        }

        /// <summary>Asserts restore Repairs Stretched Window When Display Is Smaller Than Saved Insets using isolated fixture state.</summary>
        [Test] public void RestoreRepairsStretchedWindowWhenDisplayIsSmallerThanSavedInsets()
        {
            _fullscreen.Toggle();
            _parent.sizeDelta = new Vector2(200, 120);

            _fullscreen.Toggle();

            Assert.That(_container.rect.width, Is.GreaterThan(0)); Assert.That(_container.rect.height, Is.GreaterThan(0));
            AssertFits(false);
        }

        /// <summary>Creates an owned rectangular child in the fixture hierarchy.</summary>
        /// <param name="name">Fixture object's name.</param>
        /// <param name="parent">Fixture transform that owns the child.</param>
        /// <returns>The new child's RectTransform.</returns>
        private static RectTransform Child(string name, Transform parent)
        {
            var child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(parent, false); return child;
        }

        /// <summary>Checks the fixture window geometry and the required fullscreen margins.</summary>
        /// <param name="fills">Whether the console is expected to fill its available area.</param>
        private void AssertFits(bool fills)
        {
            var corners = new Vector3[4]; _container.GetWorldCorners(corners);
            Vector2 min = _parent.InverseTransformPoint(corners[0]), max = min;
            foreach (Vector3 corner in corners)
            {
                Vector2 local = _parent.InverseTransformPoint(corner); min = Vector2.Min(min, local); max = Vector2.Max(max, local);
            }
            Vector2 expectedMin = _parent.rect.min + new Vector2(8, 8), expectedMax = _parent.rect.max - new Vector2(8, 52);
            if (fills) { AssertVector(min, expectedMin); AssertVector(max, expectedMax); }
            else
            {
                Assert.That(min.x, Is.GreaterThanOrEqualTo(expectedMin.x - .002f)); Assert.That(min.y, Is.GreaterThanOrEqualTo(expectedMin.y - .002f));
                Assert.That(max.x, Is.LessThanOrEqualTo(expectedMax.x + .002f)); Assert.That(max.y, Is.LessThanOrEqualTo(expectedMax.y + .002f));
            }
        }

        /// <summary>Compares both vector coordinates within the fixture tolerance.</summary>
        /// <param name="actual">Observed vector.</param>
        /// <param name="expected">Expected vector.</param>
        private static void AssertVector(Vector2 actual, Vector2 expected)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(.002f)); Assert.That(actual.y, Is.EqualTo(expected.y).Within(.002f));
        }
    }
}
