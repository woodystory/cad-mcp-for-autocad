---
name: cad-mcp-for-autocad
description: CAD-MCP 操作技能 - 通过自然语言驱动桌面版 AutoCAD（查询/绘图/批量编辑/设备清单提取）
version: 1.1.0
---

# CAD-MCP for AutoCAD — Skill

通过 MCP 工具驱动桌面版 AutoCAD。所有操作经由本机薄桥插件直达 AutoCAD 进程——图纸数据不出本机。

## 前置状态

- **本机需安装 .NET 8 运行时**（`Microsoft.NETCore.App 8.x`）。AutoCAD 2025/2026 安装器自带 .NET 8.x；**AutoCAD 2027 需 .NET 10 运行时**（2027 安装器自带）。例外时检测：`dotnet --list-runtimes`
- **本机需安装 AutoCAD 2025/2026/2027**（本连接器为 AutoCAD 家族，三版本各自编译的桥随包分发、按版本自动加载）
- AutoCAD 必须已启动且打开了至少一张图纸
- 薄桥插件已由连接器自动安装（server 启动时自检+自动放置；失败时 health 回执会给出手动补救步骤）
- 本连接器为 AutoCAD 家族（CADMCP_FAMILY=acad25）——与未来其他 CAD 宿主连接器（如浩辰版）目录/管道隔离，可并存安装
- **版本口径：CAD 版本以 health 回执的 `acad_version` 字段为准（2025/2026/2027）；`family` 字段是产品线标识（acad25=AutoCAD 产品线），不是版本号**

## ⚠️ 批量调用限制（必读）

宿主工具调用层对参数体有大小限制（实测约 2 个操作/几百字节）。**超过 2 个操作的批量任务必须拆分**为多次 `batch_execute` 调用（每次 ≤2 ops），或分多轮单命令执行。服务端软上限为单批 500 ops（超出仅返回警告不拒绝）。截断自证：回执中的实际执行数与预期不符时，立即按限制拆分重发。

## 工具分类与调用规则

- **C 族（只读）**：21 条——随时可调，无副作用
- **B 族（写入）**：38 条——修改图纸或建立选择集；**首次写命令会被 TARGET_UNCONFIRMED 拦截**，先调一次 `health` 解锁即可
- **回执计数口径**：写命令回执 `_target.entity_count` = **操作前**指纹（防写错图的绑定戳）；操作后实况用 `acad_get_doc_info`——勿把写回执计数当"写之后"的数量

> 注：`select_by_filter`、`block_intersect` 在运行时归 B 族（会动选择集/需绑定），`intersect_with` 归 C 族——两者语义相近但门不同，按报错改用另一条即可（SKILL 表内按使用语义放 C 表）。

## 技能清单与调用（skill 机制）

- 图纸审核、清理瘦身、重命名类任务：先调 `skill_list` 查看可用技能清单，命中后调 `skill_read(name)` 取全文按配方执行
- 预置区随连接器分发；用户自定义技能放 `~/cad-mcp-skills/`（或 env `CADMCP_SKILL_DIR`），同 name 用户区胜出

## 场景选型指引（先选旗舰工具，再补细节）

| 场景 | 首选工具 | 说明 |
|------|---------|------|
| 设备/图元清点（灯具、插座、设备表） | `extract_device_list` | 一条命令出结构化清单（EPLAN 式设备标签），**勿逐实体 get_entity**——27 次调用 13 分钟实录的反面教材；配合 `highlight=true` 提取即选中 |
| 按条件批量查询（图层/类型/范围/文本） | `query_entities` | 一次返回 handles+属性；`entity_type` 传 DXF 名（INSERT）或 .NET 类名（BlockReference）均可命中 |
| 精确单点详情 | `get_entity` | 已知 handle 时的单实体深查（含块引用增强：block_name/attributes） |
| 多图层/多区域组合清点 | `batch_execute` 混排只读 op | 见下节——一次往返拿多组数据 |
| **读图任务（用户给 .dwg 文件路径）** | `open_doc` + `list_layers`/`query_entities` | **read_dwg_offline 当前版本已停用**（调用返回 TOOL_DISABLED——该命令会锁死 CAD 主线程）；一律 open_doc 在线路径，已实测 10/10 稳定 |

## C 族只读工具（21 条）

