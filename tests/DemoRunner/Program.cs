using System;
using CadMcp.Shared.Envelope;

var pipe = "cad-mcp-cad-mcp-acad25";
var client = new System.IO.Pipes.NamedPipeClientStream(".", pipe,
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
client.Connect(10000);
var framing = new Framing();
var f = """{"id":"probe","cmd":"create_line","auth_token":"cad-mcp-acad25","params":{"p1":{"x":700,"y":700},"p2":{"x":800,"y":750}},"target":{"protocol":1,"pid":0,"process_start_utc":"2026-11-20T12:00:00Z","document_id":"D"}}""";
framing.WriteLine(client, f);
var resp = framing.ReadLine(client);
Console.WriteLine("create 回执: " + resp);
client.Dispose();
