using CadMcp.Server.Bootstrap;

namespace CadMcp.Tests;

/// <summary>
/// SDP #54① 折返复核 + NoBundle 守卫（gcad 同源回灌）单测。
/// 真注册表写入不在单测范围（SECURELOAD/TRUSTEDPATHS 为用户机真实状态）——此处只锁守卫与防重逻辑。
/// </summary>
public class BridgeTrustTests
{
    [Fact]
    public void NoBundle_ServerDirWithoutBundle_SkipsAllRegistryWork()
    {
        // 空目录（无 bundle 子目录）→ NoBundle，不碰注册表、不判 acad 进程
        var empty = Path.Combine(Path.GetTempPath(), "bridgetrust-nobundle-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(empty);
        try
        {
            var r = BridgeTrust.EnsureTrusted(empty);
            Assert.Equal("NoBundle", r.Action);
            Assert.False(r.IsOk);
            Assert.Contains("bundle", r.Summary);
        }
        finally { Directory.Delete(empty, recursive: true); }
    }

    [Fact]
    public void NoBundle_IsOk_False_RecoverySeesNotReady()
    {
        // NoBundle 不在 IsOk 白名单 → BuildTargetNotFoundRecovery 走信任未就绪分支（守卫语义与 Deferred 一致）
        var tr = new BridgeTrust.TrustResult("NoBundle", "detail");
        Assert.False(tr.IsOk);
    }

    [Fact]
    public void EnsureRecovered_NeverRun_RunsEnsureTrusted_NoBundlePath()
    {
        // 测试进程从未跑过启动期 EnsureTrusted（LastResult=null）→ EnsureRecovered 触发真跑；
        // 测试环境 server 测试目录无 bundle → 落 NoBundle（不触注册表/进程扫描），验证防重置位前的路径
        var before = BridgeTrust.LastResult;
        var r1 = BridgeTrust.EnsureRecovered();
        Assert.NotNull(r1);
        // 二次调用防重短路——返回同一实例（无论首次结果是什么）
        var r2 = BridgeTrust.EnsureRecovered();
        Assert.Same(r1, r2);
        _ = before; // 记录但不断言（测试执行顺序不可假定）
    }

    [Fact]
    public void Deferred_Summary_CarriesManualGuide()
    {
        // Deferred 文案必须保留手动路径指引（B-17：用户可见文案带完整补救动作）
        var tr = new BridgeTrust.TrustResult("Deferred", "acad.exe running");
        Assert.Contains("受信任的位置", tr.Summary);
        Assert.Contains("重新触发连接器", tr.Summary);
    }

    [Fact]
    public void TrustResult_IsOk_Whitelist_ExcludesDeferredAndNoBundle()
    {
        // IsOk 白名单锁死：Trusted/AlreadyTrusted/SecureLoadOff 之外的态都不算就绪
        //（Deferred/NoBundle/NoProfile/Failed 都会触发 recovery 的信任未就绪分支）
        Assert.True(new BridgeTrust.TrustResult("Trusted", "").IsOk);
        Assert.True(new BridgeTrust.TrustResult("AlreadyTrusted", "").IsOk);
        Assert.True(new BridgeTrust.TrustResult("SecureLoadOff", "").IsOk);
        foreach (var a in new[] { "Deferred", "NoBundle", "NoProfile", "Failed" })
            Assert.False(new BridgeTrust.TrustResult(a, "").IsOk);
    }
}
