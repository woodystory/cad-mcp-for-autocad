# Testing

CAD-MCP ships **187 automated tests** (xUnit) covering the full pipeline: envelope
contract, four dispatch gates, batch orchestration with rollback, timeout semantics,
and end-to-end flows against a simulated bridge.

## Run the suite

```bash
git clone https://github.com/<you>/cad-mcp-for-autocad.git
cd cad-mcp-for-autocad
dotnet test tests/CadMcp.Tests
```

The full suite runs without AutoCAD installed — pipeline behavior is verified
against a simulated bridge. Tests that need a real AutoCAD host are marked and
skipped when no host is found.

## Test projects

| Project | What it covers |
|---|---|
| `tests/CadMcp.Tests` | Contract (Envelope/Schema), dispatch gates, batch executor & rollback, timeouts, end-to-end pipeline against simulated bridge |
| `tests/D4Harness` | Real-machine acceptance harness — drives a **running AutoCAD** through the acceptance command sequence (requires a local AutoCAD + a prepared `.dwg`, see [fixtures](tests/fixtures/README.md)) |
| `tests/DemoRunner` | Minimal stdio demo: sends one batch frame through a named pipe and writes the receipt (useful as an integration example) |
| `tests/MemoryProbe` | Framing-layer memory profiling (single-process GC sampling) |

## Test fixtures

Test drawings are **not distributed** with the repository (see
[tests/fixtures/README.md](tests/fixtures/README.md)). Unit tests that reference
a fixture file skip automatically when the file is absent. For the real-machine
harness, prepare a small `.dwg` yourself (a blank drawing with a few lines is enough).

## What the suite does NOT cover

- Real-AutoCAD rendering behavior (fixtures are data-level; visual verification
  happens in the [clean-room test](#) during release acceptance).
- Autodesk SDK binaries are load-time references only; the suite never ships them.
