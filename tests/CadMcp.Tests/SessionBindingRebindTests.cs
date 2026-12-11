using CadMcp.Server.Tools;
using Xunit;

namespace CadMcp.Tests;

/// <summary>
/// SDP #54③（2026-12-11）——会话绑定 stale 清除语义回归锁。
/// 原缺陷：SessionBinding 静态绑定永不过期——绑定实例死亡后 Resolve 命中幸存实例，
/// 旧 owner 照样注入（target.pid 指向死实例），唯一出路全家重启。
/// 修复：①senderFactory 绑定对账（pid 不符即清）②health 派发失败即解绑。
/// </summary>
public class SessionBindingRebindTests
{
    [Fact]
    public void ClearSessionBinding_Nulls_Binding_And_Records_Reason()
    {
        // 预置绑定（可能被其他测试污染——直接覆盖写入）
        BridgeAIFunction.SessionBinding = ("E:\\a.dwg", 12345);
        BridgeAIFunction.SessionBindingClearedReason = null;

        BridgeAIFunction.ClearSessionBinding("stale: binding pid=12345 ≠ resolved pid=67890");

        Assert.Null(BridgeAIFunction.SessionBinding);
        Assert.NotNull(BridgeAIFunction.SessionBindingClearedReason);
        Assert.Contains("12345", BridgeAIFunction.SessionBindingClearedReason);
        Assert.Contains("67890", BridgeAIFunction.SessionBindingClearedReason);

        // 清场（静态状态跨测试共享——还原为 null 防污染后续测试）
        BridgeAIFunction.SessionBinding = null;
        BridgeAIFunction.SessionBindingClearedReason = null;
    }

    [Fact]
    public void ClearSessionBinding_On_Null_Binding_Is_Noop_Safe()
    {
        // 绑定本就为空时清除=幂等无副作用（防御性——双触发链并发清）
        BridgeAIFunction.SessionBinding = null;
        BridgeAIFunction.SessionBindingClearedReason = null;

        BridgeAIFunction.ClearSessionBinding("health failed: ConnectTimeout");

        Assert.Null(BridgeAIFunction.SessionBinding);
        Assert.Equal("health failed: ConnectTimeout", BridgeAIFunction.SessionBindingClearedReason);

        BridgeAIFunction.SessionBindingClearedReason = null;
    }
}
