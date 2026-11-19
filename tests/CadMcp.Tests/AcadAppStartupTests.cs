using CadMcp.Bridge.Lifecycle;
using Xunit;

namespace CadMcp.Tests;

/// <summary>M1.3-1 六步启动序断言——SDP §7.3.1 薄桥①验收（每步可达）</summary>
public class AcadAppStartupTests
{
    [Fact]
    public void Initialize_Runs_All_Six_Steps_In_Order()
    {
        var app = new AcadApp();
        app.Initialize("tok-startup-test");
        Assert.Equal(6, app.Steps.Count);
        Assert.StartsWith("step1", app.Steps[0]);
        Assert.StartsWith("step2", app.Steps[1]);
        Assert.StartsWith("step3", app.Steps[2]);
        Assert.StartsWith("step4-commands:42", app.Steps[3]);   // 42 命令反射
        Assert.StartsWith("step5", app.Steps[4]);
        Assert.StartsWith("step6", app.Steps[5]);
    }

    [Fact]
    public void BuildCommandTable_Finds_42_Commands()
    {
        var app = new AcadApp();
        Assert.Equal(42, app.BuildCommandTable());
    }
}
