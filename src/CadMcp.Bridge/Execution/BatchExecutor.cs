using CadMcp.Bridge.Dispatch;
using CadMcp.Shared.Envelope;

namespace CadMcp.Bridge.Execution;

/// <summary>SDP §7.1.3⑪⑫⑬ — BatchExecutor（M3.1-D1）：批量编排三段（六禁 preflight→逐项执行→回执汇总）</summary>
public sealed class BatchExecutor
{
    /// <summary>⑪ 六类禁令（SDP §4.7）——命中任一整批拒绝且未启动</summary>
    public static readonly string[] ForbiddenCommands =
    {
        "batch_execute",          // 嵌套批量
        "resume_batch",           // 会话命令
        "run_baked_tool",         // 工具封装直调
        "read_dwg_offline",       // 分页直调（v1.0 会话级）
        "run_lisp",               // LISP 直调
        "send_code",              // send_code 直调
    };

    /// <summary>单批软提示建议值（§9.3-#5：≤500 起步 M3 实测定）</summary>
    public const int SoftLimitOps = 500;

    /// <summary>暂停态（跨请求存薄桥内存——§6.2）</summary>
    public sealed class PausedBatch
    {
        public string BatchId { get; init; } = Guid.NewGuid().ToString("N")[..12];
        public required List<Dictionary<string, object>> RemainingOps { get; init; }
        public required Dictionary<string, object> FailedItem { get; init; }
        public required int CompletedCount { get; init; }
        public DateTime PausedUtc { get; init; } = DateTime.UtcNow;
    }

    private static PausedBatch? _paused;
    public static PausedBatch? CurrentPaused => _paused;

    private readonly Func<string, Dictionary<string, object>, McpResponse> _dispatchSingle;   // 逐项走完整派发链

    public BatchExecutor(Func<string, Dictionary<string, object>, McpResponse> dispatchSingle)
        => _dispatchSingle = dispatchSingle;

    /// <summary>⑪ 六禁 preflight——返回 null=通过；非 null=整批拒绝错误</summary>
    public McpError? Preflight(List<Dictionary<string, object>> ops)
    {
        if (ops.Count == 0)
            return new McpError { Code = "INVALID_PARAMS", Message = "ops 为空", Recovery = "提供至少一个操作项" };
        foreach (var op in ops)
        {
            var cmd = op.TryGetValue("cmd", out var c) ? c?.ToString() : null;
            if (cmd is null)
                return new McpError { Code = "INVALID_PARAMS", Message = "ops 项缺 cmd 字段", Recovery = "每项须含 cmd+params" };
            if (ForbiddenCommands.Contains(cmd))
                return new McpError
                {
                    Code = "FORBIDDEN_IN_BATCH",
                    Message = $"禁令命中：{cmd} 不允许在批量中嵌套（六禁 preflight）",
                    Recovery = "将该命令移出批量单独调用；批量仅含数据操作类命令",
                };
        }
        return null;
    }

