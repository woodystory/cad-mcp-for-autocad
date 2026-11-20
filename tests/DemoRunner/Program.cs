using System;
using CadMcp.Shared.Envelope;

var pipe = "cad-mcp-cad-mcp-acad25";
var client = new System.IO.Pipes.NamedPipeClientStream(".", pipe,
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
client.Connect(15000);
var framing = new Framing();
var f = """{"id":"e0-extract","cmd":"extract_device_list","auth_token":"cad-mcp-acad25","params":{},"target":{"protocol":1,"pid":PID,"process_start_utc":"2026-11-20T13:15:00Z","document_id":"U1"}}""";
f = f.Replace("PID", "44164");
framing.WriteLine(client, f);
var resp = framing.ReadLine(client);
Console.WriteLine("extract 回执: " + (resp is null ? "NULL" : resp.Substring(0, Math.Min(2000, resp.Length))));
client.Dispose();
