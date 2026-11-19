namespace CadMcp.Server.Tools;

/// <summary>SDP §4.5-B — 42 工具反射挂载（tools/list 目录）+ 调用期双闸</summary>
public sealed class ToolRegistration
{
    /// <summary>薄桥方法表 42 条（§4.6-C 正式级）——反射挂载后 tools/list 可见</summary>
    public int RegisterAll() => throw new NotImplementedException("M2.0 — SDP §7.1.4③");

    /// <summary>调用期双闸：ReadOnlyPolicy（只读拒写）→ SendCodePolicy（占位恒拒）</summary>
    public CadMcp.Shared.Errors.ErrorCode? CheckPolicy(string toolName) => throw new NotImplementedException("M2.1 — SDP §7.1.4④");
}
