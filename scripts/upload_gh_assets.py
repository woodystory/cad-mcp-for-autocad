# -*- coding: utf-8 -*-
"""acad GitHub 资产上传（VERSION/TAG 常量驱动；token 从临时文件读，不进 argv）
固定名纪律：资产 = cad-mcp-for-autocad-win-x64.zip + .sha256
Release id 按 TAG 动态解析（v1.0.2 时代硬编码，每次发布必变）。
"""
import json, os, sys, urllib.request, urllib.error, mimetypes

REPO = 'woodystory/cad-mcp-for-autocad'
VERSION = '1.1.0'
TAG = 'v' + VERSION
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FILES = ['cad-mcp-for-autocad-win-x64.zip', 'cad-mcp-for-autocad-win-x64.zip.sha256']

tok = open(os.path.join(os.environ['TEMP'], 'gh_token.txt')).read().strip()


def get_release_id():
    url = 'https://api.github.com/repos/%s/releases/tags/%s' % (REPO, TAG)
    req = urllib.request.Request(url, headers={
        'Authorization': 'Bearer ' + tok,
        'Accept': 'application/vnd.github+json',
        'User-Agent': 'wb-release',
    })
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.load(r)['id']


REL_ID = get_release_id()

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
