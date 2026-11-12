# 业界参考实现 可参考成果深度分析（B+C 视角）

> 生成：2026-11-12 23:00 · 前提：γ 路线已拍板（最小 .NET 薄桥起步，硬约束 = 充分考虑 β 可扩展性）
> 视角：用户定调——业界参考实现 侧重 BIM（图纸翻译/改写），cad-mcp 侧重 **B+C（批量操作 + 信息提取）**，**基础设施共通**。本文逐模块拆解其成果，标注三级参考等级：
> **A = 直接借鉴**（照搬架构思想/协议设计）· **B = 改造借鉴**（要按 B+C 场景调整）· **C = 仅参考**（了解即可，暂不建）

## 总览：他的工程分层（通读+历史还原后的完整图景）

```
┌─ src/server/（.NET 8 MCP 网关，独立进程）
│   Tools/16 文件 = 69 个 dwg_* 工具注册（McpServerTool 特性）
│   策略层：ReadOnlyPolicy / SendCodePolicy / ResponseBudget / ToolArgumentGuard
│   连接层：PluginClient（发送+目标绑定）/ TargetBinding / AuthToken
│   服务层：ServerLogger / GatewayRuntime / ServerState
├─ src/shared/（网关与插件共享代码——他复用率最高的层）
│   Infrastructure/：MainThreadExecutor ★ / DocumentInvoker ★ / BatchExecutor ★ / DwgApiExecutor
│   Transport/：ITransportServer + Pipe/Tcp + TransportDiscovery + TransportFraming
│   Cad/：CadQueryService ★ / CadEntityPageService / CadHandleResolver ★ / CadTransformService
│          CadEntityProperties / CadTextReadService / CadLayerService / CadPrimitiveWriter+Validation
│   Handlers/：40+ 个 IAcadCommand 处理器（一个命令一个类，DI 注入）
│   Clustering/：SpatialClusterer ★（文本空间聚类，翻译场景核心）
│   其余：Blocks / Dimensions / Export / Security / Unicode / Views(Toast UI)
├─ src/plugin-acad22..27/（每年度一个壳，仅 csproj + App.cs 链接复用）
├─ src/scripting/：ScriptEngine（Roslyn C# 脚本）
├─ tests/：132 个测试文件（122 核心 + 10 Toast 视觉测试）
└─ server.json（MCP Registry 注册元数据）+ AGENTS.md（54 行 AI 使用契约）
```

★ = 对 cad-mcp B+C 优先级最高的模块。

## 一、基础设施层（共通部分——γ 直接继承）

### 1.1 MainThreadExecutor ★★★（A 级：直接借鉴）
- 位置：`src/shared/Infrastructure/MainThreadExecutor.cs`（~60 行）
- 机制：ConcurrentQueue + `Application.Idle` 消费；超时只取消"未启动"任务（Interlocked 状态机 0 queued/1 running/2 cancelled——**防止"报了超时但命令稍后执行"的幻影写**）
- 对 cad-mcp：薄桥内主线程调度的唯一正确姿势，照搬设计（含 MainThreadExecutorTests 测试思路）
- 佐证：官方测试 `MainThreadExecutorTests.cs` 专门覆盖此边界

### 1.2 DocumentInvoker ★★★（A 级：直接借鉴）
- 三层 Invoke 语义分层：`InvokeHostQuery`（只读观察，不锁）/ `InvokeSession`（会话操作，不锁文档）/ `Invoke`（写操作：DwgApiExecutor 异常翻译 → 主线程队列 → LockDocument → **锁内二次校验 target** → 执行）
- 对 cad-mcp：γ 的写操作（B 用例）安全骨架，直接继承这个分层

### 1.3 Transport：NamedPipe NDJSON + 发现文件 ★★（A 级协议 / B 级实现）
- 协议设计（A 级）：2025+ 用 Named Pipe loopback（**避免 TCP 防火墙弹窗**——这个理由直接决定 γ 也用 Pipe）；NDJSON 帧 + `TransportFraming.MaxConnections` 并发闸门
- 发现文件（B 级）：schema v3（acad-year-PID.json + 别名文件 + PID 复用检测 + process_start_utc + auth_token + Global mutex 原子写）。γ 简化为单文件，但**字段保持 v3 兼容**（β 扩展性约束）
- TCP 分支（C 级）：仅 2022–2024 需要，γ 不建

