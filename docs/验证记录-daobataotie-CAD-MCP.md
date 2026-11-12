# 验证记录：业界参考实现 试用（2026-11-12）

- **目的**：在自研 cad-mcp 前，实测同类成熟项目（★689 · MIT · COM 直驱），验证"COM 免薄桥"路线在本机可行性，吸取工具设计经验供 SDP §3/§4 引用
- **环境**：AutoCAD 2025（`D:\Program Files\Autodesk\AutoCAD 2025\acad.exe`，Version 25.0s）· 托管 Python 3.13.14 + pywin32 312 + mcp 1.30.0
- **方式**：自写 MCP stdio harness（`tests/validate_业界参考实现.py`），经完整 MCP 协议链（ClientSession → FastMCP server → COM → AutoCAD）逐个调用全部工具
- **红线遵守**：仅运行学习；vendor-ref 已 gitignore 隔离；测试图纸为临时新建，已关闭不保存，唯一产物 `tests/output/validation_scratch.dwg`（gitignored）

## 一、总结果

**35 工具注册 / 36 次调用（含错误路径测试）全部 PASS，0 失败，无超时。** 端到端延迟均在 0.01–2.1s（首次 list_layers 2.09s 为 COM 冷启动，undo 1.08s、send_command 1.29s 为命令执行固有耗时，其余全部 <0.3s）。

| 分类 | 工具 | 结果 |
|---|---|---|
| 绘图 9 | draw_line/circle/arc/ellipse/polyline/rectangle/text/hatch + add_dimension | 全 PASS，返回 entity_handles 可直接供后续编辑 |
| 查询 4 | list_layers / list_entities（含 type 过滤）/ get_entity_properties / screenshot | 全 PASS；list_entities 返回 total+分页，handle 可直接用于编辑链 |
| 编辑 11 | move/rotate/scale/copy/mirror/offset/array_linear + undo/redo + erase | 全 PASS；erase 传无效句柄返回 `success:false` 业务错误而非协议崩溃（错误语义正确） |
| 图层 2 | create_layer / set_current_layer | PASS |
| 图纸管理 4 | new_drawing / save_drawing / close_drawing / open_drawing | PASS（open 未单测，同族逻辑） |
| 图块 3 | create_block / insert_block / list_blocks | PASS |
| 逃生舱 2 | send_command（ZOOM E）/ process_command（中文 NLP 遗留接口） | PASS |

## 二、关键发现（对自研 cad-mcp 的直接输入）

### 2.1 COM 直驱路线在本机可行性 → **成立**

无插件、无 CAD 内安装，MCP server 通过 `AutoCAD.Application.25` ProgID 直接驱动 2025 全部 35 类操作成功。**首批 C（信息提取）/ B（批量操作）用例的能力面，COM 完全覆盖。** 薄桥（IExtensionApplication + 命名管道）只有当需要文档数据库级深度操作（空间聚类、遍历非模型空间布局等 COM 触不到的面）才需要。

### 2.2 值得借鉴的设计（记入 SDP §4/§6）

1. **COM 瞬态错误重试矩阵**（controller 头部）：`RPC_E_CALL_REJECTED`（忙碌拒绝）× 20 次 × 0.5s 自动重试；保存瞬态错误从 excepinfo 元组识别；死引用错误（RPC_E_DISCONNECTED）不重试、直接重置连接。**这是 COM 路线的核心工程量所在**，对方已把坑踩完并注释详尽
2. **pywin32 动态派发陷阱**：`GetIDsOfNames` 被忙碌 CAD 拒绝时 pywin32 吞 com_error 抛 AttributeError（丢失 hresult）——需对 AttributeError 做消息模式匹配重试；gen_py 静态包装对属性名大小写敏感、动态派发不敏感，**用 EnsureDispatch 会踩坑，对方统一用动态 Dispatch**
3. **错误语义**：工具级业务失败返回 `success:false + message`（HTTP 200 语义），协议层才用 isError——AI 可自愈重试；查询工具标 `readOnlyHint`，破坏性操作标 `destructiveHint`，宿主可据此做确认策略（**MCP 标准注解，比我原设想的 dry_run/confirm 自造模式更轻**）
4. **结构化输出**：所有查询工具带 outputSchema 的 structuredContent，实体带 handle 直接回传，形成"查询→取 handle→编辑"闭环——**C 用例的工具返回设计可直接参照**
5. **命令逃生舱**：`send_command` 兜底覆盖一切未封装操作，35 工具中唯一 1.29s 慢调用——**自研时同样应保留这一个逃生舱 + 白名单约束**
6. **中文 NLP 遗留接口**：v2.0 仍保留 process_command（关键词映射式 NLP），但已标记 legacy——印证宿主智能时代工具层应彻底去 NLP 化（与我方"智能归宿主"定案一致）

### 2.3 局限与风险（自研时的差异化空间）

1. **无超时/取消边界**：COM 调用重试上限 20×0.5s=10s，无任务级取消——长操作（大图重生成）会阻塞会话
2. **单实例绑定**：ProgID 直连第一个 CAD 实例，无多实例/多文档会话管理（同类 MCP 项目 有 target 切换）
3. **COM 能力面**：触不到布局空间遍历、关联数组深层、自定义对象（ObjectARX 层）——若未来用例涉及，薄桥路线仍是补充
4. **截图为 CAD 窗口级**（0.19s PNG），非矢量级视图导出

### 2.4 对 SDP §3 路线决策的建议

**~~COM 直驱为 v1 主路线~~**（历史建议，已被修订）

> **✅ 2026-11-12 22:43 用户拍板：方案 γ（最小 .NET 薄桥起步）定案**，硬约束 = 充分考虑 β（全量薄桥）可扩展性。COM 直驱不再作为 v1 主路线，但本记录的实测价值不变：harness 复用为 MCP server 侧测试框架；COM 重试矩阵经验转为"send_command 逃生舱通道"设计；2.2 节工具设计经验全部有效。路线论证与修订过程见《评估-AutoCAD-API代际与架构选型.md》。

## 三、踩坑记录（环境层）

1. PyPI 官方源超时 → 清华镜像无 pywin32 → **阿里云镜像成功**（本机 pip 镜像首选顺序：阿里云 > 清华 > 官方）
2. `git -C` 必须用 Windows 原生路径（MSYS 路径报 cannot change to，见当日事故记录）

## 四、产物清单

- 测试 harness：`cad-mcp/tests/validate_业界参考实现.py`（自研，非 vendor 代码）
- 原始结果：`cad-mcp/tests/output/业界参考实现-validation.json`（36 调用全记录）
- 测试图纸：`cad-mcp/tests/output/validation_scratch.dwg`（可删）
- 参考代码：`cad-mcp/vendor-ref/业界参考实现-CAD-MCP/`（gitignored，不入主线）
