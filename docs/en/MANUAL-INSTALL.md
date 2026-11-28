# Installation Guide (MANUAL-INSTALL)

> Four supported MCP hosts: **WorkBuddy / Doubao Work (豆包工作) / TraeWork / QwenWork (千问办公)**.
> All four connect CAD-MCP as a **local stdio MCP server** — no review, no marketplace, two minutes each.
> No coding involved: download → unzip → paste one config into your host → restart AutoCAD → drive CAD by chat.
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

1. Unzip to a **path without spaces**, e.g. `E:\cad-mcp-for-autocad-v1.0.0-...\`
   (Trae rejects commands containing spaces — keep it simple for all hosts).
   After unzipping, the folder looks like this (`server\`, `manifest.json`, `MANUAL-INSTALL`, etc.):

   ![Unzipped package](../figures/install/00-install-安装包解压.png)

2. Note the server path (every host below asks for it): `<unzip-dir>\server\CadMcp.Server.exe`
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

**Three steps: open MCP manager → paste JSON → save & trust.**

**Step 1**: in the chat input toolbar, click 「+」 → 「连接器」 (Connectors) → 「管理连接器」 (Manage connectors):

![WorkBuddy connector page](../figures/install/workbuddy-01-install-找到连接器配置页面.png)

**Step 2**: click 「自定义连接器」 (custom connector) top-right → 「添加 MCP」 and paste the JSON below, then save.
**Both** `command` and `cwd` must point to your actual unzip directory:

```json
{
  "mcpServers": {
    "cad-mcp-for-autocad": {
      "type": "stdio",
      "command": "E:\\cad-mcp-for-autocad-v1.0.0-20261128-win-x64\\server\\CadMcp.Server.exe",
      "cwd": "E:\\cad-mcp-for-autocad-v1.0.0-20261128-win-x64\\server",
      "env": {
        "CADMCP_FAMILY": "acad25",
        "DWGMCP_READONLY": "false"
      },
      "timeout": 120000
    }
  }
}
```

![WorkBuddy MCP config](../figures/install/workbuddy-02-install-连接器配置.png)

**Step 3**: back in the list, **trust** and enable the new `cad-mcp-for-autocad` entry.

## 2. Doubao Work (豆包工作)

**Four steps: plugin entry → manage → new custom connector → fill the form.**
This host has no JSON paste channel — fill fields one by one.

**Step 1**: on the main screen, click 「插件」 (plugins) in the input toolbar, then 「管理」 (manage):

![Doubao Work plugin entry](../figures/install/doubaowork-01-install-打开连接器配置界面1.png)

**Step 2**: on the 「插件·技能·连接器」 page, click 「+ 添加」 top-right → choose 「**新建自定义连接器**」 (new custom connector):

![Doubao Work new custom connector](../figures/install/doubaowork-02-install-打开连接器配置界面2.png)

**Step 3**: fill three fields (leave the rest empty) — any server name, transport `STDIO`,
and the **full absolute path** to `CadMcp.Server.exe`:

| Field | Value |
|---|---|
| 服务器名称 (name) | `AutoCAD连接器` (anything) |
| 传输类型 (transport) | `STDIO` |
| 命令 (command) | `<unzip-dir>\server\CadMcp.Server.exe` (full path) |
| 参数 (args) | (leave empty) |
| 环境变量 (env) | (leave empty) |

![Doubao Work connector form](../figures/install/doubaowork-03-install-连接器配置.png)

Note: the form is labelled 「仅支持在本地电脑中使用」 (local machine only) — expected, CAD-MCP is local-only.

## 3. QwenWork (千问办公)

**Three steps: connector page → + add → paste JSON import.**

**Step 1**: main screen 「+」 menu → 「连接器」 → 「管理连接器」:

![QwenWork connector page](../figures/install/qwenwork-01-install-打开连接器配置界面.png)

**Step 2**: on the connector page, top-right 「+ 添加」 → choose 「**通过 JSON 导入**」 (import via JSON),
paste the config below (edit `command` to your unzip path), then click 「导入」:

```json
{
  "mcpServers": {
    "cad-mcp-for-autocad": {
      "command": "E:\\cad-mcp-for-autocad-v1.0.0-20261128-win-x64\\server\\CadMcp.Server.exe",
      "args": [],
      "env": {}
    }
  }
}
```

![QwenWork JSON import](../figures/install/qwenwork-02-install-连接器配置.png)

## 4. TraeWork

**Four steps: plugin entry → manage → MCP tab → manual JSON config.**

**Step 1**: Trae main screen, 「+」 menu next to the input box → 「插件」 → 「管理插件」:

![Trae plugin entry](../figures/install/Trae-01-install-打开连接器配置界面.png)

**Step 2**: in the manage page, switch to the 「**MCP**」 tab → top-right 「+ 添加」 → 「**手动添加**」 (manual):

![Trae MCP manual add](../figures/install/Trae-02-install-连接器配置.png)

**Step 3**: paste the JSON below into the manual-config box (edit `command` to your unzip path), then confirm:

```json
{
  "mcpServers": {
    "cad-mcp-for-autocad": {
      "command": "E:\\cad-mcp-for-autocad-v1.0.0-20261128-win-x64\\server\\CadMcp.Server.exe",
      "args": [],
      "env": {
        "CADMCP_FAMILY": "acad25",
        "DWGMCP_READONLY": "false"
      }
    }
  }
}
```

> **Path rule**: Trae rejects `command` values containing spaces. Keep the install path space-free.

## 5. Verify the connection (all hosts)

After configuring, send this in the host chat:

> 检查AutoCAD连接 (check AutoCAD connection)

**The first message triggers auto-initialization.** AutoCAD has most likely not loaded
the plug-in yet, so the AI returns `TARGET_NOT_FOUND` and asks you to restart AutoCAD —
**this is the normal flow, not a failure**:

![First check triggers auto-init (WorkBuddy example)](../figures/install/workbuddy-03-install-开始会话自动初始化.png)

Then:

1. **Start (or restart) AutoCAD** and open/create a drawing
2. Send 「检查AutoCAD连接」 again in the host

The second attempt reports success: `ok` + AutoCAD version + current document.
From here, just chat to draw, query, and batch-edit:

![Connected and ready (WorkBuddy demo)](../figures/install/workbuddy-04-demo-开始使用.png)

Same flow verified on the other hosts — Doubao Work ![Doubao init](../figures/install/doubaowork-04-install-开始会话自动初始化.png),
QwenWork ![Qwen init](../figures/install/qwenwork-03-install-开始会话自动初始化.png),
Trae ![Trae init](../figures/install/Trae-03-install-开始会话自动初始化.png).

### 5.1 What it looks like in action

Once connected, drive AutoCAD in plain language on every host — draw, query
properties, batch-edit:

| Host | Demo | Result |
|---|---|---|
| WorkBuddy | ![WorkBuddy draw+read](../figures/install/workbuddy-04-demo-开始使用.png) | Drew 8 objects (circle/rect/triangle/arc…), each with parameters and handles |
| Trae | ![Trae draw+read](../figures/install/Trae-04-demo-开始使用.png) | Drew 4 shapes and extracted all properties (color/layer/geometry), zoomed to extents |
| Trae | ![Trae tool list](../figures/install/Trae-05-demo-开始使用2.png) | Asked "how many tools" → 54 tools listed by category |
| Doubao Work | ![Doubao draw+read](../figures/install/doubaowork-05-demo-开始使用.png) | Drew 5 shapes and extracted entity position table |
| QwenWork | ![Qwen draw+read](../figures/install/qwenwork-04-demo-开始使用.png) | Drew 5 shapes and extracted properties (with design-parameter cross-check) |

## 6. Updating

Replace **both** pieces from the new release zip — server (`server/`) and
AutoCAD bundle (`cad-mcp-autocad.bundle/`) ship together and must stay
version-matched. As long as the install path stays the same, host connector
configuration needs **no changes**.

## 7. Feedback

Questions, install failures, feature ideas: open a GitHub Issue, or email
`woody0123@126.com`.
