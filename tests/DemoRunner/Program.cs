using System;
using CadMcp.Shared.Envelope;

var pipe = "cad-mcp-cad-mcp-acad25";
var client = new System.IO.Pipes.NamedPipeClientStream(".", pipe,
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
client.Connect(10000);
var framing = new Framing();
var f = """{"id":"x1-health","cmd":"health","auth_token":"cad-mcp-acad25","params":{},"target":{"protocol":1,"pid":29384,"process_start_utc":"2026-11-20T12:05:54Z","document_id":"D"}}""";
framing.WriteLine(client, f);
var resp = framing.ReadLine(client);
Console.WriteLine("health 回执: " + resp);
client.Dispose();
