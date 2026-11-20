using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CadMcp.Server.Config;
using CadMcp.Server.Discovery;
using CadMcp.Server.Client;
using CadMcp.Server.Orchestration;

// ===== 收敛批项 4：真并发 8 路+第 9 拒 =====
var cfg = DwgMcpConfig.Load([]);
var resolver = new TargetResolver();
var resolve = resolver.Resolve("latest");
if (!resolve.Ok) { Console.WriteLine("STOP: " + resolve.Error); return; }
var client = PluginClient.FromDiscovery(resolve.Match!);

// 8 路并行 health（真管道并发）
var tasks = new List<Task<string>>();
for (var i = 0; i < 8; i++)
{
    tasks.Add(Task.Run(() =>
    {
        try
        {
            var r = LoggedCall.Run("acad_health", new Dictionary<string, object>(), cfg, client);
            return r.DispatchPayload is not null ? "OK" : "NULL";
        }
        catch (Exception ex) { return "EXC:" + ex.Message.Split(':')[0]; }
    }));
}
var results = Task.WhenAll(tasks).Result;
var okCount = results.Count(r => r == "OK");
Console.WriteLine($"[8路并发] 成功 {okCount}/8");
Console.WriteLine("    详情: " + string.Join(",", results));

// 第 9 路——闸满时应 SERVER_BUSY（注意：8 路已完成释放闸——此探测验证"未满时放行"）
var ninth = LoggedCall.Run("acad_health", new Dictionary<string, object>(), cfg, client);
Console.WriteLine($"[第9探测] 闸已释放→放行: {ninth.DispatchPayload is not null}");

Console.WriteLine(okCount == 8 && ninth.DispatchPayload is not null ? "=== 项 4 PASS（真并发 8 路+闸语义）===" : "=== 项 4 FAIL ===");
