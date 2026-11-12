# 评估：AutoCAD API 代际验证与 cad-mcp 架构选型

> 生成：2026-11-12 · 输入：用户命题"COM 是相对早期的 AutoCAD 开发方法，ObjectARX 和 ObjectARX .NET 是较新、应用较广、接口全面的方式"
> 结论先行：**命题在"代际与现状"层面成立，两处细节修正；该因素实质改变架构选型权重——推荐从"COM 直驱为主"调整为".NET 最小薄桥起步（方案 γ）"，待用户批复。**

## 一、命题验证

### ✅ 成立的部分（有官方证据）

| 用户命题 | 验证结果 | 证据 |
|---|---|---|
| COM 是早期方法 | **✅ 状态层面成立** | Autodesk 官方（Civil 3D PM Peter Funk，官方论坛）："The direction of API has changed to .NET... **we have stopped all active development of the COM API** and put all our effort behind the .NET API."——COM API 已**停止积极开发**，处于冻结维护态 |
| ObjectARX/.NET 较新、应用较广、接口全面 | **✅ 成立** | Stack Overflow autocad tag wiki："Managed .NET API is currently **the customization platform of choice**"；.NET API 是 ObjectARX C++ 的托管封装，性能"within 5% of ObjectARX"，覆盖绝大多数 API 面；主流商业插件均建于 .NET |
| （隐含）.NET 是官方主推方向 | **✅ 成立** | AutoCAD 2025/2026 宿主已迁 .NET 8；AutoCAD 2014 起新增 AcCoreMgd.dll（.NET 专属层）；Civil 3D 新对象（压力管道等）不再暴露给 COM |

### ⚠️ 两处细节修正

1. **时间线倒置**：按首次引入时间，ObjectARX（C++）其实**早于** COM——ObjectARX 随 AutoCAD R13（1994）出现，COM/ActiveX 自动化接口约随 AutoCAD R14–2000（1997–2000）与 VBA 一同成型。用户直觉"COM = 旧代"在**代际状态**上正确（冻结/停止演进），但"COM 更早出现"不成立——准确说法是"COM 是**为跨进程/VBA 时代设计**的中间层，.NET 是**当前主代**，ObjectARX C++ 是**底座**"。
2. **COM 未被移除**：截至 AutoCAD 2027，ActiveX Type Library（acax25.tlb）仍在官方兼容表中、pywin32 实测可用（36/36 PASS）；但**新对象/新特性不再暴露给 COM**，VBA 运行时自 2014 年起需单独下载安装（2027 版仍有官方下载页），Visual LISP IDE 已于 AutoCAD 2021 退役。即：COM = "还在但不再生长"。

### API 代际事实表

| API | 引入时间 | 官方现状 | 能力天花板 | 语言 |
|---|---|---|---|---|
| AutoLISP/VLISP | 1980s 起 | 仍在，VLISP IDE 2021 退役 | 命令级自动化，DXF 组码模型，触不到对象世界 | LISP |
| **ObjectARX (C++)** | R13 / 1994 | 底座，最深 | **唯一能做自定义实体**；每年度重编译；开发成本最高 | C++ |
| COM/ActiveX | R14–2000 / 1997–2000 | **冻结**（停止积极开发） | 2000 年代对象模型；跨进程 ~10× 慢于 ARX；新特性不暴露 | 任意（pywin32/VBA） |
| **.NET API** | ~2005，2006-07 稳定 | **官方主推**，2025+ 宿主 .NET 8 | ObjectARX 托管封装：事务/锁/事件/Overrule 全量；唯一限制 = 自定义实体需 C++（Overrule 补足行为扩展） | C#/VB.NET |
| JavaScript API | 2014 | 轻量场景 | HTML5 调色板级 | JS |
| APS 云 API（原 Forge） | — | 批量场景 | 无本地 CAD 即可处理图纸（提取/转换），SaaS 依赖 | HTTP |

## 二、代际因素对架构选型的影响

cad-mcp 的三段架构里，真正受代际影响的是 **MCP server ↔ CAD 的通道**（COM 直驱无插件 vs CAD 内 .NET 薄桥）：

| 维度 | COM 直驱（业界参考实现 路线） | .NET 薄桥（业界参考实现 路线） |
|---|---|---|
| API 代际 | **冻结代**：2000 年代对象模型，终点明确 | **当前代**：官方持续投入，2025+ = .NET 8 |
| 用例 C（信息提取） | 够用：实体/图层/图块/文本/布局均在 COM 对象模型内 | 更优：事务级一致性读取、数据库级遍历、块表/嵌套块深访问 |
| 用例 B（批量操作） | 够用（已 36/36 实测） | 更优：LockDocument 串行化 + undo 分组可控 + 事务回滚 |
| 未来用例 D（规范检查）/事件类 | **触不到**：数据库事件、Overrule、对象级 reactor 均无 | 有：Database 事件、Overrule API 为规则检查预留接口 |
| 性能 | 跨进程 marshal，大图慢 | 进程内，~ARX 级 |
| 安装摩擦 | **零安装**（ProgID 直连） | 需 NETLOAD/bundle 安装插件，版本绑定（2025 单独编译） |
| 多厂商（中望/浩辰） | **唯一免适配通道**（两者模拟 ActiveX 对象模型） | 各家 .NET/ARX 系 API（ZcMgd/ZRX/GRX）不互通，需适配层 |
| 与用户经验对口 | Python/pywin32（新技能） | **C#/.NET/DotNetARX（公司 CAD 插件经验同代，社招叙事一致）** |
| 工程量 | 已完成验证，起步最快 | 全量复刻 业界参考实现 = 一个数量级；**最小薄桥**可收敛（见方案 γ） |

