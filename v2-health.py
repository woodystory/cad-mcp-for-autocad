import subprocess, os, threading, queue, time, json

env = dict(os.environ)
env['CADMCP_FAMILY'] = 'acad25'
env['DWGMCP_READONLY'] = 'false'
exe = os.path.abspath('cad-mcp-for-autocad/server/CadMcp.Server.exe')

p = subprocess.Popen([exe], stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                     stderr=subprocess.PIPE, env=env)
qo = queue.Queue()
threading.Thread(target=lambda: [qo.put(l) for l in iter(p.stdout.readline, b'')], daemon=True).start()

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

send({"jsonrpc":"2.0","id":1,"method":"initialize","params":{
    "protocolVersion":"2024-11-05","capabilities":{},
    "clientInfo":{"name":"v2","version":"1.0"}}})
r1 = recv(1, 15)
print('① init:', '✓' if r1 else '✗')

send({"jsonrpc":"2.0","method":"notifications/initialized"})
send({"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"acad_health","arguments":{}}})
r3 = recv(3, 30)
if r3:
    try:
        txt = r3['result']['content'][0]['text']
        print('② health:', txt[:500])
        ok = '"ok": true' in txt or '"ok":true' in txt
    except:
        print('② health 原始:', str(r3)[:300]); ok = False
else:
    print('② health: ✗ 30s 无响应'); ok = False

p.terminate()

# ③ 图纸信息
if ok:
    exe2 = exe
    p2 = subprocess.Popen([exe2], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, env=env)
    q2 = queue.Queue()
    threading.Thread(target=lambda: [q2.put(l) for l in iter(p2.stdout.readline, b'')], daemon=True).start()
    def send2(o):
        p2.stdin.write((json.dumps(o)+'\n').encode()); p2.stdin.flush()
    def recv2(want_id, tmo):
        t0 = time.time()
        while time.time()-t0 < tmo:
            try: line = q2.get(timeout=0.5)
            except queue.Empty: continue
            try:
                j = json.loads(line)
                if j.get('id') == want_id: return j
            except: pass
        return None
    send2({"jsonrpc":"2.0","id":1,"method":"initialize","params":{
        "protocolVersion":"2024-11-05","capabilities":{},
        "clientInfo":{"name":"v2","version":"1.0"}}})
    recv2(1, 15)
    send2({"jsonrpc":"2.0","method":"notifications/initialized"})
    # 先列工具名（上次 get_doc_info 报 Unknown——确认真实工具名）
    send2({"jsonrpc":"2.0","id":2,"method":"tools/list"})
    r2 = recv2(2, 15)
    names = [t['name'] for t in r2['result']['tools']] if r2 else []
    doc_tools = [n for n in names if 'doc' in n or 'info' in n or 'entit' in n]
    print('③ 文档相关工具:', doc_tools[:8])
    p2.terminate()

print()
print('V2 health 验收:', '✓ 通过' if ok else '✗')
