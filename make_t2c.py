# -*- coding: utf-8 -*-
# T2c：选①回滚（Abort 共享事务）→ 图回初始指纹验证
import json
import subprocess
import os

pid = None
r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
for row in r.stdout.decode('gbk', errors='ignore').split('\n'):
    parts = [p.strip().strip('"') for p in row.split('","')]
    if parts and 'acad.exe' in parts[0].lower():
        pid = parts[1]

state = json.load(open('tests/t2-state.json'))
batch_id = state['batch_id']
# 回退前 entity_count（query_entities 全量 count）
frame_obj = {
    "id": "t2-rollback",
    "cmd": "resume_batch",
    "auth_token": "cad-mcp-acad25",
    "params": {"batch_id": batch_id, "decision": "rollback"},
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
print(f'T2c 回退帧就绪（batch_id={batch_id}）')
