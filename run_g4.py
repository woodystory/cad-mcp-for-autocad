# -*- coding: utf-8 -*-
# G4.1 真机验证：代理通道 _target 恢复（强制代理模式——MainChannelDead 标记后重发）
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
subprocess.run(['dotnet', 'build', 'tests/DemoRunner'], capture_output=True, timeout=90)

def send(frame_id, cmd, params, timeout=60):
    frame_obj = {"id": frame_id, "cmd": cmd, "auth_token": "cad-mcp-acad25",
                 "params": params,
                 "target": {"protocol": 1, "pid": int(pid), "process_start_utc": "2026-11-23T01:00:00Z", "document_id": "b3-test.dwg"}}
    with open('tests/batch-frame.json', 'w', encoding='utf-8') as f:
        f.write(json.dumps(frame_obj))
    if os.path.exists('tests/frame-out.txt'):
        os.remove('tests/frame-out.txt')
    try:
        subprocess.run([r'tests/DemoRunner/bin/Debug/net8.0/DemoRunner.exe'], capture_output=True, timeout=timeout)
    except subprocess.TimeoutExpired:
        pass
    return open('tests/frame-out.txt', encoding='utf-8').read() if os.path.exists('tests/frame-out.txt') else '无'

# 快路径 query（直通分支——Idle 活）
res = send('g4-fast', 'query_entities', {'limit': 1})
d = json.loads(res)
has_target_fast = '_target' in d.get('result', {})
print(f'快路径 _target: {"✓" if has_target_fast else "✗"}')

# 触发主线程死（制造一个会挂起的队列任务——发一帧后立刻发下一帧）
# 简化触发：直接连发 50 帧 fill 队列？——更直接：health 后立即超时帧
# 实用做法：确认代理路径——创建一个 job 后主线程正忙（CAD 命令中）→ 8s 超时 → 标记 → 重发走代理
# G4.1 验证目标：代理通道回执含 _target——**只要有一次走代理且带 _target 即 PASS**
# 强制走代理：发 batch 暂停→rollback 超时→重发→代理通道 query——观察 _target
ops = []
for i in range(2):
    if i == 1:
        ops.append({"cmd": "modify_entity", "params": {"handle": "FFFF00", "layer": "E-TEST"}})
    else:
        ops.append({"cmd": "create_line", "params": {"p1": {"x": 26000, "y": 26000}, "p2": {"x": 26100, "y": 26060}}})
res = send('g4-batch', 'batch_execute', {"ops": ops}, timeout=30)
d = json.loads(res)
batch = d.get('result', {}).get('batch', d.get('result', {}))
bid = batch.get('batch_id')
print(f'batch: {batch.get("status")} bid={bid}')
res = send('g4-r1', 'resume_batch', {'batch_id': bid, 'decision': 'rollback'}, timeout=30)
d = json.loads(res)
print(f'r1: {d.get("error", {}).get("code", "ok")}')
# 重发（代理通道）
res = send('g4-r2', 'resume_batch', {'batch_id': bid, 'decision': 'rollback'}, timeout=60)
d = json.loads(res)
print(f'r2(代理): {json.dumps(d.get("result", d.get("error", {})), ensure_ascii=False)[:150]}')
# 代理通道 query——验证 _target
res = send('g4-proxy-query', 'query_entities', {'limit': 1}, timeout=60)
d = json.loads(res)
r_ = d.get('result', {})
has_target_proxy = '_target' in r_
print(f'代理 query _target: {"✓ " + json.dumps(r_.get("_target", {}), ensure_ascii=False)[:120] if has_target_proxy else "✗ 缺（G4.1 未生效？）"}')
print(f'=== G4.1 真机 {"PASS" if has_target_proxy else "FAIL"} ===')