### 1.4 认证与目标绑定 ★（B 级）
- 每会话 GUID token 写入发现文件，每请求携带（`McpRequest.Auth`）
- TargetBinding 快照 + health 握手验证 + PAIRING_REQUIRED/TARGET_LOST/TARGET_CHANGED/DOCUMENT_CHANGED 四种守卫语义 + rebind 显式恢复
- 对 cad-mcp：γ 只做单目标，但**错误语义字符串保持同名**（β 扩展性 + AGENTS.md 可复用）

### 1.5 网关层策略件（全部 B 级）
| 组件 | 机制 | γ 取舍 |
|---|---|---|
| ReadOnlyPolicy | 反射扫描 `ReadOnly=true` 特性 → 白名单；read-only 模式下 `dwg_switch_target` 从 tools/list 直接消失 | **A 级借鉴**：C 用例阶段全只读，此件必建 |
| SendCodePolicy | wire 边界拦截（含 batch 嵌套 write 前置拒绝） | γ 无 send_code，但"batch 内命令前置预检"思想进 BatchExecutor |
| ToolArgumentGuard | SDK CallTool 过滤器：missing/unknown 键 + 重命名建议 + 嵌套提示 + received_keys 回显 | γ 用 MCP SDK 原生 schema 校验替代；其**错误消息格式**（suggestion + hint）值得抄 |
| ResponseBudget | 按工具类型分级 cap（16384 默认/文本读取专项/分页 fit-with-checkpoints，meta 永不截断页面本体） | **B 级**：γ 的 C 用例（大图纸查询）必须分页 + 预算；Fit-and-checkpoint 模式照搬 |
| ErrorSanitizer | 异常消息脱敏 + 统一化 | B 级：小件，跟着 BatchExecutor 一起进 |

### 1.6 错误语义体系 ★★（A 级：这是"基础设施共通"的最大公约数）
他的错误字符串是**全链路契约**（AGENTS.md 明文规定 AI 不得绕过）：`PAIRING_REQUIRED` / `TARGET_VERIFICATION_FAILED` / `TARGET_LOST:` / `TARGET_CHANGED:` / `DOCUMENT_CHANGED` / `AMBIGUOUS_TARGET` / `SCRIPT_INPUTS_UNSUPPORTED` / `SCRIPT_INPUTS_DIRECT_TOOL_ONLY` / `PAGED_QUERY_DIRECT_TOOL_ONLY` / `INVALID_ARGUMENT:` / `plugin connection limit reached; command was not sent.`
- 特征：**错误前缀即机器可读状态码** + 冒号后人类可读 + 描述"什么没发生"（"command was not sent"）
- 对 cad-mcp：γ 直接继承这套命名风格，B+C 用例的错误语义自成族但不冲突

## 二、C 用例（信息提取）——他的相关成果

### 2.1 CadQueryService + CadEntityPageService ★★★（A 级）
- 基础查询：Transaction 内遍历 ModelSpace，type/layer/color 过滤，limit 钳制（默认 500 / 上限 5000），返回 `entities + handles` 双数组（**handle 与描述同序**，B 链直接可用）
- 扩展分页（CadEntityPageService 272 行）：空间/范围/游标分页 + `EntityQueryCursor`（signed checkpoint）+ 指纹校验（DrawingRevision.Snapshot 防图纸变更后游标失效）
- 对 cad-mcp：**C 用例的服务层骨架就是这个**。游标 + 指纹设计直接解决"大图纸查询截断 + 图纸中途变更"两个坑

### 2.2 CadEntityProperties（366 行，B 级）
- 全实体类型属性投影（Describe 方法），includeGeometry 开关
- 对 cad-mcp：他覆盖的是通用 AutoCAD 实体；cad-mcp 的 C 用例要加**设备/图纸领域字段**（块名、属性块 Attribute、标注值——设备清单提取场景），在其骨架上扩展

