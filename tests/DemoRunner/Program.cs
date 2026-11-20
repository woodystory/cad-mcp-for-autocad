using System;
using CadMcp.Shared.Envelope;

var pipe = "cad-mcp-cad-mcp-acad25";
var client = new System.IO.Pipes.NamedPipeClientStream(".", pipe,
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
client.Connect(15000);
var framing = new Framing();
var f = """{"id":"e0-full-v3","cmd":"extract_device_list","auth_token":"cad-mcp-acad25","params":{},"target":{"protocol":1,"pid":6512,"process_start_utc":"2026-11-20T15:38:00Z","document_id":"U1"}}""";
framing.WriteLine(client, f);
var resp = framing.ReadLine(client);
File.WriteAllText(@"<local-path>", resp ?? "");
Console.WriteLine("extract saved: " + (resp?.Length ?? 0) + " chars");
client.Dispose();
