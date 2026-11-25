using System.Text.Json;
using CadMcp.Shared.Discovery;

namespace CadMcp.Bridge.Discovery;

/// <summary>SDP §4.4-A⑥ / M1.2-1 — TransportDiscovery 实现：两份原子写+mutex+自属清理</summary>
public sealed class TransportDiscovery : IDiscoveryPublisher
{
    private static readonly object Mutex = new();
    private DiscoveryInfo? _last;

    /// <summary>发现文件目录：%LOCALAPPDATA%/cad-mcp-autocad[-{family}]/discovery
    /// M5-W1（家族隔离）：CADMCP_FAMILY 环境变量（浩辰壳设 gstarsoft）→ 独立目录；未设=默认（acad25 兼容）</summary>
    public static string DiscoveryDir
    {
        get
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var family = Environment.GetEnvironmentVariable("CADMCP_FAMILY");
            var rootDir = string.IsNullOrEmpty(family)
                ? Path.Combine(appData, "cad-mcp-autocad")
                : Path.Combine(appData, $"cad-mcp-{family}");
            return Path.Combine(rootDir, "discovery");   // SDP §7.1.4 产物表 #3（家族参数化——W1）
        }
    }

    private static string PerPidPath(int pid) => Path.Combine(DiscoveryDir, $"cad-mcp-autocad-{pid}.json");
    private static string YearAliasPath() => Path.Combine(DiscoveryDir, $"cad-mcp-autocad-{DateTime.Now:yyyy}.json");

    /// <summary>薄桥④ 两份原子写：tmp+Replace（防半写）——mutex 串行化（⑤ 多实例协调）</summary>
    public void Write(DiscoveryInfo info)
    {
        lock (Mutex)
        {
            Directory.CreateDirectory(DiscoveryDir);
            _last = info;
            var json = JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true });
            AtomicWrite(PerPidPath(info.Pid), json);
            AtomicWrite(YearAliasPath(), json);
        }
    }

    /// <summary>原子写：先写 tmp 再 File.Replace——半写时 tmp 被清、目标文件完好</summary>
    private static void AtomicWrite(string path, string json)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, json);
        // 跨进程并发写（实测发现：CAD 薄桥与测试/多进程同时写年度别名文件）——重试 3 次×150ms
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                File.Move(tmp, path, overwrite: true);
                break;
            }
            catch (IOException) when (attempt < 2)
            {
                Thread.Sleep(150);               // 另一进程持有目标句柄——等待重试
            }
            catch (UnauthorizedAccessException) when (attempt < 2)
            {
                Thread.Sleep(150);               // 同上（共享冲突的另一种表现）
            }
        }
    }

    /// <summary>M1.7 实测补——清理测试残留（token 以 tok- 开头的 per-pid 文件；生产 discovery 文件名前缀（cad-mcp-autocad-）不受影响）</summary>
    public static int RemoveTestArtifacts()
    {
        var removed = 0;
        var dir = DiscoveryDir;
        if (!Directory.Exists(dir)) return 0;
        foreach (var f in Directory.GetFiles(dir, "cad-mcp-autocad-*.json"))
        {
            try
            {
                var info = System.Text.Json.JsonSerializer.Deserialize<Shared.Discovery.DiscoveryInfo>(File.ReadAllText(f));
                if (info?.Token?.StartsWith("tok-") == true || info?.Token is null || info.Token == "")
                {
                    File.Delete(f);
                    removed++;
                }
            }
            catch { File.Delete(f); removed++; }   // 解析失败=坏文件，删
        }
        return removed;
    }

    /// <summary>M1.6 测试辅助：per-pid 文件是否存在</summary>
    public bool ExistsPerPid(int pid) => File.Exists(PerPidPath(pid));

    /// <summary>薄桥㉔ 读回核验（pid+token 双比对用）</summary>
    public string? TryRead(string path)
        => File.Exists(path) ? File.ReadAllText(path) : null;

    /// <summary>薄桥㉔ 自属清理：只删 pid+token 双匹配的文件（不碰兄弟实例）</summary>
    public void RemoveSelf(int pid, string token)
    {
        foreach (var path in new[] { PerPidPath(pid), YearAliasPath() })
        {
            if (!File.Exists(path)) continue;
            try
            {
                var text = TryRead(path);
                if (text is null) continue;
                var info = JsonSerializer.Deserialize<DiscoveryInfo>(text);
                if (info is { Pid: var p, Token: var t } && p == pid && t == token)
                    File.Delete(path);
            }
            catch { /* 读取失败不删——宁留孤儿不误删兄弟 */ }
        }
    }

}
