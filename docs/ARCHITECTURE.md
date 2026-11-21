# CAD-MCP Architecture

> Derived from the Software Design Package (SDP) v1.0 — abridged for contributors.
> Up-to-date source of truth: `docs/20261112-SDP.md` (Chinese).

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
CadMcp.Server  — tool catalog (43 tools) + dispatch
   │  Named Pipes (short connection per command)
   ▼
CadMcp.Bridge  — nine-step pipeline (parse→auth→gates→dispatch→execute→receipt)
   │  main-thread dispatch (COM proxy / Idle queue dual channel)
   ▼
acad25 Shell   — real AutoCAD transactions (acdbmgd)
   ▼
AutoCAD 2025/2026 (user's licensed installation)
```

## Five Modules

| Module | Responsibility | Key types |
|--------|---------------|-----------|
| `CadMcp.Shared` | Envelope contract (request/response frames), 20-item error codes, schema validation | `McpRequest/Response`, `SchemaValidator`, `EnvelopeCodec` |
| `CadMcp.Server` | MCP protocol server — tool catalog, logging, client lifecycle | `ToolDispatcher`, `LoggedCall` |
| `CadMcp.Bridge` | CAD-side orchestrator — nine-step pipeline, gates, batch orchestration, main-thread execution | `CommandDispatcher`, `BatchExecutor`, `MainThreadExecutor`, `DocumentInvoker` |
| `acad25` (shell) | AutoCAD plug-in — IExtensionApplication entry, real transactions, COM proxy | `App`, `CadOps`, `CadOpProxy`, `AcadIdleScheduler` |
| `CadMcp.Tests` | 184 automated tests (contract/pipeline/batch/timeout) | xUnit |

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
src/CadMcp.Shared      — contract types (net10.0)
src/CadMcp.Server      — MCP server (net10.0)
src/CadMcp.Bridge      — orchestrator (net10.0, no CAD references)
shells/acad25          — AutoCAD plug-in shell (net8.0, references acdbmgd)
tests/CadMcp.Tests     — xUnit suite (184 tests)
shells/acad25/bundle   — deployable bundle (Contents/)
```

## Deployment

AutoCAD loads the plug-in from
`%APPDATA%\Autodesk\ApplicationPlugins\cad-mcp.bundle\` (PackageContents.xml).
The server process is spawned per-client via stdio, or run standalone for HTTP.

## Design Decisions Worth Knowing

- **Idle → COM proxy**: AutoCAD stops firing Idle events after transaction
  boundaries; the dual-channel design (above) is the fix.
- **Deletion-based rollback**: precise per-handle erase instead of transaction
  abort (see SDP §6.2 revision note 2026-11-21).
- **Short connection per command**: a CAD crash leaves no half-open pipes.
- **43-schema single source**: `SchemaValidator` is authoritative; `server.json`
  is generated from it (reconciled by script, never hand-copied).
