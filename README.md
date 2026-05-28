# Geurts Diagnostics

**Brick:** 001  
**Package:** `com.geurts.gameforge.diagnostics`  
**Milestone:** 001 - Project Skeleton  
**Status:** Skeleton only, no runtime scripts included yet

---

## Purpose

`GeurtsDiagnostics` is the foundational diagnostics brick for Geurts Game Forge Unity projects.

This package will eventually provide:

- Centralised runtime logging.
- Required Quantum Console integration.
- Required Odin Inspector editor tooling.
- Developer and Player diagnostic modes.
- Runtime command registration.
- Performance monitoring with a small overlay.

This skeleton intentionally includes only package metadata, folder structure, documentation placeholders, and assembly definitions.

---

## Required Dependencies

Install these before implementing the runtime scripts:

1. **Quantum Console**
2. **Odin Inspector**

The assembly definitions currently keep references minimal so dependency assembly names can be patched after the assets are installed and verified.

---

## Install

Extract this zip at the Unity project root so the package lands here:

```text
Packages/com.geurts.gameforge.diagnostics/
```

Then open Unity and let it compile.

---

## Current Contents

Included now:

- `package.json`
- `README.md`
- `CHANGELOG.md`
- Runtime assembly definition
- Editor assembly definition
- Runtime folder placeholders
- Editor folder placeholders
- Sample folder placeholders
- Test folder placeholders
- Documentation placeholders

Not included yet:

- Runtime logging scripts
- Quantum Console bridge scripts
- Odin setup scripts
- Performance overlay scripts
- Tests
- Sample scene

---

## Assembly Strategy

Runtime assembly:

```text
Runtime/Geurts.GameForge.Diagnostics.Runtime.asmdef
```

Editor assembly:

```text
Editor/Geurts.GameForge.Diagnostics.Editor.asmdef
```

The runtime assembly currently has no explicit external references. The editor assembly references the runtime assembly only.

Patch later after dependency verification:

- Quantum Console runtime assembly reference.
- Odin runtime-safe assembly reference, if runtime scripts require Odin attributes.
- Odin editor assembly reference for editor tooling.

---

## Scope Guard

This skeleton does **not** include:

- Cloud logging.
- Crash reporting.
- Remote console.
- Advanced profiler graphs.
- Full multiplayer diagnostics.

Those are future features, not Milestone 001 skeleton work.

---

## Next Implementation Step

Build the first runtime vertical slice:

```text
GeurtsLogger
→ GeurtsLogEntry
→ GeurtsLogFormatter
→ GeurtsQuantumConsoleLogSink
→ Quantum Console
→ Diagnostics.Help
→ Performance.ToggleStats
→ Performance Overlay
```
