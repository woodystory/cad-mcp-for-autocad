using System;
using CadMcp.Bridge.Transport;

var pipe = "cad-mcp-cad-mcp-acad25";
var client = new System.IO.Pipes.NamedPipeClientStream(".", pipe,
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
client.Connect(10000);
var framing = new Framing();
var f = """{"id":"t1-canvas","cmd":"create_line","auth_token":"cad-mcp-acad25","params":{"p1":{"x":500,"y":500},"p2":{"x":600,"y":550},"force_fail":true},"target":{"protocol":1,"pid":42056,"process_start_utc":"2026-11-20T07:00:00Z","document_id":"T1"}}""";
framing.WriteLine(client, f);
var resp = framing.ReadLine(client);
Console.WriteLine("D-3 response: " + resp);
client.Dispose();
