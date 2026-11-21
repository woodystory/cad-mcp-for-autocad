# -*- coding: utf-8 -*-
# ②补做执行：同会话 Abort 前后 count 对比（真同源验证）
import json
import subprocess
import os

pid = None
r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
for row in r.stdout.decode('gbk', errors='ignore').split('\n'):
    parts = [p.strip().strip('"') for p in row.split('","')]
    if parts and 'acad.exe' in parts[0].lower():
        pid = parts[1]

def make_frame(frame_id, cmd, params):
    frame_obj = {"id": frame_id, "cmd": cmd, "auth_token": "cad-mcp-acad25",
                 "params": params,
                 "target": {"protocol": 1, "pid": int(pid), "process_start_utc": "2026-11-21T06:00:00Z", "document_id": "b3-test.dwg"}}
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

def send():
    if os.path.exists('tests/frame-out.txt'): os.remove('tests/frame-out.txt')
    subprocess.run(['dotnet', 'build', 'tests/DemoRunner'], capture_output=True, timeout=90)
    try:
        subprocess.run([r'tests/DemoRunner/bin/Debug/net8.0/DemoRunner.exe'], capture_output=True, timeout=120)
    except subprocess.TimeoutExpired: pass
    return open('tests/frame-out.txt', encoding='utf-8').read() if os.path.exists('tests/frame-out.txt') else '无'

# 步 1：基线 count
make_frame('v-base', 'query_entities', {'limit': 1})
d = json.loads(send())
base = d['result']['_target']['entity_count']
print(f'① Abort 前 entity_count: {base}')

# 步 2：batch 10op 第 5 项非法 → paused（4 条线在事务内未提交）
ops = []
for i in range(10):
    if i == 4:
        ops.append({"cmd": "modify_entity", "params": {"handle": "FFFF00", "layer": "E-TEST"}})
    else:
        x = 9000 + i * 150
        ops.append({"cmd": "create_line", "params": {"p1": {"x": x, "y": 9000}, "p2": {"x": x + 100, "y": 9060}}})
make_frame('v-pause', 'batch_execute', {"ops": ops})
d = json.loads(send())
batch = d['result'].get('batch', {})
print(f'② 暂停: status={batch.get("status")} completed={batch.get("completed")} batch_id={batch.get("batch_id")}')
bid = batch.get('batch_id')

# 步 3：Abort 前 count（事务保持打开——未提交的 4 条线**不在**数据库 count 中）
make_frame('v-before-abort', 'query_entities', {'limit': 1})
d = json.loads(send())
before = d['result']['_target']['entity_count']
print(f'③ Abort 前 count（未提交线不可见）: {before}')

# 步 4：Abort
make_frame('v-abort', 'resume_batch', {'batch_id': bid, 'decision': 'rollback'})
d = json.loads(send())
print(f'④ Abort 回执: {json.dumps(d["result"], ensure_ascii=False)[:150]}')

# 步 5：Abort 后 count——同源对比
make_frame('v-after', 'query_entities', {'limit': 1})
d = json.loads(send())
after = d['result']['_target']['entity_count']
print(f'⑤ Abort 后 entity_count: {after}')
print()
print(f'=== 同源判定 ===')
print(f'before={before} after={after} 差={after - before}')
print('PASS（Abort 零痕迹——同会话内 count 不变）' if before == after else f'FAIL（差 {after - before}）')
json.dump({'base': base, 'before': before, 'after': after}, open('tests/verify-result.json', 'w'))
