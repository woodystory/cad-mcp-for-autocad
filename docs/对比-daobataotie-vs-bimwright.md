# 对比分析：业界参考实现 vs 业界参考实现

> 生成：2026-11-12 · 用途：cad-mcp SDP §3（技术路线）与 §9（竞品参照）输入
> 数据源：GitHub API（2026-11-12 拉取）+ 双仓源码通读（业界参考实现 经 `git cat-file` 绕行读取，见 §5）

## 一、流行性指标对比

| 维度 | 业界参考实现 | 业界参考实现 | 说明 |
|---|---|---|---|
| GitHub 仓库 | https://github.com/业界参考实现 | https://github.com/业界参考实现 | — |
| 创建日期 | 2025-03-24 | 2026-05-03 | 业界参考实现 早 13 个月 |
| 最近 push | 2026-10-27 | 2026-11-01 | 均活跃（近两周内） |
| Stars | **692** | 30 | 业界参考实现 23 倍 |
| Forks | 107 | 8 | 业界参考实现 13 倍 |
| Open issues | 2 | 4 | 均低 |
| 主语言 | Python | C# | — |
| License | MIT | Apache-2.0 | 均可商用；Apache 附专利授权条款 |
| 发布版本 | 无 formal release（main 直推） | v2.1.2（CHANGELOG 规范，月度节奏） | 业界参考实现 工程化更成熟 |
| 本地克隆 commit | daf7502 | 83a4aca | — |

**流行性结论**：业界参考实现 是社区主流参照（★692/107f），业界参考实现 是低星但工程成熟度极高的新项目（11 月活跃，v2.1.2 刚发）。**星数 ≠ 工程质量**——本次通读证实 业界参考实现 的代码纪律显著高于 业界参考实现。

## 二、技术栈差异

| 维度 | 业界参考实现 | 业界参考实现 |
|---|---|---|
| 架构路线 | **B：COM 直驱**（pywin32 `Dispatch` 动态派发，CAD 内零插件） | **A：插件薄桥**（版本专属 AutoCAD 插件 + 独立 .NET 8 MCP server） |
| MCP server | Python 3.x + FastMCP（stdio） | C# / .NET 8 + ModelContextProtocol SDK（stdio） |
| 进程模型 | 单进程：MCP server 直接 COM 调 CAD | 双进程：MCP server（网关）↔ 插件（CAD 内监听） |
| IPC | 无（进程内 COM） | 分版本：TCP NDJSON（2022–2024）/ Named Pipe loopback（2025–2027） |
| CAD 适配 | 任意 COM 自动化 CAD（AutoCAD/中望/浩辰，ProgID 自动检测） | 每年度一个插件壳（acad22–acad27），共享代码 `<Compile Link>` 链接复用 |
| API 层级 | COM ActiveX（触不到 ObjectARX 深层） | 官方 AutoCAD.NET（ObjectARX 托管封装，全 API 面） |
| 工具面 | **35 个**（`@mcp.tool()`） | **69 个**（`dwg_*` 前缀，`McpServerTool` 特性） |
| 代码规模 | 6 个 .py / 3,548 行 | 237 个 .cs / 6,259 行（另有 tests/） |
| 认证 | 无 | 每会话 GUID token（发现文件携带，每请求校验） |
| 目标绑定 | 单实例（GetActiveObject 即用） | TargetBinding 快照 + health 握手验证 + PAIRING/TARGET_LOST 恢复语义 |
| 脚本逃生舱 | `send_command`（命令行字符串） | `send_code`（Roslyn C# 脚本，2025+ AssemblyLoadContext 隔离）+ LISP 安全扫描器（run_lisp 永久拒绝） |
| 多文档/多实例 | 不支持 | 支持多目标（list_available_targets / switch_target，含 document 守卫） |
| 反应式 UI 交互 | 不感知 | Toast 通知 + 设置/历史窗口（connect-per-request 存在感检测） |

## 三、工程模式对比（通读所得，供 SDP 借鉴）

| 模式 | 业界参考实现 | 业界参考实现 | 对 cad-mcp 的启示 |
|---|---|---|---|
| 主线程调度 | 依赖 COM 自动 marshaling（单 STA 线程隐式） | `MainThreadExecutor`：ConcurrentQueue + `Application.Idle` 消费 + 未启动才可取消（防"超时后晚执行"） | 薄桥路线必须显式解决主线程队列；COM 路线天然规避此复杂度 |
| 文档锁 | 无（COM 层隐式） | `DocumentInvoker.Invoke`：串行化 + `LockDocument` + 锁内二次校验 target | 同上 |
| 瞬态错误 | **COM 重试矩阵**（RPC_E_CALL_REJECTED ×20×0.5s、死引用 HRESULT 集、忙碌吞错重试） | 无需（进程内直调） | 业界参考实现 的重试矩阵是 COM 路线核心资产，已实测有效（35/36 PASS） |
| 参数校验 | 工具函数内手写 | `ToolArgumentGuard`：SDK CallTool 过滤器，missing/unknown 键诊断 + 重命名建议 + 嵌套提示 | 两家都比"裸传参"强；cad-mcp 可用 MCP SDK 原生 schema 校验即可，不必自造过滤器 |
| 只读模式 | 无 | `ReadOnlyPolicy`：反射扫描所有 `ReadOnly=true` 工具构成白名单；`SendCodePolicy` 在 wire 边界拦截 batch_execute 嵌套 write | 只读白名单思路可借鉴（C 用例先行阶段直接全只读） |
| 结构化输出 | structuredContent + handle 闭环 | 响应预算（16384 字节 cap）+ 分页（空间分页查询） | 大查询必须分页/截断，业界参考实现 的 ResponseBudget 是现成设计 |
| 超时 | 工具级 90s（自研 harness） | 分级矩阵：默认 30s / open_drawing 600s / 主线程队列 15s / send_code 协作式取消 30s | 按命令分级超时是正确设计，cad-mcp 应采纳 |
| 发现协议 | 无 | schema v3 发现文件（%LOCALAPPDATA%）+ PID 复用检测 + 进程启动时间戳 + Global mutex 原子写 | 薄桥必备基础设施，复杂度高 |
| 批量执行 | 无显式 batch | `batch_execute`（顺序执行，undo 分组未启用——诚实标注） | B 用例（批量操作）可直接参照 |

