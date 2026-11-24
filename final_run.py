# -*- coding: utf-8 -*-
# 三决策终验（修复后薄桥——12:30 用户开好 CAD）
import subprocess, os, json, threading, queue, time, re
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
def recv(timeout=45):
    try:
        return q.get(timeout=timeout)
    except queue.Empty:
        return None
send({"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2024-11-05", "capabilities": {}, "clientInfo": {"name": "t", "version": "1"}}})
recv(20)
send({"jsonrpc": "2.0", "method": "notifications/initialized"})
time.sleep(0.5)
def call(name, args, tid):
    send({"jsonrpc": "2.0", "id": tid, "method": "tools/call", "params": {"name": name, "arguments": args}})
    r = recv(45)
    if r is None:
        return None
    resp = json.loads(r)
    return ''.join(c.get('text', '') for c in resp.get('result', {}).get('content', []) if c.get('type') == 'text')
def cad_alive():
    r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
    return 'acad.exe' in r.stdout.decode('gbk', errors='ignore')
def get_bid(rr):
    m = re.search(r'batch_id[\\":]+([A-Za-z0-9-]{8,})', rr or '')
    return m.group(1) if m else None
def get_ch(rr):
    if not rr:
        return None
    i = rr.find('completed_handles')
    if i < 0:
        return None
    seg = rr[i + len('completed_handles'):i + len('completed_handles') + 60]
    hexset = set('0123456789ABCDEFabcdef')
    run = ''
    for ch in seg:
        if ch in hexset:
            run += ch
        else:
            if len(run) >= 4:
                return run
            run = ''
    return None
tid = 100
h = call('acad_health', {}, tid)
tid += 1
print('health:', '"ok\\":true' in (h or ''))
results = {}
for name, decision, mark, y in [('STOP', 'stop', 'stop-kept', 60000), ('SKIP', 'skip', 'skip-done', 61000), ('ROLLBACK', 'rollback', 'rb-gone', 62000)]:
    ops = [{"cmd": "create_circle", "params": {"center": {"x": 72000, "y": y}, "radius": 500}},
           {"cmd": "erase_entity", "params": {"handle": "FFFF01"}},
           {"cmd": "create_text", "params": {"height": 300, "position": {"x": 73000, "y": y}, "text": mark}}]
    r1 = call('acad_batch_execute', {'ops': ops}, tid)
    tid += 1
    b1 = get_bid(r1)
    ch1 = get_ch(r1)
    paused = 'paused' in (r1 or '')
    print(f'[{name}] 批 paused={paused} bid={b1} 已完成圆={ch1}')
    r_s1 = call('acad_resume_batch', {'batch_id': b1, 'decision': decision}, tid)
    tid += 1
    t1 = 'EXECUTION_TIMEOUT' in (r_s1 or '')
    r_s2 = call('acad_resume_batch', {'batch_id': b1, 'decision': decision}, tid)
    tid += 1
    m_d = re.search(r'decision[\\":]+(\w+)', r_s2 or '')
    dec = m_d.group(1) if m_d else '?'
    time.sleep(2)
    alive = cad_alive()
    print(f'[{name}] 首发超时={t1} 重发decision={dec} CAD存活={alive}')
    results[name] = {'decision': dec, 'alive': alive}
    if name == 'STOP':
        r_v = call('acad_get_entity', {'handle': ch1}, tid)
        tid += 1
        results[name]['kept'] = '"ok\\":true' in (r_v or '')
        print(f'  圆保留: {results[name]["kept"]}')
    elif name == 'SKIP':
        r_t = call('acad_search_text', {'text': mark}, tid)
        tid += 1
        results[name]['text_done'] = mark in (r_t or '')
        print(f'  文字画上(剩余执行): {results[name]["text_done"]}')
    elif name == 'ROLLBACK':
        r_v = call('acad_get_entity', {'handle': ch1}, tid)
        tid += 1
        results[name]['erased'] = ('ok\\":false' in (r_v or '')) or ('未找到' in (r_v or ''))
        print(f'  圆已擦: {results[name]["erased"]}')
    if not alive:
        print(f'!!! {name} 后 CAD 崩溃——终止')
        break
proc.kill()
print('=== 终验汇总 ===')
for k, v in results.items():
    print(k, v)
