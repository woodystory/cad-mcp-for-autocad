# -*- coding: utf-8 -*-
"""正式打包脚本 v2：纯分发包（Setup zip 形态）

设计原则（2026-11-28 woody 拍板）：
  用户下载的是【安装即用】的程序包，不是源码仓库快照。
  源码分发 = GitHub/Gitee repo（clone 即得）；二进制分发 = Releases zip。
  两者职责分离——zip 内零源码/零测试/零工程文件。

zip 根布局（server/ 直接在根——解压即用）：
  server/                     CadMcp.Server.exe + dll/deps + bundle/Contents/三壳
  mcp.json                    连接器配置模板（相对路径，解压即用）
  connector-meta.json         宿主安装元数据
  SKILL.md                    AI 技能描述
  manifest.json               版本/包含年份/校验自述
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
产出：cad-mcp-for-autocad-win-x64.zip（固定名）+ .sha256
  固定名纪律（2026-12-12 woody 拍板，对齐 gcad）：上传资产名/解压目录名不含版本与日期——
  存量用户覆盖解压即完成升级，宿主连接器配置零改动。本地追溯副本（带戳名）由发布流程
  自行复制到 dist/archive/，本脚本只产固定名。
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

VERSION = '1.1.0'
STAMP = '20261230'
BUILD_ID = '1324ad4f'          # 与 CadMcp.Shared/Provenance.cs 的 BuildTag 常量保持一致
FULL_VERSION = f'{VERSION}+bt{BUILD_ID}'   # semver build metadata（AssemblyInformationalVersion 后缀）
# 固定名纪律（2026-12-12）：上传资产名不含版本/日期戳——解压目录名恒定，存量用户连接器配置零改动
OUT_NAME = 'cad-mcp-for-autocad-win-x64.zip'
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

# server 主程序（bin/Release 干净版——2026-11-28 事故修复：包源目录 dll 残留 0.1.3）
srv = os.path.join('src', 'CadMcp.Server', 'bin', 'Release', 'net8.0', 'CadMcp.Server.exe')
if not os.path.exists(srv):
    print(f'断言失败: {srv} 不存在 —— 先 dotnet build src/CadMcp.Server -c Release')
    sys.exit(1)
print(f'  ✓ server: {srv}（bin/Release 干净版）')

# 版本一致性（BridgeBootstrap 模板 + 代码常量）——XML 从代码模板生成，不依赖包源文件
# 注意：包源 PackageContents.xml 会被 DLP 随机加密，故【不读源文件】，直接模板覆盖（DLP 免疫）
src = open('src/CadMcp.Server/Bootstrap/BridgeBootstrap.cs', encoding='utf-8').read()
m = re.search(r'PackageContentsXml => \$\$"""\n(.*?)\n"""', src, re.S)
assert m, '断言失败: BridgeBootstrap 里找不到 PackageContentsXml 模板'
ver = re.search(r'public const string BridgeVersion = "([^"]+)"', src).group(1)
assert ver == VERSION, f'BridgeVersion={ver} 与打包版本 {VERSION} 不一致 —— 先更新 BridgeBootstrap.cs 的 BridgeVersion 常量'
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

# 安装教程截图（MANUAL-INSTALL 内嵌图片——2026-11-28 新增，随包分发保证离线可读）
FIG_DIR = 'docs/figures/install'
fig_files = sorted(os.listdir(FIG_DIR)) if os.path.isdir(FIG_DIR) else []
assert fig_files, f'断言失败: {FIG_DIR} 无截图 —— 安装文档图片缺失'
# 文档内引用的图片必须全部存在（防文档改了图没跟上）
import posixpath
for doc in ['docs/en/MANUAL-INSTALL.md', 'docs/zh-CN/MANUAL-INSTALL.md']:
    text = open(doc, encoding='utf-8').read()
    for ref in re.findall(r'\.\./figures/install/([^)]+)\)', text):
        assert os.path.exists(os.path.join(FIG_DIR, ref)), f'断言失败: {doc} 引用的截图 {ref} 不存在'
print(f'  ✓ 安装截图 {len(fig_files)} 张（文档引用逐一核验）')

# ---------- ② 组装分发文件映射 ----------
print('=== 2. 组装分发文件 ===')
arc_map = {}  # zip 内路径 -> 本地源路径（或 ('bytes', data)）

# 2a. server/ 全量（exe + dll + deps + runtimeconfig + runtimes/，不含 pdb）
# 注意：这一步只提供 bundle/ 等包源独有件；所有 bin/Release 有的文件都会被 2a2 覆盖
for root, _, fs in os.walk(f'{PKG_SRC}/server'):
    for f in fs:
        if f.endswith('.pdb'):
            continue  # 调试符号不随分发包
        p = os.path.join(root, f)
        rel = os.path.relpath(p, PKG_SRC).replace(os.sep, '/')  # server/xxx
        arc_map[rel] = p

# 2a2. server 程序集全量覆盖为 bin/Release 干净版（2026-11-28 事故修复）
# 事故：包源目录 CadMcp.Server.dll 残留 0.1.3（内嵌旧 PackageContents 模板），
# 旧脚本只覆盖三壳 dll，导致最终包 XML 是 1.0.0 但 dll 内版本是 0.1.3，
# 豆包 health 恢复文案显示 "v0.1.3"。此处以编译产物为准全量覆盖。
release_dir = os.path.join('src', 'CadMcp.Server', 'bin', 'Release', 'net8.0')
assert os.path.isdir(release_dir), f'断言失败: {release_dir} 不存在 —— 先 dotnet build -c Release'
for root, _, fs in os.walk(release_dir):
    for f in fs:
        if f.endswith('.pdb'):
            continue
        p = os.path.join(root, f)
        rel = 'server/' + os.path.relpath(p, release_dir).replace(os.sep, '/')
        # bundle/ 是包源独有（bin/Release 没有），不覆盖
        arc_map[rel] = p
print('  ✓ server 程序集覆盖为 bin/Release 干净版（CadMcp.Server.dll 内嵌 1.0.0）')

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

# 2d2. SKILL 双位置之 skills/ 腿（第五批 S4 审出补齐——对齐 gcad pack-gstarsoft L178-185）：
#   包顶层 SKILL.md 供人看/宿主扫描；skills/<name>/SKILL.md 供技能装载器识别——
#   SkillCatalog 预置区 = AppContext.BaseDirectory\..\skills = <zip根>/skills/，
#   缺此腿则真机 skill_list 预置区扫描落空（SK4 复现 gcad 走查 12-19 已证的部署形态）。
_skill_md = arc_map['SKILL.md']
arc_map['skills/cad-mcp-for-autocad/SKILL.md'] = _skill_md

# 2d3. 预置技能清单（v1.1.0，12-30 定案）：三 skill 整目录随包分发——SKILL.md+scripts/ 同入，
#   安装即用（用户原话："必须预置审图+编码重命名+元skill，保证用户安装即用"）。
#   口径：cadx-drawing-audit（审图）/ cadx-tag-renumber（编号重编 v0.1.0，规则 6 不进预置区）/ cadx-skill-smith（元 skill v0.1.0）。
#   tag-renumber 的 SKILL L68 明写"scripts/ 随 skill 分发，解析与配对禁止现场重写"——只拷 SKILL.md = 规矩空转。
PRESET_SKILLS = ('cadx-drawing-audit', 'cadx-tag-renumber', 'cadx-skill-smith')
for _ps in PRESET_SKILLS:
    _ps_dir = f'{PKG_SRC}/skills/{_ps}'
    _ps_skill = f'{_ps_dir}/SKILL.md'
    assert os.path.exists(_ps_skill), f'断言失败: {_ps_skill} 不存在 —— 预置技能清单未入位'
    # SKILL.md 必入
    arc_map[f'skills/{_ps}/SKILL.md'] = _ps_skill
    # 其余文件（scripts/ 等）整目录同入——skill 自包含
    for _root, _dirs, _files in os.walk(_ps_dir):
        for _fn in _files:
            if _fn == 'SKILL.md':
                continue
            _full = os.path.join(_root, _fn)
            _rel = 'skills/' + os.path.relpath(_full, f'{PKG_SRC}/skills').replace('\\', '/')
            arc_map[_rel] = _full
print(f"预置技能 {len(PRESET_SKILLS)} 件整目录入包: {', '.join(PRESET_SKILLS)}")

# 2e. 用户文档（woody 拍板：放包里，离线可读）
# 2e1. zip 内 README 链接重写（2026-11-28）：
#   仓库版 README 用 docs/<lang>/... 相对路径（GitHub 树形态）——zip 内没有 docs/ 层，
#   不重写会 404。规则：
#   ① docs/<lang>/MANUAL-INSTALL → 包内根级文件名（MANUAL-INSTALL[.zh-CN].md）
#   ② 其余 docs/<lang>/X（ARCHITECTURE/TESTING/TRADEMARK-NOTES）→ GitHub 绝对 URL（包内不存在）
#   ③ ../../releases → GitHub Releases 绝对 URL
#   ④ docs/figures/demo/ → figures/demo/（0481000 README 加 demo GIF 后首次打包被 5f3 拦截——
#     同 gcad aabf545：链接重写规则 +1，figures/demo 随包分发，缺件=README 破图）
GITHUB_REPO_URL = 'https://github.com/woodystory/cad-mcp-for-autocad'

def rewrite_readme_for_zip(text: str) -> str:
    text = text.replace('docs/zh-CN/MANUAL-INSTALL.md', 'MANUAL-INSTALL.zh-CN.md')
    text = text.replace('docs/en/MANUAL-INSTALL.md', 'MANUAL-INSTALL.md')
    text = text.replace('docs/figures/demo/', 'figures/demo/')
    text = text.replace('docs/zh-CN/', f'{GITHUB_REPO_URL}/blob/main/docs/zh-CN/')
    text = text.replace('docs/en/', f'{GITHUB_REPO_URL}/blob/main/docs/en/')
    text = text.replace('../../releases', f'{GITHUB_REPO_URL}/releases')
    return text

for arc, p in docs_need.items():
    if arc in ('README.md', 'README.zh-CN.md'):
        raw = open(p, encoding='utf-8').read()
        arc_map[arc] = ('bytes', rewrite_readme_for_zip(raw).encode('utf-8'))
    else:
        arc_map[arc] = p

# 2e2. 安装教程截图（MANUAL-INSTALL 引用 ../figures/install/，zip 内保持同构相对路径）
for f in fig_files:
    arc_map[f'figures/install/{f}'] = os.path.join(FIG_DIR, f)

# 2e3. README demo GIF 随包分发（0481000 引入——链接重写后指向 figures/demo/，缺件=README 破图）
DEMO_DIR = 'docs/figures/demo'
demo_files = sorted(os.listdir(DEMO_DIR)) if os.path.isdir(DEMO_DIR) else []
assert demo_files, f'断言失败: {DEMO_DIR} 无文件 —— README demo 图缺失'
for f in demo_files:
    arc_map[f'figures/demo/{f}'] = os.path.join(DEMO_DIR, f)
print(f'  ✓ demo GIF {len(demo_files)} 张随包（README 链接重写后同构相对路径）')

# 2f. manifest.json（自述版本/年份/校验）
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
# v1.1.0 起长期形态（12-30 15:07 woody 终裁）：zip 内套顶级文件夹 cad-mcp-for-autocad-win-x64/——
# 大部分用户不用默认解压（7-Zip"解压到当前位置"/Expand-Archive 会撒一地）。此形态替代 v1.0.2 平铺定案。
# 代价自洽：MANUAL-INSTALL "<解压目录>\server\..." 语义不变（用户把顶级文件夹当解压目录即可）；
# mcp.json 相对路径不变（cwd=顶级文件夹）。所有 arc 键统一加前缀。
TOP = 'cad-mcp-for-autocad-win-x64'
if os.path.exists(OUT_ZIP):
    os.remove(OUT_ZIP)
with zipfile.ZipFile(OUT_ZIP, 'w', zipfile.ZIP_DEFLATED) as z:
    for rel in sorted(arc_map):
        v = arc_map[rel]
        arc_name = f'{TOP}/{rel}'
        if isinstance(v, tuple) and v[0] == 'bytes':
            z.writestr(arc_name, v[1])
        else:
            z.write(v, arc_name)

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
# 5a0. 顶级文件夹唯一（v1.1.0 形态：所有条目在 TOP/ 下，防解压撒一地）
tops = {n.split('/')[0] for n in names if not n.endswith('/')}
assert tops == {TOP}, f'终验失败: 顶级目录不唯一 {sorted(tops)}'
# 终验统一剥前缀（以下检查逻辑与 v1.0 时代一致，只看 TOP/ 内部相对路径）
rel_names = [n[len(TOP)+1:] for n in names if not n.endswith('/')]
# 5a. 零重复
dups = {n for n in names if names.count(n) > 1}
assert not dups, f'终验失败: 重复条目 {sorted(dups)[:5]}'
# 5b. 三壳 PE 头（根位置正确）
three = sorted(n for n in rel_names if re.match(r'server/bundle/Contents/acad\d+\.dll$', n))
assert len(three) == 3, f'终验失败: 三壳不齐 {three}'
for n in three:
    assert z.read(f'{TOP}/{n}')[:2] == b'MZ', f'{n} 非 PE 文件'
# 5c. server 在顶级文件夹根（解压即用——用户/VM 配置的路径必须匹配）
assert 'server/CadMcp.Server.exe' in rel_names, '终验失败: server 未在顶级文件夹根'
# 5d. 零源码泄漏（用户包不该带 .cs/.csproj/tests/docs 源码目录）
leak = [n for n in rel_names if n.endswith(('.cs', '.csproj', '.slnx')) or n.startswith(('src/', 'tests/', 'contract/', 'scripts/'))]
assert not leak, f'终验失败: 源码泄漏 {leak[:5]}'
# 5e. 零 DLP 密文 XML
xml_ok = all(z.read(f'{TOP}/{n}').startswith(b'\xef\xbb\xbf<?xml') for n in rel_names if n.endswith('PackageContents.xml'))
assert xml_ok, '终验失败: 存在非明文 XML'
# 5e2. server dll 内嵌模板版本 == 打包版本（2026-11-28 事故防线）
srv_dll = z.read(f'{TOP}/server/CadMcp.Server.dll')
expected_xml = ('AppVersion="' + VERSION + '"').encode('utf-16le')
assert expected_xml in srv_dll, f'终验失败: server dll 内嵌版本不是 {VERSION}（极可能是包源旧 dll 混入）'
old_stamp = ('AppVersion="0.1.3"').encode('utf-16le')
assert old_stamp not in srv_dll, '终验失败: server dll 残留 0.1.3 旧版本戳'
# 5e3. build provenance 标识（AssemblyMetadata BuildTag——CLI 元数据 blob 为 UTF-8）
expected_bt = BUILD_ID.encode('utf-8')
assert expected_bt in srv_dll, f'终验失败: server dll 缺 AssemblyMetadata BuildTag {BUILD_ID}'
print(f'  ✓ server dll 内嵌版本 = {VERSION}（无 0.1.3 残留；build provenance {BUILD_ID} 在位）')
# 5f. 用户文档齐备
for arc in docs_need:
    assert arc in rel_names, f'终验失败: 缺文档 {arc}'
# 5f3. zip 内 README 链接闭合（所有相对链接必须可解析——docs/ 前缀已重写为包内根级或绝对 URL）
import posixpath as _pp
for doc in ['README.md', 'README.zh-CN.md']:
    text = z.read(f'{TOP}/{doc}').decode('utf-8')
    for link in re.findall(r'\]\(([^)#h][^)]*)\)', text):
        target = _pp.normpath(_pp.join(posixpath.dirname(doc), link))
        assert target in rel_names, f'终验失败: {doc} 相对链接 {link} → {target} 在包内不存在'
print('  ✓ zip 内 README 相对链接全部闭合（MANUAL-INSTALL 指向包内文件，其余指 GitHub）')
# 5f2. 截图齐备 + 文档引用闭合（zip 内 MANUAL-INSTALL 引用 ../figures/install/ 可解析）
fig_arc = [n for n in rel_names if n.startswith('figures/install/')]
assert len(fig_arc) == len(fig_files), f'终验失败: 截图数不符 {len(fig_arc)}/{len(fig_files)}'
for doc in ['MANUAL-INSTALL.md', 'MANUAL-INSTALL.zh-CN.md']:
    text = z.read(f'{TOP}/{doc}').decode('utf-8')
    for ref in re.findall(r'\.\./figures/install/([^)]+)\)', text):
        assert f'figures/install/{ref}' in rel_names, f'终验失败: {doc} 引用截图 {ref} 未随包'
print('  ✓ 截图随包且文档引用闭合')
# 5g. manifest 一致
mf = json.loads(z.read(f'{TOP}/manifest.json'))
assert mf['version'] == VERSION and len(mf['packedAutocadYears']) == 3
assert mf['build'] == STAMP, f"终验失败: manifest.build={mf['build']} ≠ STAMP={STAMP}"
# 5g2. connector-meta 版本一致（12-30 补：源文件漏升 1.0.2 曾漏进 v1.1.0 包；gcad pack 三戳联动同款）
cm = json.loads(z.read(f'{TOP}/connector-meta.json'))
assert cm['version'] == VERSION, f"终验失败: connector-meta.version={cm['version']} ≠ {VERSION}"

sz = os.path.getsize(OUT_ZIP)
print(f'  ✓ 顶级文件夹 {TOP}/ 唯一（防解压撒一地）')
print(f'  ✓ server 在 {TOP}/ 根（解压即用）')
print(f'  ✓ 三壳 dll ×3 齐全（PE 头核验）')
print(f'  ✓ 零源码泄漏 / 零重复 / 零 DLP 密文')
print(f'  ✓ 用户文档 {len(docs_need)} 件 + manifest.json')
print(f'  ✓ 总计 {len(names)} 文件, {sz/1024/1024:.2f} MB')
print(f'\n产出: {OUT_NAME}\n      {OUT_SHA}')
print(f'      sha256 = {h[:16]}...')
