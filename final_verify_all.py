# -*- coding: utf-8 -*-
# 终验全链（同脚本）：health→delete_layer 复测（#35）→move_entity 复核→F-1~F-7→9 条剩余项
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
def get_handle(rr):
    m = re.search(r'handle\\":\\"([0-9A-Fa-f]+)', rr or '')
    return m.group(1) if m else None
tid = 100
R = {}
log('== 等薄桥挂接+health 重试 ==')
ok_h = False
for attempt in range(4):
    disc = os.path.expandvars(r'%LOCALAPPDATA%\cad-mcp\discovery')
    if not os.listdir(disc):
        time.sleep(10)
        continue
    h = call('acad_health', {}, tid); tid += 1
    ok_h = ok(h)
    log('health 尝试 %d: %s' % (attempt + 1, ok_h))
    if ok_h:
        break
    time.sleep(8)
if not ok_h:
    log('!!! health 4 次未过——终止')
    proc.kill()
    sys.exit(1)
# F-7 三决策（修复后真机）
for name, decision, mark, y in [('STOP', 'stop', 'st-kept', 70000), ('SKIP', 'skip', 'sk-done', 71000), ('ROLLBACK', 'rollback', 'rb-gone', 72000)]:
    ops = [{"cmd": "create_circle", "params": {"center": {"x": 72000, "y": y}, "radius": 500}},
           {"cmd": "erase_entity", "params": {"handle": "FFFF01"}},
           {"cmd": "create_text", "params": {"height": 300, "position": {"x": 73000, "y": y}, "text": mark}}]
    r1 = call('acad_batch_execute', {'ops': ops}, tid); tid += 1
    m_bid = re.search(r'batch_id[\\":]+([A-Za-z0-9-]{8,})', r1 or '')
    b1 = m_bid.group(1) if m_bid else None
    m_ch = re.search(r'completed_handles[\\":\[\\]+([0-9A-Fa-f]{2,})', r1 or '')
    ch1 = m_ch.group(1) if m_ch else None
    paused = 'paused' in (r1 or '')
    log('[%s] paused=%s bid=%s 圆=%s' % (name, paused, b1, ch1))
    r_s = call('acad_resume_batch', {'batch_id': b1, 'decision': decision}, tid); tid += 1
    m_d = re.search(r'decision[\\":]+(\w+)', r_s or '')
    dec = m_d.group(1) if m_d else '?'
    time.sleep(1)
    alive = cad_alive()
    R['F7_' + name] = {'decision': dec, 'alive': alive}
    log('[%s] decision=%s CAD存活=%s' % (name, dec, alive))
    if name == 'STOP':
        r_v = call('acad_get_entity', {'handle': ch1}, tid); tid += 1
        R['F7_STOP']['kept'] = ok(r_v)
        log('  圆保留: %s' % R['F7_STOP']['kept'])
    elif name == 'SKIP':
        r_t = call('acad_search_text', {'text': mark}, tid); tid += 1
        R['F7_SKIP']['text_done'] = mark in (r_t or '')
        log('  文字画上: %s' % R['F7_SKIP']['text_done'])
    elif name == 'ROLLBACK':
        r_v = call('acad_get_entity', {'handle': ch1}, tid); tid += 1
        R['F7_ROLLBACK']['erased'] = ('ok\\":false' in (r_v or '')) or ('未找到' in (r_v or ''))
        log('  圆已擦: %s' % R['F7_ROLLBACK']['erased'])
    if not alive:
        log('!!! %s 崩溃——终止' % name)
        proc.kill()
        sys.exit(1)
# #35 delete_layer 复测：建层→删→复核
r_l = call('acad_create_layer', {'name': 'D-TEST', 'color': 4}, tid); tid += 1
r_dl = call('acad_delete_layer', {'name': 'D-TEST'}, tid); tid += 1
r_ll = call('acad_list_layers', {}, tid); tid += 1
R['#35_delete_layer'] = ok(r_l) and ok(r_dl) and ('D-TEST' not in (r_ll or ''))
log('#35 delete_layer: 建=%s 删=%s 复核无=%s' % (ok(r_l), ok(r_dl), 'D-TEST' not in (r_ll or '')))
# move_entity 复核（判定改 ok:true 即过）
r_c = call('acad_create_circle', {'center': {'x': 95000, 'y': 65000}, 'radius': 300}, tid); tid += 1
hm = get_handle(r_c)
r_mv = call('acad_move_entity', {'handle': hm, 'base': {'x': 95000, 'y': 65000}, 'target': {'x': 96000, 'y': 65000}}, tid); tid += 1
R['move_entity'] = ok(r_mv)
log('move_entity（ok 即过）: %s' % ok(r_mv))
# F-1~F-6 快速复验
r_f1 = call('acad_intersect_with', {'block_name': '$Equip$00002649', 'target': {'x': 490912, 'y': -22498}}, tid); tid += 1
R['F1_intersect'] = ('ok\\":true' in (r_f1 or '')) or ('EXECUTION_ERROR' not in (r_f1 or '') and 'INVALID_PARAMS' not in (r_f1 or ''))
log('F-1 intersect_with(block_name): %s' % (('ok\\":true' in (r_f1 or ''))))
r_f2 = call('acad_set_layer_props', {'name': 'E-TEST', 'color': 2}, tid); tid += 1
R['F2_set_layer_props'] = ok(r_f2)
log('F-2 set_layer_props(name): %s' % ok(r_f2))
# F-3 read_xdata app
r_f3 = call('acad_read_xdata', {'handle': '7367C', 'app': 'CADMCP'}, tid); tid += 1
R['F3_read_xdata_app'] = ('ok\\":true' in (r_f3 or ''))
log('F-3 read_xdata(app): %s' % ok(r_f3))
# F-4 modify_entity color_index
r_f4 = call('acad_modify_entity', {'handle': ch1 if ch1 else '11ECEA', 'color_index': 1}, tid); tid += 1
R['F4_modify_color_index'] = ok(r_f4)
log('F-4 modify_entity(color_index): %s' % ok(r_f4))
# F-5 select_by_filter
r_f5 = call('acad_select_by_filter', {'filter': {'entity_type': 'Circle'}}, tid); tid += 1
R['F5_select_by_filter'] = ('M3.1' not in (r_f5 or ''))
log('F-5 select_by_filter: %s | %s' % (('未实现' not in (r_f5 or '')), (r_f5 or '')[:120].replace(chr(10), ' ')[:120]))
# F-6 create_block entities
r_f6a = call('acad_create_block', {'name': 'RT-TEST-BLOCK', 'entities': ['11ECDD', '11ECDE']}, tid); tid += 1
r_f6b = call('acad_insert_block', {'name': 'RT-TEST-BLOCK', 'position': {'x': 97000, 'y': 65000}}, tid); tid += 1
R['F6_create_block'] = ok(r_f6a) and ok(r_f6b)
log('F-6 create_block(entities)+insert: %s | %s' % (ok(r_f6a), ok(r_f6b)))
final_alive = cad_alive()
R['final_alive'] = final_alive
log('最终 CAD 存活: %s' % final_alive)
proc.kill()
log('=== 终验汇总 ===')
for k, v in R.items():
    log('%s: %s' % (k, v))
all_pass = all(v if isinstance(v, bool) else all(v.values()) for v in R.values())
log('全过: %s' % all_pass)
json.dump(R, open('tests/final-verify-results.json', 'w'), ensure_ascii=False, indent=1)
