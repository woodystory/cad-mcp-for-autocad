import subprocess, os, threading, queue, time

exe = os.path.abspath('cad-mcp-for-autocad/server/CadMcp.Server.exe')
p = subprocess.Popen([exe], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
time.sleep(2)
print('process alive:', p.poll() is None, '| pid:', p.pid)

q = queue.Queue()
def rd():
    for raw in iter(p.stdout.readline, b''):
        q.put(raw)
threading.Thread(target=rd, daemon=True).start()

p.stdin.write(b'{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"smoke","version":"1.0"}}}\n')
p.stdin.flush()
try:
    line = q.get(timeout=8)
    print('response:', line[:260])
except Exception:
    print('no response in 8s')

p.terminate()
