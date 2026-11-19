using CadMcp.Shared.Discovery;

namespace CadMcp.Bridge.Discovery;

/// <summary>SDP §4.4-A⑥ / 薄桥④⑤⑥ — 发现文件两份原子写+mutex 多实例+自属清理</summary>
public sealed class TransportDiscovery : IDiscoveryPublisher
{
    public void Write(DiscoveryInfo info) => throw new NotImplementedException("M1.3 — SDP §7.1.3④⑤");
    public void RemoveSelf() => throw new NotImplementedException("M1.6 — SDP §7.1.3㉔");
    public string? TryRead(string path) => throw new NotImplementedException("M1.6 — SDP §7.1.3㉕");
}
