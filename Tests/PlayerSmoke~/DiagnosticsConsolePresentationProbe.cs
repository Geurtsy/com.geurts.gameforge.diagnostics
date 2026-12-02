// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
// TEST-ONLY: copy this file into Assets of a disposable licensed validation project.
// This ignored package folder is never imported into ordinary projects or shipped as product functionality.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Geurts.GameForge.Diagnostics;
using Geurts.GameForge.God;
using QFSW.QC;
using QFSW.QC.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Opt-in standalone acceptance probe for the real configured console; no Editor, NUnit or private vendor APIs.</summary>
public sealed class DiagnosticsConsolePresentationProbe : MonoBehaviour
{
    /// <summary>Stores the standalone fixture environment, outcomes, and optional legacy artifact paths.</summary>
    [Serializable]
    private sealed class Report
    {
        public string unity, diagnostics, graphicsDevice, startedUtc, completedUtc, error;
        public bool developmentBuild, passed, heldForReview;
        public int screenWidth, screenHeight;
        public List<string> checks = new List<string>();
        public List<string> screenshots = new List<string>();
    }
    private string _evidence;
    private readonly Report _report = new Report();
    private QuantumConsole _console;
    private DiagnosticsConsolePanel _panel;
    private DiagnosticsService _service;
    private RectTransform _header, _container, _canvas;
    private ScrollRect _scroll;
    private TMP_InputField _input;

