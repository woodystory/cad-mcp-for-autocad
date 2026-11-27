# 安装指南（MANUAL-INSTALL）

> 支持四种 MCP 宿主：**WorkBuddy / 豆包工作 / TraeWork / 千问办公**。
> 四者均以**本地 stdio MCP server** 方式接入 CAD-MCP——无审核、无市场流程，每种约两分钟。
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

1. 解压到**无空格路径**（如 `C:\cad-mcp-for-autocad\`——Trae 拒绝含空格的命令）
2. 记住 server 路径：`C:\cad-mcp-for-autocad\server\CadMcp.Server.exe`
3. 首次连接器注册会自动部署 AutoCAD 插件 bundle、注册自加载、写信任路径

### AutoCAD 安全机制说明

- `SECURELOAD` 可能静默拦截未签名插件。CAD-MCP 在 **AutoCAD 关闭时**自动写入
  信任位置；若注册时 AutoCAD 正在运行，重新触发一次连接器后**重启 AutoCAD** 即完成写入。
- 手动路径：AutoCAD `OP` → 文件 → 受信任的位置 → 添加
  `%APPDATA%\Autodesk\ApplicationPlugins`

## 1. WorkBuddy

侧边栏「连接器」→「自定义连接器」→ 添加，粘贴：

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

已真机端到端验证（零人工安装路径可用）。

## 2. 豆包工作

侧边栏「技能·连接器·伙伴」→「新建自定义连接器」。传输类型选 **STDIO**，逐字段填写（该宿主无 JSON 粘贴通道）：

| 字段 | 值 |
|---|---|
| 服务器名称 | `cad-mcp` |
| 传输类型 | `STDIO` |
| 命令 | `C:\cad-mcp-for-autocad\server\CadMcp.Server.exe` |
| 参数 | （留空） |
| 环境变量 | （留空） |

表单标注「仅支持在本地电脑中使用」——正常，CAD-MCP 本就是本地工具。

## 3. 千问办公

左侧「扩展」→「连接器」→「+ 添加」。

优先粘贴 JSON（与 WorkBuddy 同构），或表单填写：服务器类型 **STDIO** → 名称 `cad-mcp` → 命令（完整路径）→ 环境变量（空）。

## 4. TraeWork

「设置 > MCP > 添加 > 手动添加」粘贴 JSON（同构）。

> **路径规则**：Trae 拒绝含空格的 `command`——保持安装路径无空格，或将 exe 注册到 PATH。

可选：用官方工具生成 `trae-cn://mcp-import` 一键导入链接分享。

## 5. 验证连接

在任一宿主问 AI：

> 检查 CAD 连接状态

预期：`ok` + AutoCAD 版本 + 文档 id。若安装时 AutoCAD 关闭，直接**重启 AutoCAD**——插件经注册表键自加载。

## 6. 更新

新版本 zip 同时替换 **server/** 与 **cad-mcp-autocad.bundle/**（两者必须版本配套）。安装路径不变则宿主连接器配置**无需修改**。

## 7. 反馈

GitHub Issue 或邮件 `woody0123@126.com`。
