using CadMcp.Server.Bootstrap;
using CadMcp.Server.Config;
using CadMcp.Server.Host;

// CAD-MCP server 入口（M5-W2 补——§9.1.0 点检暴露：M2 设计里 stdio 宿主拉起缺可执行入口）
// 用法：dotnet CadMcp.Server.dll [--transport stdio|http] [--config path]
// M5-#21：薄桥自检/安装/升级（同步——宿主 spawn 后握手前，<100ms 无感；失败降级存 LastResult 供 FailureMatrix 引用）
CadMcp.Server.Bootstrap.BridgeBootstrap.EnsureBridgeInstalled();
var cfg = DwgMcpConfig.Load(args);
await McpServerHost.RunStdioAsync(cfg);
