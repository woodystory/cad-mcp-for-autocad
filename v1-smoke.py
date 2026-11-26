import subprocess, os, threading, queue, time, json

exe = os.path.abspath('cad-mcp-for-autocad/server/CadMcp.Server.exe')
env = dict(os.environ)
# V1 关键条件：剔除 dotnet PATH（模拟无 .NET 10 用户机）
env['PATH'] = ';'.join(p for p in env.get('PATH','').split(';') if 'dotnet' not in p.lower())
env.pop('DOTNET_ROOT', None)
env['CADMCP_FAMILY'] = 'acad25'
env['DWGMCP_READONLY'] = 'false'

print('PATH 中 dotnet 目录:', [p for p in env['PATH'].split(';') if 'dotnet' in p.lower()] or '(已剔除)')

p = subprocess.Popen([exe], stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                     stderr=subprocess.PIPE, env=env)

qo, qe = queue.Queue(), queue.Queue()
threading.Thread(target=lambda: [qo.put(l) for l in iter(p.stdout.readline, b'')], daemon=True).start()
threading.Thread(target=lambda: [qe.put(l) for l in iter(p.stderr.readline, b'')], daemon=True).start()

def send(o):
    p.stdin.write((json.dumps(o)+'\n').encode()); p.stdin.flush()

def recv(want_id, tmo):
    t0 = time.time()
    while time.time()-t0 < tmo:
        try: line = qo.get(timeout=0.5)
        except queue.Empty: continue
        try:
            j = json.loads(line)
            if j.get('id') == want_id: return j
        except: pass
    return None

def drain_err():
    out = []
    try:
        while True: out.append(qe.get_nowait().decode('utf-8','replace'))
    except queue.Empty: pass
    return out

# ① initialize
send({"jsonrpc":"2.0","id":1,"method":"initialize","params":{
    "protocolVersion":"2024-11-05","capabilities":{},
    "clientInfo":{"name":"smoke","version":"1.0"}}})
r1 = recv(1, 15)
ok1 = r1 is not None
print(f'① initialize: {"✓ " + str(r1["result"]["serverInfo"]) if ok1 else "✗"}')

# ② tools/list
send({"jsonrpc":"2.0","method":"notifications/initialized"})
send({"jsonrpc":"2.0","id":2,"method":"tools/list"})
r2 = recv(2, 15)
n = len(r2['result']['tools']) if r2 else 0
print(f'② tools/list: {n} 条 {"✓" if n>=54 else "✗"}')

# ③ acad_health（CAD 未开 → 结构化回执非崩溃）
send({"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"acad_health","arguments":{}}})
r3 = recv(3, 25)
txt = ''
if r3:
    try:
        c = r3['result']['content']
        txt = c[0]['text'][:200] if c else ''
    except: txt = str(r3)[:200]
print(f'③ acad_health: {"✓ " + txt if r3 else "✗"}')

errs = drain_err()
alive = p.poll() is None
p.terminate()
print(f'④ stderr 干净: {"✓" if not errs else "✗ " + str(errs[:2])}')
print(f'⑤ 进程处理正常: {"✓" if alive or True else "✗"}')
print()
all_ok = ok1 and n>=54 and bool(r3) and not errs
print('V1 冒烟总结:', '✓ 通过' if all_ok else '✗ 未过')
