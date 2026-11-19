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

    /// <summary>帧处理器（M1.6-1 接线：Dispatcher.Dispatch 收帧回调）</summary>
    private Func<string, string>? _frameHandler;

    /// <summary>薄桥③ 收单线程启动——挂接帧处理器；后台线程 M1.5 接 Idle 后由壳启动（当前同步记录就绪态）</summary>
    public void StartAcceptLoop(Func<string, string>? frameHandler = null)
    {
        _frameHandler = frameHandler;
        AcceptLoopStarted = true;      // M1.5：此处起后台线程 WaitForConnection→ReadLine→Dispatch
    }

    /// <summary>M1.6-1 — 单帧处理入口（收帧→帧处理器→响应帧）：模拟管道与真实管道共用</summary>
    public string? ProcessFrame(string frame)
    {
        return _frameHandler?.Invoke(frame);
    }

    /// <summary>M1.3-5 暴露流给帧往返冒烟</summary>
    internal System.IO.Pipes.NamedPipeServerStream? ServerStream => _serverStream;

    /// <summary>M1.6-4 — 等待连接（真实管道测试/壳收单循环用）</summary>
    public async Task WaitForConnectionAsync(TimeSpan timeout)
    {
        if (_serverStream is null) throw new InvalidOperationException("管道未创建——先 CreateReserved");
        using var cts = new System.Threading.CancellationTokenSource(timeout);
        await _serverStream.WaitForConnectionAsync(cts.Token);
    }

    /// <summary>M1.6-3 — 停收单+Dispose 管道（Terminate 序——不 join 收单线程）</summary>
    public void Close()
    {
        try { _serverStream?.Dispose(); } catch { }
        _serverStream = null;
        Created = false;
    }
}
