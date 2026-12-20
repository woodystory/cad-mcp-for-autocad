# CAD-MCP bundle 打包脚本（M3.3-G2）
# clean -> publish -> PackageContents -> 载荷校验（缺件拒绝）
param(
    [string]$OutDir = "shells/acad25/bundle",
    [string]$DeployDir = "$env:APPDATA\Autodesk\ApplicationPlugins\cad-mcp.bundle",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$root = "."
if ($PSScriptRoot) { $root = Split-Path $PSScriptRoot -Parent }

if (-not $SkipBuild) {
    Write-Host "=== 1. clean ==="
    dotnet clean "shells/acad25" -c Release | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "clean 失败" }

    Write-Host "=== 2. publish ==="
    dotnet publish "shells/acad25" -c Release -o "$OutDir/Contents" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "publish 失败" }
} else {
    Write-Host "=== SkipBuild 模式：跳过构建，只做校验 ==="
}

Write-Host "=== 3. PackageContents.xml ==="
$pc = @"
<?xml version="1.0" encoding="utf-8"?>
<ApplicationPackage SchemaVersion="1.0"
    AppVersion="0.1.0" Name="CAD-MCP" Description="AutoCAD via MCP"
    ProductCode="{C436E145-D603-48FB-AC59-E1CE7CD8FA83}" AppNameSpace="urn:autodesk:Autodesk.AutoCAD.ApplicationModules.AddIn">
  <CompanyDetails Name="CAD-MCP Project" Email="woody0123@126.com"/>
  <Components Description="AutoCAD 2025/2026">
    <RuntimeRequirements OS="Win64" Platform="AutoCAD" SeriesMin="R25.0" SeriesMax="R27.0"/>
    <ComponentEntry AppName="CadMcpAcad25" ModuleName="./Contents/acad25.dll" AppType="NET" LoadOnCommandInvocation="False" LoadOnAutoCADStartup="True" LoadOnRequest="True"/>
  </Components>
</ApplicationPackage>
"@
Set-Content -Path "$OutDir/PackageContents.xml" -Value $pc -Encoding UTF8

Write-Host "=== 4. 载荷校验（缺件拒绝） ==="
# 单文件形态（B-13/B-14 后定案）：Bridge/Shared 源码经 csproj Compile Include 编进壳 dll，
# bundle 只剩一个程序集——required 不再校验 CadMcp.Bridge.dll / CadMcp.Shared.dll（2026-12-20 修正，
# 旧清单为多程序集时代残留，对现形态必然误报缺件）。run-server.cmd 为手工放置件，不属 publish 输出，不入清单。
$required = @("acad25.dll", "acad25.pdb", "acad25.deps.json", "PackageContents.xml")
$missing = @()
foreach ($f in $required) {
    if (-not (Test-Path "$OutDir/Contents/$f") -and -not (Test-Path "$OutDir/$f")) {
        $missing += $f
    }
}
if ($missing.Count -gt 0) {
    throw "缺件拒绝：$($missing -join ', ') —— 打包中止"
}
Write-Host "载荷齐备：$($required.Count) 项全 ✓"

Write-Host "=== 5. SKILL.md 就位（B-17 分发层：包顶层供人看/宿主扫描） ==="
$skillSrc = "cad-mcp-for-autocad/skills/cad-mcp-for-autocad/SKILL.md"
if (-not (Test-Path $skillSrc)) { throw "分发层缺件：cad-mcp-for-autocad/skills/cad-mcp-for-autocad/SKILL.md" }
$skillDst = Join-Path $OutDir "Contents/SKILL.md"
Copy-Item $skillSrc $skillDst -Force
$skillLines = (Get-Content $skillDst).Count
if ($skillLines -gt 200) { throw "SKILL.md 正文超限：$skillLines 行 > 200（catalog 警告阈值——先裁剪再打包）" }
Write-Host "SKILL.md 就位：$skillLines 行（≤200 ✓）"

Write-Host "=== 6. PackageContents 就位 ==="
if (-not (Test-Path "$OutDir/Contents/PackageContents.xml")) {
    Copy-Item "$OutDir/PackageContents.xml" "$OutDir/Contents/PackageContents.xml"
}

Write-Host "=== 打包完成：$OutDir ==="