| 工具 | 说明 |
|------|------|
| add_group | Create a group with entity handles |
| block_intersect | Find intersections between two entities by handles |
| extract_device_list | Extract device list from layout (EPLAN-style device tags) |
| get_block_usage_stats | 全块定义引用计数表：direct+nested 双计数，双零才可安全删除——清理判定一次全表 |
| get_doc_info | Get active document metadata (name, path, entity count) |
| get_entity | Get single entity detail by handle |
| health | Health check — verify bridge connectivity, active document, and queue state |
| intersect_with | Block-scope intersection test: target point falls within a block's extents (M4-G3 semantics) |
| list_blocks | List block table definitions |
| list_layers | List all layers with color/frozen state |
| list_layouts | List layouts (paper space tabs) |
| list_text_styles | List text styles |
| measure_distance | Measure distance between two entity centers |
| point_in_poly | Point-in-polygon test against a polyline |
| query_entities | Query entities by filters (layer/type/bounds/text) — returns handles+attributes |
| read_dwg_offline | Read DWG file offline (no active session) — layer/entity summary |
| read_xdata | Read extended entity data (XData) by app name |
| read_xrecord | Read XRecord dictionary entries |
| search_text | Search text/mtext entities by content substring |
| select_by_filter | Select entities by filter criteria |
| write_xdata | Write extended entity data (XData) |

## B 族写入工具（38 条）

| 工具 | 说明 |
|------|------|
| batch_execute | Batch orchestration: run ops in shared transaction; hard-fail pauses with rollback/stop/skip options |
| create_arc | Create an Arc (center+radius+angles) |
| create_block | Create block definition (empty container) |
| create_circle | Create a Circle (center+radius) |
| create_dimension | Create aligned dimension (p1→p2) |
| create_dwg | Create new empty DWG file at path |
| create_dwg2 | Create new DWG from template |
| create_ellipse | Create an Ellipse (center+major axis+ratio) |
| create_3dface | Create a 3D face (3 or 4 corner points) |
| create_hatch | Create a Hatch (predefined pattern, single closed boundary) |
| create_line | Create a Line (p1→p2, optional layer) |
| create_line3d | Create a 3D line (two 3D points) |
| create_polyline | Create a Polyline (vertex list) |
| create_spline | Create a Spline (fit points, degree 3) |
| create_text | Create single-line text (DBText) |
| delete_block_definition | 按块名删除块定义（写门禁）——内含引用复核，有引用必拒并报计数；先 get_block_usage_stats 确认双零 |
| purge_drawing | 图纸白盒清理——删除未引用块定义+空图层；`dry_run` 默认 `true` 只出快照清单，确认后传 `false` 真执行 |
| delete_group | Delete a named group |
| highlight_entities | Highlight entities (implied selection) |
| insert_block | Insert block reference at position |
| erase_entity | Erase an entity by handle |
| new_doc | Create a new blank document in session (activated immediately) |
| create_layer | Create a new layer (error if exists) |
| delete_layer | Delete an empty layer (error if referenced) |
| save_doc | Save current document |
| saveas_doc | Save current document as a new path |
| open_doc | Open a document and make it active |
| set_block_attr | Set a block attribute value by tag |
| modify_text | Modify text content of DBText/MText entity |
| copy_entity | Copy an entity with base point and target point |
| move_entity | Move an entity by base point and target point |
| modify_entity | Modify entity properties (layer/color) |
| resume_batch | Resume paused batch: decision = rollback \| stop \| skip |
| set_entity_visibility | Set entity visibility on/off |
| set_layer_props | Modify layer properties (color; visible=false freezes layer, true thaws — frozen 直传兼容) |
| zoom_extents | Zoom to drawing extents |
| zoom_to_entity | Zoom to single entity |
| zoom_window | Zoom to window (two corners) |

## 批量编排（batch_execute + resume_batch）

`batch_execute` 接收 ops 数组在共享事务中执行；任何一项硬失败会暂停并返回三选一决策：

| 决策 | 语义 |
|------|------|
| rollback | 全撤零痕迹（Abort 事务） |
| stop | 保留已完成项，放弃剩余 |
| skip | 跳过失败项，剩余项继续执行 |

回执含 `paused_doc_id`（批所在图指纹）——**切图后 resume 会被 DOCUMENT_CHANGED 拒绝**（防误画到别的图），切回原图重发即可。

**配方纪律（PU12 实测收口）**：`purge_drawing` 这类真删型写命令**不进 batch ops**——batch 直调不过写门禁，`dry_run=false` 无独立确认即真删；清理必须单发三步：`dry_run=true` 快照 → 人确认 → `dry_run=false` 执行。

### 批内只读 op（批量读取一次往返）

ops 数组中除写命令外，也可混入只读命令（`query_entities`/`get_entity`/`list_layers` 等 C 族工具）做**批量读取**——每项照常 `{cmd, params}`，只读项：

- 走同一命令分发表执行，回执 `results` 数组中每项带真实查询数据（`status:"ok"` + `result` 字段）
- **不产生实体变更、不参与回滚**（无 handle 产出，回退快照为空）
- 典型用法：一次往返同时拿「图层清单 + 两个区域的设备列表 + 若干实体详情」，省多次工具调用往返

