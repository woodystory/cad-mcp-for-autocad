# -*- coding: utf-8 -*-
"""acad GitHub Release 创建（VERSION 常量驱动——发新版只改 VERSION 一处）
用法: python create_gh_release.py <token>
body 的「本版内容」自动取 docs/zh-CN/CHANGELOG.md 对应版本段；sha256 自动读 zip 旁件（不硬编码，避免过期）。
"""
import io, json, os, re, sys, urllib.request, urllib.error

gh = sys.argv[1].strip()
REPO = 'woodystory/cad-mcp-for-autocad'
VERSION = '1.1.0'
TAG = 'v' + VERSION
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def zip_sha256():
    """从 .sha256 旁件读当前 zip 哈希（单一来源，避免脚本内置哈希过期）"""
    p = os.path.join(ROOT, 'cad-mcp-for-autocad-win-x64.zip.sha256')
    return io.open(p, encoding='utf-8').read().split()[0].upper()


def changelog_notes(ver):
    """从 docs/zh-CN/CHANGELOG.md 摘取 [ver] 段（该版本头以下到下一个版本头）"""
    p = os.path.join(ROOT, 'docs', 'zh-CN', 'CHANGELOG.md')
    txt = io.open(p, encoding='utf-8').read()
    m = re.search(r'^## \[' + re.escape(ver) + r'\][^\n]*\n(.*?)(?=^## \[|\Z)', txt, re.S | re.M)
    return m.group(1).strip() if m else ''

body = f"""**CAD-MCP for AutoCAD {VERSION}** — 让任意支持 MCP 的 AI 客户端直接驱动桌面版 AutoCAD 2025/2026/2027。

MCP connector that lets any MCP-capable AI host drive desktop AutoCAD 2025/2026/2027.

---

### 下载

| 文件 | 说明 |
|---|---|
| `cad-mcp-for-autocad-win-x64.zip` | Windows x64 发布包（解压即用，无需安装程序） |
| `cad-mcp-for-autocad-win-x64.zip.sha256` | 校验文件 |

```
sha256: {zip_sha256()}
```

校验方式：`Get-FileHash <zip> -Algorithm SHA256`，与上面一行逐字符比对。

### 安装 / 升级（3 步）

1. 解压到任意目录，例如 `E:\\cad-mcp-for-autocad-win-x64\\`（**固定名目录**——升级时覆盖解压到同一目录即可，连接器配置无需改动）
2. 在客户端里添加 MCP 服务，指向 `<解压目录>\\server\\CadMcp.Server.exe`，参数 `--transport stdio`
   （WorkBuddy / 千问办公 / Trae 支持粘贴 JSON，豆包为逐字段表单，完整 JSON 见 `MANUAL-INSTALL.md`）
3. 首次会话自动初始化：server 检测本机已安装的 AutoCAD 版本，自动装好 CAD 内的薄桥，重启 AutoCAD 后即可对话驱动

详细图文步骤见包内 `MANUAL-INSTALL.md`（中文）、`MANUAL-INSTALL.zh-CN.md` 与 `README.zh-CN.md`。

### 本版内容（v{VERSION}）

{changelog_notes(VERSION)}

### 状态

Windows x64 正式版。本机（AutoCAD 2025）与三壳虚拟机（2025/2026/2027）功能验证均已通过。
GA for Windows x64. Verified on local AutoCAD 2025 and clean VMs across all three shells (2025/2026/2027).

问题反馈：woody0123@126.com
"""

payload = {
    'tag_name': TAG,
    'name': f'CAD-MCP for AutoCAD v{VERSION}',
    'body': body,
    'draft': False,
    'prerelease': False,
}
hdr = {
    'Authorization': 'Bearer ' + gh,
    'Accept': 'application/vnd.github+json',
    'Content-Type': 'application/json',
    'User-Agent': 'wb-release',
}
url = 'https://api.github.com/repos/%s/releases' % REPO

try:
    with urllib.request.urlopen(urllib.request.Request(url, headers=hdr), timeout=90) as r:
        existing = json.load(r)
    for rel in existing:
        if rel.get('tag_name') == TAG:
            print('ALREADY_EXISTS id=%s html=%s' % (rel['id'], rel['html_url']))
            sys.exit(0)
except urllib.error.HTTPError as e:
    print('list failed', e.code, e.read().decode()[:300])
    sys.exit(1)

req = urllib.request.Request(url, data=json.dumps(payload).encode(), headers=hdr, method='POST')
try:
    with urllib.request.urlopen(req, timeout=90) as r:
        d = json.load(r)
    print('CREATED id=%s' % d['id'])
    print('tag=%s prerelease=%s draft=%s' % (d['tag_name'], d['prerelease'], d['draft']))
    print('html_url=%s' % d['html_url'])
    print('upload_url=%s' % d['upload_url'].split('{')[0])
except urllib.error.HTTPError as e:
    print('create failed', e.code, e.read().decode()[:600])
    sys.exit(1)
