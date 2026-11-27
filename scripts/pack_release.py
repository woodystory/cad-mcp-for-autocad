# -*- coding: utf-8 -*-
"""正式打包脚本：公开树快照 -> 用户分发 zip + sha256 sidecar

流水线：断言 -> 快照 -> XML 明文覆盖 -> zip -> sha256
断言项（缺一即拒）：
  ① 三壳 dll 齐全（acad25/26/27）
  ② server 主程序与 deps 在位
  ③ PackageContents 双份且为明文（DLP 防线）
  ④ bridge bootstrap（自动部署逻辑）在 server 内
产出：cad-mcp-for-autocad-v{version}.zip + .sha256（放在项目根）
"""
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(ROOT)

VERSION = '1.0.0'
STAMP = '20261127'
OUT_NAME = f'cad-mcp-for-autocad-v{VERSION}-{STAMP}.zip'
OUT_ZIP = os.path.join(ROOT, OUT_NAME)
OUT_SHA = OUT_ZIP + '.sha256'

# ---------- ① 断言 ----------
print('=== 1. 打包断言 ===')

# 三壳 dll（公开树跟踪位置）
shells = {}
for shell, tfm in [('acad25', 'net8.0'), ('acad26', 'net8.0'), ('acad27', 'net10.0')]:
    p = os.path.join('shells', shell, 'bin', 'Release', tfm, f'{shell}.dll')
    if not os.path.exists(p):
        print(f'断言失败: {p} 不存在 —— 先 dotnet build shells/{shell} -c Release')
        sys.exit(1)
    shells[shell] = p
print(f'  ✓ 三壳 dll: acad25/26/27')

# server 主程序（包源目录承载）
srv = 'cad-mcp-for-autocad/server/CadMcp.Server.exe'
if not os.path.exists(srv):
    print('断言失败: 包源 server 主程序不存在 —— 先 publish 同步')
    sys.exit(1)
print(f'  ✓ server: {srv}')

# PackageContents 模板（acad25 bundle 的双份）
for pc in ['shells/acad25/bundle/PackageContents.xml',
           'shells/acad25/bundle/Contents/PackageContents.xml']:
    raw = open(pc, 'rb').read()
    if not raw.startswith(b'\xef\xbb\xbf<?xml'):
        print(f'断言失败: {pc} 非明文 XML（DLP 密文？）——从 BridgeBootstrap 模板重建后再打包')
        sys.exit(1)
print('  ✓ PackageContents 双份明文')

# ② XML 明文（从 BridgeBootstrap 模板生成——与代码同源，DLP 免疫）
src = open('src/CadMcp.Server/Bootstrap/BridgeBootstrap.cs', encoding='utf-8').read()
m = re.search(r'PackageContentsXml => \$\$"""\n(.*?)\n"""', src, re.S)
ver = re.search(r'public const string BridgeVersion = "([^"]+)"', src).group(1)
assert ver == VERSION, f'BridgeVersion={ver} 与打包版本 {VERSION} 不一致 —— 先升级代码常量'
xml_bytes = b'\xef\xbb\xbf' + (m.group(1).replace('{{BridgeVersion}}', ver) + '\n').encode('utf-8')
print(f'  ✓ XML 模板（AppVersion={ver}）')

# ③ 快照公开树（git ls-files = 用户拿到的就是仓库内容）
print('=== 2. 快照公开树 ===')
r = subprocess.run(['git', 'ls-files'], capture_output=True, text=True)
tracked = [l.strip().strip('"') for l in r.stdout.splitlines() if l.strip()]
# 发布树排除：仓库内部布局（shells=/docs 内部过程件等——发布物形态见 zip 终验）
tracked = [f for f in tracked if not f.startswith('shells/')]

# 排除：docs/figures 已移出跟踪（2 SVG 已 rm），此处按跟踪集全量
# 附加：connector-meta / mcp.json / SKILL.md（打包源目录里的用户文件；server/bundle 由统一生成逻辑覆盖，防双源重复）
extra_files = []
pkg_src = 'cad-mcp-for-autocad'
for root, _, fs in os.walk(pkg_src):
    if '.git' in root:
        continue
    rel_root = os.path.relpath(root, ROOT).replace(os.sep, '/')
    if rel_root.startswith('cad-mcp-for-autocad/server/bundle'):
        continue  # bundle 内容由三壳 bin 产物 + XML 模板统一生成，防双源重复
    for f in fs:
        p = os.path.join(root, f)
        extra_files.append(os.path.relpath(p, ROOT).replace(os.sep, '/'))
