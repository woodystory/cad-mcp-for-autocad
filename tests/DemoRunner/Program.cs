using System;
using CadMcp.Shared.Envelope;

var pipe = "cad-mcp-cad-mcp-acad25";
var client = new System.IO.Pipes.NamedPipeClientStream(".", pipe,
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
client.Connect(15000);
var framing = new Framing();
var f = """{"id":"probe-entity","cmd":"get_entity","auth_token":"cad-mcp-acad25","params":{"handle":"E16B7"},"target":{"protocol":1,"pid":6512,"process_start_utc":"2026-11-20T15:38:00Z","document_id":"U1"}}""";
framing.WriteLine(client, f);
var resp = framing.ReadLine(client);
Console.WriteLine("get_entity 回执: " + resp);
client.Dispose();
