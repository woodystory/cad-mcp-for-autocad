using CadMcp.Shared.Envelope;

namespace CadMcp.Bridge.Dispatch;

/// <summary>SDP §4.4-C / 薄桥⑥-⑩ — 九步流水线（auth→四闸→分流→过滤回执）</summary>
public sealed class CommandDispatcher
{
    /// <summary>薄桥⑥ token 比对（快速失败不进九步）</summary>
    public bool CheckToken(string auth, string expected) => throw new NotImplementedException("M1.4 — SDP §7.1.3⑥");

    /// <summary>薄桥⑦ 四闸：run_lisp/send_code/字典命中/schema 校验</summary>
    public McpError? RunGates(McpRequest req) => throw new NotImplementedException("M1.4 — SDP §7.1.3⑦");

    /// <summary>薄桥⑧ 九步流水线主入口</summary>
    public McpResponse Dispatch(string frame) => throw new NotImplementedException("M1.4 — SDP §7.1.3⑧");

    /// <summary>薄桥⑨ 双重校验（锁外 preflight + 锁内复验）</summary>
    public bool Revalidate(McpRequest req) => throw new NotImplementedException("M1.4 — SDP §7.1.3⑨");

    /// <summary>薄桥⑩ 隐私过滤+回执组装</summary>
    public McpResponse Sanitize(McpResponse resp) => throw new NotImplementedException("M1.4 — SDP §7.1.3⑩");
}
