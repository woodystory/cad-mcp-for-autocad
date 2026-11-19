namespace CadMcp.Server.Dispatch;

/// <summary>SDP §4.5-C — LoggedCall 六步（闸→Capture→catalog 单推→派单）+ 映射 + 折返</summary>
public sealed class ToolDispatcher
{
    /// <summary>薄桥工具名↔命令名映射（acad_create_line→create_line）</summary>
    public string MapToolToCommand(string toolName) => throw new NotImplementedException("M2.0 — SDP §7.1.4⑦");

    /// <summary>LoggedCall 六步主入口（§4.5-C）</summary>
    public object? LoggedCall(string tool, string argsJson) => throw new NotImplementedException("M2.1 — SDP §7.1.4⑥");
}
