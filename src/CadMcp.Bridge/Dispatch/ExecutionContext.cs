using CadMcp.Bridge.Execution;

namespace CadMcp.Bridge.Dispatch;

/// <summary>CAD 操作上下文（M1.5-3——Handler 执行的依赖注入载体：Idle/锁/事务工厂/CAD 回调）</summary>
public sealed class CadOpContext
{
    public required MainThreadExecutor Executor { get; init; }
    public required DocumentInvoker Invoker { get; init; }
    public required ICadTransactionFactory TxFactory { get; init; }
    /// <summary>真实 CAD 操作回调（acad25 壳注入——画线/查实体等宿主侧实现；测试注入 Fake 回调）</summary>
    public required Func<string, Dictionary<string, object>, object> CadOp { get; init; }   // (cmd, params) → result
    /// <summary>M3.2 路径 B：踢醒主线程回调（壳注入 COM SendCommand——Idle 事件停发时唤醒）——可空=测试</summary>
    public Action? KickMainThread { get; init; }
}
