using CadMcp.Shared.Discovery;

namespace CadMcp.Server.Discovery;

/// <summary>SDP §7.1.4⑨⑩⑪ — 目标甄别（M2.1-D1）：枚举+双因子存活+孤儿清理</summary>
public sealed class TargetResolver
{
    private readonly string _discoveryDir;

        /// <summary>M5-W1（家族隔离）：CADMCP_FAMILY 环境变量（浩辰=gstarsoft）→ 独立 discovery 目录；未设=默认（acad25 兼容）</summary>
    private static string ResolveDefaultDiscoveryDir()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var family = Environment.GetEnvironmentVariable("CADMCP_FAMILY");
        var rootDir = string.IsNullOrEmpty(family)
            ? Path.Combine(appData, "cad-mcp-autocad")
            : Path.Combine(appData, $"cad-mcp-{family}");
        return Path.Combine(rootDir, "discovery");
    }

public TargetResolver(string? discoveryDir = null)
    {
        // M5-#25 修：空串（cfg 默认"空=默认"注释语义）与 null 同归默认路径——DwgMcpConfig.DiscoveryDir="" 语义承诺兑现
        _discoveryDir = string.IsNullOrWhiteSpace(discoveryDir)
            ? ResolveDefaultDiscoveryDir()
            : discoveryDir;
    }

    /// <summary>⑨ ListAvailable：枚举+TryReadJson 逐字段（坏文件跳过）+⑩双因子+⑪孤儿顺带删</summary>
    public List<DiscoveryInfo> ListAvailable()
    {
        var result = new List<DiscoveryInfo>();
        if (!Directory.Exists(_discoveryDir)) return result;

        foreach (var file in Directory.GetFiles(_discoveryDir, "cad-mcp-autocad-*.json"))
        {
            // ⑪ 孤儿清理前置：坏 JSON 判定。#50 守卫（2026-12-09 回灌 gstarsoft 12-08 修复）：读失败 ≠ 坏文件——
            // 并发窗口（Write 的 tmp→Replace 与 ReadAllText 相撞）会让健康文件瞬时读抛 IOException，误删活实例
            // （gcad 341 套件实测：Orphan live 被并发 ListAvailable 摘走，"活实例应保留"偶发挂）。语义改为：
            // 读/解析失败=跳过不删（保守——真坏文件下轮枚举仍走此路径）。空壳（解析成功但 Token 空）=确定性损坏，维持删除。
            DiscoveryInfo? info;
            bool readFailed = false;
            try
            {
                info = System.Text.Json.JsonSerializer.Deserialize<DiscoveryInfo>(
                    File.ReadAllText(file),
                    new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch
            {
                readFailed = true;
                info = null;
                continue;   // 读失败跳过——不删（并发窗口防误杀活实例，#50）
            }
            if (info is null || string.IsNullOrEmpty(info.Token))
            {
                if (!readFailed) TryDelete(file);   // 空壳=孤儿（确定性损坏才删）
                continue;
            }

            // ⑩ 双因子存活：PID 活 + 启动时间匹配（防 PID 回收复用）
            if (!IsAlive(info))
            {
                TryDelete(file);   // 死实例残留=孤儿（⑪"枚举时顺带"）
                continue;
            }

            result.Add(info);
        }
        // M1.2 设计：per-pid + year alias 两份原子写——同 endpoint=同一实例的别名，去重（否则自见 AMBIGUOUS）
        return result.GroupBy(r => r.Endpoint).Select(g => g.First()).ToList();
    }

    /// <summary>⑨ Resolve：year/pid:/id: 寻址 → 唯一匹配 / 多匹配不猜（AMBIGUOUS_TARGET）</summary>
    public ResolveResult Resolve(string target)
    {
        var candidates = ListAvailable();

        // pid:N 精确
        if (target.StartsWith("pid:", StringComparison.OrdinalIgnoreCase))
        {
            var pidStr = target[4..];
            candidates = candidates.Where(c => c.Pid.ToString() == pidStr).ToList();
        }
        else if (target == "latest" || target == "any")
        {
            // latest/any：唯一实例语义——多个不猜
        }
        else
        {
            // year 寻址：acad_version 字段（acad25/AutoCAD 2025）模糊含年份
            candidates = candidates.Where(c => c.AcadVersion.Contains(target)).ToList();
        }

        if (candidates.Count == 0)
            return new ResolveResult { Ok = false, Error = "TARGET_NOT_FOUND", Candidates = [], Recovery = ResolveResult.BuildRecovery("TARGET_NOT_FOUND", 0) };
        if (candidates.Count > 1)
            return new ResolveResult
            {
                Ok = false,
                Error = "AMBIGUOUS_TARGET",
                Candidates = candidates,
                Recovery = ResolveResult.BuildRecovery("AMBIGUOUS_TARGET", candidates.Count),
            };   // ⑨ 多匹配不猜
        return new ResolveResult { Ok = true, Match = candidates[0], Candidates = candidates };
    }

    /// <summary>⑩ 双因子：进程活 + 启动时间匹配（防 PID 回收——启动时间不符=复用 PID 的别进程）</summary>
    public static bool IsAlive(DiscoveryInfo info)
    {
        try
        {
            var proc = System.Diagnostics.Process.GetProcessById(info.Pid);
            if (proc.HasExited) return false;
            // 双因子第二支：启动时间比对（发现文件 ProcessStartUtc vs 进程实际启动时间）
            if (info.ProcessStartUtc != default)
            {
                var localStart = proc.StartTime.ToUniversalTime();
                if (Math.Abs((localStart - info.ProcessStartUtc).TotalSeconds) > 120)
                    return false;   // PID 被回收复用（启动时间差 >2min）
            }
            return true;
        }
        catch (ArgumentException)
        {
            return false;   // PID 不存在
        }
        catch (Exception)
        {
            return false;   // 权限/已退出竞态——保守剔除
        }
    }

    private static void TryDelete(string file)
    {
        try { File.Delete(file); } catch { /* ⑪ 删除失败不阻塞枚举 */ }
    }
}

/// <summary>⑨ Resolve 输出（多匹配不猜——候选列表给 LLM 自选）</summary>
public sealed class ResolveResult
{
    public bool Ok { get; init; }
    public DiscoveryInfo? Match { get; init; }
    public string? Error { get; init; }               // TARGET_NOT_FOUND / AMBIGUOUS_TARGET
    public required List<DiscoveryInfo> Candidates { get; init; }
    public string? Recovery { get; init; }            // ⑮ 错误即文档（16:45 自查补缺——错误自带指引）

    /// <summary>⑮ Recovery 文案生成（按错误类型——AMBIGUOUS/NOT_FOUND 两种）</summary>
    public static string BuildRecovery(string? error, int candidateCount) => error switch
    {
        "AMBIGUOUS_TARGET" => $"检测到 {candidateCount} 个运行中的 AutoCAD 实例——请指定目标: pid:<N>（候选 PID 见列表）或 year:<YYYY>；或关闭多余实例后重试",
        "TARGET_NOT_FOUND" => "未发现运行中的 AutoCAD——请启动对应版本的 AutoCAD（支持 2025/2026/2027）；若无画布请 Ctrl+N 新建；若 AutoCAD 已在运行请重启以加载连接器组件",
        _ => "",
    };
}
