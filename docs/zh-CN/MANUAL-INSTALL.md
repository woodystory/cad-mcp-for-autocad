# 安装指南（MANUAL-INSTALL）

> 支持四种 MCP 宿主：**WorkBuddy / 豆包工作 / TraeWork / 千问办公**。
> 四者均以**本地 stdio MCP server** 方式接入 CAD-MCP——无审核、无市场流程，每种约两分钟。
> 全程无需代码：下载解压 → 宿主里粘一段配置 → 重启 AutoCAD，即可对话操作 CAD。
> **直接跳到你用的宿主章节**——每章都是完整流程，从解压到开始使用一页读完。
> 英文版：[en/MANUAL-INSTALL.md](../en/MANUAL-INSTALL.md)

## 快速导航

| 你用的宿主 | 去哪一章 |
|---|---|
| WorkBuddy | [§1](#1-workbuddy) |
| 豆包工作 | [§2](#2-豆包工作) |
| 千问办公 | [§3](#3-千问办公) |
| TraeWork | [§4](#4-traework) |

## 0. 下载与解压（所有宿主通用，1 分钟）

### 下载

| 来源 | 下载地址 | 使用场景 |
|---|---|---|
| **GitHub Releases**（主） | https://github.com/woodystory/cad-mcp-for-autocad/releases/tag/v1.0.0 | 直连可用时优先，先看 Release 页 |
| **GitHub 直链**（zip） | https://github.com/woodystory/cad-mcp-for-autocad/releases/download/v1.0.0/cad-mcp-for-autocad-v1.0.0-20261128-win-x64.zip | 不想翻页，点开即下 |
| **GitHub + 加速前缀** | https://gh-proxy.com/https://github.com/woodystory/cad-mcp-for-autocad/releases/download/v1.0.0/cad-mcp-for-autocad-v1.0.0-20261128-win-x64.zip | 直连卡顿或超时时换这条 |
| **Gitee 镜像** | https://gitee.com/woodystory/cad-mcp-for-autocad/releases/download/v1.0.0/cad-mcp-for-autocad-v1.0.0-20261128-win-x64.zip | 国内直连优先，速度通常更快 |

下载文件名固定为 `cad-mcp-for-autocad-v1.0.0-20261128-win-x64.zip`；换版本时把地址里的 `v1.0.0` 与文件名中的日期戳替换掉即可。校验文件也可直取：在上面任意 `.zip` 地址末尾补 `.sha256`。

每个 Release 附 `.sha256` sidecar，可校验完整性：

```powershell
Get-FileHash .\cad-mcp-for-autocad-*.zip -Algorithm SHA256
# 与 .sha256 文件内容比对
```

### 解压

解压到**无空格路径**（如 `E:\cad-mcp-for-autocad-v1.0.0-...\`——Trae 拒绝含空格的命令）。解压后目录内容如下图（`server\`、`manifest.json`、`MANUAL-INSTALL` 等）：

![安装包解压](../figures/install/00-install-安装包解压.png)

**记住 server 路径**（后面配置要填的就是它）：`<解压目录>\server\CadMcp.Server.exe`

> **遇到连接问题时再看**：AutoCAD 的 `SECURELOAD` 安全机制可能静默拦截未签名插件。CAD-MCP 会在 AutoCAD 关闭时自动写入信任位置；若注册时 AutoCAD 正在运行，重新触发一次连接器后重启 AutoCAD 即可。手动路径：AutoCAD `OP` → 文件 → 受信任的位置 → 添加 `%APPDATA%\Autodesk\ApplicationPlugins`。详见各宿主章节末尾的「疑难排查」。

## 1. WorkBuddy

> 完整流程：解压（§0，已完成）→ 配置连接器 → 重启 AutoCAD → 开始使用。

### 1.1 配置连接器

**第 1 步**：输入框旁「+」菜单 → 「连接器」→ 「管理连接器」：

![WorkBuddy 找到连接器配置页面](../figures/install/workbuddy-01-install-找到连接器配置页面.png)

**第 2 步**：右上「自定义连接器」→ 「添加 MCP」，粘贴下面 JSON 后保存。
注意 `command` 和 `cwd` 两处路径都要改成你的实际解压目录：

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

![WorkBuddy 连接器配置](../figures/install/workbuddy-02-install-连接器配置.png)

**第 3 步**：返回列表，对新出现的 `cad-mcp-for-autocad` 条目点击**信任**并启用。

### 1.2 连接 AutoCAD

配置完成后，在对话里发送：

> 检查AutoCAD连接

**首次发送 = 触发自动初始化。** 此时 AutoCAD 大概率还没加载插件，AI 会返回
`TARGET_NOT_FOUND` 并提示重启 AutoCAD——**这是正常流程，不是故障**：

![WorkBuddy 首次检查触发自动初始化](../figures/install/workbuddy-03-install-开始会话自动初始化.png)

1. **启动（或重启）AutoCAD**，打开或新建一张图纸
2. 再发一次「检查AutoCAD连接」→ 看到连接成功：`ok` + AutoCAD 版本 + 当前文档

### 1.3 开始使用

直接用自然语言画图、查询属性、批量修改——下图演示一次绘制 8 个图形对象（圆/矩形/三角形/圆弧等），逐个返回参数与句柄：

![WorkBuddy 演示](../figures/install/workbuddy-04-demo-开始使用.png)

## 2. 豆包工作

> 完整流程：解压（§0，已完成）→ 新建自定义连接器 → 重启 AutoCAD → 开始使用。
> 该宿主无 JSON 粘贴通道，逐字段填表。

### 2.1 配置连接器

**第 1 步**：主界面输入框下方工具条点「插件」，再点「管理」：

![豆包工作 打开插件管理](../figures/install/doubaowork-01-install-打开连接器配置界面1.png)

**第 2 步**：在「插件·技能·连接器」页面点右上「+ 添加」→ 菜单里选「**新建自定义连接器**」：

![豆包工作 新建自定义连接器](../figures/install/doubaowork-02-install-打开连接器配置界面2.png)

**第 3 步**：表单填三个字段（其余留空）——服务器名称随意、传输类型选 `STDIO`、
命令填 `CadMcp.Server.exe` 的**完整绝对路径**：

| 字段 | 值 |
|---|---|
| 服务器名称 | `AutoCAD连接器`（随意） |
| 传输类型 | `STDIO` |
| 命令 | `<解压目录>\server\CadMcp.Server.exe`（完整路径） |
| 参数 | （留空，不要点"添加"） |
| 环境变量 | （留空） |

![豆包工作 连接器配置表单](../figures/install/doubaowork-03-install-连接器配置.png)

表单标注「仅支持在本地电脑中使用」——正常，CAD-MCP 本就是本地工具。

### 2.2 连接 AutoCAD

配置完成后，在对话里发送「检查AutoCAD连接」。首次会提示重启 AutoCAD（正常流程）：

![豆包工作 首次检查触发自动初始化](../figures/install/doubaowork-04-install-开始会话自动初始化.png)

1. **启动（或重启）AutoCAD**，打开或新建一张图纸
2. 再发一次「检查AutoCAD连接」→ 连接成功

### 2.3 开始使用

用自然语言画图、提取实体信息——下图演示绘制 5 个图形并提取实体位置信息表格：

![豆包工作 演示](../figures/install/doubaowork-05-demo-开始使用.png)

## 3. 千问办公

> 完整流程：解压（§0，已完成）→ JSON 导入 → 重启 AutoCAD → 开始使用。

### 3.1 配置连接器

**第 1 步**：主界面「+」菜单 → 「连接器」→ 「管理连接器」：

![千问办公 打开连接器配置界面](../figures/install/qwenwork-01-install-打开连接器配置界面.png)

**第 2 步**：在连接器管理页切到「连接器」标签 → 右上「+ 添加」→ 选「**通过 JSON 导入**」，
粘贴下面配置（`command` 改成你的实际解压路径）后点「导入」：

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

![千问办公 JSON 导入](../figures/install/qwenwork-02-install-连接器配置.png)

### 3.2 连接 AutoCAD

配置完成后，在对话里发送「检查AutoCAD连接」。首次会提示重启 AutoCAD（正常流程）：

![千问办公 首次检查触发自动初始化](../figures/install/qwenwork-03-install-开始会话自动初始化.png)

1. **启动（或重启）AutoCAD**，打开或新建一张图纸
2. 再发一次「检查AutoCAD连接」→ 连接成功

### 3.3 开始使用

用自然语言画图、提取属性——下图演示绘制 5 个几何图形并提取属性（含设计参数复核）：

![千问办公 演示](../figures/install/qwenwork-04-demo-开始使用.png)

## 4. TraeWork

> 完整流程：解压（§0，已完成）→ MCP 手动配置 → 重启 AutoCAD → 开始使用。

### 4.1 配置连接器

**第 1 步**：Trae 主界面输入框旁「+」菜单 → 「插件」→ 「管理插件」：

![Trae 打开插件管理](../figures/install/Trae-01-install-打开连接器配置界面.png)

**第 2 步**：管理页切到「**MCP**」标签 → 右上「+ 添加」→ 选「**手动添加**」：

![Trae MCP 手动添加入口](../figures/install/Trae-02-install-连接器配置.png)

**第 3 步**：在手动配置框粘贴下面 JSON（`command` 改成你的实际解压路径）后确认：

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

> **路径规则**：Trae 拒绝含空格的 `command`——保持安装路径无空格。

### 4.2 连接 AutoCAD

配置完成后，在对话里发送「检查AutoCAD连接」。首次会提示重启 AutoCAD（正常流程）：

![Trae 首次检查触发自动初始化](../figures/install/Trae-03-install-开始会话自动初始化.png)

1. **启动（或重启）AutoCAD**，打开或新建一张图纸
2. 再发一次「检查AutoCAD连接」→ 连接成功

### 4.3 开始使用

用自然语言画图、读图、查询工具清单——下面两张图演示绘制 4 个图形并提取全部属性（含颜色/图层/几何定义），以及问"你有多少工具"得到按功能分组的完整列表：

![Trae 画图+读图演示](../figures/install/Trae-04-demo-开始使用.png)

![Trae 工具清单演示](../figures/install/Trae-05-demo-开始使用2.png)

## 5. 疑难排查

| 现象 | 原因与处置 |
|---|---|
| 连接检查恒返回 `TARGET_NOT_FOUND`，重启 AutoCAD 后仍如此 | 受信任位置未写入（注册连接器时 AutoCAD 正在运行）。正确顺序：①关闭 AutoCAD ②重新触发一次连接器 ③再启动 AutoCAD。手动兜底：AutoCAD `OP` → 文件 → 受信任的位置 → 添加 `%APPDATA%\Autodesk\ApplicationPlugins` |
| AutoCAD 弹「安全性 - 未签名的可执行文件」 | 选「始终加载」放行本次会话；持久方案 = 上一条的受信任位置 |
| 启动连接器时报缺少 .NET 运行时 | `dotnet --list-runtimes` 应显示 `Microsoft.WindowsDesktop.App 8.x`，缺失时[下载安装](https://dotnet.microsoft.com/download/dotnet/8.0)（AutoCAD 2027 需 .NET 10，安装器自带） |
| Trae 报 command 含空格 | 保持安装路径无空格，或将 exe 注册到 PATH |
| 更新后行为异常 | 新版本 zip 同时替换 `server/` 与 `cad-mcp-autocad.bundle/`（两者必须版本配套）；安装路径不变则宿主配置无需修改 |

## 6. 反馈

GitHub Issue 或邮件 `woody0123@126.com`。
