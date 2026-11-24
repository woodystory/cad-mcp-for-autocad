# -*- coding: utf-8 -*-
# 4 项判据修正复测（F7_ROLLBACK 复核/F1/F2/F3/F5 详情）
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
# F7_ROLLBACK 复测（修 handle 提取——completed_handles 扫描）
ops = [{"cmd": "create_circle", "params": {"center": {"x": 74000, "y": 60000}, "radius": 500}},
       {"cmd": "erase_entity", "params": {"handle": "FFFF01"}}]
r1 = call('acad_batch_execute', {'ops': ops}, tid)
tid += 1
b1 = None
m_bid = re.search(r'batch_id[\\":]+([A-Za-z0-9-]{8,})', r1 or '')
if m_bid:
    b1 = m_bid.group(1)
ch1 = None
i_ch = (r1 or '').find('completed_handles')
if i_ch >= 0:
    seg = (r1 or '')[i_ch:i_ch + 80]
    hexrun = ''
    for chx in seg:
        if chx in '0123456789ABCDEFabcdef':
            hexrun += chx
        else:
            if len(hexrun) >= 4:
                ch1 = hexrun
                break
            hexrun = ''
log('F7_RB 批 bid=%s 圆=%s' % (b1, ch1))
r_s1 = call('acad_resume_batch', {'batch_id': b1, 'decision': 'rollback'}, tid)
tid += 1
r_s2 = call('acad_resume_batch', {'batch_id': b1, 'decision': 'rollback'}, tid)
tid += 1
m_d = re.search(r'decision[\\":]+(\w+)', r_s2 or '')
m_er = re.search(r'erased[\\":]+(\d+)', r_s2 or '')
log('F7_RB 重发: decision=%s erased=%s' % (m_d.group(1) if m_d else '?', m_er.group(1) if m_er else '?'))
r_v = call('acad_get_entity', {'handle': ch1}, tid)
tid += 1
gone = ('未找到' in (r_v or '')) or ('ok\\":false' in (r_v or ''))
R['F7_ROLLBACK'] = {'decision': m_d.group(1) if m_d else '?', 'erased': gone, 'alive': cad_alive()}
log('F7_ROLLBACK: 圆已擦=%s CAD存活=%s' % (gone, R['F7_ROLLBACK']['alive']))
# F-1 详情
r_f1 = call('acad_intersect_with', {'block_name': '$Equip$00002649', 'target': {'x': 490912, 'y': -22498}}, tid)
tid += 1
R['F1'] = {'raw': (r_f1 or '')[:260]}
log('F-1: %s' % (r_f1 or 'NULL')[:260].replace(chr(10), ' '))
# F-2 详情
r_f2 = call('acad_set_layer_props', {'name': 'E-TEST', 'color': 2}, tid)
tid += 1
R['F2'] = {'raw': (r_f2 or '')[:260]}
log('F-2: %s' % (r_f2 or 'NULL')[:260].replace(chr(10), ' '))
# F-3 详情
r_f3 = call('acad_read_xdata', {'handle': '7367C', 'app': 'CADMCP'}, tid)
tid += 1
R['F3'] = {'raw': (r_f3 or '')[:260]}
log('F-3: %s' % (r_f3 or 'NULL')[:260].replace(chr(10), ' '))
# F-5 详情
r_f5 = call('acad_select_by_filter', {'filter': {'entity_type': 'Circle'}}, tid)
tid += 1
R['F5'] = {'raw': (r_f5 or '')[:260]}
log('F-5: %s' % (r_f5 or 'NULL')[:260].replace(chr(10), ' '))
R['alive_final'] = cad_alive()
log('最终存活: %s' % R['alive_final'])
proc.kill()
json.dump(R, open('tests/retest-4items.json', 'w'), ensure_ascii=False, indent=1)
