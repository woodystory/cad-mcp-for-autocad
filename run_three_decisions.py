import subprocess, os, json, threading, queue, time, re
acad = r'D:/Program Files\AutoDesk\AutoCAD 2025\acad.exe'
subprocess.Popen([acad, '/b', os.path.abspath('tests/newdoc.scr')])
print('启动……80s（含脚本建图）')
time.sleep(80)
r = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
print('CAD alive:', 'acad.exe' in r.stdout.decode('gbk', errors='ignore'))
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
def recv(timeout=40):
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
    r = recv(40)
    if r is None:
        return None
    resp = json.loads(r)
    return ''.join(c.get('text', '') for c in resp.get('result', {}).get('content', []) if c.get('type') == 'text')
tid = 100
h = call('acad_health', {}, tid)
tid += 1
print('health:', '"ok\\":true' in (h or ''))
def get_bid(rr):
    m = re.search(r'batch_id\\":\\"([A-Za-z0-9-]+)', rr or '')
    return m.group(1) if m else None
def get_handle(rr):
    m = re.search(r'handle\\":\\"([0-9A-Fa-f]+)', rr or '')
    return m.group(1) if m else None
# STOP
ops1 = [{"cmd": "create_circle", "params": {"center": {"x": 72000, "y": 60000}, "radius": 500}},
        {"cmd": "erase_entity", "params": {"handle": "FFFF01"}},
        {"cmd": "create_text", "params": {"height": 300, "position": {"x": 73000, "y": 60000}, "text": "stop-kept"}}]
r1 = call('acad_batch_execute', {'ops': ops1}, tid)
tid += 1
b1, h1 = get_bid(r1), get_handle(r1)
print(f'批1 paused: {"paused" in (r1 or "")} bid={b1} 圆={h1}')
r_s = call('acad_resume_batch', {'batch_id': b1, 'decision': 'stop'}, tid)
tid += 1
m_s = re.search(r'decision\\":\\"(\w+)', r_s or '')
r_v = call('acad_get_entity', {'handle': h1}, tid)
tid += 1
kept_ok = '"ok\\":true' in (r_v or '')
print(f'决策1 stop: decision={m_s.group(1) if m_s else "?"} | 圆保留: {kept_ok}')
r_cad = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
print('CAD 存活(stop 后):', 'acad.exe' in r_cad.stdout.decode('gbk', errors='ignore'))
# SKIP
ops2 = [{"cmd": "create_circle", "params": {"center": {"x": 72000, "y": 61000}, "radius": 500}},
        {"cmd": "erase_entity", "params": {"handle": "FFFF01"}},
        {"cmd": "create_text", "params": {"height": 300, "position": {"x": 73000, "y": 61000}, "text": "skip-done"}}]
r2b = call('acad_batch_execute', {'ops': ops2}, tid)
tid += 1
b2, h2 = get_bid(r2b), get_handle(r2b)
r_k = call('acad_resume_batch', {'batch_id': b2, 'decision': 'skip'}, tid)
tid += 1
m_k = re.search(r'decision\\":\\"(\w+)', r_k or '')
r_t2 = call('acad_search_text', {'text': 'skip-done'}, tid)
tid += 1
r_cad2 = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
print(f'决策2 skip: decision={m_k.group(1) if m_k else "?"} | skip-done 存在: {"skip-done" in (r_t2 or "")} | CAD 存活: {"acad.exe" in r_cad2.stdout.decode("gbk", errors="ignore")}')
# ROLLBACK
ops3 = [{"cmd": "create_circle", "params": {"center": {"x": 72000, "y": 62000}, "radius": 500}},
        {"cmd": "erase_entity", "params": {"handle": "FFFF01"}},
        {"cmd": "create_text", "params": {"height": 300, "position": {"x": 73000, "y": 62000}, "text": "rollback-gone"}}]
r3 = call('acad_batch_execute', {'ops': ops3}, tid)
tid += 1
b3, h3 = get_bid(r3), get_handle(r3)
r_rb = call('acad_resume_batch', {'batch_id': b3, 'decision': 'rollback'}, tid)
tid += 1
m_rb = re.search(r'decision\\":\\"(\w+)', r_rb or '')
r_v3 = call('acad_get_entity', {'handle': h3}, tid)
tid += 1
gone = ('ok\\":false' in (r_v3 or '')) or ('未找到' in (r_v3 or ''))
r_cad3 = subprocess.run(['tasklist', '/FI', 'IMAGENAME eq acad.exe', '/FO', 'CSV'], capture_output=True)
print(f'决策3 rollback: decision={m_rb.group(1) if m_rb else "?"} | 圆已擦: {gone} | CAD 存活: {"acad.exe" in r_cad3.stdout.decode("gbk", errors="ignore")}')
proc.kill()
print('=== 三决策终验完成 ===')
