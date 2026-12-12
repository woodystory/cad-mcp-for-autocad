# Installation Guide (MANUAL-INSTALL)

> Four supported MCP hosts: **WorkBuddy / Doubao Work (豆包工作) / TraeWork / QwenWork (千问办公)**.
> All four connect CAD-MCP as a **local stdio MCP server** — no review, no marketplace, two minutes each.
> No coding involved: download & unzip → paste one config into your host → restart AutoCAD → drive CAD by chat.
> **Jump straight to your host's chapter** — each one is a complete flow from unzipping to first use.
> 中文用户可直接按各宿主章节操作；本文件同时是 README「Installation」章的母本。

## Quick Navigation

| Your host | Go to |
|---|---|
| WorkBuddy | [§1](#1-workbuddy) |
| Doubao Work (豆包工作) | [§2](#2-doubao-work-豆包工作) |
| QwenWork (千问办公) | [§3](#3-qwenwork-千问办公) |
| TraeWork | [§4](#4-traework) |

## 0. Download & Unzip (all hosts, ~1 min)

### Download

| Source | Download URL | When to use |
|---|---|---|
| **GitHub Releases** (primary) | https://github.com/woodystory/cad-mcp-for-autocad/releases/latest | direct link works for most networks — browse the Release page first |
| **GitHub direct** (zip) | https://github.com/woodystory/cad-mcp-for-autocad/releases/latest/download/cad-mcp-for-autocad-win-x64.zip | skip the page, download immediately |
| **GitHub + proxy prefix** | https://gh-proxy.com/https://github.com/woodystory/cad-mcp-for-autocad/releases/latest/download/cad-mcp-for-autocad-win-x64.zip | use this if the direct link stalls or times out |
| **Gitee mirror** | https://gitee.com/woodystory/cad-mcp-for-autocad/releases/download/v1.0.2/cad-mcp-for-autocad-win-x64.zip | China-direct, usually faster |

The asset name is fixed at `cad-mcp-for-autocad-win-x64.zip` (**no version or date stamp** —
upgrade in place by extracting over the same folder; your connector config needs no change).
The `.sha256` sidecar sits in the same Release — appending `.sha256` to any `.zip` URL above
also works.

Each release ships a `.sha256` sidecar for integrity verification:

```powershell
Get-FileHash .\cad-mcp-for-autocad-*.zip -Algorithm SHA256
# compare with the .sha256 file content
```

### Unzip

Unzip to a **path without spaces**, e.g. `E:\cad-mcp-for-autocad-v1.0.0-...\`
(Trae rejects commands containing spaces). After unzipping, the folder looks like this
(`server\`, `manifest.json`, `MANUAL-INSTALL`, etc.):

![Unzipped package](../figures/install/00-install-安装包解压.png)

> Note: the folder name shown in this screenshot was taken with an earlier release (version/date
> stamped). Extracted results always follow the current download: the folder is consistently named
> `cad-mcp-for-autocad-win-x64` (fixed name — upgrading in place never renames it).

**Note the server path** (every host config asks for it): `<unzip-dir>\server\CadMcp.Server.exe`

> **Only if things go wrong**: AutoCAD's `SECURELOAD` may silently block unsigned plug-ins.
> CAD-MCP writes the install folder into Trusted Locations automatically when AutoCAD is
> closed; if AutoCAD was running during setup, re-trigger the connector once, then restart
> AutoCAD. Manual route: AutoCAD `OP` → Files → Trusted Locations → add
> `%APPDATA%\Autodesk\ApplicationPlugins`. See the Troubleshooting section at the end.

## 1. WorkBuddy

> Complete flow: unzip (§0, done) → configure connector → restart AutoCAD → start using.

### 1.1 Configure the connector

**Step 1**: in the chat input toolbar, click 「+」 → 「连接器」 (Connectors) → 「管理连接器」 (Manage connectors):

![WorkBuddy connector page](../figures/install/workbuddy-01-install-找到连接器配置页面.png)

**Step 2**: click 「自定义连接器」 (custom connector) top-right → 「添加 MCP」 and paste the JSON below, then save.
**Both** `command` and `cwd` must point to your actual unzip directory:

```json
{
  "mcpServers": {
    "cad-mcp-for-autocad": {
      "type": "stdio",
      "command": "E:\\cad-mcp-for-autocad-win-x64\\server\\CadMcp.Server.exe",
      "cwd": "E:\\cad-mcp-for-autocad-win-x64\\server",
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

### 1.2 Connect to AutoCAD

After configuring, send this in the chat:

> 检查AutoCAD连接 (check AutoCAD connection)

**The first message triggers auto-initialization.** AutoCAD has most likely not loaded
the plug-in yet, so the AI returns `TARGET_NOT_FOUND` and asks you to restart AutoCAD —
**this is the normal flow, not a failure**:

![WorkBuddy first check triggers auto-init](../figures/install/workbuddy-03-install-开始会话自动初始化.png)

1. **Start (or restart) AutoCAD** and open/create a drawing
2. Send 「检查AutoCAD连接」 again → success: `ok` + AutoCAD version + current document

### 1.3 Start using

Drive AutoCAD in plain language — draw, query properties, batch-edit. The demo below
draws 8 objects (circle/rectangle/triangle/arc…), each returning parameters and handles:

![WorkBuddy demo](../figures/install/workbuddy-04-demo-开始使用.png)

## 2. Doubao Work (豆包工作)

> Complete flow: unzip (§0, done) → new custom connector → restart AutoCAD → start using.
> This host has no JSON paste channel — fill fields one by one.

### 2.1 Configure the connector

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

### 2.2 Connect to AutoCAD

After configuring, send 「检查AutoCAD连接」. The first attempt asks you to restart AutoCAD (normal flow):

![Doubao Work first check triggers auto-init](../figures/install/doubaowork-04-install-开始会话自动初始化.png)

1. **Start (or restart) AutoCAD** and open/create a drawing
2. Send 「检查AutoCAD连接」 again → connected

### 2.3 Start using

Draw and extract entity info in plain language — the demo below draws 5 shapes and
extracts an entity position table:

![Doubao Work demo](../figures/install/doubaowork-05-demo-开始使用.png)

## 3. QwenWork (千问办公)

> Complete flow: unzip (§0, done) → JSON import → restart AutoCAD → start using.

### 3.1 Configure the connector

**Step 1**: main screen 「+」 menu → 「连接器」 → 「管理连接器」:

![QwenWork connector page](../figures/install/qwenwork-01-install-打开连接器配置界面.png)

**Step 2**: on the connector page, top-right 「+ 添加」 → choose 「**通过 JSON 导入**」 (import via JSON),
paste the config below (edit `command` to your unzip path), then click 「导入」:

```json
{
  "mcpServers": {
    "cad-mcp-for-autocad": {
      "command": "E:\\cad-mcp-for-autocad-win-x64\\server\\CadMcp.Server.exe",
      "args": [],
      "env": {}
    }
  }
}
```

![QwenWork JSON import](../figures/install/qwenwork-02-install-连接器配置.png)

### 3.2 Connect to AutoCAD

After configuring, send 「检查AutoCAD连接」. The first attempt asks you to restart AutoCAD (normal flow):

![QwenWork first check triggers auto-init](../figures/install/qwenwork-03-install-开始会话自动初始化.png)

1. **Start (or restart) AutoCAD** and open/create a drawing
2. Send 「检查AutoCAD连接」 again → connected

### 3.3 Start using

Draw and extract properties in plain language — the demo below draws 5 shapes and
extracts properties (with design-parameter cross-check):

![QwenWork demo](../figures/install/qwenwork-04-demo-开始使用.png)

## 4. TraeWork

> Complete flow: unzip (§0, done) → manual MCP config → restart AutoCAD → start using.

### 4.1 Configure the connector

**Step 1**: Trae main screen, 「+」 menu next to the input box → 「插件」 → 「管理插件」:

![Trae plugin entry](../figures/install/Trae-01-install-打开连接器配置界面.png)

**Step 2**: in the manage page, switch to the 「**MCP**」 tab → top-right 「+ 添加」 → 「**手动添加**」 (manual):

![Trae MCP manual add](../figures/install/Trae-02-install-连接器配置.png)

**Step 3**: paste the JSON below into the manual-config box (edit `command` to your unzip path), then confirm:

```json
{
  "mcpServers": {
    "cad-mcp-for-autocad": {
      "command": "E:\\cad-mcp-for-autocad-win-x64\\server\\CadMcp.Server.exe",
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

### 4.2 Connect to AutoCAD

After configuring, send 「检查AutoCAD连接」. The first attempt asks you to restart AutoCAD (normal flow):

![Trae first check triggers auto-init](../figures/install/Trae-03-install-开始会话自动初始化.png)

1. **Start (or restart) AutoCAD** and open/create a drawing
2. Send 「检查AutoCAD连接」 again → connected

### 4.3 Start using

Draw, read drawings, and query the tool list in plain language — the two demos below
draw 4 shapes and extract all properties (color/layer/geometry), and answer
"how many tools do you have" with the full categorized tool list:

![Trae draw+read demo](../figures/install/Trae-04-demo-开始使用.png)

![Trae tool list demo](../figures/install/Trae-05-demo-开始使用2.png)

## 5. Troubleshooting

| Symptom | Cause & fix |
|---|---|
| Connection check keeps returning `TARGET_NOT_FOUND`, even after restarting AutoCAD | Trusted Location not written (AutoCAD was running when the connector registered). Correct order: ① close AutoCAD ② re-trigger the connector once ③ start AutoCAD. Manual fallback: AutoCAD `OP` → Files → Trusted Locations → add `%APPDATA%\Autodesk\ApplicationPlugins` |
| AutoCAD shows a "Security - unsigned executable file" dialog | Choose "Always Load" for this session; for a permanent fix use the Trusted Location above |
| Connector start-up reports a missing .NET runtime | `dotnet --list-runtimes` should show `Microsoft.WindowsDesktop.App 8.x`; if missing [install it](https://dotnet.microsoft.com/download/dotnet/8.0) (AutoCAD 2027 needs .NET 10, included in its installer) |
| Trae reports spaces in `command` | Keep the install path space-free, or register the exe on `PATH` |
| Odd behavior after updating | The new release zip replaces **both** `server/` and `cad-mcp-autocad.bundle/` (they must stay version-matched); same install path = host config needs **no changes** |

## 6. Feedback

Questions, install failures, feature ideas: open a GitHub Issue, or email
`woody0123@126.com`.
