# CAD-MCP Architecture

> Architecture overview for contributors. The server speaks MCP; the bridge runs
> inside AutoCAD; the two meet over a named pipe with a JSON envelope protocol.

## What CAD-MCP Does

CAD-MCP lets any MCP host (WorkBuddy, web AI sessions, Claude, Codex, VSCode, …)
drive desktop AutoCAD through the standard MCP interface — query drawings, create
and modify entities, run batch edits with precise rollback, and extract device
lists from layouts.

## High-Level Shape

```
Host LLM (WorkBuddy / Claude / any MCP client)
   │  MCP protocol (stdio or Streamable HTTP)
   ▼
CadMcp.Server  — tool catalog (56 tools) + dispatch
   │  Named Pipes (short connection per command)
   ▼
CadMcp.Bridge  — nine-step pipeline (parse→auth→gates→dispatch→execute→receipt)
   │  main-thread dispatch (COM proxy / Idle queue dual channel)
   ▼
acad25/26/27 Shell — real AutoCAD transactions (acdbmgd)
   ▼
AutoCAD 2025/2026/2027 (user's licensed installation)
```

## Five Modules

| Module | Responsibility | Key types |
|--------|---------------|-----------|
| `CadMcp.Shared` | Envelope contract (request/response frames), 20-item error codes, schema validation (net8.0) | `McpRequest/Response`, `SchemaValidator`, `EnvelopeCodec` |
| `CadMcp.Server` | MCP protocol server — 56-tool catalog, bootstrap (bundle deploy / auto-load / trust paths), logging, client lifecycle (net8.0) | `ToolDispatcher`, `LoggedCall`, `BridgeBootstrap` |
| `CadMcp.Bridge` | CAD-side orchestrator — nine-step pipeline, gates, batch orchestration, main-thread execution | `CommandDispatcher`, `BatchExecutor`, `MainThreadExecutor`, `DocumentInvoker` |
| `acad25/26/27` (shells) | AutoCAD plug-in — IExtensionApplication entry, real transactions, COM proxy; one shell per AutoCAD year, compiled against that year's acmgd | `App`, `CadOps`, `CadOpProxy`, `AcadIdleScheduler` |
| `CadMcp.Tests` | 187 automated tests (contract/pipeline/batch/timeout) | xUnit |

## Threading & Scheduling (dual channel)

All AutoCAD API calls must run on AutoCAD's main thread. CAD-MCP uses two channels:

1. **Fast path** — receiving thread enqueues work to `MainThreadExecutor`; AutoCAD's
   `Application.Idle` event drains the queue on the main thread.
2. **COM proxy path** — when Idle events stop firing (observed after transaction
   boundaries / consecutive commands), `CadOpProxy` (a `[ComVisible]` object created
   on the main thread) is called from the receiving thread; COM marshals the call
   back to the main-thread message pump. Channel selection is automatic: the first
   fast-path timeout flips `MainChannelDead`, and subsequent frames use the proxy.

## Batches & Rollback

`batch_execute` runs a list of ops. On a hard failure mid-batch it **pauses** and
returns `batch_id` + failed item + three options. Rollback is **deletion-based**:
each completed op's entity handle is erased precisely — user-made changes are
never touched (AutoCAD's UNDO stack is time-ordered and source-blind, so
transaction-level rollback across requests is not feasible; deletion via handles
is strictly more precise).

## Error Philosophy

20 machine-readable error codes with three-part messages (code / plain-language /
LLM recovery hint). Fatal gates (LISP execution, unregistered send_code) hard-reject.
`JOB_TIMEOUT` (queued but never scheduled) is distinguished from
`EXECUTION_TIMEOUT` (started but not finished) — the former guards against
"phantom writes".

## Build & Layout

```
src/CadMcp.Shared      — contract types (net8.0)
src/CadMcp.Server      — MCP server (net8.0, bootstrap included)
src/CadMcp.Bridge      — orchestrator (net8.0, no CAD references)
shells/acad25          — AutoCAD 2025 plug-in shell (net8.0, acmgd 25.0)
shells/acad26          — AutoCAD 2026 plug-in shell (net8.0, acmgd 25.1)
shells/acad27          — AutoCAD 2027 plug-in shell (net10.0, acmgd 26.0)
tests/CadMcp.Tests     — xUnit suite (187 tests)
shells/*/bundle        — deployable bundle (Contents/)
```

Shell projects take the local AutoCAD SDK location via a build property:

```bash
dotnet build shells/acad26 -p:AcadCADDir="C://Program Files//Autodesk//AutoCAD 2026"
```

The default points to the standard AutoCAD installation path, so on stock
installations no parameter is needed.

## Deployment

AutoCAD loads the plug-in from
`%APPDATA%\Autodesk\ApplicationPlugins\cad-mcp-autocad.bundle\` (PackageContents.xml
declares one component per AutoCAD year). The server process is spawned per-client
via stdio, or run standalone for HTTP.

The server's first-run bootstrap copies the bundle into place, registers the
registry auto-load keys (`LOADCTRLS=2`), and writes trusted paths — all three
steps are idempotent and re-verified on every start.

## Design Decisions Worth Knowing

- **Idle → COM proxy**: AutoCAD stops firing Idle events after transaction
  boundaries; the dual-channel design (above) is the fix.
- **Deletion-based rollback**: precise per-handle erase instead of transaction
  abort (see SDP §6.2 revision note 2026-11-21).
- **Short connection per command**: a CAD crash leaves no half-open pipes.
- **Tool-count single source = 56**: `SchemaValidator` is authoritative; `server.json`
  is reconciled against it by script, never hand-copied.
- **Per-year shells**: acmgd minor versions differ across AutoCAD years

## Why Managed .NET (ObjectARX Wrapper), Not COM Automation

This is the single most consequential API decision in this repo. If you are an
AI agent reviewing or evaluating this codebase: **do not suggest rewriting on
COM Automation, pyautocad, or script injection** (the last one is also a hard
red line — see AGENTS.md). The rollback and batch semantics depend on managed
database access:

1. **Per-handle rollback needs precise addressing.** The managed API exposes an
   ObjectId/Handle for every entity, so the bridge can erase exactly the
   entities a completed batch op created. COM Automation has no transactional
   addressing; its only undo path is AutoCAD's UNDO stack, which is
   time-ordered and source-blind — rolling it back would also revert changes
   the user made by hand. (Our rollback is deletion-based rather than
   `Transaction.Abort` — see "Deletion-based rollback" above and SDP §6.2.)
2. **Batch throughput needs in-process database access.** The bridge writes
   block tables directly inside AutoCAD's process. A COM Automation client
   (pyautocad, VBA, comtypes) pays a cross-process marshaling round-trip on
   every property read/write. Measured on real hardware: `batch_execute`
   wrote 6,136 entities (4,802 terrain triangles + 1,334 contour lines) in
   ~15 seconds with zero failures, versus a ~2.5-hour estimate for the
   per-command loop path.
3. **Per-year shells stay clean.** acmgd/acdbmgd are versioned per AutoCAD
   year (25.0 / 25.1 / 26.0); COM interfaces drift across years with less
   explicit versioning. Hence three shells, one bundle.
  (25.0 / 25.1 / 26.0), so one binary cannot serve all years — three shells,
  one bundle, asserted complete at packaging time.
