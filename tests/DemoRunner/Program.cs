using System;
using System.IO;
using CadMcp.Shared.Envelope;
var client = new System.IO.Pipes.NamedPipeClientStream(".", "cad-mcp-autocad-acad25",
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
client.Connect(30000);
var framing = new Framing();
var frame = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "batch-frame.json"));
framing.WriteLine(client, frame);
var resp = framing.ReadLine(client);
File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "frame-out.txt"), resp ?? "NULL");
Console.WriteLine("saved");
client.Dispose();