    /// <summary>⑫⑬ 逐项执行+回执汇总——硬失败暂停（§6.2：释放锁+断开由收单层自然发生——状态留薄桥内存）</summary>
    public McpResponse Execute(List<Dictionary<string, object>> ops)
    {
        // ⑪ preflight
        var preErr = Preflight(ops);
        if (preErr is not null)
            return new McpResponse { Id = "", Ok = false, Error = preErr };

        var results = new List<Dictionary<string, object>>();
        var warnings = new List<string>();
        if (ops.Count > SoftLimitOps)
            warnings.Add($"本批 {ops.Count} op 超建议值 {SoftLimitOps}，回滚耗时可能增加，建议后续分批");

        for (var i = 0; i < ops.Count; i++)
        {
            var op = ops[i];
            var cmd = op["cmd"].ToString()!;
            var p = op.TryGetValue("params", out var pv) && pv is Dictionary<string, object> pd ? pd : new Dictionary<string, object>();
            try
            {
                var r = _dispatchSingle(cmd, p);
                if (r.Ok)
                {
                    results.Add(new Dictionary<string, object> { ["index"] = i, ["cmd"] = cmd, ["status"] = "ok", ["result"] = r.Result ?? new Dictionary<string, object>() });
                }
                else
                {
                    results.Add(new Dictionary<string, object> { ["index"] = i, ["cmd"] = cmd, ["status"] = "failed", ["error"] = r.Error?.Message ?? "" });
                }
            }
            catch (Exception ex)
            {
                // 硬失败→暂停（γ 三选项等 LLM 决策——§6.2）
                _paused = new PausedBatch
                {
                    RemainingOps = ops.Skip(i + 1).ToList(),
                    FailedItem = new Dictionary<string, object> { ["index"] = i, ["cmd"] = cmd, ["params"] = p, ["error"] = ex.Message },
                    CompletedCount = i,
                };
                var pauseResult = new Dictionary<string, object>
                {
                    ["batch_id"] = _paused.BatchId,
                    ["status"] = "paused",
                    ["completed"] = i,
                    ["failed"] = _paused.FailedItem,
                    ["remaining"] = ops.Count - i - 1,
                    ["options"] = new Dictionary<string, object>
                    {
                        ["rollback"] = "回退已完成项（事务标记逐步撤）",
                        ["stop"] = "停止（保留已完成项）",
                        ["skip"] = "跳过失败项继续剩余",
                    },
                    ["cost_note"] = "暂停期间文档锁已释放、连接已断开——用户可手动改图，恢复前请 health 复核",
                };
                return new McpResponse
                {
                    Id = "",
                    Ok = true,
                    Result = warnings.Count > 0
                        ? new Dictionary<string, object> { ["batch"] = pauseResult, ["warnings"] = warnings }
                        : new Dictionary<string, object> { ["batch"] = pauseResult },
                };
            }
        }

        // ⑬ 回执汇总
        var okCount = results.Count(r => r["status"].ToString() == "ok");
        var payload = new Dictionary<string, object>
        {
            ["status"] = "completed",
            ["total"] = ops.Count,
            ["ok"] = okCount,
            ["failed"] = ops.Count - okCount,
            ["results"] = results,
        };
        if (warnings.Count > 0) payload["warnings"] = warnings;
        return new McpResponse { Id = "", Ok = true, Result = payload };
    }

    /// <summary>#42 resume_batch——恢复暂停批（§6.2：回退/停止/跳过三选项）</summary>
    public McpResponse Resume(string batchId, string decision)
    {
        if (_paused is null || _paused.BatchId != batchId)
            return new McpResponse { Id = "", Ok = false, Error = new McpError { Code = "INVALID_PARAMS", Message = $"无暂停批或 batch_id 不匹配（当前={_paused?.BatchId ?? "无"}）", Recovery = "先 batch_execute 触发暂停态" } };

        var paused = _paused;
        _paused = null;   // 取消暂停态（无论哪个决策）

        switch (decision)
        {
            case "rollback":
                // γ 回退：已完成项由调用方 UNDO（AutoCAD 时间逆序撤 AI 批——§6.2 决议：不做来源挑选）
                return new McpResponse
                {
                    Id = "",
                    Ok = true,
                    Result = new Dictionary<string, object>
                    {
                        ["batch_id"] = paused.BatchId,
                        ["decision"] = "rollback",
                        ["note"] = $"已完成 {paused.CompletedCount} 项——回退走 AutoCAD UNDO（时间逆序一次撤本批，§6.2 决议）；剩余 {paused.RemainingOps.Count} 项已丢弃",
                        ["undo_hint"] = "Ctrl+Z 或 UNDO 命令按 UNDO 栈撤本批",
                    },
                };
            case "stop":
                return new McpResponse
                {
                    Id = "",
                    Ok = true,
                    Result = new Dictionary<string, object>
                    {
                        ["batch_id"] = paused.BatchId,
                        ["decision"] = "stop",
                        ["note"] = $"停止——保留已完成 {paused.CompletedCount} 项；剩余 {paused.RemainingOps.Count} 项已丢弃",
                    },
                };
            case "skip":
                // 跳过失败项继续剩余——重新逐项执行
                var r = Execute(paused.RemainingOps);
                return r;
            default:
                return new McpResponse { Id = "", Ok = false, Error = new McpError { Code = "INVALID_PARAMS", Message = $"未知决策 {decision}", Recovery = "rollback / stop / skip 三选一" } };
        }
    }
}
