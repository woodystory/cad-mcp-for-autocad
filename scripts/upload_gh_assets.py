# -*- coding: utf-8 -*-
"""acad v1.0.2 GitHub 资产上传（token 从临时文件读，不进 argv）
固定名纪律：资产 = cad-mcp-for-autocad-win-x64.zip + .sha256
"""
import json, os, sys, urllib.request, urllib.error, mimetypes

REPO = 'woodystory/cad-mcp-for-autocad'
REL_ID = 479228751
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FILES = ['cad-mcp-for-autocad-win-x64.zip', 'cad-mcp-for-autocad-win-x64.zip.sha256']

tok = open(os.path.join(os.environ['TEMP'], 'gh_token.txt')).read().strip()

def upload(name, path):
    url = 'https://uploads.github.com/repos/%s/releases/%d/assets?name=%s' % (REPO, REL_ID, name)
    data = open(path, 'rb').read()
    req = urllib.request.Request(url, data=data, headers={
        'Authorization': 'Bearer ' + tok,
        'Content-Type': mimetypes.guess_type(path)[0] or 'application/octet-stream',
        'User-Agent': 'wb-release',
    }, method='POST')
    with urllib.request.urlopen(req, timeout=300) as r:
        d = json.loads(r.read().decode())
    print('UPLOADED %s size=%s state=%s' % (d['name'], d['size'], d['state']))

for f in FILES:
    p = os.path.join(ROOT, f)
    assert os.path.exists(p), f + ' 不存在'
    upload(f, p)
print('ALL_ASSETS_DONE')
