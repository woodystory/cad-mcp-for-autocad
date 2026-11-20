using System;
using System.Linq;
using CadMcp.Bridge.Transport;

var pipe = "cad-mcp-cad-mcp-acad25";
var client = new System.IO.Pipes.NamedPipeClientStream(".", pipe,
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
client.Connect(10000);
var framing = new Framing();

// 连发 3 帧 = 3 个独立事务（每帧一个）
var coords = new[] { (200, 10, 300, 60), (200, 80, 300, 130), (200, 150, 300, 200) };
for (var i = 0; i < 3; i++)
{
    var (x1, y1, x2, y2) = coords[i];
    var f = """{"id":"c5-multi-IDX","cmd":"create_line","auth_token":"cad-mcp-acad25","params":{"p1":{"x":X1,"y":Y1},"p2":{"x":X2,"y":Y2}},"target":{"protocol":1,"pid":35084,"process_start_utc":"2026-11-20T01:00:00Z","document_id":"Drawing1"}}"""
        .Replace("IDX", (i + 2).ToString()).Replace("X1", x1.ToString()).Replace("Y1", y1.ToString())
        .Replace("X2", x2.ToString()).Replace("Y2", y2.ToString());
    framing.WriteLine(client, f);
    var resp = framing.ReadLine(client);
    Console.WriteLine($"线{i + 1}: {resp}");
}
client.Dispose();
