// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.

using System;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Diagnostics.Editor
{
    internal sealed class ConsoleSetupConfirmation : EditorWindow
    {
        private string _message;
        private bool _confirmed;
        private string _action = "Configure Console";
        internal static Action<ConsoleSetupConfirmation> OpenedForTests;

        internal static bool Confirm(string message, string action = "Configure Console")
        {
            ConsoleSetupConfirmation window = CreateInstance<ConsoleSetupConfirmation>();
            window._message = message; window._action = action;
            window.titleContent = new GUIContent("Review Diagnostics Console Setup");
            window.minSize = new Vector2(580f, 280f);
            ForgeEditorTheme.SetInitialSize(window, window.minSize);
            window.ShowModalUtility();
            return window._confirmed;
        }

        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            ForgeEditorTheme.ApplyToolkit(root);
            root.style.paddingTop = root.style.paddingBottom = 12f;
            root.style.paddingLeft = root.style.paddingRight = 12f;
            var heading = new Label("Review Diagnostics setup");
            heading.AddToClassList("forge-header");
            root.Add(heading);
            // Long user-selected paths can scroll while the confirmation buttons remain visible.
            ScrollView message = new ScrollView();
            message.style.flexGrow = 1f;
            var warning = new HelpBox("Warning · " + _message, HelpBoxMessageType.Warning);
            warning.AddToClassList("forge-warning");
            message.Add(warning);
            root.Add(message);

            VisualElement buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.justifyContent = Justify.FlexEnd;
            buttons.style.marginTop = 12f;
            buttons.style.flexShrink = 0f;
            Button cancel = new Button(() => root.schedule.Execute(Close)) { text = "Cancel", name = "cancel-install" };
            Button install = new Button(() =>
            {
                _confirmed = true;
                root.schedule.Execute(Close);
            }) { text = _action, name = "confirm-install" };
            install.AddToClassList("forge-danger");
            cancel.style.minWidth = 100f;
            install.style.minWidth = 170f;
            buttons.Add(cancel);
            buttons.Add(install);
            root.Add(buttons);

            // Enter, Escape, and closing the window decline; installation requires an explicit choice.
            root.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Escape || evt.keyCode == KeyCode.Return ||
                    evt.keyCode == KeyCode.KeypadEnter)
                {
                    evt.StopImmediatePropagation();
                    root.schedule.Execute(Close);
                }
            }, TrickleDown.TrickleDown);
            cancel.schedule.Execute(cancel.Focus);
            root.schedule.Execute(() => OpenedForTests?.Invoke(this)).StartingIn(100);
        }
    }
}
