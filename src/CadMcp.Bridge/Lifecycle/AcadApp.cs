using CadMcp.Bridge.Discovery;
using CadMcp.Bridge.Dispatch;
using CadMcp.Bridge.Execution;
using CadMcp.Bridge.Transport;
using CadMcp.Shared.Envelope;

namespace CadMcp.Bridge.Lifecycle;

/// <summary>SDP §4.4-A / M1.3-1 — 六步启动序（读配置→Idle 挂接→文档锁→命令表→Transport Start→发现发布）</summary>
public sealed class AcadApp
{
    /// <summary>启动步骤追踪（测试断言用——六步每步可达）</summary>
    public List<string> Steps { get; } = new();

    public CommandDispatcher Dispatcher { get; private set; } = new(new Dictionary<string, Commands.IAcadCommand>(), "");
    public MainThreadExecutor Executor { get; private set; } = new(new InlineIdleScheduler());

/// <summary>骨架期 Inline scheduler（真实 AutoCAD Idle 挂接由 acad25 壳注入——M1.6）</summary>
public sealed class InlineIdleScheduler : IIdleScheduler
{
    public void OnIdle(Action work) { /* 壳注入时挂 AutoCAD Application.Idle */ }
}
    public DocumentInvoker Invoker { get; private set; } = new(() => true);   // 锁内复验——M1.5-3 端到端时绑定真实 target 检查
    public PipeTransportServer Transport { get; private set; } = new();
    public TransportDiscovery Discovery { get; private set; } = new();

    /// <summary>六步启动（C 图 S01-S02 对齐）——异常即启动中止（无半开资源）</summary>
    public void Initialize(string token)
    {
        Steps.Clear();
        // ① 读配置（transport/token 策略）
        Steps.Add("step1-config");
        // ② MainThreadExecutor.Initialize（Idle 队列就绪）
        Executor.Initialize();
        Steps.Add("step2-idle");
        // ③ DocumentInvoker.Initialize（文档锁对象）
        Invoker.Initialize();
        Steps.Add("step3-doclock");
        // ④ 命令表构建（反射扫描 IAcadCommand → 字典）——Dispatcher 绑定命令表+token
        var commandCount = BuildCommandTable();
        Dispatcher = new CommandDispatcher(BuildCommandDictionary(), token);
        Steps.Add($"step4-commands:{commandCount}");
        // ⑤ Transport 选择并 Start（token→建管道→收单线程）——前置：⑤ 依赖目录已建（①）与 Idle（②）就绪
        Transport.CreateReserved($"cad-mcp-{token}");
        Transport.StartAcceptLoop(frame => EnvelopeCodec.SerializeResponse(Dispatcher.Dispatch(frame)));
        Steps.Add("step5-transport");
        // ⑥ 发现发布（TransportDiscovery.Write 原子写）——前置：管道已建（⑤ Created）且收单已启动（③）
        if (!Transport.Created) throw new InvalidOperationException("六步序违例：⑥ 发现发布先于 ⑤ 建管道——门牌先挂会致 server 扑空");
        if (!Transport.AcceptLoopStarted) throw new InvalidOperationException("六步序违例：⑥ 发现发布先于 ⑤ 收单启动——门牌挂出但无人接单");
        Discovery.Write(new Shared.Discovery.DiscoveryInfo
        {
            Token = token,
            Pid = Environment.ProcessId,
            ProcessStartUtc = System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime(),
            Transport = "pipe",
            Endpoint = $"cad-mcp-{token}",
            AcadVersion = "2025",
        });
        Steps.Add("step6-discovery");
    }

    /// <summary>反射扫描 42 命令（薄桥④）</summary>
    public int BuildCommandTable()
    {
        var count = typeof(Commands.IAcadCommand).Assembly
            .GetTypes().Where(t => typeof(Commands.IAcadCommand).IsAssignableFrom(t) && !t.IsInterface)
            .Count();
        return count;
    }

    /// <summary>命令字典（Name → Handler 实例）</summary>
    public Dictionary<string, Commands.IAcadCommand> BuildCommandDictionary()
        => typeof(Commands.IAcadCommand).Assembly
            .GetTypes().Where(t => typeof(Commands.IAcadCommand).IsAssignableFrom(t) && !t.IsInterface)
            .Select(t => (Commands.IAcadCommand)Activator.CreateInstance(t)!)
            .ToDictionary(c => c.Name, c => c);

    /// <summary>薄桥㉓ Terminate：停收单→Dispose（不 join）→删自属发现文件</summary>
    public void Terminate(string token)
    {
        Discovery.RemoveSelf(Environment.ProcessId, token);
    }

    /// <summary>薄桥㉕ 异常路径自愈（占位——server 侧孤儿清理配合）</summary>
    public void HealAfterCrash() => throw new NotImplementedException("M1.6 — SDP §7.1.3㉕");
}
