# -*- coding: utf-8 -*-
# T0a：batch_execute 100 条线（10x10 网格）+ 目标层 E-TEST 制备
import json
import subprocess
import os

pid = None
r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
for row in r.stdout.decode('gbk', errors='ignore').split('\n'):
    parts = [p.strip().strip('"') for p in row.split('","')]
    if parts and 'acad.exe' in parts[0].lower():
        pid = parts[1]

# 100 op：10x10 网格线（每格 100 单位，起点 (0,0)）
ops = []
for row in range(10):
    for col in range(10):
        x0 = col * 200
        y0 = row * 200
        ops.append({"cmd": "create_line", "params": {"p1": {"x": x0, "y": y0}, "p2": {"x": x0 + 120, "y": y0 + 80}}})

frame_obj = {
    "id": "t0-build",
    "cmd": "batch_execute",
    "auth_token": "cad-mcp-acad25",
    "params": {"ops": ops},
    "target": {"protocol": 1, "pid": int(pid), "process_start_utc": "2026-11-21T04:00:00Z", "document_id": "b3-test.dwg"},
}
frame = json.dumps(frame_obj)
with open('tests/batch-frame.json', 'w', encoding='utf-8') as f:
    f.write(frame)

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
print(f'T0a 帧+探针就绪（pid {pid}·100 op）')