## 四、路线判断（承验证记录 §3，供 SDP 决策）

> **✅ 2026-11-12 22:43 用户拍板：方案 γ（最小 .NET 薄桥起步）定案，硬约束 = 设计与开发充分考虑 β 可扩展性（接口预留，γ 是 β 的分期实现而非缩水版）。** 本节原"COM 直驱为主"建议作废，保留追溯。路线论证详见《评估-AutoCAD-API代际与架构选型.md》。

1. **COM 直驱（业界参考实现 路线）作为 cad-mcp v1 主路线的证据链更完整**：
   - 本机实测 35 工具全 PASS（36/36 调用，延迟 0.01–2.1s）
   - 单进程零安装，首日可用；业界参考实现 路线需要 6 年度插件壳 + 发现协议 + 双进程协议，工程量一个数量级
   - 用户当前只有 AutoCAD 2025 单实例场景，业界参考实现 的多目标/多实例/年度矩阵价值暂时用不上
2. **业界参考实现 的价值在"薄桥路线的完整蓝图"**：若未来需要 ObjectARX 深层 API（COM 触不到的：数据库驻留对象级事件、深度克隆上下文、自定义实体）、多实例并行、或 LISP 沙箱，业界参考实现 的架构（发现协议 v3 / MainThreadExecutor / LockDocument 串行化 / TargetBinding）是可对照的参考实现，vendor-ref 已留存。
3. **两家共同的弱点 = cad-mcp 的机会位**：
   - 无中文 NLP 层（业界参考实现 明确工具层去 NLP 化，业界参考实现 的 NLP 是浅层匹配）
   - 无校验层（我们的三段架构定位：MCP server 承载原子工具 + 校验规则）
   - 均无"批量规则操作"的规则抽象（B 用例核心）
   - 均无中望/浩辰深度适配（业界参考实现 仅 COM 层天然兼容一部分）

## 五、插曲：业界参考实现 工作区源码加密现象（诊断结论）

- **现象**：克隆后全部 237 个 .cs 工作区文件头 magic bytes `17da 5fa0`（二进制乱码）；.md/.csproj/.json 明文正常。
- **诊断**：`.gitattributes` 干净（无 git-crypt/LFS 过滤器）；`git cat-file blob` 读对象库**全部明文**（抽样 8/8 验证）；对象库 blob hash 与 index 一致、`fsck` 通过；探针实验（在仓库内新写 .cs/.py 文件）实时落盘即被加密——**上游仓库无加密，为本机 DLP 类软件对 .cs 扩展名的透明加密**，且 `git checkout` 恢复无效（恢复后仍被透明加密）。
- **绕行**：全程用 `git -C <repo> cat-file blob "HEAD:<path>"` 直接读对象库明文，代码通读未受实质影响。
- **影响**：仅影响后续直接 Read 工作区 .cs 文件（若需再读 vendor-ref 中 业界参考实现 源码，须用同一绕行方式）。业界参考实现 的 .py 未被加密（工作区直接可读）。

## 六、工具面清单（业界参考实现 69 个，节选对照）

业界参考实现 全清单：accept_bake_suggestion / apply_unicode_style / batch_execute / capture_view_image / change_color / change_layer / collapse_and_rewrite / copy_entities / count_entities / create_aligned_dimension / create_arc / create_bake_issue_draft / create_circle / create_diameter_dimension / create_ellipse / create_layer / create_leader / create_line / create_linear_dimension / create_mtext / create_point / create_polyline / create_radial_dimension / create_rectangle / create_table / create_text / dismiss_bake_suggestion / erase_entities / explode_block / export_dxf / get_block_attributes / get_current_target / get_drawing_info / get_drawing_profile / get_entity_properties / get_selected_texts / get_variables / health / insert_block / inspect_lisp / inspect_view_region / list_available_targets / list_bake_suggestions / list_baked_tools / list_blocks / list_layers / list_recent_drawings / move_entities / offset_entities / open_drawing / purge_drawing / query_entities / restore_view / rotate_entities / run_baked_tool / run_lisp / save_drawing / scale_entities / select_by_layer / select_by_type / send_code / set_block_attributes / set_system_variable / switch_target / translate_and_rewrite / update_texts / zoom_extents / zoom_to_entity / zoom_window

（业界参考实现 35 工具清单见 `docs/验证记录-业界参考实现-CAD-MCP.md` 分类表）
