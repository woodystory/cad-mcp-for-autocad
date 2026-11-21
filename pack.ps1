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
    ProductCode="{8F3A2C61-4E9B-4E44-9A7C-CADMCP202601}" AppNameSpace="urn:autodesk:Autodesk.AutoCAD.ApplicationModules.AddIn">
  <CompanyDetails Name="CAD-MCP Project" Url="https://github.com/cad-mcp" Email="cad-mcp@example.com"/>
  <Components Description="AutoCAD 2025/2026">
    <RuntimeRequirements OS="Win64" Platform="AutoCAD" SeriesMin="R25.0" SeriesMax="R26.0"/>
    <ComponentEntry AppName="CadMcpAcad25" ModuleName="./Contents/acad25.dll" AppType="NET" LoadOnCommandInvocation="False" LoadOnAutoCADStartup="True" LoadOnRequest="True"/>
  </Components>
</ApplicationPackage>
"@
Set-Content -Path "$OutDir/PackageContents.xml" -Value $pc -Encoding UTF8

Write-Host "=== 4. 载荷校验（缺件拒绝） ==="
$required = @("acad25.dll", "acad25.pdb", "acad25.deps.json", "CadMcp.Bridge.dll", "CadMcp.Bridge.pdb", "CadMcp.Shared.dll", "PackageContents.xml")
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

Write-Host "=== 5. PackageContents 就位 ==="
if (-not (Test-Path "$OutDir/Contents/PackageContents.xml")) {
    Copy-Item "$OutDir/PackageContents.xml" "$OutDir/Contents/PackageContents.xml"
}

Write-Host "=== 打包完成：$OutDir ==="
