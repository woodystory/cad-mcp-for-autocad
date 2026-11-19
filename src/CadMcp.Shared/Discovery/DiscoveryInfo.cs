namespace CadMcp.Shared.Discovery;

/// <summary>SDP §4.6-A — 发现文件 schema v3（per-pid + year alias 两份原子写）</summary>
public sealed class DiscoveryInfo
{
    [System.Text.Json.Serialization.JsonPropertyName("version")] public int Version { get; set; } = 3;
    [System.Text.Json.Serialization.JsonPropertyName("token")] public string Token { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("pid")] public int Pid { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("process_start_utc")] public DateTime ProcessStartUtc { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("transport")] public string Transport { get; set; } = "pipe";
    [System.Text.Json.Serialization.JsonPropertyName("endpoint")] public string Endpoint { get; set; } = "";
    [System.Text.Json.Serialization.JsonPropertyName("acad_version")] public string AcadVersion { get; set; } = "";
}

/// <summary>SDP §4.4-A⑥ — 发现文件两份原子写（tmp+Replace 防半写）</summary>
public interface IDiscoveryPublisher
{
    void Write(DiscoveryInfo info);              // 两份原子写
    void RemoveSelf(int pid, string token);      // 自属清理（pid+token 双比对）
    string? TryRead(string path);                // 读（server 侧甄别用）
}
