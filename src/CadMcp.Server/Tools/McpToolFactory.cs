using CadMcp.Server.Config;
using CadMcp.Server.Discovery;
using CadMcp.Server.Client;
using CadMcp.Server.Orchestration;
using CadMcp.Server.Tools;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;

namespace CadMcp.Server.Host;

/// <summary>M5-#25 — MCP 工具面工厂（ToolDirectory 43 条目 → AIFunction 动态注册——§7.1.4③ V2 清偿）</summary>
public static class McpToolFactory
{
    /// <summary>构建全部工具的 AIFunction 列表（43 条目——acad_health 真实现由 LoggedCall 链覆盖）</summary>
    public static IEnumerable<ModelContextProtocol.Server.McpServerTool> BuildAll(DwgMcpConfig cfg)
    {
        var entries = ToolDirectory.Build();
        var resolver = new TargetResolver(cfg.DiscoveryDir);

        // sender 工厂：每次调用惰性解析发现文件 → 唯一目标 → Client（M2.2 语义——Resolve 四步）
        Func<LoggedCall.ISendBoundAsync> senderFactory = () =>
        {
            var r = resolver.Resolve("latest");
            if (!r.Ok || r.Match is null)
                throw new InvalidOperationException(
                    $"TARGET_NOT_FOUND: 未发现 CAD 薄桥——{Discovery.ResolveResult.BuildRecovery(r.Error, r.Candidates.Count)}");
            // M5-#25 会话绑定注入：health 捕获的 document_id+pid → Owner（薄桥锁内复验消费）
            LoggedCall.TargetBindingOwner? owner = null;
            if (BridgeAIFunction.SessionBinding is { } sb)
                owner = new LoggedCall.TargetBindingOwner { Pid = sb.Pid.ToString(), DocumentId = sb.DocumentId };
            return PluginClient.FromDiscovery(r.Match, owner);
        };

        foreach (var e in entries)
            yield return ModelContextProtocol.Server.McpServerTool.Create(
                new BridgeAIFunction(e, cfg, senderFactory));
    }
}
