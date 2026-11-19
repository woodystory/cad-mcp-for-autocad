using CadMcp.Bridge.Discovery;
using CadMcp.Bridge.Dispatch;
using CadMcp.Bridge.Execution;
using CadMcp.Bridge.Transport;
using CadMcp.Shared.Envelope;   // EnvelopeCodec（M1.6-1 帧处理器挂接）

namespace CadMcp.Bridge.Lifecycle;

/// <summary>SDP §4.4-A / M1.3+M1.6 — 六步启动序 + Terminate 清理 + 崩溃自愈</summary>
public sealed class AcadApp
{
    /// <summary>启动步骤追踪（测试断言用——六步每步可达）</summary>
    public List<string> Steps { get; } = new();

    public CommandDispatcher Dispatcher { get; private set; } = new(new Dictionary<string, Commands.IAcadCommand>(), "");
    public MainThreadExecutor Executor { get; private set; } = new(new InlineIdleScheduler());
    public DocumentInvoker Invoker { get; private set; } = new(() => true);
    public PipeTransportServer Transport { get; private set; } = new();
    public TransportDiscovery Discovery { get; private set; } = new();

    /// <summary>骨架期 Inline scheduler（真实 AutoCAD Idle 挂接由 acad25 壳注入——M1.6）</summary>
    public sealed class InlineIdleScheduler : IIdleScheduler
    {
        public void OnIdle(Action work) { /* 壳注入时挂 AutoCAD Application.Idle */ }
    }

    public void Initialize(string token, int? fakePid = null, Dispatch.CadOpContext? cadCtx = null)
    {
        Steps.Clear();
        Steps.Add("step1-config");
        Executor.Initialize();
        Steps.Add("step2-idle");
        Invoker.Initialize();
        Steps.Add("step3-doclock");
        var commandCount = BuildCommandTable();
        Dispatcher = cadCtx is not null
            ? new CommandDispatcher(BuildCommandDictionary(), token, cadCtx)
            : new CommandDispatcher(BuildCommandDictionary(), token);
        Steps.Add($"step4-commands:{commandCount}");
        Transport.CreateReserved($"cad-mcp-{token}");
        Transport.StartAcceptLoop(frame => EnvelopeCodec.SerializeResponse(Dispatcher.Dispatch(frame)));
        Steps.Add("step5-transport");
        if (!Transport.Created) throw new InvalidOperationException("六步序违例：⑥ 发现发布先于 ⑤ 建管道——门牌先挂会致 server 扑空");
        if (!Transport.AcceptLoopStarted) throw new InvalidOperationException("六步序违例：⑥ 发现发布先于 ⑤ 收单启动——门牌挂出但无人接单");
        Discovery.Write(new Shared.Discovery.DiscoveryInfo
        {
            Token = token,
            Pid = fakePid ?? Environment.ProcessId,
            ProcessStartUtc = System.Diagnostics.Process.GetCurrentProcess().StartTime.ToUniversalTime(),
            Transport = "pipe",
            Endpoint = $"cad-mcp-{token}",
            AcadVersion = "2025",
        });
        Steps.Add("step6-discovery");
        _pid = fakePid ?? Environment.ProcessId;
    }

    private int _pid;
    public int DiscoveryInfoPid() => _pid;

    public int BuildCommandTable()
    {
        var count = typeof(Commands.IAcadCommand).Assembly
            .GetTypes().Where(t => typeof(Commands.IAcadCommand).IsAssignableFrom(t) && !t.IsInterface)
            .Count();
        return count;
    }

    public Dictionary<string, Commands.IAcadCommand> BuildCommandDictionary()
        => typeof(Commands.IAcadCommand).Assembly
            .GetTypes().Where(t => typeof(Commands.IAcadCommand).IsAssignableFrom(t) && !t.IsInterface)
            .Select(t => (Commands.IAcadCommand)Activator.CreateInstance(t)!)
            .ToDictionary(c => c.Name, c => c);

    /// <summary>薄桥㉓㉔ Terminate：停收单→Dispose（不 join）→自属清理（pid+token 双比对）</summary>
    public void Terminate(string token, int? fakePid = null)
    {
        Discovery.RemoveSelf(fakePid ?? Environment.ProcessId, token);
        Transport.Close();      // 停收单语义占位（真实 Dispose 在 acad25 壳——IExtensionApplication.Terminate）
    }

    /// <summary>薄桥㉕ M1.6-2 崩溃自愈：新实例启动时清理同 token 旧残留（pid 不同=旧实例已死）</summary>
    public void HealOrphan(string token, int oldPid)
    {
        Discovery.RemoveSelf(oldPid, token);   // 双比对：oldPid+token 的残留被删（若文件里 pid/token 匹配）
    }
}
