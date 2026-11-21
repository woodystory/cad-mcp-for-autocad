using System.Runtime.InteropServices;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;

namespace AcadShell;

/// <summary>
/// #1 COM 代理（M3.2 五步①）：主线程创建的 ComVisible 代理——收单线程经 RCW 调用时
/// COM 自动 marshal 到主线程消息泵执行——不依赖 Idle 事件（#16 根治）。
/// </summary>
[ComVisible(true)]
public sealed class CadOpProxy
{
    /// <summary>主线程创建时注册的 CadOp 回调（App.Initialize 注入）</summary>
    private readonly Func<string, Dictionary<string, object>, object> _cadOp;
    private readonly CadMcp.Bridge.Execution.DocumentInvoker _invoker;
    private readonly CadMcp.Bridge.Execution.ICadTransactionFactory _txFactory;

    /// <summary>全局引用（收单线程取用）——主线程 Initialize 时赋值</summary>
    public static CadOpProxy? Current { get; private set; }

    public CadOpProxy(Func<string, Dictionary<string, object>, object> cadOp,
        CadMcp.Bridge.Execution.DocumentInvoker invoker,
        CadMcp.Bridge.Execution.ICadTransactionFactory txFactory)
    {
        _cadOp = cadOp;
        _invoker = invoker;
        _txFactory = txFactory;
        Current = this;
    }

    /// <summary>COM 入口——收单线程调用（marshal 回主线程执行）——事务包裹走 Invoker（锁内复验+事务+Reattach 全链）</summary>
    public string ExecuteCommand(string cmd, string paramsJson)
    {
        var p = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(paramsJson)
                ?? new Dictionary<string, object>();
        var result = _invoker.Invoke<object>(
            tx => _cadOp(cmd, p),
            _txFactory);
        return System.Text.Json.JsonSerializer.Serialize(result);
    }

    /// <summary>COM 入口——健康检查（通道可用性探测）</summary>
    public string Ping() => "pong:" + (Application.DocumentManager.MdiActiveDocument?.Name ?? "no-doc");
}
