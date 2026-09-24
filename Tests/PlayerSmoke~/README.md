# Standalone console presentation acceptance probe

This ignored test-tool folder is not imported by Unity. It contains no licensed assets.

In a disposable validation project with licensed Quantum Console and the real God-configured bootstrap scene, copy `DiagnosticsConsolePresentationProbe.cs` into `Assets`. Build the actual scene into a standalone player. The script starts itself only when the player receives:

```text
-ggfConsoleEvidence <absolute-output-path.json>
```

No scene attachment or NUnit test assembly is needed. Do not pass the older `-ggfEvidence` argument at the same time; that activates a separate existing acceptance probe.

Add `-ggfConsoleHold` to write the outcome and leave the player running for manual control checks after either success or failure. The JSON records `heldForReview: true`; inspect its `passed` and `error` fields because hold mode intentionally does not exit. Without this argument, success/failure still exits with code 0/1.

The probe checks the real grouped controls, channel policy, paused Help response, narrow and minimum window layouts, native DynamicCanvasScaler zoom, console fullscreen, close/reopen, overlay stacking and detach/reattach restoration. A fullscreen console must cover the performance overlay; closing or restoring the console puts the overlay and its handles above the window again. The probe leaves vendor assets and the application's fullscreen mode unchanged. It writes JSON with the Unity/package versions, successful checks and any failure, captures narrow/fullscreen PNGs beside the JSON, and normally exits with code 0 on success or 1 on failure. This is development evidence, not a shipped Diagnostics export feature.

Run with a visible player window and a graphics device: hidden D3D11 windows can produce black screenshots, and `-nographics` cannot provide visual evidence. The probe checks screenshot file creation; inspect the images before claiming their rendered contents passed. Remove the copied test source from the disposable validation project before making unrelated production builds.

The selection checks exercise actual TMP pointer selection, a visible selection mesh, Ctrl+A/C beyond 16,383 characters, read-only output, native command-field paste without execution, stable capture, audience/filter/response invalidation and focus/close/detach cleanup. A selection PNG shows literal output and the green highlight. The probe restores the system clipboard in `finally`; it never submits pasted text. EditMode tests separately exercise the real Odin Editor's selection, copy and read-only behavior. The PlayMode suite also covers selection scrollbar focus and the runtime rendered-line capacity guard.
