using CadMcp.Server.Config;
using CadMcp.Server.Host;

// E2 验证：stdio Run 拉起（SDK 初始化+transport 挂载——stdin 关闭即退）
var cfg = DwgMcpConfig.Load([]);
Console.Error.WriteLine("[E2] stdio host starting...");
try
{
    await McpServerHost.RunStdioAsync(cfg);
    Console.Error.WriteLine("[E2] run completed (stdin EOF)");
}
catch (Exception ex)
{
    Console.Error.WriteLine("[E2] error: " + ex.ToString());
}
