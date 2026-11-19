using CadMcp.Bridge.Lifecycle;
using Autodesk.AutoCAD.Runtime;

namespace AcadShell;

/// <summary>SDP §7.1.6 壳① — IExtensionApplication 入口（M1.7-D1）</summary>
public class App : IExtensionApplication
{
    /// <summary>固定 token（单机单实例；多实例/动态 token 由 M2.1 server 侧协调）</summary>
    public const string Token = "cad-mcp-acad25";

    private readonly AcadApp _app = new();

    /// <summary>壳① — CAD 加载时六步真跑</summary>
    public void Initialize()
    {
        _app.Initialize(Token);
    }

    /// <summary>壳① — CAD 卸载时清理</summary>
    public void Terminate()
    {
        _app.Terminate(Token);
    }
}
