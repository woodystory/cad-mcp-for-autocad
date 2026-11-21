# -*- coding: utf-8 -*-
# T2：原子性/暂停态——100 op 第 50 项注入非法（handle 不存在）→ 真机暂停 → 选①回滚
# 注：暂停态在共享事务版中=事务保持打开+释放锁——"图回初始指纹"的回滚走 Abort
# 先做 T2 的前置：记录当前 entity_count（基线=2448）
import json
import subprocess
import os

pid = None
r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
for row in r.stdout.decode('gbk', errors='ignore').split('\n'):
    parts = [p.strip().strip('"') for p in row.split('","')]
    if parts and 'acad.exe' in parts[0].lower():
        pid = parts[1]

# 100 op：100 条新线（右下区 x=5000+），第 50 项（index 49）=create_line 带 handle 参数（非法——create_line 无 handle 参数会忽略……）
# 更强注入：modify_entity handle="FFFF00"（不存在句柄）→ EXECUTION_ERROR
ops = []
for i in range(100):
    if i == 49:
        ops.append({"cmd": "modify_entity", "params": {"handle": "FFFF00", "layer": "E-TEST"}})
    else:
        x = 5000 + (i % 10) * 150
        y = 5000 + (i // 10) * 150
        ops.append({"cmd": "create_line", "params": {"p1": {"x": x, "y": y}, "p2": {"x": x + 100, "y": y + 60}}})

frame_obj = {
    "id": "t2-pause",
    "cmd": "batch_execute",
    "auth_token": "cad-mcp-acad25",
    "params": {"ops": ops},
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
print(f'T2 暂停帧就绪（pid {pid}·100 op·第 50 项非法）')