### 2.3 SpatialClusterer ★（B 级：他最强也是场景最特化的部分）
- EntityRecord（handle/kind/text/xy/height/layer/blockHandle/bounds）→ 行列间隙聚类（Weak/Normal/Strong 三档参数）→ 段落合并
- 这是他为**图纸翻译**造的核心（把散乱文字聚成"可翻译段落"）
- 对 cad-mcp：**设备清单提取不需要全文聚类，但"表格区识别"子问题同构**。γ 不建；记入 backlog（若 B+C 后期做"标题栏/明细表识别"再回来参考）

### 2.4 CadTextReadService（260 行，C 级）
- 显式源读取 + 游标 + 快照指纹——强绑定翻译改写闭环（"读取→改写→回执"）
- 对 cad-mcp：γ 不建（无翻译场景）；其"快照指纹防中途变更"思想已被 2.1 覆盖

### 2.5 select_by_layer / select_by_type / count_entities（A 级工具面参考）
- 纯过滤计数工具，C 用例的"预检"件（先 count 再 query，避免大响应）
- γ 的 C 工具面直接对齐这组粒度

## 三、B 用例（批量操作）——他的相关成果

### 3.1 BatchExecutor ★★★（A 级：这是本次分析最大发现）
位置：`src/shared/Infrastructure/BatchExecutor.cs`（~130 行）+ 149 行专项测试
- **preflight 全量预检**：整个 batch 先扫一遍，任何禁止项（嵌套 batch / send_code 增强版 / 分页查询 / run_lisp / 会话级命令）→ **在第一个命令执行前整体拒绝**（"Reject the entire batch before any earlier item can mutate the drawing"）——原子性由"预检"而非"回滚"实现
- **逐项结果模型**：每项返回 `{index, cmd, command_ok, ok, outcome, output_verified, mutation_applied, result, error}`
  - `mutation_applied: null` + 注释 "A handler error does not prove rollback of earlier effects"——**诚实地承认没有事务**
  - outcome 枚举：succeeded / failed / completed_output_unverified / unknown
- **输出验证回执**：save/export/capture 类命令检查 `file_receipt.verified`，未验证不算成功
- **显式声明**：`transactional: false, rollback: "logical batch only; AutoCAD undo grouping is not enabled in this build"`
- 对 cad-mcp：**B 用例的执行器直接按这个模式造**（preflight + 逐项回执 + 诚实事务声明）；**γ 可以比他进一步**——用 Transaction + undo group 做"真回滚"（他没做，是明确的差异化机会位，也呼应红线"独立实现"）

### 3.2 编辑族 Handler（12 个，B 级）
- move/rotate/scale/copy/mirror/offset/array_linear/erase/change_layer/change_color/update_texts/collapse_and_rewrite
- 结构统一：IAcadCommand 接口（Name/Description/Schema/Execute）+ CommandSchemas 集中定义 + CadTransformService 共享变换 + CadHandleResolver 解析
- 增强面：offset 支持管线增强参数（221 行）、update_texts 支持批量 JSON 数组 + Unicode 样式附带应用
- 对 cad-mcp：接口形状（一个命令一个类 + DI）照搬；**实体变换本身用 DotNetARX 风格重写**（领域知识转化点，红线 #1/#3 允许）

### 3.3 CadHandleResolver + CadWire ★★（A 级）
- handle 字符串 → ObjectId 的全部边界：TryParseHandleValue（含 0x 前缀/非法字符）+ `db.GetObjectId(false, new Handle(value), 0)` + NullObjectId 检查 + "handle not found" 统一错误
- 对 cad-mcp：B 链第一环（C 查到 handle → B 按 handle 改），照搬

## 四、工程化外围（全部 A 级参考价值）

### 4.1 测试矩阵（132 文件，他 10 月大爆发的产物）
- **无 AutoCAD 依赖测试**：BatchExecutor/Schema/Policy/Transport 全部纯逻辑测试（TestDoubles 目录 + FakeNamedPipeServer）——**CAD 未安装也能跑 CI**
- **Source 合约测试**：`*SourceTests.cs`（如 OffsetEntitiesHandlerSourceTests）——直接断言源码结构（防退化），这是他测试方法学的特色
- **协议测试**：*ProtocolTests（Health/Target/EntityQuery/TextRead/ResponseBudget）——对 wire 格式的回归锁
- **视觉测试**：Toast.Tests 10 文件（UI 回归）
- 对 cad-mcp：γ 测试策略 = 纯逻辑层全覆盖（照他）+ COM 路线的实机 harness（我们已有）双轨；**Source 合约测试思路可选**

