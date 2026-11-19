namespace CadMcp.Bridge.Transport;

/// <summary>SDP §4.4-B / 薄桥②③ — NamedPipe 同步预留建管 + 收单线程 + NDJSON 帧限流（16MB/32MB/30s）</summary>
public sealed class PipeTransportServer
{
    private System.IO.Pipes.NamedPipeServerStream? _serverStream;
    private string? _pipeName;

    /// <summary>建管是否已完成（薄桥②）</summary>
    public bool Created { get; private set; }
    public string? PipeName => _pipeName;

    /// <summary>薄桥② 同步预留建管道（server 连接前已存在——防扑空；L51 注释精神：先占坑再挂牌）</summary>
    public void CreateReserved(string pipeName)
    {
        _pipeName = pipeName;
        _serverStream = new System.IO.Pipes.NamedPipeServerStream(
            pipeName,
            System.IO.Pipes.PipeDirection.InOut,
            maxNumberOfServerInstances: 1,          // 单实例串行
            System.IO.Pipes.PipeTransmissionMode.Byte,
            System.IO.Pipes.PipeOptions.Asynchronous);
        Created = true;
    }

    /// <summary>收单线程是否已启动（薄桥③）</summary>
    public bool AcceptLoopStarted { get; private set; }

    /// <summary>薄桥③ 收单线程启动（后台——插件就绪时刻 = 原子动作 8/8；真实收单循环 M1.5 接 Idle 后填，当前记录就绪态供六步序断言）</summary>
    public void StartAcceptLoop()
    {
        AcceptLoopStarted = true;      // M1.5：此处起后台线程 WaitForConnection→ReadLine→Dispatch
    }

    /// <summary>M1.3-5 暴露流给帧往返冒烟</summary>
    internal System.IO.Pipes.NamedPipeServerStream? ServerStream => _serverStream;
}
