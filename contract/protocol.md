# cad-mcp 协议文本（protocol.md）

> SDP §4.6-A 派生 · M1.1-1 落地 · schema v3 兼容 · 2026-11-19

## 1. 传输与帧

- 传输：NamedPipe（默认，`cad-mcp-<token>` 具名管道）/ Tcp 127.0.0.1 备选
- 帧：NDJSON——一行一个 JSON 信封，UTF-8 无 BOM，`\n` 结尾
- 限流：请求 16MB / 响应 32MB / 连接 8 并发 / 输入超时 30s / 写超时 30s

## 2. 就绪语义

薄桥就绪时刻 = 后台收单线程启动（六步启动序第⑤步末）。发现文件落盘即"营业"：
- `cad-mcp-<pid>.json`（per-pid 实例文件）
- `cad-mcp-<year>.json`（year alias 最新指针）

server 通过发现文件甄别目标（Resolve 四步→双因子存活→Commit 绑定）。

## 3. 信封

- 请求：`{id, cmd, params, auth_token, target?}`
- 响应：`{id, ok, result | error, _target}`
- `result` 与 `error` 互斥；`_target` 自证回执（实际目标图指纹）恒带

## 4. 失败处置矩阵

| 错误码 | 语义 | LLM 处置 |
|--------|------|---------|
| unauthorized | token 不符 | 读发现文件取正确 token 重试 |
| unknown command | 命令未注册 | tools/list 核对 |
| INVALID_PARAMS | 参数非法 | 按 error.recovery 修正参数重试 |
| TARGET_LOST | 目标进程死/PID 复用 | 重新甄别（list→switch） |
| TARGET_CHANGED | generation 变/活动图变 | 重新绑定后重发 |
| AMBIGUOUS_TARGET | 多实例候选 | 按 id: 寻址精确指定 |
| TARGET_UNCONFIRMED | 未确认目标 | 先 health 确认 |
| DOCUMENT_CHANGED | 换绑对账失败 | 按恢复指引 switch 后重发 |
| DOCUMENT_UNCONFIRMED | 写前活动图未验证 | 先验证再写 |
| PAIRING_REQUIRED | 协议戳不匹配 | 网关与插件成对升级 |
| TARGET_VERIFICATION_FAILED | 探测回执核验失败 | 重连或重甄别 |
| CONNECT_TIMEOUT | 连接失败 | CAD 未启动？先启动 CAD |
| READ_TIMEOUT | 已启动不可取消 | 查状态再重试写 |
| WRITE_TIMEOUT | 投递未知 | 查主机状态再重试 |
| POLICY_READONLY | 只读模式拒写 | 提示用户放开只读 |
| POLICY_LISP_DENIED | run_lisp 硬拒 | 不重试（安全红线） |
| POLICY_SENDCODE_DISABLED | send_code 未使能 | 不重试（安全红线） |
| PREFLIGHT_FAILED | 六禁拦截（附逐项原因） | 拆批/修正后重试 |
| BATCH_PARTIAL | 用户授权后部分完成 | 按逐项 result 处理失败项 |
| SERVER_BUSY | 并发已满 | 稍后重试（重试安全） |

## 5. 批量暂停态（2026-11-19 二次定案）

硬失败 → 事务暂停（释放文档锁+断开，状态存薄桥内存）→ paused 回执
（batch_id/失败项/三选项/代价告知）→ 用户决策 → resume_batch
`{batch_id, decision: rollback|stop|skip}` → 重锁→恢复→执行。
