# -*- coding: utf-8 -*-
# B-1/B-2 真机检查执行（合并会话）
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

def make_frame(frame_id, cmd, params):
    frame_obj = {"id": frame_id, "cmd": cmd, "auth_token": "cad-mcp-acad25",
                 "params": params,
                 "target": {"protocol": 1, "pid": int(pid), "process_start_utc": "2026-11-21T07:00:00Z", "document_id": "b3-test.dwg"}}
    with open('tests/batch-frame.json', 'w', encoding='utf-8') as f:
        f.write(json.dumps(frame_obj))

def send(timeout=120):
    if os.path.exists('tests/frame-out.txt'): os.remove('tests/frame-out.txt')
    try:
        subprocess.run([r'tests/DemoRunner/bin/Debug/net8.0/DemoRunner.exe'], capture_output=True, timeout=timeout)
    except subprocess.TimeoutExpired: pass
    return open('tests/frame-out.txt', encoding='utf-8').read() if os.path.exists('tests/frame-out.txt') else '无'

results = {}

# B1.2 通道三态：帧 1 快路径
make_frame('b1-base', 'query_entities', {'limit': 1})
d = json.loads(send())
results['B1.2_快路径'] = d['result']['_target']['entity_count']
print(f'B1.2 快路径: {results["B1.2_快路径"]}（Idle 活——走队列）')

# B1.3/B1.5 代理事务+失败传播：代理通道（已死）注入非法参数
make_frame('b1-bad', 'batch_execute', {"ops": [{"cmd": "create_line", "params": {}}]})
d = json.loads(send(timeout=30))
# 第一次 batch 会挂起队列→标记→异常
print(f'B1.5 首帧异常: {d.get("error", {}).get("code", "ok")}')
# 重发走代理
make_frame('b1-bad2', 'batch_execute', {"ops": [{"cmd": "create_line", "params": {}}]})
d = json.loads(send(timeout=60))
r_ = d.get('result', {}).get('batch', d.get('result', {}))
print(f'B1.5 代理失败传播: {json.dumps(r_, ensure_ascii=False)[:180]}')
results['B1.5_失败传播'] = d.get('error', {}).get('code') or 'paused'

# B2.1 三选项回执字段——rollback
ops = []
for i in range(3):
    if i == 1:
        ops.append({"cmd": "modify_entity", "params": {"handle": "FFFF00", "layer": "E-TEST"}})
    else:
        x = 21000 + i * 150
        ops.append({"cmd": "create_line", "params": {"p1": {"x": x, "y": 21000}, "p2": {"x": x + 100, "y": 21060}}})
make_frame('b2-batch', 'batch_execute', {"ops": ops})
d = json.loads(send(timeout=30))
batch = d['result'].get('batch', d.get('result', {}))
print(f'B2.1 暂停: {batch.get("status")} bid={batch.get("batch_id")}')
bid = batch.get('batch_id')
# 字段核对（§6.2 规范）
fields_ok = all(k in batch for k in ['batch_id', 'failed', 'options', 'cost_notice', 'remaining'])
results['B2.1_回执字段'] = '✓ 全齐' if fields_ok else '✗ 缺字段'
print(f'B2.1 回执字段: {results["B2.1_回执字段"]}（batch_id/failed/options/cost_notice/remaining）')

# B2.3 幂等：回退两次
make_frame('b2-rollback1', 'resume_batch', {'batch_id': bid, 'decision': 'rollback'})
d = json.loads(send(timeout=90))
r1 = d.get('result', d.get('error', {}))
print(f'B2.3 第一次 rollback: {json.dumps(r1, ensure_ascii=False)[:150]}')
make_frame('b2-rollback2', 'resume_batch', {'batch_id': bid, 'decision': 'rollback'})
d = json.loads(send(timeout=60))
r2 = d.get('error', {})
results['B2.3_幂等'] = r2.get('code', '?')
print(f'B2.3 第二次 rollback: {r2.get("code", "?")}（预期 BATCH_ALREADY_RESOLVED）')

json.dump(results, open('tests/bcheck-results.json', 'w'))
print('B-1/B-2 批次 1 完成')
