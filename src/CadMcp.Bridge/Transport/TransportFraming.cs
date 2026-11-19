namespace CadMcp.Bridge.Transport;

/// <summary>SDP §4.4-B — 帧限流五常量 + NDJSON 逐行帧读写（BoundedLineReader）</summary>
public static class FramingLimits
{
    public const long RequestBytes = 16 * 1024 * 1024;   // 16MB
    public const long ResponseBytes = 32 * 1024 * 1024;  // 32MB
    public const int MaxConnections = 8;
    public const int InputTimeoutSeconds = 30;
    public const int WriteTimeoutSeconds = 30;
}

/// <summary>帧读写器（薄桥③）</summary>
public sealed class Framing
{
    public string? ReadLine(Stream s) => throw new NotImplementedException("M1.3 — SDP §7.1.3③");
    public void WriteLine(Stream s, string frame) => throw new NotImplementedException("M1.3 — SDP §7.1.3③");
}
