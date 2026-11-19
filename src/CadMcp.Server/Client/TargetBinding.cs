namespace CadMcp.Server.Client;

/// <summary>SDP §4.5-D.2 — 四守卫+Validate+Commit 对账+Recovery 文案</summary>
public sealed class TargetBinding
{
    public bool ValidateBeforeSend() => throw new NotImplementedException("M2.1 — SDP §7.1.4⑫⑬");
    public bool Commit(string stamp) => throw new NotImplementedException("M2.1 — SDP §7.1.4⑭");
    public string RecoveryText() => throw new NotImplementedException("M2.1 — SDP §7.1.4⑮");
}

/// <summary>SDP §4.5-D.3 — AuthToken 四步+双因子存活+孤儿清理</summary>
public sealed class AuthToken
{
    public string? Resolve() => throw new NotImplementedException("M2.1 — SDP §7.1.4⑨⑩⑪");
}

/// <summary>SDP §4.5-D.1 — 短连接+动态超时+8 并发闸（满即拒 SERVER_BUSY）+失败处置矩阵</summary>
public sealed class PluginClient
{
    public string Send(string frame, int timeoutSec) => throw new NotImplementedException("M2.1 — SDP §7.1.4⑯⑰⑱⑲");
}
