# -*- coding: utf-8 -*-
# R4a 验收：batch 10op（第 5 项非法）→ paused → rollback（UNDO Back）→ 快照核对
import json
import subprocess
import os
import time

pid = None
r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
for row in r.stdout.decode('gbk', errors='ignore').split('\n'):
    parts = [p.strip().strip('"') for p in row.split('","')]
    if parts and 'acad.exe' in parts[0].lower():
        pid = parts[1]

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

def make_frame(frame_id, cmd, params):
    frame_obj = {"id": frame_id, "cmd": cmd, "auth_token": "cad-mcp-acad25",
                 "params": params,
                 "target": {"protocol": 1, "pid": int(pid), "process_start_utc": "2026-11-21T06:00:00Z", "document_id": "b3-test.dwg"}}
    with open('tests/batch-frame.json', 'w', encoding='utf-8') as f:
        f.write(json.dumps(frame_obj))

def send(timeout=120):
    if os.path.exists('tests/frame-out.txt'): os.remove('tests/frame-out.txt')
    subprocess.run(['dotnet', 'build', 'tests/DemoRunner'], capture_output=True, timeout=90)
    try:
        subprocess.run([r'tests/DemoRunner/bin/Debug/net8.0/DemoRunner.exe'], capture_output=True, timeout=timeout)
    except subprocess.TimeoutExpired: pass
    return open('tests/frame-out.txt', encoding='utf-8').read() if os.path.exists('tests/frame-out.txt') else '无'

# ①基线
make_frame('r4-base', 'query_entities', {'limit': 1})
d = json.loads(send())
base = d['result']['_target']['entity_count']
print(f'① 基线 entity_count: {base}')

# ② batch 10op 第 5 项非法
ops = []
for i in range(10):
    if i == 4:
        ops.append({"cmd": "modify_entity", "params": {"handle": "FFFF00", "layer": "E-TEST"}})
    else:
        x = 10000 + i * 150
        ops.append({"cmd": "create_line", "params": {"p1": {"x": x, "y": 10000}, "p2": {"x": x + 100, "y": 10060}}})
make_frame('r4-batch', 'batch_execute', {"ops": ops})
d = json.loads(send())
batch = d['result'].get('batch', {})
print(f'② 暂停: status={batch.get("status")} completed={batch.get("completed")} batch_id={batch.get("batch_id")}')
bid = batch.get('batch_id')

# ③ Abort 前 count
make_frame('r4-before', 'query_entities', {'limit': 1})
d = json.loads(send())
before = d['result']['_target']['entity_count']
print(f'③ Abort 前 count: {before}')

# ④ rollback（UNDO Back）
make_frame('r4-rollback', 'resume_batch', {'batch_id': bid, 'decision': 'rollback'})
d = json.loads(send())
print(f'④ 回执: {json.dumps(d["result"], ensure_ascii=False)[:200]}')
time.sleep(3)   # UNDO Back 异步执行窗口

# ⑤ 回滚后 count + 快照核对
make_frame('r4-after', 'query_entities', {'limit': 1})
d = json.loads(send())
after = d['result']['_target']['entity_count']
print(f'⑤ 回滚后 count: {after}')
print()
print('=== R4a 同源判定 ===')
print(f'before={before} after={after} 差={after - before}')
# 预期：before=base+4（4 条未提交线可见——共享事务）→ rollback UNDO Back 撤回 Mark（批量前）→ after=base
print('PASS（UNDO Back 精确撤回基线）' if after == base else f'FAIL（after={after} vs base={base}——差 {after - base}）')
json.dump({'base': base, 'before': before, 'after': after, 'batch_id': bid}, open('tests/r4-result.json', 'w'))
