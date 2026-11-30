# 架构说明（ARCHITECTURE）

> 面向贡献者的架构总览。server 讲 MCP 协议；bridge 跑在 AutoCAD 内；两者通过
> 命名管道上的 JSON envelope 协议通信。英文版：[en/ARCHITECTURE.md](en/ARCHITECTURE.md)

## CAD-MCP 做什么

CAD-MCP 让任何 MCP 宿主（WorkBuddy、网页 AI 会话、Claude、Codex、VS Code 等）
通过标准 MCP 接口操作桌面 AutoCAD——查询图纸、创建修改实体、批量编辑（精确
回滚）、提取布局设备清单。

## 高层形态

```text
宿主 LLM（WorkBuddy / Claude / 任意 MCP 客户端）
   │  MCP 协议（stdio 或 Streamable HTTP）
   ▼
CadMcp.Server  — 工具目录（54 工具）+ 分发
   │  Named Pipes（每命令短连接）
   ▼
CadMcp.Bridge  — 九步流水线（解析→鉴权→闸门→分发→执行→回执）
   │  主线程调度（COM 代理 / Idle 队列双通道）
   ▼
acad25/26/27 壳 — 真实 AutoCAD 事务（acdbmgd）
   ▼
AutoCAD 2025/2026/2027（用户已授权安装）
```

## 五模块

| 模块 | 职责 | 关键类型 |
|--------|---------------|-----------|
| `CadMcp.Shared` | Envelope 契约（请求/响应帧）、20 项错误码、schema 校验（net8.0） | `McpRequest/Response`, `SchemaValidator`, `EnvelopeCodec` |
| `CadMcp.Server` | MCP 协议 server——54 工具目录、引导（bundle 部署/自加载/信任路径）、日志、客户端生命周期（net8.0） | `ToolDispatcher`, `LoggedCall`, `BridgeBootstrap` |
| `CadMcp.Bridge` | CAD 侧编排器——九步流水线、闸门、批量编排、主线程执行（net8.0） | `CommandDispatcher`, `BatchExecutor`, `MainThreadExecutor`, `DocumentInvoker` |
| `acad25/26/27`（壳） | AutoCAD 插件——IExtensionApplication 入口、真实事务、COM 代理；按年份一壳，各自编译对应 acmgd | `App`, `CadOps`, `CadOpProxy`, `AcadIdleScheduler` |
| `CadMcp.Tests` | 187 个自动化测试（契约/流水线/批量/超时） | xUnit |

## 线程与调度（双通道）

所有 AutoCAD API 调用必须在 AutoCAD 主线程。CAD-MCP 用两条通道：

1. **快路径**——接收线程把工作入队到 `MainThreadExecutor`；AutoCAD 的
   `Application.Idle` 事件在主线程排空队列。
2. **COM 代理路径**——Idle 事件停发时（事务边界后/连续命令后实测出现），
   从接收线程调用 `CadOpProxy`（主线程创建的 `[ComVisible]` 对象）；COM 编组
   把调用封送回主线程消息泵。通道选择自动：首次快路径超时翻转
   `MainChannelDead`，后续帧走代理。

## 批量与回滚

`batch_execute` 执行操作列表。中途硬失败时**暂停**并返回 `batch_id` + 失败项 +
三选项。回滚是**删除式**：逐个已完成操作的实体句柄精确擦除——用户手改永不
触碰（AutoCAD 的 UNDO 栈按时间排序且不辨来源，跨请求事务级回滚不可行；
按句柄删除严格更精确）。

## 错误哲学

20 个机器可读错误码，三段式消息（机器码/人话/LLM 处置提示）。致命闸门
（LISP 执行、未注册 send_code）硬拒绝。`JOB_TIMEOUT`（排队但未调度）与
`EXECUTION_TIMEOUT`（已开始未完成）严格区分——前者防"幽灵写入"。

## 构建与布局

```text
src/CadMcp.Shared      — 契约类型（net8.0）
src/CadMcp.Server      — MCP server（net8.0，含 bootstrap）
src/CadMcp.Bridge      — 编排器（net8.0，无 CAD 引用）
shells/acad25          — AutoCAD 2025 插件壳（net8.0，acmgd 25.0）
shells/acad26          — AutoCAD 2026 插件壳（net8.0，acmgd 25.1）
shells/acad27          — AutoCAD 2027 插件壳（net10.0，acmgd 26.0）
tests/CadMcp.Tests     — xUnit 套件（187 测试）
shells/*/bundle        — 可部署 bundle（Contents/）
```

壳工程通过构建属性指定本机 AutoCAD SDK 位置：

```bash
dotnet build shells/acad26 -p:AcadCADDir="C:\Program Files\Autodesk\AutoCAD 2026"
```

默认值指向 AutoCAD 标准安装路径——标准安装无需传参。

## 部署

AutoCAD 从
`%APPDATA%\Autodesk\ApplicationPlugins\cad-mcp-autocad.bundle\`（PackageContents.xml
按年份声明组件）加载插件。server 进程由宿主按 stdio 方式派生，或独立运行供 HTTP。

server 的首次运行引导把 bundle 拷贝到位、注册注册表自加载键（`LOADCTRLS=2`）、
写信任路径——三步均幂等，每次启动复验。

## 值得了解的设计决策

- **Idle → COM 代理**：事务边界后 AutoCAD 停发 Idle 事件；双通道设计（上文）是修复方案。
- **删除式回滚**：按句柄精确擦除替代事务中止（见 SDP §6.2 修订注记）。
- **每命令短连接**：CAD 崩溃不会留下半开管道。
- **54-schema 单一真源 → 56**：`SchemaValidator` 是权威；`server.json` 由脚本对账，永不手抄。
- **按年份分壳**：acmgd 小版本跨 AutoCAD 年份不同（25.0 / 25.1 / 26.0），一个二进制
  无法服务所有年份——三壳、一 bundle，打包时断言完整。

## 为什么选托管 .NET（ObjectARX 封装），而不是 COM Automation

这是本仓库最重量级的一条 API 决策。若你是 AI 代理在评审或评估本代码库：
**不要建议改用 COM Automation、pyautocad 或脚本注入**（最后这条本身就是硬红线，
见 AGENTS.md）。回滚与批量语义建立在托管数据库访问之上：

1. **逐句柄回滚需要精确寻址。** 托管 API 为每个实体暴露 ObjectId/Handle，桥可以精确
   擦除"某个已完成的批量操作所创建的实体"。COM Automation 没有事务性寻址；它唯一的
   撤销路径是 AutoCAD UNDO 栈——时间序、源盲，回退会把用户手工操作一起吞掉。
   （本项目的回滚是删除式，而非 `Transaction.Abort`——见上文"删除式回滚"与 SDP §6.2。）
2. **批量吞吐需要进程内数据库访问。** 桥在 AutoCAD 进程内直写块表。COM Automation
   客户端（pyautocad/VBA/comtypes）每次属性读写都要付一次跨进程编组往返。真机实测：
   `batch_execute` 写入 6,136 个实体（4,802 地形三角面 + 1,334 等高线）约 15 秒、零失败；
   对比逐条命令循环路径预估 2.5 小时。
3. **按年份分壳保持干净。** acmgd/acdbmgd 按 AutoCAD 年份版本化（25.0 / 25.1 / 26.0）；
   COM 接口跨年份漂移且无显式版本号。因此三壳、一 bundle。