    /// <summary>Starts the standalone fixture only when its command line supplies an evidence destination.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BeginWhenRequested()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-ggfConsoleEvidence");
        if (index < 0 || index + 1 >= args.Length) return;
        string evidence = Path.GetFullPath(args[index + 1]);
        DiagnosticsConsolePresentationProbe owner;
        try { owner = ForgeBootstrap.CreateRuntimeHost("DBG_Diagnostics_ConsolePresentationProbe").AddComponent<DiagnosticsConsolePresentationProbe>(); }
        catch (Exception error)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(evidence));
            File.WriteAllText(evidence, JsonUtility.ToJson(new Report { unity = Application.unityVersion, error = error.ToString(), completedUtc = DateTime.UtcNow.ToString("O") }, true));
            if (!args.Contains("-ggfConsoleHold")) Application.Quit(1);
            return;
        }
        owner._evidence = evidence;
        Directory.CreateDirectory(Path.GetDirectoryName(owner._evidence));
        owner._report.unity = Application.unityVersion;
        owner._report.diagnostics = new DiagnosticsBrick().Version;
        owner._report.graphicsDevice = SystemInfo.graphicsDeviceName;
        owner._report.developmentBuild = Debug.isDebugBuild;
        owner._report.heldForReview = args.Contains("-ggfConsoleHold");
        owner._report.startedUtc = DateTime.UtcNow.ToString("O");
        owner.StartCoroutine(owner.Guard(args.Contains("-ggfConsoleOwnershipOnly") ? owner.RunOwnershipOnly() : owner.Run()));
    }

    /// <summary>Checks bootstrap ownership for the probe and its temporary target, then releases the target.</summary>
    /// <returns>The coroutine for the ownership checks.</returns>
    private IEnumerator RunOwnershipOnly()
    {
        Check(gameObject.name == "DBG_Diagnostics_ConsolePresentationProbe", "The opt-in probe retains its diagnostic authored role.");
        Check(gameObject.scene == ForgeBootstrap.RequireOwnershipScene(), "The opt-in probe belongs to the ordinary loaded bootstrap.");
        var owned = ForgeBootstrap.CreateRuntimeHost("DBG_Diagnostics_ConsoleOwnershipTarget");
        Check(owned.scene == gameObject.scene, "A fresh test target shares the known bootstrap ownership.");
        Destroy(owned); yield return null;
        Check(!owned, "The owner releases its exact temporary target without persistent Unity scene state.");
    }

    /// <summary>Advances the scenario and records a terminal outcome if it throws.</summary>
    /// <param name="work">Selected fixture scenario.</param>
    /// <returns>A coroutine driving the scenario until completion or failure.</returns>
    private IEnumerator Guard(IEnumerator work)
    {
        while (true)
        {
            bool more;
            object next;
            try { more = work.MoveNext(); next = more ? work.Current : null; }
            catch (Exception error) { Finish(error); yield break; }
            if (!more) { Finish(null); yield break; }
            yield return next;
        }
    }

    /// <summary>Runs the standalone console fixture through its configured presentation and behavior checks.</summary>
    /// <returns>The standalone console scenario coroutine.</returns>
    private IEnumerator Run()
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 30;
        while ((!DeveloperConsoleBridge.CurrentConsole || !QuantumConsoleProcessor.TableGenerated || DiagnosticsService.Current == null) && Time.realtimeSinceStartupAsDouble < deadline)
            yield return null;
        _console = DeveloperConsoleBridge.CurrentConsole;
        Check(_console && QuantumConsoleProcessor.TableGenerated, "The real Quantum Console and command table loaded.");
        _panel = _console.GetComponent<DiagnosticsConsolePanel>();
        while ((!_panel || !_panel.Connected) && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        _service = DiagnosticsService.Current;
        Check(_panel && _panel.Connected && _service != null, "God started one connected Diagnostics panel.");
        Check(UnityEngine.Object.FindObjectsByType<QuantumConsole>().Length == 1, "Exactly one Quantum Console is present.");
        _scroll = _console.GetComponentInChildren<ScrollRect>(true);
        _input = _console.GetComponentInChildren<TMP_InputField>(true);
        _canvas = (RectTransform)_console.GetComponentInChildren<Canvas>(true).transform;
        _console.Activate(false);
        yield return new WaitForSecondsRealtime(.4f);
        Canvas.ForceUpdateCanvases();
        RefreshOwnedReferences();
        var zoom = _console.GetComponentInChildren<DynamicCanvasScaler>(true);
        Check(zoom && zoom.enabled, "The prefab's real DynamicCanvasScaler remains active.");
        float originalZoom = zoom.ZoomMagnification;

        // Begin at a reproducible window size while preserving the real prefab, native input and canvas.
        _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 640);
        _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 480);
        yield return new WaitForSecondsRealtime(.4f);
        Canvas.ForceUpdateCanvases();
        VerifyGroups();
        VerifyLayout("640 x 480 console");
        _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 500);
        _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 320);
        yield return new WaitForSecondsRealtime(.4f);
        Canvas.ForceUpdateCanvases();
        VerifyLayout("500 x 320 requested minimum");
        Check(_container.rect.height > 320 && _scroll.viewport.rect.height >= 63, "A minimum-size window grows only enough to retain a usable log viewport.");
        _service.SelectTab(FORGE_AUDIENCE.PLAYER);
        _service.Preferences.Player.Warning = true;
        _service.Preferences.Developer.Warning = true;
        _service.Preferences.Player.Topics.Clear();
        _service.Preferences.Player.Info = false;
        _service.Save();
        _service.Capture(new ForgeLogMessage("Presentation player record", FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.PLAYER, new[] { "PresentationProbe" }));
        _service.Capture(new ForgeLogMessage("Presentation developer record", FORGE_SEVERITY.WARNING, FORGE_AUDIENCE.DEVELOPER, new[] { "PresentationProbe" }));
        _service.Tick();
        yield return new WaitForSecondsRealtime(.3f);
        Check(_service.ReadPage().Any(row => row.Record.Message == "Presentation player record") && !_service.ReadPage().Any(row => row.Record.Message == "Presentation developer record"),
            "Player control retains explicit Player classification.");
        Click("Developer");
        yield return new WaitForSecondsRealtime(.3f);
        Check(_service.Preferences.LastTab == FORGE_AUDIENCE.DEVELOPER && _service.ReadPage().Any(row => row.Record.Message == "Presentation developer record"), "Developer control reveals both audiences.");
        Check(IsGreen(Control("Developer").GetComponentInChildren<TextMeshProUGUI>().color), "The selected Developer channel has a green accent.");
        Click("Player");
        var ownedNames = _console.GetComponentsInChildren<Transform>(true).Where(item => item.name.StartsWith("UI_Diagnostics_", StringComparison.Ordinal)).ToArray();
        Check(ownedNames.All(item => System.Text.RegularExpressions.Regex.IsMatch(item.name, "^UI_Diagnostics_[A-Z][A-Za-z0-9]*$")), "New owned hierarchy names retain their UI role and three-segment structure.");
        Check(ownedNames.GroupBy(item => item.parent).All(group => group.Select(item => item.name).Distinct().Count() == group.Count()), "New owned siblings remain distinguishable while vendor names are preserved.");
        Click("Pause/resume");
        Click("Overlay");
        yield return new WaitForSecondsRealtime(.3f);
        Check(_service.DisplayPaused, "Pause logs freezes ordinary display.");
        Click("Help");
        yield return new WaitForSecondsRealtime(.5f);
        Check(_service.DisplayPaused && _service.ReadPage().Any(row => row.Record.Response && row.Record.Audience == FORGE_AUDIENCE.PLAYER), "Real QC Help responses remain available while ordinary logs stay paused.");
        Check(IsGreen(Control("Logs").GetComponentInChildren<TextMeshProUGUI>().color), "An allowed response returns to the Logs view.");
        Click("Pause/resume");

        _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 480);
        _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 420);
        yield return new WaitForSecondsRealtime(.4f);
        Canvas.ForceUpdateCanvases();
        VerifyLayout("480 x 420 console");
        string narrow = ScreenshotPath("narrow");
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(narrow);
        _report.screenshots.Add(narrow);

        zoom.ZoomMagnification = Mathf.Min(2, originalZoom + .5f);
        yield return new WaitForSecondsRealtime(.5f);
        Canvas.ForceUpdateCanvases();
        VerifyLayout("Windowed console after native zoom increase");
        Check(zoom.ZoomMagnification > originalZoom, "The actual DynamicCanvasScaler accepted increased zoom.");
        zoom.ZoomMagnification = originalZoom;
        yield return new WaitForSecondsRealtime(.5f);
        Canvas.ForceUpdateCanvases();

        var nativeGeometry = new Geometry(_container);
        FullScreenMode applicationMode = Screen.fullScreenMode;
        CheckOverlayLayer(false, "Windowed console");
        Click("Fullscreen");
        yield return new WaitForSecondsRealtime(.4f);
        Canvas.ForceUpdateCanvases();
        Check(Screen.fullScreenMode == applicationMode, "Console fullscreen leaves the application's screen mode unchanged.");
        Check(Control("Fullscreen").GetComponentInChildren<TextMeshProUGUI>().text.Contains("Restore"), "Fullscreen changes its action to Restore.");
        CheckOverlayLayer(true, "Fullscreen console");
        VerifyLayout("Fullscreen console");
        Check(Inside(_container, _canvas), "Fullscreen remains inside the real canvas.");
        Rect expanded = Bounds(_container, _canvas);
        Check(expanded.width > _canvas.rect.width * .9f && expanded.height > _canvas.rect.height * .8f, "Fullscreen expands the console across the real canvas.");
        string fullscreen = ScreenshotPath("fullscreen");
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(fullscreen);
        _report.screenshots.Add(fullscreen);

        zoom.ZoomMagnification = Mathf.Min(2, originalZoom + .5f);
        yield return new WaitForSecondsRealtime(.5f);
        Canvas.ForceUpdateCanvases();
        VerifyLayout("Fullscreen console after native zoom increase");
        Check(Inside(_container, _canvas), "Fullscreen follows real DynamicCanvasScaler zoom without leaving the canvas.");
        zoom.ZoomMagnification = originalZoom;
        yield return new WaitForSecondsRealtime(.5f);
        Canvas.ForceUpdateCanvases();

        _console.Deactivate();
        yield return null;
        CheckOverlayLayer(false, "Closed fullscreen console");
        _console.Activate(false);
        yield return new WaitForSecondsRealtime(.3f);
        Canvas.ForceUpdateCanvases();
        VerifyLayout("Fullscreen after closing and reopening QC");
        CheckOverlayLayer(true, "Reopened fullscreen console");
        Click("Fullscreen");
        yield return new WaitForSecondsRealtime(.3f);
        Check(nativeGeometry.Matches(_container), "Restore returns to the previous reachable window geometry.");
        CheckOverlayLayer(false, "Restored windowed console");

        // Detach once to obtain QC's native presentation, then test exact restoration through a second attach.
        _panel.Detach();
        yield return null;
        Canvas.ForceUpdateCanvases();
        var nativeContent = _scroll.content;
        bool nativeActive = nativeContent.gameObject.activeSelf;
        var frame = (RectTransform)_scroll.viewport.parent;
        Vector2 oldMin = frame.offsetMin, oldMax = frame.offsetMax;
        var nativeColours = new[] { _container.GetComponent<Image>(), _scroll.GetComponent<Image>() }
            .Where(item => item).Distinct().ToDictionary(item => item, item => item.color);
        nativeGeometry = new Geometry(_container);
        var interactionStates = _container.GetComponentsInChildren<Behaviour>(true)
            .Where(item => item is DraggableUI || item is ResizableUI).ToDictionary(item => item, item => item.enabled);
        _panel.Attach(_service);
        yield return new WaitForSecondsRealtime(.3f);
        RefreshOwnedReferences();
        Click("Fullscreen");
        yield return new WaitForSecondsRealtime(.3f);
        Check(interactionStates.Keys.All(item => !item.enabled), "Native drag and resize controls are suspended during fullscreen.");
        _panel.Detach();
        yield return null;
        Canvas.ForceUpdateCanvases();
        Check(_scroll.content == nativeContent && nativeContent.gameObject.activeSelf == nativeActive && frame.offsetMin == oldMin && frame.offsetMax == oldMax,
            "Detach restores QC's original content, visibility and viewport offsets.");
        Check(nativeGeometry.Matches(_container) && interactionStates.All(item => item.Key.enabled == item.Value), "Detach restores exact native geometry and control enabled states.");
        Check(nativeColours.All(item => item.Key.color == item.Value), "Detach restores native shell colours.");
        Check(!_console.GetComponentsInChildren<Transform>(true).Any(item => item.name == "UI_Diagnostics_DiagnosticsControls"), "Detach removes the owned header.");
        _panel.Attach(_service);
        yield return new WaitForSecondsRealtime(.3f);
        RefreshOwnedReferences();
        Check(_console.GetComponentsInChildren<Transform>(true).Count(item => item.name == "UI_Diagnostics_DiagnosticsControls") == 1, "Reattachment creates exactly one owned header.");
        VerifyLayout("Reattached console");
        // The real release-player slider must work with pointer/keyboard UI and survive reattachment.
        _service.Preferences.FramesPerSecond = true;
        _service.Preferences.OverlayAutoSize = true;
        _service.Save();
        Click("Overlay");
        _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 640);
        _container.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 650);
        yield return new WaitForSecondsRealtime(.4f);
        var slider = _console.GetComponentsInChildren<Slider>(true).Single(item => item.name == "UI_Diagnostics_BackgroundTransparency");
        var overlayImage = _console.GetComponentsInChildren<RectTransform>(true).Single(item => item.name == "UI_Diagnostics_DiagnosticsPerformanceOverlay").GetComponent<Image>();
        var metricText = overlayImage.GetComponentInChildren<TextMeshProUGUI>();
        Color textColour = metricText.color;
        Check(slider.gameObject.activeInHierarchy && Inside((RectTransform)slider.transform, _scroll.viewport), "Metrics exposes its labelled transparency slider in the scroll viewport.");
        foreach (int transparency in new[] { 0, 100, 65 })
        {
            slider.value = transparency;
            Check(Mathf.Abs(overlayImage.color.a - (1 - transparency / 100f)) < .001f && metricText.color == textColour,
                "Transparency " + transparency + "% previews immediately without fading metric text.");
            Check(_service.Preferences.OverlayBackgroundTransparency == transparency, "Slider saves " + transparency + "% to shared preferences.");
        }
        slider.OnMove(new UnityEngine.EventSystems.AxisEventData(UnityEngine.EventSystems.EventSystem.current) { moveDir = UnityEngine.EventSystems.MoveDirection.Right });
        Check(slider.value == 66 && _service.Preferences.OverlayBackgroundTransparency == 66, "A keyboard arrow adjusts and saves the slider.");
        _panel.Detach();
        yield return null;
        _panel.Attach(_service);
        yield return new WaitForSecondsRealtime(.3f);
        RefreshOwnedReferences();
        Click("Overlay");
        yield return new WaitForSecondsRealtime(.3f);
        slider = _console.GetComponentsInChildren<Slider>(true).Single(item => item.name == "UI_Diagnostics_BackgroundTransparency");
        Check(slider.value == 66, "Reattachment restores exactly one slider with the saved transparency.");
        string transparencyScreenshot = ScreenshotPath("transparency");
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(transparencyScreenshot);
        _report.screenshots.Add(transparencyScreenshot);
        var selection = VerifyTextSelection();
        try { while (selection.MoveNext()) yield return selection.Current; }
        finally { (selection as IDisposable)?.Dispose(); }
        deadline = Time.realtimeSinceStartupAsDouble + 10;
        while (_report.screenshots.Any(path => !File.Exists(path)) && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        Check(_report.screenshots.All(File.Exists), "Actual player screenshots were written.");
    }

    /// <summary>Exercises selection, clipboard contents and restoration using the fixture's configured console.</summary>
    /// <returns>The selection scenario coroutine.</returns>
    private IEnumerator VerifyTextSelection()
    {
        string clipboard = GUIUtility.systemCopyBuffer;
        int invocations = 0;
        Action<string> invoked = _ => invocations++;
        _console.OnInvoke += invoked;
        try
        {
            Click("Player");
            Click("Logs");
            _service.PauseDisplay(false);
            _service.SetHistoryLimit(2);
            var filter = _service.Preferences.Player;
            filter.Topics.Clear(); filter.Topics.Add("SelectionAcceptance");
            filter.Info = filter.Warning = filter.Error = false;
            _service.Save();
            _service.Capture(new ForgeLogMessage("drag-copy <b>literal tags</b>\nSecond source line", FORGE_SEVERITY.WARNING,
                FORGE_AUDIENCE.PLAYER, new[] { "SelectionAcceptance" }));
            _service.Capture(new ForgeLogMessage("Second record\n" + new string('x', 20000) + "\nLast source line", FORGE_SEVERITY.WARNING,
                FORGE_AUDIENCE.PLAYER, new[] { "SelectionAcceptance" }));
            _service.Tick();
            yield return new WaitForSecondsRealtime(.3f);
            _console.OverrideConsoleInput("unsubmitted command draft", false);
            var originalKeys = _console.KeyConfig;
            Click("Select text");
            yield return new WaitForSecondsRealtime(.4f);
            Canvas.ForceUpdateCanvases();
            var output = SelectionInput();
            string snapshot = output.text;
            Check(output.isFocused && output.readOnly && !output.richText && !output.textComponent.richText,
                "Selection uses the actual focused read-only TMP input with literal source text.");
            Check(snapshot.Length > 16383 && snapshot.Contains("<b>literal tags</b>\nSecond source line") && snapshot.Contains("Second record\n") && snapshot.EndsWith("Last source line"),
                "Selection preserves literal tags and newlines across records beyond the first TMP glyph mesh.");
            CheckSelectionKeys(originalKeys);
            Check(!_scroll.enabled && !_scroll.content.gameObject.activeSelf, "Selection suspends only the ordinary history scroller and rows.");
            DragSelection(output, snapshot.IndexOf("drag-copy", StringComparison.Ordinal), "drag-copy".Length);
            output.ProcessEvent(Event.KeyboardEvent("^c"));
            Check(GUIUtility.systemCopyBuffer == "drag-copy", "Pointer dragging copies exactly the selected source substring.");
            yield return null;
            Canvas.ForceUpdateCanvases();
            var caret = output.GetComponentInChildren<TMP_SelectionCaret>(true);
            Check(caret && caret.canvasRenderer.GetMesh() && caret.canvasRenderer.GetMesh().vertexCount > 0,
                "First-use text selection has a real visible highlight mesh.");
            output.ProcessEvent(Event.KeyboardEvent("^a"));
            output.ProcessEvent(Event.KeyboardEvent("^c"));
            Check(GUIUtility.systemCopyBuffer == snapshot, "Native TMP Ctrl+A and Ctrl+C copy the entire loaded snapshot without truncation.");
            foreach (string key in new[] { "x", "backspace", "delete", "^v", "^x", "up", "down", "tab", "return" })
                output.ProcessEvent(Event.KeyboardEvent(key));
            yield return new WaitForSecondsRealtime(.3f);
            Check(output.text == snapshot && _input.text == "unsubmitted command draft" && invocations == 0,
                "Typing, deletion, cut, paste and navigation leave output read-only and the native draft unexecuted.");
            CheckSelectionKeys(originalKeys);

            _console.FocusConsoleInput();
            yield return new WaitForSecondsRealtime(.3f);
            Check(_console.KeyConfig == originalKeys, "Focusing native command input restores the exact prior key asset.");
            GUIUtility.systemCopyBuffer = "GeurtsGameForge.Diagnostics.Help";
            _input.ProcessEvent(Event.KeyboardEvent("^a"));
            _input.ProcessEvent(Event.KeyboardEvent("^v"));
            yield return new WaitForSecondsRealtime(.3f);
            Check(_input.text == "GeurtsGameForge.Diagnostics.Help" && invocations == 0,
                "Pasting into Quantum Console's existing input prepares a draft without executing it.");
            output.Select(); output.ActivateInputField();
            yield return new WaitForSecondsRealtime(.3f);
            CheckSelectionKeys(originalKeys);
            _service.Capture(new ForgeLogMessage("Captured during selection", FORGE_SEVERITY.WARNING,
                FORGE_AUDIENCE.PLAYER, new[] { "SelectionAcceptance" }));
            _service.Tick();
            yield return new WaitForSecondsRealtime(.3f);
            Check(output.text == snapshot && _service.ReadPage().Any(row => row.Record.Message == "Captured during selection"),
                "Incoming records remain captured while the selected snapshot stays stable.");
            _service.PauseDisplay(true);
            _service.Response("Hidden selection response", FORGE_AUDIENCE.DEVELOPER);
            yield return new WaitForSecondsRealtime(.3f);
            Check(output.gameObject.activeSelf && output.text == snapshot && _service.DisplayPaused,
                "Display pause and hidden Developer responses preserve Player's selection.");
            _service.Response("Visible selection response", FORGE_AUDIENCE.PLAYER);
            yield return new WaitForSecondsRealtime(.3f);
            CheckSelectionEnded(originalKeys, "Allowed Player response");
            Check(_service.DisplayPaused && _service.ReadPage().Any(row => row.Record.Message == "Visible selection response"),
                "Allowed responses exit selection and remain visible without resuming ordinary logs.");

            Click("Select text");
            yield return new WaitForSecondsRealtime(.3f);
            filter.Info = true; _service.Save();
            yield return new WaitForSecondsRealtime(.3f);
            CheckSelectionEnded(originalKeys, "Changed visible filter");
            filter.Info = false; _service.Save();
            Click("Select text");
            yield return new WaitForSecondsRealtime(.3f);
            Click("Developer");
            yield return new WaitForSecondsRealtime(.3f);
            CheckSelectionEnded(originalKeys, "Changed channel");
            Click("Player");
            Click("Select text");
            yield return new WaitForSecondsRealtime(.3f);
            _console.Deactivate();
            yield return null;
            Check(!output.gameObject.activeSelf && _console.KeyConfig == originalKeys, "Closing QC releases selection and restores native keys.");
            _console.Activate(false);
            yield return new WaitForSecondsRealtime(.3f);
            CheckSelectionEnded(originalKeys, "Reopened console");
            Click("Select text");
            yield return new WaitForSecondsRealtime(.3f);
            _panel.Detach();
            yield return null;
            Check(!output && _console.KeyConfig == originalKeys && _scroll.enabled, "Detach destroys owned selectable output and restores native key/scroller ownership.");
            _panel.Attach(_service);
            yield return new WaitForSecondsRealtime(.3f);
            RefreshOwnedReferences();
            Click("Logs");
            _service.PauseDisplay(false);
            _service.Capture(new ForgeLogMessage("Selected text stays readable with a green highlight.\nLiteral source: <b>tags</b>", FORGE_SEVERITY.WARNING,
                FORGE_AUDIENCE.PLAYER, new[] { "SelectionAcceptance" }));
            _service.Capture(new ForgeLogMessage("Copy with Ctrl+C, then paste into the command input.\nPasting never runs a command automatically.", FORGE_SEVERITY.WARNING,
                FORGE_AUDIENCE.PLAYER, new[] { "SelectionAcceptance" }));
            _service.Tick();
            Click("Latest");
            yield return new WaitForSecondsRealtime(.3f);
            Click("Select text");
            yield return new WaitForSecondsRealtime(.3f);
            Check(_console.GetComponentsInChildren<TMP_InputField>(true).Count(item => item.name == "UI_Diagnostics_DiagnosticsSelectableOutput") == 1,
                "Reattachment creates exactly one selectable output field.");
            output = SelectionInput();
            output.ProcessEvent(Event.KeyboardEvent("^a"));
            // ProcessEvent bypasses OnUpdateSelected's normal keyboard redraw; request that redraw explicitly.
            output.ForceLabelUpdate();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Check(output.isFocused && Mathf.Abs(output.selectionStringAnchorPosition - output.selectionStringFocusPosition) == output.text.Length,
                "The screenshot holds actual keyboard focus and the complete selected source range.");
            var selectedCaret = output.GetComponentInChildren<TMP_SelectionCaret>(true);
            Check(selectedCaret && selectedCaret.canvasRenderer.GetMesh() && selectedCaret.canvasRenderer.GetMesh().vertexCount > 4,
                "The screenshot includes a generated multiline selection highlight after the keyboard redraw.");
            VerifyLayout("Selected output after reattachment");
            string selectionScreenshot = ScreenshotPath("selection");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(selectionScreenshot);
            _report.screenshots.Add(selectionScreenshot);
        }
        finally
        {
            GUIUtility.systemCopyBuffer = clipboard;
            _console.OnInvoke -= invoked;
        }
    }

    /// <summary>Finds the owned selectable output under the console.</summary>
    /// <returns>The selectable output field.</returns>
    private TMP_InputField SelectionInput() => _console.GetComponentsInChildren<TMP_InputField>(true).Single(item => item.name == "UI_Diagnostics_DiagnosticsSelectableOutput");
    /// <summary>Verifies that selection cleared and native state returned after the supplied action.</summary>
    /// <param name="originalKeys">Native keys before selection.</param>
    /// <param name="cause">Action that ended selection.</param>
    private void CheckSelectionEnded(QuantumKeyConfig originalKeys, string cause)
    {
        Check(!SelectionInput().gameObject.activeSelf && _console.KeyConfig == originalKeys && _scroll.enabled && _scroll.content.gameObject.activeSelf,
            cause + " exits selection and restores the original command keys and history rows.");
    }
    /// <summary>Verifies which native command keys are masked while text is selected.</summary>
    /// <param name="originalKeys">Native keys before selection.</param>
    private void CheckSelectionKeys(QuantumKeyConfig originalKeys)
    {
        var keys = _console.KeyConfig;
        Check(keys && keys != originalKeys && keys.SubmitCommandKey == KeyCode.None && keys.NextCommandKey == KeyCode.None && keys.PreviousCommandKey == KeyCode.None &&
            keys.SelectNextSuggestionKey.Key == KeyCode.None && keys.SelectPreviousSuggestionKey.Key == KeyCode.None && keys.DeleteWordBeforeCursorKey.Key == KeyCode.None && keys.CancelActionsKey.Key == KeyCode.None,
            "Output focus masks native submit/history/autocomplete/deletion and Ctrl+C action cancellation.");
        Check(keys.ShowConsoleKey.Equals(originalKeys.ShowConsoleKey) && keys.HideConsoleKey.Equals(originalKeys.HideConsoleKey) &&
            keys.ToggleConsoleVisibilityKey.Equals(originalKeys.ToggleConsoleVisibilityKey) && keys.ZoomInKey.Equals(originalKeys.ZoomInKey) && keys.ZoomOutKey.Equals(originalKeys.ZoomOutKey),
            "Selection preserves the existing console visibility and zoom shortcuts.");
    }
    /// <summary>Dispatches pointer input between two character positions in the selectable output.</summary>
    /// <param name="output">Selectable text field.</param>
    /// <param name="startIndex">Source index of the first character.</param>
    /// <param name="length">Number of characters in the requested range.</param>
    private void DragSelection(TMP_InputField output, int startIndex, int length)
    {
        var text = output.textComponent;
        text.ForceMeshUpdate();
        var first = text.textInfo.characterInfo.First(item => item.index == startIndex);
        var last = text.textInfo.characterInfo.First(item => item.index == startIndex + length - 1);
        var raycaster = output.GetComponentInParent<GraphicRaycaster>();
        Vector2 start = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera, text.transform.TransformPoint(
            new Vector3(Mathf.Lerp(first.origin, first.xAdvance, .1f), (first.ascender + first.descender) * .5f, 0)));
        Vector2 end = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera, text.transform.TransformPoint(
            new Vector3(Mathf.Lerp(last.origin, last.xAdvance, .9f), (last.ascender + last.descender) * .5f, 0)));
        var pointer = new PointerEventData(EventSystem.current)
        {
            button = PointerEventData.InputButton.Left, position = start,
            pointerPressRaycast = new RaycastResult { gameObject = output.gameObject, module = raycaster, screenPosition = start },
            pointerCurrentRaycast = new RaycastResult { gameObject = output.gameObject, module = raycaster, screenPosition = start }
        };
        Check(ExecuteEvents.ExecuteHierarchy(text.gameObject, pointer, ExecuteEvents.pointerDownHandler) == output.gameObject &&
            ExecuteEvents.GetEventHandler<IDragHandler>(text.gameObject) == output.gameObject, "The pointer selects TMP text without dragging the parent history or console.");
        ExecuteEvents.Execute(output.gameObject, pointer, ExecuteEvents.beginDragHandler);
        pointer.delta = end - start; pointer.position = end;
        ExecuteEvents.Execute(output.gameObject, pointer, ExecuteEvents.dragHandler);
        ExecuteEvents.Execute(output.gameObject, pointer, ExecuteEvents.endDragHandler);
        ExecuteEvents.Execute(output.gameObject, pointer, ExecuteEvents.pointerUpHandler);
    }

    /// <summary>Refreshes the fixture's references to the current console controls.</summary>
    private void RefreshOwnedReferences()
    {
        _header = _console.GetComponentsInChildren<RectTransform>(true).Single(item => item.name == "UI_Diagnostics_DiagnosticsControls");
        _container = (RectTransform)_scroll.transform.parent;
    }
    /// <summary>Finds the Diagnostics button whose owned name is derived from the supplied key.</summary>
    /// <param name="key">Control key under test.</param>
    /// <returns>The matching Diagnostics button.</returns>
    private Button Control(string key) => _header.GetComponentsInChildren<Button>(true).Single(item => item.name == "UI_Diagnostics_" + string.Concat(System.Text.RegularExpressions.Regex.Split(key, "[^A-Za-z0-9]+").Where(word => word.Length > 0).Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1))));
    /// <summary>Records whether the metrics overlay has the expected order relative to the console.</summary>
    /// <param name="behind">Whether the overlay must be behind the console.</param>
    /// <param name="description">Scenario label for the check.</param>
    private void CheckOverlayLayer(bool behind, string description)
    {
        var overlay = _console.GetComponentsInChildren<RectTransform>(true).Single(item => item.name == "UI_Diagnostics_DiagnosticsPerformanceOverlay");
        Check(overlay.parent == _container.parent && (overlay.GetSiblingIndex() < _container.GetSiblingIndex()) == behind,
            description + (behind ? ": the performance overlay is behind QC so it cannot cover fullscreen controls."
                : ": the performance overlay and its handles are above the closed or windowed container."));
    }
    /// <summary>Invokes the matching Diagnostics control after checking that it is available.</summary>
    /// <param name="key">Key identifying the Diagnostics button.</param>
    private void Click(string key)
    {
        Button button = Control(key);
        Check(button.interactable, key + " is enabled when requested.");
        button.onClick.Invoke();
    }
    /// <summary>Checks that channel, window, view and log controls stay in their owned groups.</summary>
    private void VerifyGroups()
    {
        CheckGroup("Channel", "Player", "Developer");
        CheckGroup("Window controls", "Fullscreen");
        CheckGroup("Views", "Logs", "Topics", "Health", "Inspect", "Overlay", "History", "Session");
        CheckGroup("Log actions", "Pause/resume", "Older", "Newer", "Latest", "Select text", "Help");
        Check(Control("Player").transform.parent.GetComponentsInChildren<Button>(true).Length == 2, "Channel contains only Player and Developer.");
    }
    /// <summary>Records whether the named controls belong to the supplied Diagnostics group.</summary>
    /// <param name="group">Expected owner group.</param>
    /// <param name="controls">Controls expected under the group.</param>
    private void CheckGroup(string group, params string[] controls)
    {
        Check(controls.All(id => Control(id).GetComponentsInParent<Transform>(true).Any(item => item.name == "UI_Diagnostics_" + string.Concat(System.Text.RegularExpressions.Regex.Split(group, "[^A-Za-z0-9]+").Where(word => word.Length > 0).Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1))))), group + " has the correct controls.");
    }
    /// <summary>Checks the owned header, native input and log viewport bounds for the named fixture state.</summary>
    /// <param name="description">Scenario label used in recorded checks.</param>
    private void VerifyLayout(string description)
    {
        Canvas.ForceUpdateCanvases();
        Check(_header.GetComponent<LayoutElement>().ignoreLayout && Inside(_header, _container), description + ": the header remains inside QC without entering its native layout flow.");
        Check(_scroll.viewport.rect.height > 30 && Disjoint(_header, _scroll.viewport) && Disjoint(_header, (RectTransform)_input.transform) && Disjoint(_scroll.viewport, (RectTransform)_input.transform), description + ": logs, header and native input do not overlap.");
        if (_scroll.verticalScrollbar) Check(Disjoint(_header, (RectTransform)_scroll.verticalScrollbar.transform), description + ": native scrollbar stays clear of the header.");
        Button[] buttons = _header.GetComponentsInChildren<Button>(true);
        Check(buttons.All(button => Inside((RectTransform)button.transform, _header) && ((RectTransform)button.transform).rect.height >= 20), description + ": every toolbar action stays reachable.");
        for (int first = 0; first < buttons.Length; first++)
            for (int second = first + 1; second < buttons.Length; second++)
                if (!Disjoint((RectTransform)buttons[first].transform, (RectTransform)buttons[second].transform))
                    throw new InvalidOperationException(description + ": overlapping actions " + buttons[first].name + " and " + buttons[second].name);
        foreach (TextMeshProUGUI text in _header.GetComponentsInChildren<TextMeshProUGUI>())
        {
            text.ForceMeshUpdate();
            if (text.isTextOverflowing || !Inside((RectTransform)text.transform, _header)) throw new InvalidOperationException(description + ": clipped label " + text.name + " / " + text.text);
        }
        Check(true, description + ": all control labels and explanations are complete.");
    }
    /// <summary>Checks whether green exceeds the red and blue channels by the fixture margin.</summary>
    /// <param name="color">Colour taken from the control property.</param>
    /// <returns>True when the green-accent condition is met.</returns>
    private static bool IsGreen(Color color) => color.g > color.r + .1f && color.g > color.b + .1f;
    /// <summary>Checks for separated control bounds in the shared canvas coordinates.</summary>
    /// <param name="first">First control rectangle.</param>
    /// <param name="second">Second control rectangle.</param>
    /// <returns>True when the rectangles do not overlap beyond the fixture tolerance.</returns>
    private bool Disjoint(RectTransform first, RectTransform second)
    {
        Rect a = Bounds(first, _canvas), b = Bounds(second, _canvas);
        return Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) <= .5f || Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) <= .5f;
    }
    /// <summary>Checks that a control fits within its expected owner's rectangle.</summary>
    /// <param name="item">Control rectangle to check.</param>
    /// <param name="parent">Expected containing rectangle.</param>
    /// <returns>True when the rectangle is contained within the fixture tolerance.</returns>
    private static bool Inside(RectTransform item, RectTransform parent)
    {
        Rect bounds = Bounds(item, parent), allowed = parent.rect;
        return bounds.xMin >= allowed.xMin - 1 && bounds.yMin >= allowed.yMin - 1 && bounds.xMax <= allowed.xMax + 1 && bounds.yMax <= allowed.yMax + 1;
    }
    /// <summary>Projects the control's corners into the reference transform's coordinates.</summary>
    /// <param name="item">Control to measure.</param>
    /// <param name="relativeTo">Coordinate reference.</param>
    /// <returns>The enclosing bounds in the reference coordinates.</returns>
    private static Rect Bounds(RectTransform item, RectTransform relativeTo)
    {
        var corners = new Vector3[4]; item.GetWorldCorners(corners);
        Vector2 min = relativeTo.InverseTransformPoint(corners[0]), max = min;
        foreach (Vector3 corner in corners) { Vector2 point = relativeTo.InverseTransformPoint(corner); min = Vector2.Min(min, point); max = Vector2.Max(max, point); }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
    /// <summary>Resolves the legacy optional capture path beside the fixture evidence file.</summary>
    /// <param name="state">Fixture state included in the filename.</param>
    /// <returns>The full path for that optional capture.</returns>
    private string ScreenshotPath(string state) => Path.Combine(Path.GetDirectoryName(_evidence), Path.GetFileNameWithoutExtension(_evidence) + "-" + state + ".png");
    /// <summary>Records a successful check or stops the fixture with the supplied failure message.</summary>
    /// <param name="condition">Observed test condition.</param>
    /// <param name="message">Check description and failure context.</param>
    private void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        _report.checks.Add(message);
    }
    /// <summary>Writes the final report and exits unless the standalone fixture is held open.</summary>
    /// <param name="error">Terminal fixture error, or null after success.</param>
    private void Finish(Exception error)
    {
        _report.passed = error == null;
        _report.error = error?.ToString();
        _report.completedUtc = DateTime.UtcNow.ToString("O");
        _report.screenWidth = Screen.width; _report.screenHeight = Screen.height;
        File.WriteAllText(_evidence, JsonUtility.ToJson(_report, true));
        Destroy(gameObject);
        if (!_report.heldForReview) Application.Quit(error == null ? 0 : 1);
    }
    private readonly struct Geometry
    {
        private readonly Vector2 _min, _max, _pivot, _offsetMin, _offsetMax;
        private readonly Vector3 _scale;
        /// <summary>Captures anchors, pivot, offsets and scale for a later restore check.</summary>
        /// <param name="rect">Rectangle whose geometry is captured.</param>
        internal Geometry(RectTransform rect) { _min = rect.anchorMin; _max = rect.anchorMax; _pivot = rect.pivot; _offsetMin = rect.offsetMin; _offsetMax = rect.offsetMax; _scale = rect.localScale; }
        /// <summary>Compares a rectangle with the captured window geometry.</summary>
        /// <param name="rect">Rectangle after the restore action.</param>
        /// <returns>True when the captured properties match.</returns>
        internal bool Matches(RectTransform rect) => rect.anchorMin == _min && rect.anchorMax == _max && rect.pivot == _pivot && rect.offsetMin == _offsetMin && rect.offsetMax == _offsetMax && rect.localScale == _scale;
    }
}
