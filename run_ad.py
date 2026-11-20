import subprocess
try:
    r = subprocess.run(['dotnet', 'run', '--project', 'tests/DemoRunner'], capture_output=True, text=True, timeout=140)
    for l in (r.stdout or '').split('\n'):
        if 'PASS' in l or 'FAIL' in l:
            print(l[:140])
except subprocess.TimeoutExpired as e:
    out = (e.stdout or b'').decode('utf-8', errors='ignore')
    print('TIMEOUT—partial:')
    for l in out.split('\n'):
        if 'PASS' in l or 'FAIL' in l:
            print(l[:140])
