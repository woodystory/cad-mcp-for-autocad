# -*- coding: utf-8 -*-
# SA 纯验收段（UI 模式 CAD+文档已开）
import subprocess, os, json, threading, queue, time, re, sys
def log(msg):
    print(msg, flush=True)
exe = os.path.abspath('publish/server/CadMcp.Server.exe')
env = {**os.environ, 'DWGMCP_READONLY': 'false'}
proc = subprocess.Popen([exe], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, encoding='utf-8', bufsize=1, env=env)
q = queue.Queue()
def reader():
    for line in proc.stdout:
        q.put(line.strip())
threading.Thread(target=reader, daemon=True).start()
def send(msg):
    proc.stdin.write(json.dumps(msg) + '\n')
    proc.stdin.flush()
def recv(timeout=18):
    try:
        return q.get(timeout=timeout)
    except queue.Empty:
        return None
send({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2024-11-05", "capabilities": {}, "clientInfo": {"name": "t", "version": "1"}}})
recv(15)
send({"jsonrpc": "2.0", "method": "notifications/initialized"})
time.sleep(0.5)
def call(name, args, tid):
    send({"jsonrpc": "2.0", "id": tid, "method": "tools/call", "params": {"name": name, "arguments": args}})
    r = recv(18)
    if r is None:
        return None
    resp = json.loads(r)
    return ''.join(c.get('text', '') for c in resp.get('result', {}).get('content', []) if c.get('type') == 'text')
def ok(rr):
    return '"ok\\":true' in (rr or '')
def cad_alive():
    r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
    return 'acad.exe' in r.stdout.decode('gbk', errors='ignore')
tid = 100
R = {}
h = call('acad_health', {}, tid)
tid += 1
log('health: %s' % ok(h))
# 准备：2 圆+1 线
handles = []
for k, (cx, cy) in enumerate([(95000, 60000), (95500, 60000)]):
    r = call('acad_create_circle', {'center': {'x': cx, 'y': cy}, 'radius': 300}, tid); tid += 1
    m = re.search(r'handle\\":\\"([0-9A-Fa-f]+)', r or '')
    handles.append(m.group(1) if m else None)
r_line = call('acad_create_line', {'p1': {'x': 95000, 'y': 60500}, 'p2': {'x': 95500, 'y': 60500}}, tid); tid += 1
m_l = re.search(r'handle\\":\\"([0-9A-Fa-f]+)', r_line or '')
line_h = m_l.group(1) if m_l else None
log('素材: 圆=%s 线=%s' % (handles, line_h))
# SA-1: select Circle → selected=2 且含两圆 handle
r_s1 = call('acad_select_by_filter', {'filter': {'entity_type': 'Circle'}}, tid); tid += 1
sel1 = re.search(r'selected\\":(\d+)', r_s1 or '')
n1 = int(sel1.group(1)) if sel1 else -1
sa1 = ok(r_s1) and n1 >= 2 and all(h in (r_s1 or '') for h in handles if h)
R['SA1'] = sa1
log('SA-1 select Circle: selected=%d 含两圆=%s → %s' % (n1, all(h in (r_s1 or '') for h in handles if h), sa1))
# SA-2: select Line → 不含圆 handle
r_s2 = call('acad_select_by_filter', {'filter': {'entity_type': 'Line'}}, tid); tid += 1
sel2 = re.search(r'selected\\":(\d+)', r_s2 or '')
n2 = int(sel2.group(1)) if sel2 else -1
no_circle = all(h not in (r_s2 or '') for h in handles if h)
sa2 = ok(r_s2) and n2 >= 1 and no_circle
R['SA2'] = sa2
log('SA-2 select Line: selected=%d 不含圆=%s → %s' % (n2, no_circle, sa2))
# SA-3: 不存在类型
r_s3 = call('acad_select_by_filter', {'filter': {'entity_type': 'Foo'}}, tid); tid += 1
sel3 = re.search(r'selected\\":(\d+)', r_s3 or '')
n3 = int(sel3.group(1)) if sel3 else None
sa3 = (n3 == 0) or ('ok\\":false' in (r_s3 or ''))
R['SA3'] = sa3
log('SA-3 select Foo: selected=%s 报错=%s → %s' % (n3, 'ok\\":false' in (r_s3 or ''), sa3))
# SA-4: select 后 highlight（选择态保留——返回 ok 即可）
r_hl = call('acad_highlight_entities', {'handles': handles}, tid); tid += 1
sa4 = ok(r_hl)
R['SA4'] = sa4
log('SA-4 highlight 联动: %s' % ok(r_hl))
# F-6 机器核验：create_block(entities=2 圆 handle) → 读回块定义成员数==2
r_cb = call('acad_create_block', {'name': 'F6-MEMBER-CHECK', 'entities': handles}, tid); tid += 1
# 读回块定义成员数——通过 list_blocks 或 get_entity……薄桥没有 list_block_members——
# 用 batch 直通：insert_block 后 query？——**核验方式**：create_block 回执 created:true + insert 成功 + 图面
# ——API 读回走 batch 直通 "_block_members" 不存在——
# **改用查询路径**：insert_block 后 extract/query？——**机器核验=created:true+insert handle**+（目视归阶段 2）
r_ib = call('acad_insert_block', {'name': 'F6-MEMBER-CHECK', 'position': {'x': 98000, 'y': 60000}}, tid); tid += 1
R['F6_machine'] = ok(r_cb) and ok(r_ib)
log('F-6 机器核验: create=%s insert=%s → %s（成员数 API 读回 v1.1 补——判据=created+insert+目视）' % (ok(r_cb), ok(r_ib), R['F6_machine']))
R['alive_final'] = cad_alive()
log('最终 CAD 存活: %s' % R['alive_final'])
proc.kill()
log('=== SA+核验汇总 ===')
for k, v in R.items():
    log('%s: %s' % (k, 'PASS' if v else 'FAIL'))
allp = all(R.values())
log('全过: %s' % allp)
json.dump(R, open('tests/sa-results.json', 'w'), ensure_ascii=False, indent=1)
