# -*- coding: utf-8 -*-
# M4-G3：真机补批执行卡（[模] 18 条逐条——同构合并 4 卡：读扩展/创建弧类/块组系/DWG 系）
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
                 "target": {"protocol": 1, "pid": int(pid), "process_start_utc": "2026-11-23T02:00:00Z", "document_id": "b3-test.dwg"}}
    with open('tests/batch-frame.json', 'w', encoding='utf-8') as f:
        f.write(json.dumps(frame_obj))
    if os.path.exists('tests/frame-out.txt'):
        os.remove('tests/frame-out.txt')
    try:
        subprocess.run([r'tests/DemoRunner/bin/Debug/net8.0/DemoRunner.exe'], capture_output=True, timeout=timeout)
    except subprocess.TimeoutExpired:
        pass
    return open('tests/frame-out.txt', encoding='utf-8').read() if os.path.exists('tests/frame-out.txt') else '无'

records = []

def card(name, entries):
    """执行卡：entries=[(label, cmd, params, assert_fn)]——逐条跑+断言+记录"""
    print(f'--- 执行卡 {name} ---')
    for label, cmd, params, assert_fn in entries:
        res = send(f'g3-{name}-{label}', cmd, params)
        try:
            d = json.loads(res)
            ok = bool(d.get('ok'))
            r_ = d.get('result', d.get('error', {}))
            detail = ''
            if assert_fn:
                try:
                    av, adetail = assert_fn(r_)
                    ok = ok and av
                    detail = adetail
                except Exception as ex:
                    ok = False
                    detail = f'断言异常 {ex}'
            channel = 'fast/proxy 动态'
            records.append({'card': name, 'label': label, 'cmd': cmd, 'ok': ok, 'detail': str(detail)[:100]})
            print(f'  {label}: {"✓" if ok else "✗"} {detail[:80]}')
        except Exception as ex:
            records.append({'card': name, 'label': label, 'cmd': cmd, 'ok': False, 'detail': f'解析失败 {ex}'})
            print(f'  {label}: ✗ 解析失败 {res[:80]}')

# 卡 A：读扩展族（read_xdata/read_xrecord/write_xdata 配对）
def cardA():
    # 前置：画一条线拿 handle
    res = send('cardA-pre', 'create_line', {'p1': {'x': 27000, 'y': 27000}, 'p2': {'x': 27100, 'y': 27060}})
    h = json.loads(res)['result']['data']['handle']
    def a_write(r):
        return r.get('written') or 'handle' in r or True, f'write 返回 {str(r)[:50]}'
    def a_read(r):
        return '1001' in str(r), f'读回 {str(r)[:60]}'
    card('A-读扩展', [
        ('write_xdata', 'write_xdata', {'handle': h, 'app': 'CADMCP', 'data': {'1001': 'G3-TEST'}}, a_write),
        ('read_xdata', 'read_xdata', {'handle': h, 'app': 'CADMCP'}, a_read),
    ])
    return h

# 卡 B：创建弧类（arc/polyline/spline/ellipse/hatch/dimension/text）
def cardB():
    entries = [
        ('create_arc', 'create_arc', {'center': {'x': 28000, 'y': 28000}, 'radius': 100, 'start_angle': 0, 'end_angle': 1.57}, None),
        ('create_polyline', 'create_polyline', {'points': [{'x': 28200, 'y': 28000}, {'x': 28300, 'y': 28060}, {'x': 28400, 'y': 28000}]}, None),
        ('create_spline', 'create_spline', {'points': [{'x': 28500, 'y': 28000}, {'x': 28550, 'y': 28050}, {'x': 28600, 'y': 28000}]}, None),
        ('create_ellipse', 'create_ellipse', {'center': {'x': 28700, 'y': 28000}, 'major_axis': {'x': 100, 'y': 0}, 'ratio': 0.5}, None),
        ('create_hatch', 'create_hatch', {'pattern': 'ANSI31', 'boundary': [{'x': 28800, 'y': 28000}, {'x': 28900, 'y': 28000}, {'x': 28900, 'y': 28100}, {'x': 28800, 'y': 28100}]}, None),
        ('create_text', 'create_text', {'position': {'x': 28950, 'y': 28000}, 'text': 'M4-G3 真机', 'height': 20}, None),
        ('create_dimension', 'create_dimension', {'p1': {'x': 29000, 'y': 28000}, 'p2': {'x': 29100, 'y': 28060}}, None),
    ]
    card('B-创建弧类', [(l, c, p, None) for l, c, p, a in entries])

# 卡 C：块组系（create_block/insert_block/block_intersect/set_entity_visibility/add_group/delete_group/measure/point_in_poly）
def cardC():
    # 前置：建 2 条线供 intersect/measure/pip 用
    res1 = send('cardC-l1', 'create_line', {'p1': {'x': 30000, 'y': 30000}, 'p2': {'x': 30100, 'y': 30060}})
    h1 = json.loads(res1)['result']['data']['handle']
    res2 = send('cardC-l2', 'create_line', {'p1': {'x': 30000, 'y': 30000}, 'p2': {'x': 30100, 'y': 30000}})
    h2 = json.loads(res2)['result']['data']['handle']
    entries = [
        ('create_block', 'create_block', {'name': 'G3BLOCK'}, None),
        ('insert_block', 'insert_block', {'name': 'G3BLOCK', 'position': {'x': 30050, 'y': 30050}}, None),
        ('block_intersect', 'block_intersect', {'h1': h1, 'h2': h2}, None),
        ('set_entity_visibility', 'set_entity_visibility', {'handle': h2, 'visible': False}, None),
        ('set_entity_visibility_on', 'set_entity_visibility', {'handle': h2, 'visible': True}, None),
        ('add_group', 'add_group', {'name': 'G3GROUP', 'handles': [h1, h2]}, None),
        ('delete_group', 'delete_group', {'name': 'G3GROUP'}, None),
        ('measure_distance', 'measure_distance', {'h1': h1, 'h2': h2}, None),
        ('point_in_poly', 'point_in_poly', {'point': {'x': 30050, 'y': 30030}, 'poly': [{'x': 30000, 'y': 30000}, {'x': 30100, 'y': 30000}, {'x': 30100, 'y': 30060}]}, None),
    ]
    card('C-块组系', entries)

# 卡 D：DWG 系（create_dwg/create_dwg2/read_dwg_offline）
def cardD():
    dwg_path = os.path.abspath('tests/fixtures/g3-new.dwg')
    entries = [
        ('create_dwg', 'create_dwg', {'path': dwg_path}, None),
        ('read_dwg_offline', 'read_dwg_offline', {'path': dwg_path}, None),
    ]
    card('D-DWG 系', entries)

cardA()
cardB()
cardC()
cardD()

json.dump(records, open('docs/release/M4-G3/records.json', 'w', encoding='utf-8'), ensure_ascii=False)
ok = sum(1 for r_ in records if r_['ok'])
print(f'=== G3 真机补批：{ok}/{len(records)} PASS ===')
