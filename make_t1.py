# -*- coding: utf-8 -*-
# T1：正确性——批量改层 100 条线（先建 100 个新线改层，避免碰 b3 前面画的）
import json
import subprocess
import os

pid = None
r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
for row in r.stdout.decode('gbk', errors='ignore').split('\n'):
    parts = [p.strip().strip('"') for p in row.split('","')]
    if parts and 'acad.exe' in parts[0].lower():
        pid = parts[1]

# 100 条新线（不同网格避免与 T0 重叠）——两步：
# 步 1：batch 建 100 条线（右半区 x=3000+）→ 记录 handles
# 步 2：batch modify_entity 100 个 handle 改层 E-TEST → 断言
def make_batch(ops, frame_id):
    frame_obj = {
        "id": frame_id,
        "cmd": "batch_execute",
        "auth_token": "cad-mcp-acad25",
        "params": {"ops": ops},
        "target": {"protocol": 1, "pid": int(pid), "process_start_utc": "2026-11-21T04:00:00Z", "document_id": "b3-test.dwg"},
    }
    return json.dumps(frame_obj)

# 步 1 ops
ops1 = []
for i in range(100):
    x = 3000 + (i % 10) * 150
    y = 3000 + (i // 10) * 150
    ops1.append({"cmd": "create_line", "params": {"p1": {"x": x, "y": y}, "p2": {"x": x + 100, "y": y + 60}}})
with open('tests/batch-frame.json', 'w', encoding='utf-8') as f:
    f.write(make_batch(ops1, 't1-create'))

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
print(f'T1 步 1 就绪（pid {pid}）')
