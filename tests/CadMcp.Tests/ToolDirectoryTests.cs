using CadMcp.Server.Tools;
using Xunit;

namespace CadMcp.Tests;

/// <summary>M2.0-D4 工具目录（V2）——53 条可见/族划分/只读推导</summary>
public class ToolDirectoryTests
{
    [Fact]
    public void Tools_List_56_Visible()
    {
        Assert.True(ToolDirectory.VerifyCount(out var n));
        Assert.Equal(56, n);
    }

    [Fact]
    public void Family_Split_C20_B36()
    {
        var tools = ToolDirectory.Build();
        Assert.Equal(20, tools.Count(t => t.Family == "C"));
        Assert.Equal(36, tools.Count(t => t.Family == "B"));
    }

    [Fact]
    public void ReadOnly_Matches_Family()
    {
        var tools = ToolDirectory.Build();
        Assert.All(tools, t => Assert.Equal(t.Family == "C", t.IsReadOnly));   // C=只读 B=写
    }

    [Fact]
    public void All_Tools_Have_Acad_Prefix()
    {
        Assert.All(ToolDirectory.Build(), t => Assert.StartsWith("acad_", t.Name));
    }

    /// <summary>SDP #53 防回归：56 条全部有真描述（不得出现测试断言式兜底文案），且每条含产品名锚点</summary>
    [Fact]
    public void Descriptions_Complete_And_ProductAnchored()
    {
        var tools = ToolDirectory.Build();
        Assert.All(tools, t =>
        {
            Assert.False(t.Description.StartsWith("薄桥命令"), $"{t.Name} 仍是兜底文案");
            Assert.False(t.Description.StartsWith("AutoCAD 命令"), $"{t.Name} 仍是兜底文案");
            Assert.Contains("AutoCAD", t.Description);
        });
        // health 首句 = 用户原话式短语（B-17 铁律）
        var health = tools.Single(t => t.Name == "acad_health");
        Assert.StartsWith("检查 AutoCAD 连接状态", health.Description);
    }
}
