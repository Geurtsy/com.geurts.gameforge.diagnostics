# Geurts Game Forge Diagnostics

**Package Name:** `com.geurts.gameforge.diagnostics`  
**Display Name:** `Geurts Game Forge Diagnostics`  
**Current Version:** `0.1.1`  
**Status:** Milestone 001 package skeleton / pre-runtime implementation

`Geurts Game Forge Diagnostics` is the foundational diagnostics brick for Geurts Game Forge Unity projects.

It is planned to provide:

- Centralised runtime logging.
- Required Quantum Console integration.
- Required Odin Inspector editor tooling.
- Developer and Player diagnostic modes.
- Filterable logs by category and severity.
- Runtime command registration and help output.
- Performance monitoring with a small runtime overlay.
- Local log export for bug reporting and debugging.

## Required Dependencies

Install these in the Unity project before implementing or compiling the runtime slice:

1. Quantum Console.
2. Odin Inspector.

## Development Workflow

This package is intended to be developed as a Unity Package Manager package.

Recommended package folder:

```text
Packages/com.geurts.gameforge.diagnostics/
```

Recommended Git repository name:

```text
com.geurts.gameforge.diagnostics
```

## Versioning Rule

Every ChatGPT-generated package update should increment the package version in `package.json`.

This update sets the version to:

```text
0.1.1
```

## Current Update Notes

This update locks the human-facing display name as:

```text
Geurts Game Forge Diagnostics
```

The technical package name remains:

```text
com.geurts.gameforge.diagnostics
```
