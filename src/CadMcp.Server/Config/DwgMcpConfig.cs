namespace CadMcp.Server.Config;

/// <summary>SDP §4.5-D.4 — 运行配置 9 字段三层（CLI>env>文件）</summary>
public sealed class DwgMcpConfig
{
    public string Transport { get; set; } = "stdio";
    public int HttpPort { get; set; } = 8000;
    public string TokenStrategy { get; set; } = "auto";
    public bool ReadOnly { get; set; }
    public bool EnableSendCode { get; set; }
    public int MaxConcurrency { get; set; } = 8;
    public int ReadTimeoutSeconds { get; set; } = 5;
    public int WriteTimeoutSeconds { get; set; } = 30;
    public string[] SupportedVersions { get; set; } = ["2025", "2026"];  // supported_versions 元数据（§4.5-A）

    /// <summary>三层优先级装载（CLI>env>文件）</summary>
    public static DwgMcpConfig Load() => throw new NotImplementedException("M2.0 — SDP §7.1.4②");
}