### 4.2 AGENTS.md（54 行，A 级模板）
- 内容：session startup 协议（先 list_available_targets → switch_target → health 验证）→ 写操作确认语义（rebind/expected_document_id）→ 只读模式约束 → dwg_health(check_updates) 网络策略 → 更新契约（v2.1.2 vs v2.0.1 差异声明）
- 对 cad-mcp：**γ 的 AGENTS.md 直接以此做骨架**，替换为 B+C 场景（C 只读会话协议 / B 批量确认协议）

### 4.3 server.json（MCP Registry 注册，A 级）
- io.github.业界参考实现 格式 + NuGet 包 registryType + stdio transport 声明
- 对 cad-mcp：发布时照此格式注册 MCP Registry（免费分发渠道）

### 4.4 CI（build.yml，B 级）
- Windows runner + 安装器测试 checkout-independent（10-30 commit 修的坑）
- 对 cad-mcp：γ 后期引入，先本地 build + 纯逻辑测试

### 4.5 多语言 README（en/vi/zh-CN/ja，A 级运营模板）
- zh-CN 版质量高（不是机器翻译，痛点叙事完整）
- 对 cad-mcp：首发 en + zh-CN 双语

## 五、他没有做的（cad-mcp 的机会位清单）

1. **批量操作无真事务**（BatchExecutor 明示 undo grouping 未启用）——γ 用 Transaction/undo group 做"可回滚批量"，直接超越
2. **无设备/工程领域抽象**——他的实体模型是通用 AutoCAD 面；设备清单、明细表、标注值这些 CAD 工程域概念零覆盖（正是用户 EPLAN/CAD 插件经验的主场）
3. **无规则/校验层**——MCP server 只是"工具转发器"；我们的定位是"原子工具 + 校验规则"（把领域经验写成规则让机器执行），这是三段架构的核心差异
4. **无中文场景**——文档/工具描述/错误全英文；中望/浩辰零适配
5. **无企业图纸结构理解**（标题栏/图框/明细表识别）——C 用例做深的机会

## 六、给 γ 的直接行动清单（按 SDP 可引用粒度）

| # | 行动 | 参考源 | 等级 |
|---|---|---|---|
| 1 | 薄桥骨架：IExtensionApplication + NamedPipe NDJSON + MainThreadExecutor + DocumentInvoker 三层 Invoke | shared/Infrastructure | A 直接借鉴 |
| 2 | 发现文件：γ 简化版但字段 v3 兼容 | shared/Transport/TransportDiscovery | B |
| 3 | C 服务层：CadQueryService（limit 钳制 + handle 同序）+ 游标/指纹分页 | shared/Cad | A |
| 4 | B 执行器：BatchExecutor（preflight + 逐项回执 + 诚实声明）+ **加 Transaction 真回滚**（差异化） | shared/Infrastructure/BatchExecutor | A+改进 |
| 5 | 错误语义：前缀状态码风格 + 四守卫语义同名 | 全链路 | A |
| 6 | 只读模式：ReadOnlyPolicy 反射白名单 | server/ReadOnlyPolicy | A |
| 7 | 响应预算：Fit-and-checkpoint 分页 | server/ResponseBudget | B |
| 8 | AGENTS.md：以他的 54 行为骨架改写 B+C 版 | AGENTS.md | A |
| 9 | 测试：纯逻辑全覆盖 + FakeNamedPipeServer 模式 | tests/ | A |
| 10 | 发布：server.json 注册 MCP Registry + 双语 README | server.json / README.zh-CN.md | B |

**红线核查**：以上全部为"架构思想/协议设计/测试方法学"级参考，零源码复制（vendor-ref gitignore 隔离 + 独立重写）；符合红线四条。
