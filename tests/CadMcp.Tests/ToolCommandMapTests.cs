using CadMcp.Bridge.Commands;
using CadMcp.Server.Dispatch;
using Xunit;
using System.Linq;

namespace CadMcp.Tests;

/// <summary>一致性测试②——映射完整性：反射扫 Map ↔ IAcadCommand.Name 逐一断言（SDP §7.3.1 契约⑤·M1.1-6）</summary>
public class ToolCommandMapTests
{
    [Fact]
    public void Map_Has_42_Entries()
    {
        Assert.Equal(42, ToolCommandMap.Map.Count);
    }

    [Fact]
    public void Every_Command_Handler_Has_A_Map_Entry()
    {
        // 反射扫 IAcadCommand 实现 → Name → 必须在 Map 的值集合里
        var handlerNames = typeof(IAcadCommand).Assembly
            .GetTypes().Where(t => typeof(IAcadCommand).IsAssignableFrom(t) && !t.IsInterface)
            .Select(t => (string)Activator.CreateInstance(t)!.GetType()
                .GetProperty("Name")!.GetValue(Activator.CreateInstance(t))!)
            .ToHashSet();
        foreach (var name in handlerNames)
            Assert.True(ToolCommandMap.Map.Values.Contains(name), $"IAcadCommand {name} 无 Map 条目");
    }

    [Fact]
    public void Every_Map_Value_Has_A_Handler()
    {
        // 反向：Map 值 → 必须有 IAcadCommand 实现
        var handlerNames = typeof(IAcadCommand).Assembly
            .GetTypes().Where(t => typeof(IAcadCommand).IsAssignableFrom(t) && !t.IsInterface)
            .Select(t => (IAcadCommand)Activator.CreateInstance(t)!)
            .Select(c => c.Name)
            .ToHashSet();
        foreach (var cmd in ToolCommandMap.Map.Values)
            Assert.True(handlerNames.Contains(cmd), $"Map 值 {cmd} 无 IAcadCommand 实现");
    }

    [Fact]
    public void CommandFor_Unknown_Tool_Returns_Null()
    {
        Assert.Null(ToolCommandMap.CommandFor("acad_not_exist"));
        Assert.Equal("create_line", ToolCommandMap.CommandFor("acad_create_line"));
    }
}
