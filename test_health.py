import subprocess, os, json, threading, queue
exe = os.path.abspath('publish/server/CadMcp.Server.exe')
proc = subprocess.Popen([exe], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, encoding='utf-8', bufsize=1)
q = queue.Queue()
def reader():
    for line in proc.stdout:
        q.put(line.strip())
threading.Thread(target=reader, daemon=True).start()
def send(msg):
    proc.stdin.write(json.dumps(msg) + '\n')
    proc.stdin.flush()
def recv(timeout=15):
    try:
        return q.get(timeout=timeout)
    except queue.Empty:
        return None
send({"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"t","version":"1"}}})
recv(15)
send({"jsonrpc":"2.0","method":"notifications/initialized"})
import time
time.sleep(0.3)
send({"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"acad_health","arguments":{}}})
r2 = recv(25)
if r2:
    resp = json.loads(r2)
    text = ''.join(c.get('text','') for c in resp['result'].get('content', []) if c.get('type')=='text')
    print('acad_health:', text[:300])
else:
    print('no response')
proc.kill()
