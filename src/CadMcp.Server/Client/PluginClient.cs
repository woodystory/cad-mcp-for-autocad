using System.IO.Pipes;
using System.Text;
using CadMcp.Server.Discovery;
using CadMcp.Shared.Envelope;
using CadMcp.Server.Orchestration;
using CadMcp.Shared.Discovery;

namespace CadMcp.Server.Client;

/// <summary>SDP §7.1.4⑯⑱ — PluginClient（M2.2-D2）：短连接 connect-per-request + 8 并发闸满即拒</summary>
public sealed class PluginClient : LoggedCall.ISendBoundAsync
{
    private readonly SemaphoreSlim _gate = new(8, 8);      // ⑱ 8 并发闸（满即拒）
    private readonly string _pipeName;

    public PluginClient(string pipeName) => _pipeName = pipeName;

    /// <summary>D4 联动：从 Resolver 匹配结果建 Client（pipeName=Match.Endpoint）</summary>
    public static PluginClient FromDiscovery(DiscoveryInfo match)
        => new(match.Endpoint);

    /// <summary>⑯ 短连接派单（ISendBoundAsync 真实现——M2.1 替身退役）</summary>
    public object? Send(string bridgeCommand, Dictionary<string, object> payload)
    {
        // ⑱ 并发闸：满即拒（第 9 个不排队——即时 SERVER_BUSY）
        if (_gate.CurrentCount == 0)
            throw new InvalidOperationException("SERVER_BUSY: 8 并发已满——稍后重试安全（无排队无抢占）");

        var acquired = false;
        try
        {
            _gate.Wait();          // 拿闸（有位才往下）
            acquired = true;

            // ⑯ connect-per-request：新建→发→收→Dispose
            using var pipe = new NamedPipeClientStream(".", _pipeName,
                PipeDirection.InOut, PipeOptions.Asynchronous);
            try
            {
                pipe.Connect(5000);    // connect timeout（§矩阵：安全重试）
            }
            catch (TimeoutException)
            {
                throw new InvalidOperationException("CONNECT_TIMEOUT: 管道连接超时（5s）——安全重试（未投递，无副作用）");
            }
            var framing = new Framing();

            var frame = System.Text.Json.JsonSerializer.Serialize(new
            {
                id = $"s-{Guid.NewGuid():N}",
                cmd = bridgeCommand,
                auth_token = "cad-mcp-acad25",               // M2.1 AuthToken 骨架后续接真值
                @params = payload,
            });
            framing.WriteLine(pipe, frame);
            var resp = framing.ReadLine(pipe);
            return new Dictionary<string, object> { ["raw"] = resp ?? "" };
        }
        finally
        {
            if (acquired) _gate.Release();    // 闸释放（短连接已 Dispose）
        }
    }
}
