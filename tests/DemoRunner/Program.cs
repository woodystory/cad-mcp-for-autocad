using System;
using System.Linq;
using CadMcp.Bridge.Transport;

var pipe = "cad-mcp-cad-mcp-acad25";   // endpoint（发现文件核验一致）
var client = new System.IO.Pipes.NamedPipeClientStream(".", pipe,
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
Console.WriteLine($"连接 {pipe} ...");
client.Connect(10000);
Console.WriteLine("已连接");

var framing = new Framing();

// 帧 1：health（读命令·无门牌）——预期进分流→NotImpl 占位
var f1 = """{"id":"r1","cmd":"health","auth_token":"cad-mcp-acad25"}""";
Console.WriteLine("发帧1 (health): " + f1);
framing.WriteLine(client, f1);
var r1 = framing.ReadLine(client);
Console.WriteLine("响应1: " + r1);
Console.WriteLine();

// 帧 2：create_line 真画线（全参数+target）
var f2 = """{"id":"r2","cmd":"create_line","auth_token":"cad-mcp-acad25","params":{"p1":{"x":0,"y":0},"p2":{"x":100,"y":50}},"target":{"protocol":1,"pid":33344,"process_start_utc":"2026-11-19T14:22:00Z","document_id":"Drawing1"}}""";
Console.WriteLine("发帧2 (create_line 真画线): " + f2);
framing.WriteLine(client, f2);
var r2 = framing.ReadLine(client);
Console.WriteLine("响应2: " + r2);

client.Dispose();
