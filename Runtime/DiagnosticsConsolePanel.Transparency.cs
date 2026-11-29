// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Geurts.GameForge.Diagnostics
{
    public sealed partial class DiagnosticsConsolePanel
    {
        private RectTransform _transparencyRow;
        private Slider _transparencySlider;
        private TextMeshProUGUI _transparencyLabel;
        private Image _overlayBackground;

        /// <summary>Creates the native slider that controls only the metrics overlay background opacity.</summary>
        private void BuildTransparencyControl()
        {
            _transparencyRow = Rect("Overlay transparency controls", _content);
            _transparencyRow.anchorMin = new Vector2(0, 1); _transparencyRow.anchorMax = Vector2.one;
            _transparencyRow.pivot = new Vector2(.5f, 1); _transparencyRow.sizeDelta = new Vector2(-4, 88);
            Background(_transparencyRow, _panel);
            _transparencyLabel = Label(_transparencyRow, "");
            _transparencyLabel.name = ObjectName("Transparency percentage");
            var title = (RectTransform)_transparencyLabel.transform;
            title.anchorMin = new Vector2(0, 1); title.offsetMin = new Vector2(10, -29); title.offsetMax = new Vector2(-10, -3);

            // A full-height hit target makes track clicks, pointer drags and keyboard arrows usable.
            var track = Rect("Background transparency", _transparencyRow);
            track.anchorMin = new Vector2(0, 1); track.anchorMax = Vector2.one;
            track.offsetMin = new Vector2(18, -59); track.offsetMax = new Vector2(-18, -31);
            Background(track, _raised);
            _transparencySlider = track.gameObject.AddComponent<Slider>();
            _transparencySlider.minValue = 0; _transparencySlider.maxValue = 100; _transparencySlider.wholeNumbers = true;
            var fill = Rect("Green fill", track); fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one;
            fill.offsetMin = new Vector2(0, 11); fill.offsetMax = new Vector2(0, -11);
            Background(fill, _accent).raycastTarget = false;
            _transparencySlider.fillRect = fill;
            var handle = Rect("Handle", track); handle.sizeDelta = new Vector2(14, 0);
            var handleImage = Background(handle, Color.white);
            _transparencySlider.handleRect = handle; _transparencySlider.targetGraphic = handleImage;
            var colours = _transparencySlider.colors;
            colours.normalColor = _accent; colours.highlightedColor = Color.white;
            colours.selectedColor = Color.white; colours.pressedColor = _muted;
            _transparencySlider.colors = colours;
            _transparencySlider.onValueChanged.AddListener(SetOverlayTransparency);

            var explanation = Label(_transparencyRow, "0% solid · 100% clear · text stays readable");
            explanation.name = ObjectName("Transparency explanation");
            explanation.fontSize = 13; explanation.color = _muted;
            var caption = (RectTransform)explanation.transform;
            caption.anchorMax = new Vector2(1, 0); caption.offsetMin = new Vector2(10, 4); caption.offsetMax = new Vector2(-10, 25);
            SyncTransparencyControl();
            _transparencyRow.gameObject.SetActive(false);
        }

        /// <summary>Applies and saves the selected background transparency.</summary>
        /// <param name="value">The chosen percentage of transparency.</param>
        private void SetOverlayTransparency(float value)
        {
            if (_service == null) return;
            _service.Preferences.OverlayBackgroundTransparency = value;
            ApplyOverlayTransparency();
            SyncTransparencyControl();
            _service.Save();
        }

        /// <summary>Reflects the saved background transparency in the slider and its status label.</summary>
        private void SyncTransparencyControl()
        {
            float value = _service.Preferences.OverlayBackgroundTransparency;
            _transparencySlider.SetValueWithoutNotify(value);
            _transparencyLabel.text = "Background transparency: " + value.ToString("0") + "%";
        }

        /// <summary>Applies the current opacity preference to the metrics overlay background.</summary>
        private void ApplyOverlayTransparency()
        {
            if (!_overlayBackground || _service == null) return;
            var colour = _overlayBackground.color;
            colour.a = 1 - _service.Preferences.OverlayBackgroundTransparency / 100f;
            _overlayBackground.color = colour;
        }
    }
}
