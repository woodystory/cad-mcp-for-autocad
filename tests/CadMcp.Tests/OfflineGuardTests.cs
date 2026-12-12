using System.Text.Json;
using CadMcp.Server.Tools;
using ModelContextProtocol.Server;
using Xunit;

namespace CadMcp.Tests;

/// <summary>
/// SDP #54④ 临时缓解（2026-12-12 用户拍板）——read_dwg_offline 守卫停用回归锁。
/// 原缺陷（12-11 十图实测实录）：read_dwg_offline 声明 C 族"无需活动会话"，
/// 实现却在壳侧 CAD 主线程同步解析全图且被 Dispatcher 通用段包进事务链（TxFactory.Begin），
/// 单发 3MB 图即锁死宿主（30s EXECUTION_TIMEOUT→桥断→CAD Responding=False 4GB）。
/// 缓解：InvokeCoreAsync 入口秒拒（TOOL_DISABLED + open_doc 在线替代路径）——AI 到不了主线程。
/// 根治（真离线解析或移出事务+异步化）挂 v1.1 #54④。
/// </summary>
public class OfflineGuardTests
{
    private static BridgeAIFunction NewFn(string bridgeCommand)
        => new(new ToolDirectoryEntry
        {
            Name = "acad_" + bridgeCommand,
            BridgeCommand = bridgeCommand,
            Family = "C",
            Description = "test",
            IsReadOnly = true,
        }, new CadMcp.Server.Config.DwgMcpConfig(), () => throw new InvalidOperationException("guard must reject before sender is touched"));

    [Fact]
    public async Task ReadDwgOffline_Rejected_Before_Dispatch_With_ToolDisabled()
    {
        // 守卫必须在 senderFactory 之前拒绝——senderFactory 此处 throw 即"被触碰就会炸"的哨兵
        var fn = NewFn("read_dwg_offline");
        var result = await fn.InvokeAsync(new Microsoft.Extensions.AI.AIFunctionArguments { ["path"] = "E:\\x.dwg" });
        var dict = Assert.IsType<Dictionary<string, object?>>(result);
        var err = Assert.IsType<Dictionary<string, object?>>(dict["error"]);
        Assert.Equal("TOOL_DISABLED", err["code"]);
        var recovery = Assert.IsType<string>(err["recovery"]);
        Assert.Contains("open_doc", recovery);   // 改道路径必须指名
        Assert.Contains("list_layers", recovery);
    }

    [Fact]
    public async Task Other_Tools_Not_Affected_By_Guard()
    {
        // 非守卫命令不误伤——health 走 senderFactory 炸哨兵 → 上层包装为执行错误（而非 TOOL_DISABLED）
        // 断言核心：守卫只拦 read_dwg_offline，其他命令仍会尝试真实派发链路
        var fn = NewFn("health");
        var result = await fn.InvokeAsync(new Microsoft.Extensions.AI.AIFunctionArguments());
        var dict = Assert.IsType<Dictionary<string, object?>>(result);
        var err = Assert.IsType<Dictionary<string, object?>>(dict["error"]);
        Assert.NotEqual("TOOL_DISABLED", err["code"]);
    }

    [Fact]
    public void ToolDirectory_Description_Warns_Disabled()
    {
        // B-17：描述即选型入口——停用信息必须写进描述，AI 在选型阶段就避开
        var entry = ToolDirectory.Build().Single(e => e.BridgeCommand == "read_dwg_offline");
        Assert.Contains("已停用", entry.Description);
        Assert.Contains("open_doc", entry.Description);
    }
}
