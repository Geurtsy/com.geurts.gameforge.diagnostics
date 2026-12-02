# Standalone console presentation acceptance probe

This ignored test-tool folder is not imported by Unity. It contains no licensed assets.

In a disposable validation project with licensed Quantum Console and the real God-configured bootstrap scene, copy `DiagnosticsConsolePresentationProbe.cs` into `Assets`. Build the actual scene into a standalone player. The script starts itself only when the player receives:

```text
-ggfConsoleEvidence <absolute-output-path.json>
```

No scene attachment or NUnit test assembly is needed. Do not pass the older `-ggfEvidence` argument at the same time; that activates a separate existing acceptance probe.

Add `-ggfConsoleHold` to write the outcome and leave the player running for explicitly authorized manual control checks after either success or failure. The JSON records `heldForReview: true`; inspect its `passed` and `error` fields because hold mode intentionally does not exit. Without this argument, success/failure still exits with code 0/1.

The probe checks console controls, channel policy, paused Help responses, narrow and minimum window geometry, canvas zoom, fullscreen transitions, overlay ordering, and detach/reattach restoration. It writes JSON with Unity and package versions, completed checks, and any failure. The presentation and selection scenario requires an isolated player environment because it uses the real clipboard and keyboard focus inside the player. To check bootstrap ownership in an unattended silent headless fixture, add `-ggfConsoleOwnershipOnly` and launch with `-disable-audio -batchmode -nographics`. The output remains development evidence.

Remove copied test source from the disposable validation project before unrelated production builds.
