using CadMcp.Bridge.Transport;

// M1.6-6 Framing 内存峰值单进程实测（#13-③）——非 xUnit 环境，GC 采样干净
Console.WriteLine("cad-mcp Framing 内存峰值实测（M1.6-6）");
Console.WriteLine($"环境: 单进程·.NET {Environment.Version}");
Console.WriteLine();

var framing = new Framing();
var sizes = new[] { 1, 5, 15 };   // MB
foreach (var mb in sizes)
{
    var big = new string('a', mb * 1024 * 1024);
    var bytes = System.Text.Encoding.UTF8.GetBytes(big + "\n");

    GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
    var before = GC.GetTotalMemory(true);

    var ms = new MemoryStream(bytes);
    var line = framing.ReadLine(ms);
    ms.Dispose();

    var after = GC.GetTotalMemory(true);
    var delta = (after - before) / 1024.0 / 1024.0;

    Console.WriteLine($"{mb}MB 帧: 读回 {line!.Length:N0} 字符 ✓ | 内存增量 {delta:F1}MB | 流式上限 {mb * 6}MB 判定: {(delta < mb * 6 ? "✓ 无退化" : "⚠ 超限")}");
    big = null; bytes = null; line = null;
}
Console.WriteLine();
Console.WriteLine("实测完成——数据供 SDP §7.1.3③ 限流设计复核");
