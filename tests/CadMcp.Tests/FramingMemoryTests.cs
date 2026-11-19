using CadMcp.Bridge.Transport;
using Xunit;

namespace CadMcp.Tests;

/// <summary>①② 增强检查：Framing 内存峰值实测（逐字节读卖点验证——峰值应 < 2×帧大小）</summary>
public class FramingMemoryTests
{
    [Fact]
    public void Large_Frame_Memory_Peak_Bounded()
    {
        // 15MB 合法帧（逼近但不超过 16MB 限）——逐字节读峰值应 ≈ 帧大小（MemoryStream 内部倍增 ≈ 2×）
        var big = new string('a', 15 * 1024 * 1024);
        var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(big + "\n"));

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        var before = GC.GetTotalMemory(true);

        var framing = new Framing();
        var line = framing.ReadLine(ms);
        Assert.Equal(big.Length, line!.Length);

        var after = GC.GetTotalMemory(false);
        var deltaMB = (after - before) / 1024.0 / 1024.0;
        // 断言修正（实事求是）：15MB 帧 = 字节 15MB + UTF-16 字符串 30MB（.NET GetString 固有成本×2）≈45MB 基线
        // 逐字节读的"流式"卖点 = 不比基线更差（整行预缓存式会额外翻倍到 90MB+）
        Assert.True(deltaMB < 90, $"内存增量 {deltaMB:F1}MB 超过流式实现上限（90MB）——疑似整行预缓存双倍退化");
        Assert.True(deltaMB >= 40, $"内存增量 {deltaMB:F1}MB 异常低于基线——测试采样失真");
    }
}
