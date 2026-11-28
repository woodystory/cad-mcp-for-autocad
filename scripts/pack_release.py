# -*- coding: utf-8 -*-
"""正式打包脚本 v2：纯分发包（对标 业界参考实现 Setup zip）

设计原则（2026-11-28 wudi 拍板）：
  用户下载的是【安装即用】的程序包，不是源码仓库快照。
  源码分发 = GitHub/Gitee repo（clone 即得）；二进制分发 = Releases zip。
  两者职责分离——zip 内零源码/零测试/零工程文件。

zip 根布局（server/ 直接在根——解压即用）：
  server/                     CadMcp.Server.exe + dll/deps + bundle/Contents/三壳
  mcp.json                    连接器配置模板（相对路径，解压即用）
  connector-meta.json         宿主安装元数据
  SKILL.md                    AI 技能描述
  manifest.json               版本/包含年份/校验自述（对标 业界参考实现）
  MANUAL-INSTALL.md / MANUAL-INSTALL.zh-CN.md
  README.md / README.zh-CN.md / LICENSE / TRADEMARK-NOTES.md

流水线：断言 -> 组装分发病 -> xml 明文覆盖 -> zip -> sha256 -> 终验
断言（缺一即拒）：
  ① 三壳 dll 齐全（bin/Release，干净版）
  ② server 主程序在位
  ③ PackageContents 双份明文（DLP 防线）
  ④ BridgeVersion == 打包版本
终验：
  三壳 PE 头 / 零重复条目 / 零源码泄漏 / 零 DLP 密文 / 路径根正确
产出：cad-mcp-for-autocad-v{version}-{date}-win-x64.zip + .sha256
"""
import hashlib
import json
import os
import re
import subprocess
import sys
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(ROOT)

VERSION = '1.0.0'
STAMP = '20261128'
OUT_NAME = f'cad-mcp-for-autocad-v{VERSION}-{STAMP}-win-x64.zip'
OUT_ZIP = os.path.join(ROOT, OUT_NAME)
OUT_SHA = OUT_ZIP + '.sha256'
PKG_SRC = 'cad-mcp-for-autocad'  # 包源目录（发布物形态）

# ---------- ① 断言 ----------
print('=== 1. 打包断言 ===')

# 三壳 dll（干净版从 bin/Release 取）
shells = {}
for shell, tfm in [('acad25', 'net8.0'), ('acad26', 'net8.0'), ('acad27', 'net10.0')]:
    p = os.path.join('shells', shell, 'bin', 'Release', tfm, f'{shell}.dll')
    if not os.path.exists(p):
        print(f'断言失败: {p} 不存在 —— 先 dotnet build shells/{shell} -c Release')
        sys.exit(1)
    with open(p, 'rb') as f:
        if f.read(2) != b'MZ':
            print(f'断言失败: {p} 非 PE 文件')
            sys.exit(1)
    shells[shell] = p
print('  ✓ 三壳 dll: acad25/26/27（PE 头核验）')

# server 主程序（包源）
srv = f'{PKG_SRC}/server/CadMcp.Server.exe'
if not os.path.exists(srv):
    print(f'断言失败: {srv} 不存在')
    sys.exit(1)
print(f'  ✓ server: {srv}')

# 版本一致性（BridgeBootstrap 模板 + 代码常量）——XML 从代码模板生成，不依赖包源文件
# 注意：包源 PackageContents.xml 会被 DLP 随机加密，故【不读源文件】，直接模板覆盖（DLP 免疫）
src = open('src/CadMcp.Server/Bootstrap/BridgeBootstrap.cs', encoding='utf-8').read()
m = re.search(r'PackageContentsXml => \$\$"""\n(.*?)\n"""', src, re.S)
assert m, '断言失败: BridgeBootstrap 里找不到 PackageContentsXml 模板'
ver = re.search(r'public const string BridgeVersion = "([^"]+)"', src).group(1)
assert ver == VERSION, f'BridgeVersion={ver} 与打包版本 {VERSION} 不一致'
xml_bytes = b'\xef\xbb\xbf' + (m.group(1).replace('{{BridgeVersion}}', ver) + '\n').encode('utf-8')
assert xml_bytes.startswith(b'\xef\xbb\xbf<?xml'), '断言失败: 生成的 XML 模板异常'
print(f'  ✓ XML 模板（AppVersion={ver}，与代码同源，DLP 免疫——不读包源 XML）')

# 用户文档齐备
docs_need = {
    'MANUAL-INSTALL.md': 'docs/en/MANUAL-INSTALL.md',
    'MANUAL-INSTALL.zh-CN.md': 'docs/zh-CN/MANUAL-INSTALL.md',
    'README.md': 'README.md',
    'README.zh-CN.md': 'README.zh-CN.md',
    'LICENSE': 'LICENSE',
    'TRADEMARK-NOTES.md': f'{PKG_SRC}/TRADEMARK-NOTES.md',
}
for arc, p in docs_need.items():
    if not os.path.exists(p):
        print(f'断言失败: 文档 {p} 不存在')
        sys.exit(1)
print(f'  ✓ 用户文档 {len(docs_need)} 件')

# ---------- ② 组装分发文件映射 ----------
print('=== 2. 组装分发文件 ===')
arc_map = {}  # zip 内路径 -> 本地源路径（或 ('bytes', data)）

# 2a. server/ 全量（exe + dll + deps + runtimeconfig + runtimes/，不含 pdb）
for root, _, fs in os.walk(f'{PKG_SRC}/server'):
    for f in fs:
        if f.endswith('.pdb'):
            continue  # 调试符号不随分发包
        p = os.path.join(root, f)
        rel = os.path.relpath(p, PKG_SRC).replace(os.sep, '/')  # server/xxx
        arc_map[rel] = p

