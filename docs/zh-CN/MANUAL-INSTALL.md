# 安装指南（MANUAL-INSTALL）

> 支持四种 MCP 宿主：**WorkBuddy / 豆包工作 / TraeWork / 千问办公**。
> 四者均以**本地 stdio MCP server** 方式接入 CAD-MCP——无审核、无市场流程，每种约两分钟。
> 全程无需代码：下载 → 解压 → 宿主里粘一段配置 → 重启 AutoCAD，即可对话操作 CAD。
> 英文版：[en/MANUAL-INSTALL.md](en/MANUAL-INSTALL.md)

## 0. 前置条件（所有宿主通用）

| 项 | 检查 | 兜底 |
|---|---|---|
| AutoCAD 2025 / 2026 / 2027 | 已安装且授权，至少启动过一次 | — |
| .NET 8 桌面运行时 | `dotnet --list-runtimes` 显示 `Microsoft.WindowsDesktop.App 8.x` | [下载](https://dotnet.microsoft.com/download/dotnet/8.0) |
| 安装包 | `cad-mcp-for-autocad-*.zip`（GitHub Releases 主渠道 / Gitee 镜像国内） | 见下方「下载」 |

### 下载

| 来源 | 使用场景 |
|---|---|
| **GitHub Releases**（主） | 直连可用时优先 |
| **GitHub + 加速前缀** | 下载卡顿时在附件 URL 前加 `https://gh-proxy.com/` |
| **Gitee 镜像** | 国内直连备用 |

### 校验

每个 Release 附 `.sha256` sidecar：

```powershell
Get-FileHash .\cad-mcp-for-autocad-*.zip -Algorithm SHA256
# 与 .sha256 文件内容比对
```

### 安装步骤

1. 解压到**无空格路径**（如 `E:\cad-mcp-for-autocad-v1.0.0-...\`——Trae 拒绝含空格的命令）。
   解压后目录内容如下图（`server\`、`manifest.json`、`MANUAL-INSTALL` 等）：

   ![安装包解压](../figures/install/00-install-安装包解压.png)

2. 记住 server 路径（后面每个宿主要填的就是它）：`<解压目录>\server\CadMcp.Server.exe`
3. 首次连接器注册会自动部署 AutoCAD 插件 bundle、注册自加载、写信任路径

### AutoCAD 安全机制说明

- `SECURELOAD` 可能静默拦截未签名插件。CAD-MCP 在 **AutoCAD 关闭时**自动写入
  信任位置；若注册时 AutoCAD 正在运行，重新触发一次连接器后**重启 AutoCAD** 即完成写入。
- 手动路径：AutoCAD `OP` → 文件 → 受信任的位置 → 添加
  `%APPDATA%\Autodesk\ApplicationPlugins`

## 1. WorkBuddy

**三步：打开 MCP 服务管理 → 粘贴 JSON → 保存并信任。**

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

## 2. 豆包工作

**四步：插件入口 → 管理插件 → 新建自定义连接器 → 表单填写。** 该宿主无 JSON 粘贴通道，逐字段填表。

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

## 3. 千问办公

**三步：连接器页 → + 添加 → 粘贴 JSON 导入。**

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

## 4. TraeWork

**四步：插件入口 → 管理插件 → MCP 标签 → 手动配置 JSON。**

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

## 5. 验证连接（所有宿主通用）

配置完成后，在宿主对话里发送：

> 检查AutoCAD连接

**首次发送 = 触发自动初始化。** 此时 AutoCAD 大概率还没加载插件，AI 会返回
`TARGET_NOT_FOUND` 并提示重启 AutoCAD——**这是正常流程，不是故障**：

![首次检查触发自动初始化（WorkBuddy 为例）](../figures/install/workbuddy-03-install-开始会话自动初始化.png)

按提示操作：

1. **启动（或重启）AutoCAD**，打开或新建一张图纸
2. 回到宿主再发一次「检查AutoCAD连接」

第二次即可看到连接成功：`ok` + AutoCAD 版本 + 当前文档。之后就可以直接用自然语言
画图、查询、批量编辑了：

![连接成功后开始使用（WorkBuddy 演示）](../figures/install/workbuddy-04-demo-开始使用.png)

各宿主同一流程的实测截图：豆包工作 ![豆包工作初始化](../figures/install/doubaowork-04-install-开始会话自动初始化.png)、
千问办公 ![千问办公初始化](../figures/install/qwenwork-03-install-开始会话自动初始化.png)、
Trae ![Trae 初始化](../figures/install/Trae-03-install-开始会话自动初始化.png)。

### 5.1 实际效果一览

连接成功后，各宿主直接用自然语言即可驱动 AutoCAD——画图、查询属性、批量修改：

| 宿主 | 演示 | 效果 |
|---|---|---|
| WorkBuddy | ![WorkBuddy 画图+读图](../figures/install/workbuddy-04-demo-开始使用.png) | 绘制 8 个图形对象（圆/矩形/三角形/圆弧等），逐个返回参数与句柄 |
| Trae | ![Trae 画图+读图](../figures/install/Trae-04-demo-开始使用.png) | 绘制 4 个图形并提取全部属性（含颜色/图层/几何定义），视图缩放到全图 |
| Trae | ![Trae 工具清单](../figures/install/Trae-05-demo-开始使用2.png) | 问"你有多少工具"→ 54 个按功能分组列表 |
| 豆包工作 | ![豆包工作 画图+读图](../figures/install/doubaowork-05-demo-开始使用.png) | 绘制 5 个图形并提取实体位置信息表格 |
| 千问办公 | ![千问办公 画图+读图](../figures/install/qwenwork-04-demo-开始使用.png) | 绘制 5 个几何图形并提取属性（含设计参数复核） |

## 6. 更新

新版本 zip 同时替换 **server/** 与 **cad-mcp-autocad.bundle/**（两者必须版本配套）。安装路径不变则宿主连接器配置**无需修改**。

## 7. 反馈

GitHub Issue 或邮件 `woody0123@126.com`。
