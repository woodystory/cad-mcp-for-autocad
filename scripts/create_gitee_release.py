# -*- coding: utf-8 -*-
"""acad v1.0.2 Gitee Release 创建 + 资产上传（token 从临时文件读）
Gitee 铁律（12-08 入档）：①PATCH 强制 tag_name+name+body ②资产删传走 attach_files ③prerelease 字段 Gitee 不生效
"""
import json, os, sys, urllib.request, urllib.error, mimetypes

OWNER = 'woodystory'
REPO = 'cad-mcp-for-autocad'
TAG = 'v1.0.2'
BASE = 'https://gitee.com/api/v5/repos/%s/%s' % (OWNER, REPO)
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FILES = ['cad-mcp-for-autocad-win-x64.zip', 'cad-mcp-for-autocad-win-x64.zip.sha256']

gt = open(os.path.join(os.environ['TEMP'], 'gitee_token.txt')).read().strip()

body = """**CAD-MCP for AutoCAD 1.0.2** — 让任意支持 MCP 的 AI 客户端直接驱动桌面版 AutoCAD 2025/2026/2027。

---

### 下载

| 文件 | 说明 |
|---|---|
| `cad-mcp-for-autocad-win-x64.zip` | Windows x64 发布包（解压即用，无需安装程序） |
| `cad-mcp-for-autocad-win-x64.zip.sha256` | 校验文件 |

```
sha256: 306e4559ad95d336fcb42dec3e7eb5d4baa104aa2fafe54ac9fb510a0c71373d
```

校验方式：`Get-FileHash <zip> -Algorithm SHA256`，与上面一行逐字符比对。

### 安装 / 升级（3 步）

1. 解压到任意目录，例如 `E:\\cad-mcp-for-autocad-win-x64\\`（**固定名目录**——升级时覆盖解压到同一目录即可，连接器配置无需改动）
2. 在客户端里添加 MCP 服务，指向 `<解压目录>\\server\\CadMcp.Server.exe`，参数 `--transport stdio`
   （WorkBuddy / 千问办公 / Trae 支持粘贴 JSON，豆包为逐字段表单，完整 JSON 见 `MANUAL-INSTALL.md`）
3. 首次会话自动初始化：server 检测本机已安装的 AutoCAD 版本，自动装好 CAD 内的薄桥，重启 AutoCAD 后即可对话驱动

详细图文步骤见包内 `MANUAL-INSTALL.md`（中文）、`MANUAL-INSTALL.zh-CN.md` 与 `README.zh-CN.md`。

### 本版内容（v1.0.2）

修复十图实测暴露的稳定性问题，AI 读图体验显著提速：

- **开始页可开图**——AI 在 AutoCAD 开始页（未打开任何图纸）时无法打开图纸，已修复
- **多实例自动重绑**——同时开多个 AutoCAD 时，关闭其中一个后 AI 不再"跟丢"，自动重新绑定存活实例
- **大图纸卡死隐患消除**——离线读取工具在较大图纸上会锁死 AutoCAD 界面，本版本已将其停用并引导 AI 改用更快的在线读取路径（实测 10 张图纸全部秒开）；彻底的离线解析将在下个版本回归
- **设备清点提速**——从设备表提取清单从"逐个查询约 13 分钟"降到一条命令秒级完成；清点同时可让 AI 自动在图面上选中全部设备，便于人工复核
- **块查询增强**——块引用回执带块名与属性；按图层/类型/范围/文本条件批量查询支持 DXF 名与 .NET 类名双命中
- **批量任务一次往返**——批量读取可混排只读命令，多图层/多区域组合清点一次完成

### 状态

Windows x64 正式版。本机（AutoCAD 2025）与三壳虚拟机（2025/2026/2027）功能验证均已通过。

问题反馈：woody0123@126.com
"""

hdr = {'User-Agent': 'wb-release', 'Content-Type': 'application/json'}

# ① 查重
try:
    with urllib.request.urlopen(urllib.request.Request(BASE + '/releases?access_token=' + gt, headers=hdr), timeout=90) as r:
        existing = json.load(r)
    for rel in (existing if isinstance(existing, list) else []):
        if rel.get('tag_name') == TAG:
            print('ALREADY_EXISTS id=%s' % rel['id'])
            rel_id = rel['id']
            break
    else:
        rel_id = None
except urllib.error.HTTPError as e:
    print('list failed', e.code, e.read().decode()[:300])
    rel_id = None

# ② 创建或复用
if rel_id is None:
    payload = {
        'access_token': gt,
        'tag_name': TAG,
        'name': 'CAD-MCP for AutoCAD v1.0.2',
        'body': body,
        'target_commitish': 'main',
    }
    req = urllib.request.Request(BASE + '/releases', data=json.dumps(payload).encode(), headers=hdr, method='POST')
    try:
        with urllib.request.urlopen(req, timeout=120) as r:
            d = json.load(r)
        rel_id = d['id']
        print('CREATED id=%s tag=%s' % (rel_id, d.get('tag_name')))
        print('html_url=%s' % d.get('html_url'))
    except urllib.error.HTTPError as e:
        print('create failed', e.code, e.read().decode()[:600])
        sys.exit(1)

# ③ 已有同名资产先删（attach_files 拿 id——release.assets 无 id 铁律）
try:
    with urllib.request.urlopen(urllib.request.Request('%s/releases/%d/attach_files?access_token=%s' % (BASE, rel_id, gt), headers=hdr), timeout=60) as r:
        atts = json.load(r)
    for a in atts if isinstance(atts, list) else []:
        if a.get('name') in FILES:
            del_req = urllib.request.Request('%s/releases/%d/attach_files/%d?access_token=%s' % (BASE, rel_id, a['id'], gt), headers=hdr, method='DELETE')
            urllib.request.urlopen(del_req, timeout=60)
            print('DELETED old asset %s (id=%s)' % (a['name'], a['id']))
except Exception as ex:
    print('attach list/delete skipped:', str(ex)[:150])

# ④ 上传资产
for f in FILES:
    p = os.path.join(ROOT, f)
    assert os.path.exists(p), f + ' 不存在'
    # Gitee 上传 = multipart POST /releases/{id}/attach_files
    boundary = '----wbdy20261212'
    parts = []
    parts.append(('--%s\r\nContent-Disposition: form-data; name="access_token"\r\n\r\n%s\r\n' % (boundary, gt)).encode())
    parts.append(('--%s\r\nContent-Disposition: form-data; name="file"; filename="%s"\r\nContent-Type: %s\r\n\r\n' % (boundary, f, mimetypes.guess_type(p)[0] or 'application/octet-stream')).encode())
    parts.append(open(p, 'rb').read())
    parts.append(('\r\n--%s--\r\n' % boundary).encode())
    body_bytes = b''.join(parts)
    req = urllib.request.Request(
        '%s/releases/%d/attach_files' % (BASE, rel_id),
        data=body_bytes,
        headers={'User-Agent': 'wb-release', 'Content-Type': 'multipart/form-data; boundary=' + boundary},
        method='POST')
    with urllib.request.urlopen(req, timeout=300) as r:
        d = json.loads(r.read().decode() or '{}')
    print('UPLOADED %s id=%s' % (f, d.get('id')))

print('ALL_GITEE_DONE rel_id=%s' % rel_id)