```json
{"ops": [
  {"cmd": "list_layers", "params": {}},
  {"cmd": "query_entities", "params": {"layer": "E-POWER", "entity_type": "INSERT"}},
  {"cmd": "get_entity", "params": {"handle": "2A1"}}
]}
```

仅有的六条禁令：`batch_execute`（嵌套）/`resume_batch`/`run_baked_tool`/`read_dwg_offline`/`run_lisp`/`send_code`——命中整批拒绝（FORBIDDEN_IN_BATCH）。

## 错误码速查

| 错误码 | 含义与处置 |
|--------|-----------|
| TARGET_UNCONFIRMED | 首次写命令防呆——调一次 health 后重发 |
| TARGET_NOT_FOUND | AutoCAD 未运行或薄桥未加载——按回执指引处理 |
| DOCUMENT_CHANGED | 活动图已切换——切回批所在图重发 |
| BATCH_ALREADY_RESOLVED | 批已处理过——无需重发 |
| EXECUTION_ERROR | 执行失败——UNDO 零痕迹回滚，检查参数重试 |
| POLICY_READONLY | 只读模式——需切换配置 |
| READ_TIMEOUT | 宿主 120s 内未收到响应——server 侧命令可能仍在执行；**勿盲目重发**，先调 health 查状态再决策（写命令重复提交=重复操作风险）。超时边界：批量恢复 500 op 约 130s（超 120s 宿主上限——属已知 v1.1 待优化项 #42） |
| TARGET_LOST | 目标 CAD 已退出——health 确认实例状态后重绑重试 |
| TARGET_CHANGED | 活动图/PID 已切换——get_doc_info 确认当前图，重绑重试 |
| AMBIGUOUS_TARGET | 多 AutoCAD 实例并存——按回执候选列表指定 pid |
| SERVER_BUSY | 8 并发已满——稍后重试安全 |
| UNKNOWN_COMMAND | 命令名不存在——检查拼写（工具清单见上表） |
| INVALID_PARAMS | 参数非法——按工具表 schema 修正后重试 |
| CONNECT_TIMEOUT | 管道连接超时（5s）——未投递无副作用，安全重试 |
| WRITE_TIMEOUT | 写超时——投递状态未知，先 health 查文档状态再决策（勿盲目重发） |
| DOCUMENT_UNCONFIRMED | 活动图未确认——先 get_doc_info 确认当前图再写 |
| POLICY_LISP_DENIED | run_lisp 被安全策略拒绝（红线）——不可绕过 |
| POLICY_SENDCODE_DISABLED | SendCode 被禁用——同红线，不可绕过 |

## 首次连接：AutoCAD 安全加载（SECURELOAD）

AutoCAD 出厂 `SECURELOAD=1`，**未签名的插件 DLL 若不在受信任位置，会在加载阶段被静默拒绝**——表现为：bundle 目录已就位、AutoCAD 正常运行，但 health 恒返回 `TARGET_NOT_FOUND`，且 `%LOCALAPPDATA%\cad-mcp-<family>\discovery` 下没有任何文件。

本连接器在 server 启动时自动把 `%APPDATA%\Autodesk\ApplicationPlugins` 追加到各 profile 的 `TRUSTEDPATHS`（仅写 HKCU，不覆盖既有值，只追加一条）。两类未生效情形及处置：

| health 回执中的 `bridge_trust` | 含义 | 处置 |
|---|---|---|
| Deferred | 写入时 AutoCAD 正在运行（CAD 退出会回写注册表覆盖） | 关闭 AutoCAD → 重新触发本连接器 → 再启动 AutoCAD |
| NoProfile / Failed | 未找到用户配置，或写入被企业策略拒绝 | 手动添加：AutoCAD `OP`（选项）→ 文件 → 受信任的位置 → 添加 `%APPDATA%\Autodesk\ApplicationPlugins` → 重启 AutoCAD |

若 AutoCAD 弹出「安全性 - 未签名的可执行文件」对话框，选**始终加载**可放行本次会话；持久方案是上面的受信任位置（按文件夹信任，后续 DLL 更新不再提示）。

## 安全边界

- 本工具设计为**本机单用户场景**：discovery/token 为本机进程间协作机制，非防恶意软件手段；不可信环境请勿使用
- 图纸数据全程不出本机（无远程服务调用）
- 写操作均有 UNDO 零痕迹回滚保护；批量失败自动暂停等待决策，不会静默半途执行
- 本工具与 Autodesk 无隶属关系；AutoCAD 是 Autodesk, Inc. 的商标
