using CadMcp.Bridge.Lifecycle;
using Autodesk.AutoCAD.Runtime;

// 【关键】AutoCAD 的 bundle autoloader 靠程序集级特性定位入口（反射扫描实现 IExtensionApplication 的类只在 NETLOAD 路径下有效）。
// 缺这一行 → autoloader 认了 PackageContents 却认为"无入口"，静默跳过：无弹框、无报错、无 boot.log，但 Loaded 注册表键照写。
// VM 实测 2026-11-25：加此特性前每次开机不加载，手动 NETLOAD 才加载。
[assembly: Autodesk.AutoCAD.Runtime.ExtensionApplication(typeof(AcadShell.App))]

namespace AcadShell;

/// <summary>加载期探针——模块初始化/Initialize 全过程落盘（VM 实测诊断用，零依赖，可随包发布）</summary>
internal static class BootDiag
{
    public static string Dir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "cad-mcp-diag");

    public static string LogPath => Path.Combine(Dir, "boot.log");

    public static void Log(string msg)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] pid={Environment.ProcessId} {msg}\r\n");
        }
        catch { /* 探针自身绝不抛 */ }
    }

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Init() =>
        Log($"①[2026] module loaded (assembly {typeof(BootDiag).Assembly.GetName().Version})");
}

/// <summary>SDP §7.1.6 壳① — IExtensionApplication 入口（M1.7-D1）</summary>
public class App : IExtensionApplication
{
    /// <summary>固定 token（单机单实例；多实例/动态 token 由 M2.1 server 侧协调）</summary>
    public const string Token = "cad-mcp-acad26";

    private readonly AcadApp _app = new();

    private readonly CadMcp.Bridge.Execution.AcadIdleScheduler _idle = new();

    /// <summary>壳（2026）— CAD 加载时六步真跑（两段式：先 Initialize 建真 Executor，再构造 cadCtx 注入 Dispatcher）</summary>
    public void Initialize()
    {
        BootDiag.Log($"②[2026] Initialize entered (acad ver={SafeAcadVersion()})");
        try
        {
            // M5-W1（家族隔离）：本壳家族标识——discovery 目录/管道名按家族隔离（浩辰壳设 gstarsoft）
            Environment.SetEnvironmentVariable("CADMCP_FAMILY", "acad25");   // 同家族共享 discovery 目录（多版本靠 PID 隔离）
            BootDiag.Log($"③[2026] family set -> {CadMcp.Bridge.Discovery.TransportDiscovery.DiscoveryDir}");

            CadOps.ProductYear = "2026";   // #48：回执版本字段真源
        _app.Initialize(Token, idleScheduler: _idle, productYear: "2026");   // #48：壳声明产品年（health/discovery 回执如实报版本）          // 六步：Executor 用真 Idle 重建
            BootDiag.Log($"④[2026] six-step done: {string.Join(",", _app.Steps)}");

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
            BootDiag.Log($"⑤[2026] Initialize OK (pid={Environment.ProcessId}, discovery={CadMcp.Bridge.Discovery.TransportDiscovery.DiscoveryDir})");
        }
        catch (System.Exception ex)
        {
            BootDiag.Log($"⑤ FAILED {ex.GetType().FullName}: {ex.Message}\r\n{ex.StackTrace}");
            throw;   // 照旧抛给 AutoCAD（命令行/对话框可见），探针只负责留证
        }
    }

    /// <summary>壳（2026）— CAD 卸载时清理</summary>
    public void Terminate()
    {
        BootDiag.Log($"⑥[2026] Terminate called");
        _app.Terminate(Token);
    }

    private static string SafeAcadVersion()
    {
        try { return Autodesk.AutoCAD.ApplicationServices.Core.Application.Version.ToString(); }
        catch (System.Exception ex) { return "n/a:" + ex.GetType().Name; }
    }
}
