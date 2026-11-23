using CadMcp.Server.Config;
using CadMcp.Server.Discovery;
using Xunit;

namespace CadMcp.Tests;

public class ProbeLiveTests
{
    [Fact]
    public void ListAvailable_Live()
    {
        var cfg = DwgMcpConfig.Load(new string[0]);
        var r = new TargetResolver(cfg.DiscoveryDir);
        var list = r.ListAvailable();
        Assert.True(list.Count > 0, $"ListAvailable={list.Count}——discoveryDir={cfg.DiscoveryDir}");
        var res = r.Resolve("latest");
        Assert.True(res.Ok, $"Resolve latest 失败: {res.Error}");
    }
}
