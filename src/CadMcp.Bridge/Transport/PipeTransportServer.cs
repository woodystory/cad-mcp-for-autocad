namespace CadMcp.Bridge.Transport;

/// <summary>SDP §4.4-B / 薄桥②③ — NamedPipe 同步预留建管 + 收单线程 + NDJSON 帧限流（16MB/32MB/30s）</summary>
public sealed class PipeTransportServer
{
    /// <summary>薄桥② 同步预留建管道（server 连接前已存在——防扑空）</summary>
    public void CreateReserved(string pipeName) => throw new NotImplementedException("M1.3 实现 — SDP §7.1.3②");

    /// <summary>薄桥③ 收单线程启动（后台——插件就绪时刻 = 原子动作 8/8）</summary>
    public void StartAcceptLoop() => throw new NotImplementedException("M1.3 — SDP §7.1.3③");
}
