using System;
using CadMcp.Shared.Envelope;

var pid = 9844;
var client = new System.IO.Pipes.NamedPipeClientStream(".", "cad-mcp-cad-mcp-acad25",
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
client.Connect(15000);
var framing = new Framing();
var frame = "{\"id\":\"b1\",\"cmd\":\"health\",\"auth_token\":\"cad-mcp-acad25\",\"params\":{},\"target\":{\"protocol\":1,\"pid\":" + pid + ",\"process_start_utc\":\"2026-11-20T16:45:00Z\",\"document_id\":\"U1\"}}";
framing.WriteLine(client, frame);
var resp = framing.ReadLine(client);
var text = resp ?? "NULL";
File.AppendAllText(@"<local-path>", text);
Console.WriteLine("saved");
client.Dispose();
