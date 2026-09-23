// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Diagnostics.Editor
{
    /// <summary>Window-owned IMGUI styling for the existing Odin Diagnostics surface.</summary>
    internal sealed class DiagnosticsEditorTheme : IDisposable
    {
        internal static readonly Color Background = new Color32(10, 16, 18, 255);
        internal static readonly Color Panel = new Color32(18, 28, 30, 255);
        internal static readonly Color Raised = new Color32(23, 36, 37, 255);
        internal static readonly Color Border = new Color32(43, 67, 63, 255);
        internal static readonly Color Green = new Color32(110, 242, 157, 255);
        internal static readonly Color Text = new Color32(222, 236, 231, 255);
        internal static readonly Color Muted = new Color32(143, 168, 161, 255);
        internal static readonly Color Warning = new Color32(255, 230, 109, 255);
        internal static readonly Color Error = new Color32(255, 107, 107, 255);

        private readonly List<Texture2D> _textures = new List<Texture2D>();
        internal readonly GUIStyle Window, Title, Eyebrow, Body, Small, Section, Button, SelectedButton, Log, Card, Inspection;

        internal DiagnosticsEditorTheme()
        {
            Window = new GUIStyle { padding = new RectOffset(14, 14, 0, 10) };
            Title = Label(23, Text, true);
            Eyebrow = Label(10, Green, true);
            Body = Label(12, Text); Body.wordWrap = true;
            Small = Label(10, Muted); Small.wordWrap = true;
            Section = Label(14, Text, true); Section.wordWrap = true;
            Button = new GUIStyle(GUI.skin.button)
            {
                fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                border = new RectOffset(1, 1, 1, 1), padding = new RectOffset(10, 10, 7, 7),
                margin = new RectOffset(2, 2, 2, 2), wordWrap = true
            };
            SetState(Button.normal, Texture(Raised, Border), Text);
            SetState(Button.hover, Texture(new Color32(31, 58, 46, 255), Green), Green);
            SetState(Button.active, Texture(new Color32(48, 91, 64, 255), Green), Color.white);
            SetState(Button.focused, Button.hover.background, Green);
            SelectedButton = new GUIStyle(Button);
            SetState(SelectedButton.normal, Texture(new Color32(31, 65, 46, 255), Green), Green);
            SetState(SelectedButton.hover, Button.hover.background, Color.white);
            SetState(SelectedButton.active, Button.active.background, Color.white);
            SetState(SelectedButton.focused, Button.hover.background, Color.white);
            Log = Label(12, Text); Log.richText = true; Log.wordWrap = true;
            Log.padding = new RectOffset(14, 12, 10, 10);
            SetState(Log.hover, null, Color.white);
            SetState(Log.active, null, Color.white);
            Card = new GUIStyle { padding = new RectOffset(14, 14, 12, 12), margin = new RectOffset(0, 0, 0, 8) };
            Card.normal.background = Texture(Panel, Border);
            Card.border = new RectOffset(1, 1, 1, 1);
            Inspection = new GUIStyle(Body) { padding = new RectOffset(10, 10, 8, 8) };
            Inspection.normal.background = Texture(Background, Border);
            Inspection.border = new RectOffset(1, 1, 1, 1);
        }

        internal void Heading(string index, string title, string description)
        {
            GUILayout.Space(10);
            GUILayout.Label(index + "  /  " + title, Section);
            if (!string.IsNullOrEmpty(description)) GUILayout.Label(description, Small);
            GUILayout.Space(8);
        }

        internal void Notice(string title, string message, Color accent)
        {
            using (new EditorGUILayout.VerticalScope(Card))
            {
                var rect = GUILayoutUtility.GetRect(new GUIContent(title), Section);
                GUI.Label(rect, title, Section);
                EditorGUI.DrawRect(new Rect(rect.x - 13, rect.y - 11, 3, 20), accent);
                GUILayout.Space(4);
                GUILayout.Label(message, Body);
            }
        }

        internal static Color Severity(Geurts.GameForge.God.FORGE_SEVERITY severity) =>
            severity == Geurts.GameForge.God.FORGE_SEVERITY.ERROR ? Error :
            severity == Geurts.GameForge.God.FORGE_SEVERITY.WARNING ? Warning : Text;

        private static GUIStyle Label(int size, Color color, bool bold = false)
        {
            var style = new GUIStyle(EditorStyles.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal };
            style.normal.textColor = color;
            return style;
        }

        private static void SetState(GUIStyleState state, Texture2D texture, Color color)
        {
            state.background = texture;
            state.textColor = color;
        }

        // Small nine-sliced textures avoid per-repaint allocations and do not ship bitmap assets.
        private Texture2D Texture(Color fill, Color edge)
        {
            var texture = new Texture2D(3, 3) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
            var pixels = new Color[9];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = i == 4 ? fill : edge;
            texture.SetPixels(pixels); texture.Apply(); _textures.Add(texture);
            return texture;
        }

        /// <summary>Releases only this window's generated style textures on disable or script reload.</summary>
        public void Dispose()
        {
            foreach (var texture in _textures) UnityEngine.Object.DestroyImmediate(texture);
            _textures.Clear();
        }
    }
}