print(f'  ✓ 跟踪 {len(tracked)} + 包源 {len(extra_files)} 文件')

# ---------- ④ 打 zip ----------
print('=== 3. 打 zip ===')
if os.path.exists(OUT_ZIP):
    os.remove(OUT_ZIP)
count = 0
with zipfile.ZipFile(OUT_ZIP, 'w', zipfile.ZIP_DEFLATED) as z:
    for rel in sorted(tracked):
        if rel.endswith('PackageContents.xml'):
            z.writestr(rel, xml_bytes)  # 模板明文（DLP 免疫）
        else:
            z.write(rel, rel)
        count += 1
    # 包源目录：connector-meta/mcp.json/SKILL.md/TRADEMARK-NOTES 等（ acadXX.dll 覆盖为干净版）
    for rel in sorted(set(extra_files)):
        p = os.path.join(ROOT, rel.replace('/', os.sep))
        if rel.endswith('PackageContents.xml'):
            z.writestr(rel, xml_bytes)
        elif rel.endswith(('acad25.dll', 'acad26.dll', 'acad27.dll')):
            continue  # 由三壳 bin 产物替代（下方显式写入）
        else:
            z.write(p, rel)
        count += 1
    # 三壳 dll（干净版，从 bin/Release 取）+ deps/pdb
    for shell, tfm in [('acad25', 'net8.0'), ('acad26', 'net8.0'), ('acad27', 'net10.0')]:
        bindir = os.path.join('shells', shell, 'bin', 'Release', tfm)
        for f in [f'{shell}.dll', f'{shell}.pdb', f'{shell}.deps.json']:
            srcp = os.path.join(bindir, f)
            arc = f'cad-mcp-for-autocad/server/bundle/Contents/{f}'
            z.write(srcp, arc)
            count += 1
    # server 主程序：由包源目录承载（cad-mcp-for-autocad/server/ = d 版验证形态）
    # publish/server2 快照不再重复写入（双源对账问题——#51 教训）

# ⑤ sha256 sidecar
print('=== 4. sha256 sidecar ===')
h = hashlib.sha256(open(OUT_ZIP, 'rb').read()).hexdigest()
with open(OUT_SHA, 'w', newline='\n') as f:
    f.write(f'{h}  {OUT_NAME}\n')
print(f'  SHA256: {h[:16]}...')

# ⑥ 终验
print('=== 5. 终验 ===')
z = zipfile.ZipFile(OUT_ZIP)
names = z.namelist()
# 查重（zip 内同名多写=错误）
dups = {n for n in names if names.count(n) > 1}
assert not dups, f'终验失败: zip 内重复条目 {sorted(dups)[:5]}'
# 三壳 dll：包源位置（cad-mcp-for-autocad/server/bundle/Contents/）
three = sorted(n for n in names if re.match(r'cad-mcp-for-autocad/server/bundle/Contents/acad\d+\.dll$', n))
assert len(three) == 3, f'终验失败: 三壳不齐 {three}'
for n in three:
    assert z.read(n)[:2] == b'MZ', f'{n} 非 PE 文件'
# 发布树也不应有 shells/ 路径（那是仓库内部布局）
assert not [n for n in names if n.startswith('shells/')], '终验失败: shells/ 路径混入（仓库布局泄漏）'
xml_ok = all(z.read(n).startswith(b'\xef\xbb\xbf<?xml')
             for n in names if n.endswith('PackageContents.xml'))
assert xml_ok, '终验失败: 存在非明文 XML'
sz = os.path.getsize(OUT_ZIP)
print(f'  ✓ 三壳 dll ×3 齐全（PE 头核验，包源位置）')
print(f'  ✓ XML 全明文')
print(f'  ✓ 零重复条目 / 零仓库布局泄漏')
print(f'  ✓ 总计 {len(names)} 文件, {sz/1024/1024:.2f} MB')
print(f'\n产出: {OUT_NAME}\n      {OUT_SHA}')
print(f'      sha256 = {h[:16]}...')
