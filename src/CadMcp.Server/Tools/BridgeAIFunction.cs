using CadMcp.Server.Client;
using CadMcp.Server.Orchestration;
using Microsoft.Extensions.AI;
using CadMcp.Server.Config;
using CadMcp.Shared.Envelope;
using System.ComponentModel;
using System.Text.Json;

namespace CadMcp.Server.Tools;

/// <summary>
/// M5-#25 — BridgeAIFunction：54 工具的动态 AIFunction 载体（1 类 × 54 实例）。
/// JsonSchema 从 SchemaValidator 导出（单一事实源——参数面与薄桥零漂移）；
/// InvokeAsync 走 LoggedCall 六步全链（只读闸/代码闸/目录单推/TARGET 折返/并发闸——M2.2 成果全复用）。
/// </summary>
public sealed class BridgeAIFunction : AIFunction
{
    /// <summary>M5-#25 会话绑定状态：health 成功后记录（document_id+pid）——写命令 target 自动注入源</summary>
    internal static (string DocumentId, int Pid)? SessionBinding;

    /// <summary>#54③（2026-12-11）最后清除原因（诊断用——stale 对账/health 失败解绑/正常覆盖）</summary>
    internal static string? SessionBindingClearedReason;

    /// <summary>
    /// #54③ 绑定失效清除——两条触发链：①senderFactory 绑定对账（SessionBinding.Pid ≠ Resolve 命中 pid）
    /// ②health 派发失败（绑定实例死了 health 必失败——失败即解绑，给下次 health 重建新绑定的窗口）。
    /// 原缺陷：绑定永不过期，杀绑定实例后不自动重绑幸存实例，须全家重启。
    /// </summary>
    internal static void ClearSessionBinding(string reason)
    {
        SessionBinding = null;
        SessionBindingClearedReason = reason;
    }
    private readonly ToolDirectoryEntry _entry;
    private readonly DwgMcpConfig _cfg;
    private readonly Func<LoggedCall.ISendBoundAsync> _senderFactory;
    private readonly LoggedCall.TargetBindingOwner? _owner;
    private readonly string _jsonSchema;

    public BridgeAIFunction(
        ToolDirectoryEntry entry,
        DwgMcpConfig cfg,
        Func<LoggedCall.ISendBoundAsync> senderFactory,
        LoggedCall.TargetBindingOwner? owner = null)
    {
        _entry = entry;
        _cfg = cfg;
        _senderFactory = senderFactory;
        _owner = owner;
        // 参数 schema 从 SchemaValidator 导出（单一事实源）
        var schema = ParamSchemas.All.TryGetValue(entry.BridgeCommand, out var ps)
            ? ps
            : new ParamSchema { Required = new() };
        _jsonSchema = SchemaValidator.ExportJsonSchema(schema);
    }

    public override string Name => _entry.Name;
    public override string Description => _entry.Description;
    public override JsonElement JsonSchema
        => JsonSerializer.Deserialize<JsonElement>(_jsonSchema);
    public override IReadOnlyDictionary<string, object?> AdditionalProperties
        => new Dictionary<string, object?>
        {
            ["family"] = _entry.Family,
            ["readOnly"] = _entry.IsReadOnly,
            ["bridgeCommand"] = _entry.BridgeCommand,
        };

