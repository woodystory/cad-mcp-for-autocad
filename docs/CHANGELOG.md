# Changelog

All notable changes to CAD-MCP are documented here. Format follows [Keep a Changelog](https://keepachangelog.com/).

## [0.1.3] - 2026-11-27

### Added
- **Multi-version AutoCAD support**: separate plug-in shells for AutoCAD 2025, 2026 and 2027 (`acad25.dll` / `acad26.dll` / `acad27.dll`), each compiled against its own `acmgd` version (25.0.0.0 / 25.1.0.0 / 26.0.0.0). A single bundle ships all three; PackageContents.xml declares one entry per year and a registry-based auto-loader writes `LOADCTRLS=2` keys under the matching `R25.0` / `R25.1` / `R26.0` key.
- **connector-meta** now declares all three supported years; `acad_version` is auto-detected per running instance.

### Fixed
- Shell bundle completeness is now asserted at packaging time (a missing year DLL aborts the build) and the default `AcadCADDir` in each shell project points to the AutoCAD default installation path; custom locations are passed via `-p:AcadCADDir=`.

## [0.1.2] - 2026-11-26

### Changed
- Server runtime lowered from .NET 10 to **.NET 8** so the server process starts on machines without a .NET 10 preview runtime (AutoCAD 2025 ships .NET 8).

## [0.1.1] - 2026-11-26

### Added
- Registry-based auto-load (`Applications\CadMcpBridge.*` + `LOADCTRLS=2`): the bundle autoloader proved unreliable on AutoCAD 2025 (registered in `Loaded` but never invoked, silently); writing the Applications registry key uses the same `Assembly.LoadFrom` path as manual `NETLOAD` and works reliably. Trust-path registration runs at server start-up whenever AutoCAD is not running; if AutoCAD is running the write is deferred and retried on the next start.
- First-run bootstrap: on connector registration the server copies the bridge bundle to `%APPDATA%\Autodesk\ApplicationPlugins\cad-mcp-autocad.bundle`, registers auto-load, and writes trusted paths — a fresh user goes from "add connector" to "plug-in loaded" with one AutoCAD restart and no manual steps.

### Fixed
- Structured error receipts when AutoCAD is not reachable: `TARGET_NOT_FOUND` now carries the plug-in deployment/trust status in `recovery`, so the LLM tells the user exactly what to do (restart AutoCAD to finish initialization) instead of a generic "start AutoCAD" that misleads when AutoCAD is already running.
- `health` receipts include `bridge_bootstrap` / `bridge_trust` status fields (per SKILL.md contract).
