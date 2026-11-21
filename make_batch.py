import json
import subprocess
import os

pid = None
r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
for row in r.stdout.decode('gbk', errors='ignore').split('\n'):
    parts = [p.strip().strip('"') for p in row.split('","')]
    if parts and 'acad.exe' in parts[0].lower():
        pid = parts[1]

frame_obj = {
    "id": "batch1",
    "cmd": "batch_execute",
    "auth_token": "cad-mcp-acad25",
    "params": {
        "ops": [
            {"cmd": "create_line", "params": {"p1": {"x": 900, "y": 900}, "p2": {"x": 950, "y": 950}}},
            {"cmd": "create_circle", "params": {"center": {"x": 1000, "y": 900}, "radius": 30}},
            {"cmd": "create_text", "params": {"position": {"x": 900, "y": 830}, "text": "M3.1批量测试"}},
        ]
    },
    "target": {"protocol": 1, "pid": int(pid), "process_start_utc": "2026-11-21T04:00:00Z", "document_id": "u1-test.dwg"},
}
frame = json.dumps(frame_obj)

cs = '''using System;
using CadMcp.Shared.Envelope;

var pid = ''' + pid + ''';
var frame = File.ReadAllText(@"<local-path>");
var client = new System.IO.Pipes.NamedPipeClientStream(".", "cad-mcp-cad-mcp-acad25",
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
client.Connect(15000);
var framing = new Framing();
framing.WriteLine(client, frame);
var resp = framing.ReadLine(client);
File.WriteAllText(@"<local-path>", resp ?? "NULL");
Console.WriteLine("saved");
client.Dispose();
'''
with open('tests/DemoRunner/Program.cs', 'w', encoding='utf-8') as f:
    f.write(cs)
with open('tests/batch-frame.json', 'w', encoding='utf-8') as f:
    f.write(frame)
print('batch 帧+探针就绪（pid', pid, '）')