# 2b. 三壳 dll 覆盖为 bin/Release 干净版（覆盖包源旧件）
for shell, tfm in [('acad25', 'net8.0'), ('acad26', 'net8.0'), ('acad27', 'net10.0')]:
    srcp = shells[shell]
    arc_map[f'server/bundle/Contents/{shell}.dll'] = srcp
    # bundle 根目录的 acad25.dll（兼容旧布局）
    if shell == 'acad25':
        arc_map[f'server/bundle/{shell}.dll'] = srcp

# 2c. PackageContents 双份用模板明文覆盖（DLP 免疫）
for rel in ['server/bundle/PackageContents.xml', 'server/bundle/Contents/PackageContents.xml']:
    arc_map[rel] = ('bytes', xml_bytes)

# 2d. 宿主元数据 + 技能
for rel, p in {
    'mcp.json': f'{PKG_SRC}/mcp.json',
    'connector-meta.json': f'{PKG_SRC}/connector-meta.json',
    'SKILL.md': f'{PKG_SRC}/skills/cad-mcp-for-autocad/SKILL.md',
}.items():
    arc_map[rel] = p

# 2e. 用户文档（wudi 拍板：放包里，离线可读）
for arc, p in docs_need.items():
    arc_map[arc] = p

# 2f. manifest.json（对标 业界参考实现：自述版本/年份/校验）
manifest = {
    'name': 'CAD-MCP for AutoCAD',
    'version': VERSION,
    'build': STAMP,
    'packedAutocadYears': ['2025', '2026', '2027'],
    'shellAssemblies': {
        '2025': 'server/bundle/Contents/acad25.dll',
        '2026': 'server/bundle/Contents/acad26.dll',
        '2027': 'server/bundle/Contents/acad27.dll',
    },
    'serverEntry': 'server/CadMcp.Server.exe',
    'runtime': '.NET 8 Desktop Runtime (server); AutoCAD licensed install (shells)',
    'platform': 'win-x64',
    'note': 'Verify this ZIP against the .sha256 sidecar before installing.',
}
arc_map['manifest.json'] = ('bytes', (json.dumps(manifest, indent=2, ensure_ascii=False) + '\n').encode('utf-8'))

print(f'  ✓ 分发文件 {len(arc_map)} 件（server {sum(1 for k in arc_map if k.startswith("server/"))} + 文档/元数据 {sum(1 for k in arc_map if not k.startswith("server/"))}）')

# ---------- ③ 打 zip ----------
print('=== 3. 打 zip ===')
if os.path.exists(OUT_ZIP):
    os.remove(OUT_ZIP)
with zipfile.ZipFile(OUT_ZIP, 'w', zipfile.ZIP_DEFLATED) as z:
    for rel in sorted(arc_map):
        v = arc_map[rel]
        if isinstance(v, tuple) and v[0] == 'bytes':
            z.writestr(rel, v[1])
        else:
            z.write(v, rel)

# ---------- ④ sha256 ----------
print('=== 4. sha256 sidecar ===')
h = hashlib.sha256(open(OUT_ZIP, 'rb').read()).hexdigest()
with open(OUT_SHA, 'w', newline='\n') as f:
    f.write(f'{h}  {OUT_NAME}\n')
print(f'  SHA256: {h[:16]}...')

# ---------- ⑤ 终验 ----------
print('=== 5. 终验 ===')
z = zipfile.ZipFile(OUT_ZIP)
names = z.namelist()
# 5a. 零重复
dups = {n for n in names if names.count(n) > 1}
assert not dups, f'终验失败: 重复条目 {sorted(dups)[:5]}'
# 5b. 三壳 PE 头（根位置正确）
three = sorted(n for n in names if re.match(r'server/bundle/Contents/acad\d+\.dll$', n))
assert len(three) == 3, f'终验失败: 三壳不齐 {three}'
for n in three:
    assert z.read(n)[:2] == b'MZ', f'{n} 非 PE 文件'
# 5c. server 在 zip 根（解压即用——用户/VM 配置的路径必须匹配）
assert 'server/CadMcp.Server.exe' in names, '终验失败: server 未在 zip 根'
# 5d. 零源码泄漏（用户包不该带 .cs/.csproj/tests/docs 源码目录）
leak = [n for n in names if n.endswith(('.cs', '.csproj', '.slnx')) or n.startswith(('src/', 'tests/', 'contract/', 'scripts/'))]
assert not leak, f'终验失败: 源码泄漏 {leak[:5]}'
# 5e. 零 DLP 密文 XML
xml_ok = all(z.read(n).startswith(b'\xef\xbb\xbf<?xml') for n in names if n.endswith('PackageContents.xml'))
assert xml_ok, '终验失败: 存在非明文 XML'
# 5f. 用户文档齐备
for arc in docs_need:
    assert arc in names, f'终验失败: 缺文档 {arc}'
# 5g. manifest 一致
mf = json.loads(z.read('manifest.json'))
assert mf['version'] == VERSION and len(mf['packedAutocadYears']) == 3

sz = os.path.getsize(OUT_ZIP)
print(f'  ✓ server 在 zip 根（解压即用）')
print(f'  ✓ 三壳 dll ×3 齐全（PE 头核验）')
print(f'  ✓ 零源码泄漏 / 零重复 / 零 DLP 密文')
print(f'  ✓ 用户文档 {len(docs_need)} 件 + manifest.json')
print(f'  ✓ 总计 {len(names)} 文件, {sz/1024/1024:.2f} MB')
print(f'\n产出: {OUT_NAME}\n      {OUT_SHA}')
print(f'      sha256 = {h[:16]}...')
