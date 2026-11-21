# -*- coding: utf-8 -*-
# T3：UNDO 语义（§6.4③）——AI 批量 Commit 后 UNDO 一次全撤
# 步 1：batch 画 5 条线（Commit）→ count+5
# 步 2：COM 发 UNDO（SendStringToExecute）→ count 回基线
import json
import subprocess
import os

pid = None
r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
for row in r.stdout.decode('gbk', errors='ignore').split('\n'):
    parts = [p.strip().strip('"') for p in row.split('","')]
    if parts and 'acad.exe' in parts[0].lower():
        pid = parts[1]

ops = []
for i in range(5):
    x = 8000 + i * 150
    ops.append({"cmd": "create_line", "params": {"p1": {"x": x, "y": 8000}, "p2": {"x": x + 100, "y": 8060}}})

frame_obj = {"id": "t3-commit", "cmd": "batch_execute", "auth_token": "cad-mcp-acad25",
             "params": {"ops": ops},
             "target": {"protocol": 1, "pid": int(pid), "process_start_utc": "2026-11-21T04:00:00Z", "document_id": "b3-test.dwg"}}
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
print('T3 步 1 就绪（5 op Commit）')