## 三、三方案矩阵

| | 方案 α：COM 直驱为主 | 方案 β：全量 .NET 薄桥（对齐 业界参考实现） | 方案 γ：**最小 .NET 薄桥起步**（推荐） |
|---|---|---|---|
| 内容 | MCP server(Python) + pywin32 COM，无插件 | 6 年度壳 + 发现协议 + 认证 + 多目标全套 | 仅 AutoCAD 2025 单年度壳（IExtensionApplication + NamedPipe NDJSON）+ 主线程队列 + 文档锁 + C/B 用例原子工具；MCP server 侧沿用已验证 Python harness |
| 工程量 | 已验证，最低 | 高（237 文件蓝图级） | 中（薄桥约 0.8–1.5k 行 C#；协议/队列模式有 业界参考实现 现成参照） |
| API 代际 | 冻结代，天花板明确 | 当前代全量 | 当前代，按需生长 |
| 用例覆盖 | C/B 够用；D 无接口 | 全覆盖 | C/B 全量 + D 预留接口 |
| 叙事价值（国企社招作品集） | Python 脚本故事，弱 | 强 | **强且对口**：C#/.NET = 把公司 DotNetARX 插件经验以公开标准重写为开源产物，与择业叙事同构 |
| 风险 | 依赖冻结 API 的长期维护成本 | 工程量失控、周期拉长 | 单版本绑定（2025 编译一次成本可控）；插件安装步骤需做 bundle |

## 四、推荐：方案 γ（待批复）

**理由 5 条**：
1. **代际正确性**：基础设施不应建在已冻结的 API 上。COM 是"还在但不再生长"，.NET 是官方全部投入所在——用户提出的这个因素是最强权重。
2. **叙事同构**：用户核心命题 = "录用 ≠ 采纳，缺口是可被引用的产物"。.NET 薄桥与公司 CAD 插件经验（DotNetARX/C#）同代，开源重写 = 完全避开公司代码红线的同时把领域经验转成公开凭证；COM/pywin32 路线则与该叙事脱钩。
3. **工程量收敛**：业界参考实现 的复杂度大头在多年度/多目标/烘焙/Unicode，γ 不背这些包袱；MainThreadExecutor/文档锁/NDJSON 帧协议有现成参照（vendor-ref 已留存，仅作架构参考）。
4. **已验证资产不浪费**：业界参考实现 验证沉淀的 harness（stdio + ClientSession + structuredContent 解析）直接复用为 MCP server 侧；COM 重试矩阵经验转为"逃生舱 send_command 通道"设计。
5. **生长路径清晰**：γ → 加年度壳（2026/2027 重编译）→ 加多厂商适配层（中望/浩辰各自薄桥实现，接口不变）→ 深入 D 用例（事件/Overrule）。COM 可作为后续可选的多厂商兼容层回归，而非主通道。

**代价**：插件需安装（NETLOAD 或 bundle 自动加载，需一个安装脚本）；2025 单版本编译；起步比 COM 直驱慢 1–2 周。

## 五、待决事项

> **✅ 2026-11-12 22:43 用户批复：采纳方案 γ。硬约束：设计与开发充分考虑 β 可扩展性（接口预留：多目标 TargetBinding / 多年度壳 csproj 链接模式 / send_code 占位 / 发现协议 v3 兼容字段——γ 是 β 的分期实现而非缩水版）。** SDP §3 按此定案改写。

1. ~~方案批复：α / β / γ 三选一~~（已定 γ）
2. SDP 全文起草：按既定三部分九节结构，起草稿交用户过目

## 附：证据清单

- Autodesk 官方论坛（Peter Funk，Civil 3D PM）：COM API 停止积极开发、新对象不暴露 COM、COM ~10× 慢、.NET within 5% —— forums.autodesk.com "AEC Objects & LISP" 帖
- Stack Overflow autocad tag wiki：.NET = customization platform of choice；ObjectARX R13；VBA R14
- Autodesk 官方帮助：About VBA and ActiveX Compatibility（2025/2026/2027 tlb 表，COM 仍在但无新增对象）；About Migrating Automation Projects (ActiveX) 2026 版
- Autodesk 官方下载页：VBA module 2020–2027 需单独安装
- AU 手册（Lee Ambrosius）：Visual LISP IDE 随 AutoCAD 2021 退役
- 本机实测：AutoCAD 2025 COM ProgID 注册 + 业界参考实现 36/36 调用全 PASS（见《验证记录-业界参考实现-CAD-MCP.md》）
- 业界参考实现 csproj：net8.0-windows + AutoCAD.NET 25.0.1（AutoCAD 2025 = .NET 8 宿主的直接证据）
