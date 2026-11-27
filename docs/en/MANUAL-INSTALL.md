# Installation Guide (MANUAL-INSTALL)

> Four supported MCP hosts: **WorkBuddy / Doubao Work (豆包工作) / TraeWork / QwenWork (千问办公)**.
> All four connect CAD-MCP as a **local stdio MCP server** — no review, no marketplace, two minutes each.
> 中文用户可直接按各宿主章节操作；本文件同时是 README「Installation」章的母本。

## 0. Prerequisites (all hosts)

| Item | Check | Fallback |
|---|---|---|
| AutoCAD 2025 / 2026 / 2027 | Installed and licensed, launched at least once | — |
| .NET 8 Desktop Runtime | `dotnet --list-runtimes` shows `Microsoft.WindowsDesktop.App 8.x` | [download](https://dotnet.microsoft.com/download/dotnet/8.0) |
| Download package | `cad-mcp-for-autocad-*.zip` from GitHub Releases (main) or Gitee mirror (China) | see **Downloads** below |

### Downloads

| Source | When to use |
|---|---|
| **GitHub Releases** (primary) | `github.com/<you>/cad-mcp-for-autocad/releases` — direct link works for most networks |
| **GitHub + proxy prefix** | if download stalls, prepend `https://gh-proxy.com/` to the release asset URL |
| **Gitee mirror** | `gitee.com/<you>/cad-mcp-for-autocad/releases` — full mirror, China-direct |

### Verify checksum

Each release ships a `.sha256` sidecar. PowerShell:

```powershell
Get-FileHash .\cad-mcp-for-autocad-*.zip -Algorithm SHA256
# compare with the .sha256 file content
```

### Install

1. Unzip to a **path without spaces**, e.g. `C:\cad-mcp-for-autocad\`
   (Trae rejects commands containing spaces — keep it simple for all hosts)
2. Note the server path: `C:\cad-mcp-for-autocad\server\CadMcp.Server.exe`
3. The first connector registration auto-deploys the AutoCAD plug-in bundle,
   registers auto-load, and writes trusted paths.

### AutoCAD security notes

- AutoCAD's `SECURELOAD` may silently block unsigned plug-ins. CAD-MCP writes the
  install folder into **Trusted Locations** automatically when AutoCAD is closed;
  if AutoCAD was running during setup, restart AutoCAD **after** re-triggering the
  connector once (the connector completes the write then).
- Manual route: AutoCAD `OP` → Files → Trusted Locations → add
  `%APPDATA%\Autodesk\ApplicationPlugins`

## 1. WorkBuddy

**Connector page**: sidebar → 「连接器」 → 「自定义连接器」 → add.

```json
{
  "mcpServers": {
    "cad-mcp": {
      "command": "C:\\cad-mcp-for-autocad\\server\\CadMcp.Server.exe",
      "args": []
    }
  }
}
```

Already verified end-to-end (zero-touch install works on WorkBuddy).

## 2. Doubao Work (豆包工作)

**Connector page**: sidebar 「技能·连接器·伙伴」 → 「新建自定义连接器」.
Transport type: **STDIO**. Fill the form (no JSON paste in this host):

| Field | Value |
|---|---|
| 服务器名称 | `cad-mcp` |
| 传输类型 | `STDIO` |
| 命令 | `C:\cad-mcp-for-autocad\server\CadMcp.Server.exe` |
| 参数 | (leave empty) |
| 环境变量 | (leave empty) |

Note: the form is labelled 「仅支持在本地电脑中使用」 — expected, CAD-MCP is local-only.

## 3. QwenWork (千问办公)

**Connector page**: left nav 「扩展」 → 「连接器」 → 「+ 添加」.

Preferred (paste JSON — same shape as WorkBuddy above):

```json
{
  "mcpServers": {
    "cad-mcp": {
      "command": "C:\\cad-mcp-for-autocad\\server\\CadMcp.Server.exe",
      "args": []
    }
  }
}
```

Or the form: server type **STDIO** → 服务器名称 `cad-mcp` → 命令 (full path) → 环境变量 (empty).

## 4. TraeWork

**Connector page**: 「设置 > MCP > 添加 > 手动添加」— paste JSON:

```json
{
  "mcpServers": {
    "cad-mcp": {
      "command": "C:\\cad-mcp-for-autocad\\server\\CadMcp.Server.exe",
      "args": [],
      "env": {}
    }
  }
}
```

> **Path rule**: Trae rejects `command` values containing spaces. Keep the install
> path space-free, or register it on `PATH` and use the bare exe name.

Optional one-click import: generate a `trae-cn://mcp-import?...` link with the
official tool (docs.trae.ai → MCP install links) and share it instead of the JSON.

## 5. Verify the connection

In any host, ask the AI:

> 检查 CAD 连接状态 / check CAD connection

Expected: `ok` + AutoCAD version + document id. If AutoCAD was closed during
setup, just **restart AutoCAD** — the plug-in auto-loads via the registry key
written during registration.

## 6. Updating

Replace **both** pieces from the new release zip — server (`server/`) and
AutoCAD bundle (`cad-mcp-autocad.bundle/`) ship together and must stay
version-matched. As long as the install path stays the same, host connector
configuration needs **no changes**.

## 7. Feedback

Questions, install failures, feature ideas: open a GitHub Issue, or email
`woody0123@126.com`.
