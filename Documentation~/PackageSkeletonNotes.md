# Package Skeleton Notes

> Historical skeleton notes, superseded by the implemented Diagnostics 0.3.0 package. See the current README and setup guide.

## Package Identity

Technical package name:

```text
com.geurts.gameforge.diagnostics
```

Human-facing Package Manager display name:

```text
Geurts Game Forge Diagnostics
```

Current package version:

```text
0.1.1
```

## Update Workflow Rule

Every future ChatGPT edit/update for this package should include:

1. A package version bump in `package.json`.
2. A changelog entry for that version.
3. A downloadable update zip.
4. A `.bat` updater placed directly inside the update folder.
5. Staged update files under `UpdateFiles/`.
6. An `UpdateManifest.txt` listing exactly which files should be copied into the real package.

Expected unzip location:

```text
UnityProject/Packages/GeurtsDiagnostics_Update_vX_Y_Z/
```

Expected real package location:

```text
UnityProject/Packages/com.geurts.gameforge.diagnostics/
```

The updater should be run from inside the update folder and should update the sibling real package folder.

## Scope Guard

This update does not add runtime scripts, cloud logging, crash reporting, or advanced profiler features.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.diagnostics",
  "packageVersion": "0.11.24",
  "dependencies": {
    "com.geurts.gameforge.god": "0.50.0",
    "com.unity.modules.uielements": "1.0.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
