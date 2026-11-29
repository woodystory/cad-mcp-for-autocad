# Changelog

All notable changes to CAD-MCP are documented here. Format follows
[Keep a Changelog](https://keepachangelog.com/) and [Semantic Versioning](https://semver.org/).

## [1.0.0] - 2026-11-27

**First public release.**

Multi-version AutoCAD MCP server: 56 tools driving AutoCAD 2025/2026/2027 from
any MCP host, with batch editing backed by precise per-handle rollback.

### Added

- **56-tool catalog** across four families: query/read (C-family, read-only),
  create/modify (entity ops), batch orchestration (`batch_execute` with
  pause-and-decide semantics: rollback / stop / skip), and document/file ops.
  Includes 3D primitives `create_3dface` / `create_line3d` (true x/y/z
  coordinates — terrain TIN, wireframe) added before release.
- **Three AutoCAD shells** — `acad25` / `acad26` / `acad27`, each compiled
  against its own Autodesk SDK minor version (acmgd 25.0 / 25.1 / 26.0); one
  bundle ships all three, `PackageContents.xml` declares one entry per year.
- **Registry-based auto-load** — server start-up writes
  `Applications\CadMcpBridge.*` keys (`LOADCTRLS=2`) under the matching
  `R25.0` / `R25.1` / `R26.0` version branch; same `Assembly.LoadFrom` path as
  manual `NETLOAD`.
- **First-run bootstrap** — connector registration auto-deploys the bridge
  bundle to `%APPDATA%\Autodesk\ApplicationPlugins\cad-mcp-autocad.bundle`,
  registers auto-load, and writes trusted paths (idempotent, re-verified every
  start; writes deferred while AutoCAD is running, retried on next start).
- **Structured error receipts** — 20 machine-readable error codes with
  three-part messages (code / plain-language / LLM recovery hint);
  `TARGET_NOT_FOUND` carries deployment and trust status so the host AI can
  guide first-time setup.
- **Batch rollback** — deletion-based precise rollback (per-completed-op entity
  handle erase); user-made changes are never touched. Verified: 151-op batch,
  150 erased, zero residue; 100/500/1000-op timing linear (0.7/2.6/4.8 s).
- **Test suite** — 187 xUnit tests: envelope contract, dispatch gates, batch
  semantics, timeouts, end-to-end pipeline (no AutoCAD needed for the suite).
- **Documents** — architecture overview, four-host installation guide
  (WorkBuddy / Doubao Work / TraeWork / QwenWork), testing guide, trademark
  notices.

### Notes

- Internal development builds prior to this release (0.1.0–0.1.3) were never
  published; this version is the baseline all future releases build on.
- Windows-only (AutoCAD .NET API requirement). Server and tests run without
  AutoCAD installed; plug-in shells require a licensed local AutoCAD.

[1.0.0]: https://github.com/<you>/cad-mcp-for-autocad/releases/tag/v1.0.0