    protected override ValueTask<object?> InvokeCoreAsync(
        AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        // #54④ 临时缓解（2026-12-12 用户拍板停用）：read_dwg_offline 名实不符——声明 C 族"无需活动会话"，
        // 实现却在壳侧 CAD 主线程同步解析全图且被 Dispatcher 通用段包进事务链（TxFactory.Begin），
        // 单发 3MB 图即锁死宿主（12-11 十图实测实录：30s EXECUTION_TIMEOUT→桥断→CAD Responding=False）。
        // 守卫停用：工具仍在目录可见（56 计数/目录站口径不动），调用秒拒并给出 open_doc 在线替代路径。
        // 根治（真离线解析或移出事务+异步化）挂 v1.1 #54④。
        if (_entry.BridgeCommand == "read_dwg_offline")
        {
            return ValueTask.FromResult<object?>(new Dictionary<string, object>
            {
                ["ok"] = false,
                ["error"] = new Dictionary<string, object>
                {
                    ["code"] = "TOOL_DISABLED",
                    ["message"] = "read_dwg_offline 当前版本已停用——该命令会在 CAD 主线程同步解析全图，较大图纸会锁死 AutoCAD 界面",
                    ["recovery"] = "读图改用 acad_open_doc 打开图纸（在线路径，已实测 10/10 稳定），再用 acad_list_layers / acad_query_entities / acad_get_doc_info 读取图层与实体信息；只有 CAD 无法打开该文件时才需要离线解析（等 v1.1 真离线实现）",
                },
            });
        }

        // 参数字典化（AIFunctionArguments → Dictionary<string, object>——JsonElement 解包）
        var args = new Dictionary<string, object>();
        foreach (var kv in arguments)
            args[kv.Key] = kv.Value ?? new object();

        try
        {
            LoggedCall.ISendBoundAsync sender;
            try
            {
                sender = _senderFactory();
            }
            catch (Exception ex) when (ex.Message.Contains("TARGET_NOT_FOUND"))
            {
                // #50 提示语送达——薄桥安装/信任状态直达 LLM（此前 Summary 被过滤/注入 args 双断链）。
                // 四态判定收口在 BridgeBootstrap.BuildTargetNotFoundRecovery（纯函数，可单测）；
                // Skip 稳态 + trust 异常（用户实测场景：组件早装好、CAD 后开）→ 三步全序防 SECURELOAD 拦截。
                var lr = Bootstrap.BridgeBootstrap.LastResult;
                // #54① 折返复核：TARGET_NOT_FOUND 命中时当场重跑 trust 补写（Deferred 补写窗口缺陷——
                // stdio 按轮次回收可能永远等不到"下次启动"；CAD 已关则此处当场补齐，还开则幂等 Deferred）
                var tr = Bootstrap.BridgeTrust.EnsureRecovered();
                var recovery = Bootstrap.BridgeBootstrap.BuildTargetNotFoundRecovery(lr, tr);
                var err = new Dictionary<string, object>
                {
                    ["ok"] = false,
                    ["error"] = new Dictionary<string, object>
                    {
                        ["code"] = "TARGET_NOT_FOUND",
                        ["message"] = ex.Message,
                        ["recovery"] = recovery,
                    },
                };
                if (tr is not null && !tr.IsOk) err["bridge_trust"] = tr.Summary;
                return ValueTask.FromResult<object?>(err);
            }

            var r = LoggedCall.Run(_entry.Name, args, _cfg, sender, owner: _owner);

            // #50 兑现 SKILL.md「health 回执中的 bridge_trust/bridge_bootstrap」——注入回执而非请求参数
            //（原实现注入 args：薄桥 HealthRead 不回显、请求先失败时整体丢弃——双重无效）
            if (_entry.BridgeCommand == "health" && r.DispatchPayload is Dictionary<string, object> receipt)
            {
                var lr = Bootstrap.BridgeBootstrap.LastResult;
                if (lr is not null && lr.Action == "Degraded")
                    receipt["bridge_bootstrap"] = lr.Summary;
                var tr = Bootstrap.BridgeTrust.EnsureRecovered();   // #54① 折返复核（health 命中同样补写）
                if (tr is not null && !tr.IsOk)
                    receipt["bridge_trust"] = tr.Summary;
            }

            // health 成功捕获会话绑定（宽容提取——payload 可能是格式化 JSON 字符串或对象）
            if (_entry.BridgeCommand == "health" && r.DispatchPayload is not null)
            {
                try
                {
                    // DispatchPayload=Send() 返回 Dictionary——raw 键=薄桥帧原文（零转义字符串扫描）
                    if (r.DispatchPayload is Dictionary<string, object> dict &&
                        dict.TryGetValue("raw", out var rv) && rv is not null)
                    {
                        var rawStr = rv.ToString() ?? "";
                        var keyDoc = "document_id";
                        var keyPid = "pid";
                        var iDoc = rawStr.IndexOf(keyDoc, StringComparison.OrdinalIgnoreCase);
                        var iPid = rawStr.IndexOf(keyPid, StringComparison.OrdinalIgnoreCase);
                        string? documentId = null;
                        int pid = 0;
                        if (iDoc >= 0)
                        {
                            var colon = rawStr.IndexOf(':', iDoc + keyDoc.Length);
                            var q1 = rawStr.IndexOf('"', colon);
                            var q2 = rawStr.IndexOf('"', q1 + 1);
                            if (q1 >= 0 && q2 > q1) documentId = rawStr[(q1 + 1)..q2];
                            // #54② 同域缺件（2026-12-11，gcad E-02 复测修 12-04 移植）：帧原文是 JSON 文本——
                            // Windows 路径值是转义形态（反斜杠翻倍 `\\` + 中文 `\uXXXX`）。朴素扫描提取的是
                            // 转义串，直接入库会与真实 doc.Name 不等 → 守卫比对必失败（TARGET_CHANGED 误拒）。
                            // 补 JSON 字符串反转义（gcad 同款补丁）。
                            if (!string.IsNullOrEmpty(documentId))
                                try { documentId = JsonDocument.Parse("\"" + documentId + "\"").RootElement.GetString(); }
                                catch { documentId = documentId.Replace("\\\\", "\\"); }
                        }
                        if (iPid >= 0)
                        {
                            var colon = rawStr.IndexOf(':', iPid + keyPid.Length);
                            var digits = "";
                            for (var k = colon + 1; k < rawStr.Length && (char.IsDigit(rawStr[k]) || rawStr[k] == ' ' || rawStr[k] == '\\'); k++)
                                if (char.IsDigit(rawStr[k])) digits += rawStr[k];
                                else if (digits.Length > 0) break;
                            _ = int.TryParse(digits, out pid);
                        }
                        if (!string.IsNullOrEmpty(documentId) && pid > 0)
                            SessionBinding = (documentId, pid);
                    }
                }
                catch { /* 捕获失败不阻塞 health 返回 */ }
            }

            // #54② 移植（2026-12-11，gcad E-02 修 12-04）：open_doc/saveas_doc 成功后刷新会话绑定——
            // AI 主动切图=合法跟随新活动图。此前 SessionBinding 只在 health 刷新：open_doc 后绑定停留旧图，
            // 写命令带旧 document_id → 锁内复验拒 TARGET_CHANGED——但 AI 主动 open_doc 是合法操作，
            // 不应被自己上一条命令造成的"过期绑定"误伤。跟随刷新后：open_doc→写命令=直通新图；
            // 用户 GUI 手动切图（server 无感知）→ 绑定过期 → 守卫拒 → recovery 指引 health 重绑。语义闭环。
            else if ((_entry.BridgeCommand == "open_doc" || _entry.BridgeCommand == "saveas_doc")
                     && r.DispatchPayload is Dictionary<string, object> od
                     && SessionBinding is { } sb)
                try
                {
                    // open_doc 回执 data.document_id=新图全路径（壳 OpenDoc 返回）；raw 帧 JSON 双保险解析
                    string? newDoc = null;
                    if (od.TryGetValue("raw", out var orv) && orv?.ToString() is { } oraw)
                    {
                        var doc = JsonDocument.Parse(oraw).RootElement;
                        if (doc.TryGetProperty("result", out var res2) && res2.TryGetProperty("data", out var dat2)
                            && dat2.TryGetProperty("document_id", out var did2))
                            newDoc = did2.GetString();
                    }
                    if (string.IsNullOrEmpty(newDoc) && od.TryGetValue("data", out var odData)
                        && odData is Dictionary<string, object> odD
                        && odD.TryGetValue("document_id", out var didObj))
                        newDoc = didObj?.ToString();
                    if (!string.IsNullOrEmpty(newDoc))
                        SessionBinding = (newDoc, sb.Pid);
                }
                catch { /* 刷新失败不阻塞 open_doc 返回——下次 health 修正 */ }

            // 折返/闸错误 → 错误作为结果（MCP 模式：isError=false+错误 JSON——三段式文案直达 LLM）
            if (r.FoldedError is not null)
            {
                // #54③ 自查补缺：health 折返路径（TARGET_NOT_FOUND 被 LoggedCall 折返不进 catch）同样解绑——
                // 绑定实例死了 → discovery 被孤儿清理 → Resolve 空 → 折返。虽然新实例出现后 pid 对账仍兜底，
                // 折返即解绑让"health 失败 → 重试 health"两步内重建绑定，不等对账。
                if (_entry.BridgeCommand == "health")
                    ClearSessionBinding($"health folded: {r.FoldedError.Code}");
                return ValueTask.FromResult<object?>(new Dictionary<string, object>
                {
                    ["ok"] = false,
                    ["error"] = new Dictionary<string, object>
                    {
                        ["code"] = r.FoldedError.Code ?? "UNKNOWN",
                        ["message"] = r.FoldedError.Message,
                        ["recovery"] = r.FoldedError.Recovery ?? "",
                    },
                });
            }
            if (!r.PassedGates)
                return ValueTask.FromResult<object?>(new Dictionary<string, object>
                {
                    ["ok"] = false,
                    ["error"] = new Dictionary<string, object> { ["code"] = r.GateErrorCode ?? "GATE_REJECTED", ["message"] = "请求被策略闸拒绝", ["recovery"] = "检查只读模式/命令白名单配置" },
                });

            return ValueTask.FromResult<object?>(r.DispatchPayload);
        }
        catch (Exception ex)
        {
            // #54③ health 失败即解绑：绑定实例死了 health 派发必失败（CONNECT_TIMEOUT/TARGET_LOST 等）——
            // 清除 stale 绑定给下次 health 重建窗口（原缺陷：绑定 sticky 须全家重启）。
            // 只在 health 命令清——其他命令失败可能是参数/闸原因，与绑定存活性无关。
            if (_entry.BridgeCommand == "health")
                ClearSessionBinding($"health failed: {ex.GetType().Name}");
            // 派发层意外异常 → 错误作为结果（三段式）
            return ValueTask.FromResult<object?>(new Dictionary<string, object>
            {
                ["ok"] = false,
                ["error"] = new Dictionary<string, object> { ["code"] = "EXECUTION_ERROR", ["message"] = ex.Message, ["recovery"] = "检查 CAD 运行状态与参数后重试" },
            });
        }
    }
}
