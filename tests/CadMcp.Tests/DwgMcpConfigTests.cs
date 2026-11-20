using CadMcp.Server.Config;
using Xunit;

namespace CadMcp.Tests;

/// <summary>M2.0-D1 运行配置三层装载（V7）——CLI>env>文件 + 预算校验</summary>
public class DwgMcpConfigTests : IDisposable
{
    private readonly List<string> _envCleanup = new();

    private void SetEnv(string k, string v)
    {
        Environment.SetEnvironmentVariable(k, v);
        _envCleanup.Add(k);
    }

    public void Dispose()
    {
        foreach (var k in _envCleanup) Environment.SetEnvironmentVariable(k, null);
    }

    [Fact]
    public void File_Only_Loads()
    {
        var tmp = Path.GetTempFileName();
        File.WriteAllText(tmp, """{"transport":"http","httpPort":9999}""");
        var cfg = DwgMcpConfig.Load([], tmp);
        Assert.Equal("http", cfg.Transport);
        Assert.Equal(9999, cfg.HttpPort);
        File.Delete(tmp);
    }

    [Fact]
    public void Env_Overrides_File()
    {
        var tmp = Path.GetTempFileName();
        File.WriteAllText(tmp, """{"transport":"http"}""");
        SetEnv("DWGMCP_TRANSPORT", "stdio");
        var cfg = DwgMcpConfig.Load([], tmp);
        Assert.Equal("stdio", cfg.Transport);            // env > 文件
        File.Delete(tmp);
    }

    [Fact]
    public void Cli_Overrides_Env()
    {
        var tmp = Path.GetTempFileName();
        File.WriteAllText(tmp, """{"transport":"http"}""");
        SetEnv("DWGMCP_TRANSPORT", "stdio");
        var cfg = DwgMcpConfig.Load(["--transport", "http"], tmp);
        Assert.Equal("http", cfg.Transport);             // CLI > env > 文件
        File.Delete(tmp);
    }

    [Fact]
    public void Budget_OutOfRange_Throws()
    {
        var cfg = new DwgMcpConfig { ResponseBudgetBytes = 20_000_000 };
        Assert.Throws<InvalidOperationException>(() => cfg.ValidateResponseBudget());
        var ok = new DwgMcpConfig { ResponseBudgetBytes = 1_500_000 };
        ok.ValidateResponseBudget();                     // 合法值不抛
    }

    [Fact]
    public void Defaults_ReadOnly_True_SendCode_False()
    {
        var cfg = DwgMcpConfig.Load([], null);
        Assert.True(cfg.ReadOnlyPolicy);                 // C 用例期只读默认
        Assert.False(cfg.SendCodeEnabled);               // send_code 恒关
        Assert.Equal(["2025", "2026"], cfg.SupportedVersions);
    }
}
