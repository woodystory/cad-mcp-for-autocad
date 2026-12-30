# Changelog

All notable changes to CAD-MCP are documented here. Format follows
[Keep a Changelog](https://keepachangelog.com/) and [Semantic Versioning](https://semver.org/).

## [1.1.0] - 2026-12-30

### Added

- **Preset skills +3**: `cadx-tag-renumber` (tag renumbering, v0.1.0) +
  `cadx-drawing-audit` (pre-release drawing audit: block reference dual-counting +
  empty layers + custom-rule review) + `cadx-skill-smith` (meta-skill: turns your
  rules into a new skill file via a five-step draft-confirm-write flow) — shipped as
  whole directories (SKILL.md + scripts/) with the installer, ready out of the box and
  visible via `skill_list`. Tutorial series: "CAD × AI Workflow" articles. Put custom
  rules in `~/cad-mcp-skills/` (never overwritten by upgrades; user dir wins on name
  conflicts).

## [1.0.2] - 2026-12-12

Release assets renamed to fixed names (aligned with the GStarCAD repo
discipline), plus fixes validated in gcad v1.0.0 ported back.

### Fixed

- **Fixed-name release assets** — zip/sha256 renamed to
  `cad-mcp-for-autocad-win-x64.zip` (version stamp dropped; stamped copies
  kept in local dist for traceability).
- `read_dwg_offline` guard disabled — instant `TOOL_DISABLED` rejection with
  `open_doc` reroute guidance (SDP #54iv mitigation).
- Bootstrap guarded by `OperatingSystem.IsWindows` (g20, ported from
  gstarsoft 58f3e19) — container introspection no longer triggers registry
  writes on non-Windows.
- Discovery `ListAvailable` skips instead of deleting on read failure
  (#50 port).
- Config discovery falls back to the exe directory (E-05 port).
- Trust Deferred re-entry re-check — write-back window defect fix (SDP #54i).
- Tool description debt cleared — `Descriptions` 6→56 full rich entries
  (SDP #53).
- Document-management commands no longer run inside transactions — state
  machine inversion cleared (SDP #54ii); health fold-back path unbound too
  (SDP #54iii).
- Performance fixes ported in three batches — #g18/#g19/block-reference
  enrichment A/B1/B2a (`query_entities` block refs carry `block_name`,
  optional `with_attributes`).

### Changed

- `vendor-ref-sources.md` moved out of the public tree (red-line self-check).
- AGENTS.md test-count wording synced.

## [1.0.1] - 2026-12-06

Registry-compliance republish — tool-count wording unified (54→56, matching
`ToolCommandRegistry` and `server.json`), `server.json` aligned with the
official 2025-12-11 schema, Gitee declared as the official mirror in README,
`glama.json` added for directory-site claim.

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

[1.1.0]: https://github.com/woodystory/cad-mcp-for-autocad/releases/tag/v1.1.0
[1.0.2]: https://github.com/woodystory/cad-mcp-for-autocad/releases/tag/v1.0.2
[1.0.1]: https://github.com/woodystory/cad-mcp-for-autocad/releases/tag/v1.0.1
[1.0.0]: https://github.com/woodystory/cad-mcp-for-autocad/releases/tag/v1.0.0
