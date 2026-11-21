# -*- coding: utf-8 -*-
# T2c 验证：回滚后 query 全量 count（Abort 撤 4 条线——entity_count 回落）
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
    "id": "t2-verify",
    "cmd": "query_entities",
    "auth_token": "cad-mcp-acad25",
    "params": {"limit": 10},
    "target": {"protocol": 1, "pid": int(pid), "process_start_utc": "2026-11-21T04:00:00Z", "document_id": "b3-test.dwg"},
}
with open('tests/batch-frame.json', 'w', encoding='utf-8') as f:
    f.write(json.dumps(frame_obj))

cs = '''using System;
using CadMcp.Shared.Envelope;
var client = new System.IO.Pipes.NamedPipeClientStream(".", "cad-mcp-cad-mcp-acad25",
    System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.Asynchronous);
client.Connect(30000);
var framing = new Framing();
var frame = File.ReadAllText(@"<local-path>");
framing.WriteLine(client, frame);
var resp = framing.ReadLine(client);
File.WriteAllText(@"<local-path>", resp ?? "NULL");
Console.WriteLine("saved");
client.Dispose();
'''
with open('tests/DemoRunner/Program.cs', 'w', encoding='utf-8') as f:
    f.write(cs)
print('验证帧就绪')
