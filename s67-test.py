import os, json, re

# ===== S6: 路由单测（模拟三版本注册表→3 键各指对应 dll）=====
# 真注册表不能在开发机乱写（HKCU 会影响本机）——单测用内存模拟验证映射逻辑本身。
# 映射逻辑已抽成 seriesMap 字典，这里直接测字典与路径合成规则。
series_map = {"R25.0": "25", "R25.1": "26", "R26.0": "27"}
contents = os.path.abspath('cad-mcp-for-autocad/server/bundle/Contents')

print('=== S6: 路由映射单测 ===')
cases = [
    ('R25.0', 'acad25.dll', 'CadMcpBridge.Acad25'),
    ('R25.1', 'acad26.dll', 'CadMcpBridge.Acad26'),
    ('R26.0', 'acad27.dll', 'CadMcpBridge.Acad27'),
]
all_ok = True
for series, dll, key in cases:
    shell = series_map.get(series)
    loader = os.path.join(contents, f'acad{shell}.dll') if shell else None
    kname = f'CadMcpBridge.Acad{shell}' if shell else None
    exists = os.path.exists(loader) if loader else False
    ok = shell and exists and kname == key
    all_ok &= ok
    print(f'  {series} → shell={shell} LOADER存在={exists} 键={kname}  {"✓" if ok else "✗"}')

print()
print('=== S7: 降级单测（壳缺失 → skip + 不写键）===')
# 场景：机器注册表出现 R24.0（旧版）或未来 R26.1——无映射 → skip
for series in ['R24.0', 'R26.1', 'R27.0']:
    shell = series_map.get(series)
    print(f'  {series} → shell={shell}（None=跳过，不写键）{"✓" if shell is None else "✗ 应跳过"}')
    all_ok &= shell is None

# 场景：映射存在但 dll 缺失 → skip
os.rename(os.path.join(contents, 'acad27.dll'), os.path.join(contents, 'acad27.dll.bak'))
shell = series_map['R26.0']
loader = os.path.join(contents, f'acad{shell}.dll')
exists = os.path.exists(loader)
print(f'  R26.0 + acad27.dll 临时移除 → 存在={exists}（False=会跳过）{"✓" if not exists else "✗"}')
os.rename(os.path.join(contents, 'acad27.dll.bak'), os.path.join(contents, 'acad27.dll'))
print('  acad27.dll 已还原')

print()
print('S6+S7:', '✓ 全过' if all_ok else '✗ 有失败')

# ===== S5: PackageContents 合法性 =====
import xml.etree.ElementTree as ET
print()
print('=== S5: PackageContents ===')
p = 'cad-mcp-for-autocad/server/bundle/PackageContents.xml'
try:
    root = ET.fromstring(open(p, encoding='utf-8-sig').read())
    entries = [c.get('AppName') for c in root.iter('ComponentEntry')]
    rr = root.find('.//RuntimeRequirements')
    smax = rr.get('SeriesMax'); smin = rr.get('SeriesMin')
    ver = root.get('AppVersion')
    print(f'  解析 ✓  AppVersion={ver}  ComponentEntry={entries}  SeriesMin={smin} SeriesMax={smax}')
    ok5 = (entries == ['CadMcpAcad25','CadMcpAcad26','CadMcpAcad27'] and smax == 'R26.0' and ver == '0.1.3')
    print(f'  三入口+R26.0 封顶+0.1.3: {"✓" if ok5 else "✗"}')
except Exception as e:
    print(f'  ✗ 解析失败 {e}'); ok5 = False
