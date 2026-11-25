using CadMcp.Bridge.Lifecycle;
using Autodesk.AutoCAD.Runtime;

namespace AcadShell;

/// <summary>SDP §7.1.6 壳① — IExtensionApplication 入口（M1.7-D1）</summary>
public class App : IExtensionApplication
{
    /// <summary>固定 token（单机单实例；多实例/动态 token 由 M2.1 server 侧协调）</summary>
    public const string Token = "cad-mcp-acad25";

    private readonly AcadApp _app = new();

    private readonly CadMcp.Bridge.Execution.AcadIdleScheduler _idle = new();

    /// <summary>壳① — CAD 加载时六步真跑（两段式：先 Initialize 建真 Executor，再构造 cadCtx 注入 Dispatcher）</summary>
    public void Initialize()
    {
        // M5-W1（家族隔离）：本壳家族标识——discovery 目录/管道名按家族隔离（浩辰壳设 gstarsoft）
        Environment.SetEnvironmentVariable("CADMCP_FAMILY", "acad25");
        _app.Initialize(Token, idleScheduler: _idle);          // 六步：Executor 用真 Idle 重建
        _app.Invoker.SetIdleReattach(_idle.Reattach);          // #16 修复：事务边界后重挂 Idle
        // #1 COM 代理：主线程创建注册（Initialize 天然主线程——COM RCW 跨线程 marshal 前提）
        new CadOpProxy((cmd, p) => CadOps.Execute(cmd, p), _app.Invoker, new CadMcp.Bridge.Execution.AcadTransactionFactory());   // Current = this（主线程创建）
        // M3.2 路径 B：Idle 停发踢醒——COM SendCommand 跨线程可调
        CadMcp.Bridge.Execution.MainThreadExecutor.IdleKick = () =>
        {
            var doc = Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument;
            doc?.SendStringToExecute(" ", true, true, false);   // 空命令踢醒主线程命令循环
        };
        var ctx = new CadMcp.Bridge.Dispatch.CadOpContext       // Initialize 后取新 Executor 引用
        {
            Executor = _app.Executor,
            Invoker = _app.Invoker,
            TxFactory = new CadMcp.Bridge.Execution.AcadTransactionFactory(),
            CadOp = (cmd, p) => CadOps.Execute(cmd, p),
        };
        ctx = new CadMcp.Bridge.Dispatch.CadOpContext   // #1 代理回调注入（重建 ctx——CadOpContext 非 record 无 with）
        {
            Executor = ctx.Executor,
            Invoker = ctx.Invoker,
            TxFactory = ctx.TxFactory,
            CadOp = ctx.CadOp,
            ProxyCommand = (cmd, pJson) => CadOpProxy.Current!.ExecuteCommand(cmd, pJson),
        };
        _app.AttachCadContext(ctx);                            // 六步后补挂 Dispatcher ctx
    }

    /// <summary>壳① — CAD 卸载时清理</summary>
    public void Terminate()
    {
        _app.Terminate(Token);
    }
}
