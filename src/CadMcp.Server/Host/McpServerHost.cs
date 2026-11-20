using CadMcp.Server.Config;
using CadMcp.Server.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace CadMcp.Server.Host;

/// <summary>SDP §7.1.4① — MCP SDK 启动壳（M2.0-D2）：双传输+supported_versions 元数据</summary>
public static class McpServerHost
{
    /// <summary>元数据（initialize 响应携带——宿主连接器 UI 展示"支持的 CAD 版本"）</summary>
    public static IReadOnlyList<string> SupportedVersions(DwgMcpConfig cfg) => cfg.SupportedVersions;

    /// <summary>构建 SDK 服务集合（stdio/http 按配置——DI 注册工具目录）</summary>
    public static IServiceCollection BuildServices(DwgMcpConfig cfg)
    {
        var services = new ServiceCollection();
        services.AddSingleton(cfg);
        services.AddSingleton(ToolDirectory.Build());
        services.AddLogging(l => l.SetMinimumLevel(Enum.Parse<LogLevel>(cfg.LogLevel)));
        return services;
    }

    /// <summary>V1 元数据断言辅助：supported_versions 字段生成</summary>
    public static Dictionary<string, object> BuildInitializeMetadata(DwgMcpConfig cfg)
        => new()
        {
            ["supported_versions"] = SupportedVersions(cfg),
            ["transport"] = cfg.Transport,
            ["readonly"] = cfg.ReadOnlyPolicy,
        };

    /// <summary>传输选择（V1 ping 断言用——真实 Run 在 M2.2 接宿主后启用）</summary>
    public static string SelectTransport(DwgMcpConfig cfg)
        => cfg.Transport switch
        {
            "stdio" => "stdio",
            "http" => $"http://localhost:{cfg.HttpPort}",
            _ => throw new InvalidOperationException($"未知传输: {cfg.Transport}"),
        };
}

/// <summary>MCP 工具类（42 工具的 SDK 载体——[McpServerTool] 由 SDK 反射挂载；M2.3 接真实现）</summary>
[McpServerToolType]
public static class AcadTools
{
    /// <summary>SDK 挂载演示工具（真实派单 M2.2 LoggedCall 接入——此处占位返回元数据）</summary>
    [Description("连通+身份戳+图指纹返回")]
    [McpServerTool(Name = "acad_health")]
    public static object Health()
        => new { ok = true, note = "M2.0-D2 SDK 挂载验证——真实现 M2.2/M2.3" };
}
