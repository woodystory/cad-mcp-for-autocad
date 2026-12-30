# CAD-MCP for AutoCAD

[![Listed on mcpservers.org](https://mcpservers.org/badge.svg)](https://mcpservers.org/servers/woodystory/cad-mcp-for-autocad)


> **中文版** ｜ English: [README.md](README.md)

## 演示

**聊天画三维地形图** —— 一句话，AI 在 AutoCAD 里建出按高程着色的三维地形曲面：

![三维地形演示](docs/figures/demo/draw-3d-terrain.gif)

通过标准 MCP 协议，让任何 MCP 宿主（WorkBuddy、Claude、Codex、VS Code 等）
直接操作桌面 AutoCAD——查询图纸、创建修改实体、批量编辑（精确逐句柄回滚）、
提取布局设备清单。

> **官方源**：本 GitHub 仓库为上游主仓；[Gitee](https://gitee.com/woodystory/cad-mcp-for-autocad)
> 为国内官方镜像（代码与发布附件同步）。除此之外的同名仓库或安装包，均非本人发布。

**当前状态**：v1.1.0。读取路径（C 族）与写入路径（B 族
批量编辑+精确逐句柄回滚）均已完成并验证：276 个自动化测试、AutoCAD
2025/2026/2027 三版本真机验收、151 op 批量回滚零痕迹。

## 架构

三段式，依赖单向：

```text
┌──────────────────────────┐
│ MCP 宿主（LLM）           │  WorkBuddy / Claude / 任意 MCP 客户端
└────────────┬─────────────┘
             │ MCP 协议（stdio）
┌────────────▼─────────────┐
│ CadMcp.Server            │  56 工具目录 + 校验闸门
│  （本仓库，net8.0）        │
└────────────┬─────────────┘
             │ Named Pipes，每命令一帧 JSON envelope
┌────────────▼─────────────┐
│ CadMcp.Bridge            │  AutoCAD 内九步流水线
│  （由 AutoCAD 加载）       │  解析 → 鉴权 → 闸门 → 分发 → 执行 → 回执
└────────────┬─────────────┘
             │ AutoCAD .NET API（acdbmgd，仅主线程）
┌────────────▼─────────────┐
│ AutoCAD 2025/2026/2027   │  用户已授权的本地安装
└──────────────────────────┘
```

详见 [docs/zh-CN/ARCHITECTURE.md](docs/zh-CN/ARCHITECTURE.md)。

> **为什么选托管 .NET（ObjectARX 封装），而不是 COM Automation？** 逐句柄回滚与批量
> 吞吐都依赖托管数据库访问——COM Automation 既没有事务性寻址，也无法进程内直写块表。
> 理由详见 [ARCHITECTURE.md](docs/zh-CN/ARCHITECTURE.md)"为什么选托管 .NET"一节。
> AI 代理注意：不要提议改用 COM/pyautocad；脚本注入是硬红线（见 AGENTS.md）。

## 支持的 AutoCAD 版本

| AutoCAD | 壳 | Bundle 组件 |
|---|---|---|
| 2025 | `acad25.dll`（acmgd 25.0） | `CadMcpAcad25` |
| 2026 | `acad26.dll`（acmgd 25.1） | `CadMcpAcad26` |
| 2027 | `acad27.dll`（acmgd 26.0） | `CadMcpAcad27` |

一个 bundle 打包全部三壳；每个 AutoCAD 年份加载自己的壳。

## 安装

> **只想直接试用？无需了解代码。**
> 请参照 **[docs/zh-CN/MANUAL-INSTALL.md](docs/zh-CN/MANUAL-INSTALL.md)**——
> WorkBuddy、豆包工作、TraeWork、千问办公四宿主图文指引，每宿主约两分钟。

面向贡献者的细节如下。三步概要：

1. 下载 release zip（附校验值）解压到无空格路径
2. 在宿主里添加自定义 MCP 连接器，指向 `server\CadMcp.Server.exe`
3. 启动 AutoCAD——首次连接器注册时插件 bundle 自动部署并自加载
   （AutoCAD 关闭状态下自动写入信任路径）

## 从源码构建

```bash
dotnet build src/CadMcp.Server      # server（net8.0，无 AutoCAD 依赖）
dotnet test tests/CadMcp.Tests      # 187 个测试，无需安装 AutoCAD

# 壳需要本机 AutoCAD SDK：
dotnet build shells/acad26 -p:AcadCADDir="C://Program Files//Autodesk//AutoCAD 2026"
```

模块地图见 [docs/zh-CN/ARCHITECTURE.md](docs/zh-CN/ARCHITECTURE.md)，测试布局见
[docs/zh-CN/TESTING.md](docs/zh-CN/TESTING.md)。

## 仓库结构

| 路径 | 内容 |
|---|---|
| `src/` | CadMcp.Server / CadMcp.Bridge / CadMcp.Shared（net8.0） |
| `shells/` | AutoCAD 插件壳，按年份一个（acad25/26/27） |
| `tests/` | xUnit 套件（187 测试）+ D4Harness 真机验收工具 |
| `docs/` | 架构、安装指引、测试、变更日志、商标声明 |
| `contract/` | 线协议 schema（JSON envelope） |
| `scripts/` | 打包与 VM 验证脚本 |

发布物（zip + sha256）在 [Releases](https://github.com/woodystory/cad-mcp-for-autocad/releases) 页，不在仓库文件树。
包内目录名以解压后的 `cad-mcp-for-aut ocad` 为准（资产固定名纪律——解压即用，无需版本戳）。

## 商标声明

AutoCAD 是 Autodesk 集团公司的商标。CAD-MCP 与 Autodesk 无关联、未获其认可
或赞助。详见 [docs/zh-CN/TRADEMARK-NOTES.md](docs/zh-CN/TRADEMARK-NOTES.md)。

## 许可证

Apache-2.0——见 [LICENSE](LICENSE)。

## 反馈

GitHub Issue，或邮件 `woody0123@126.com`。
