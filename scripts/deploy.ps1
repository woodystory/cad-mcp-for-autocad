# cad-mcp 部署链固化脚本（lessons 规则 9 长效机制——2026-11-20 M2.2 自查 #1 三犯后固化）
# 用法: .\scripts\deploy.ps1   （CAD 必须先关闭——脚本不杀进程，交给人判断）
$ErrorActionPreference = "Stop"

Write-Host "== 步骤 1: publish ==" -ForegroundColor Cyan
dotnet publish "$PSScriptRoot\..\shells\acad25" -c Release -o "$PSScriptRoot\..\shells\acad25\bundle\Contents"
if ($LASTEXITCODE -ne 0) { throw "publish 失败" }

$src = "$PSScriptRoot\..\shells\acad25\bundle\Contents"
$dst = "$env:APPDATA\Autodesk\ApplicationPlugins\cad-mcp.bundle\Contents"

Write-Host "== 步骤 2: 复制三件 ==" -ForegroundColor Cyan
foreach ($dll in @("CadMcp.Bridge.dll", "CadMcp.Shared.dll", "acad25.dll")) {
    Copy-Item "$src\$dll" "$dst\$dll" -Force
}

Write-Host "== 步骤 3: 组合验证（Bridge/Shared 同批次——防半新半旧）==" -ForegroundColor Cyan
$tBridge = (Get-Item "$dst\CadMcp.Bridge.dll").LastWriteTimeUtc
$tShared = (Get-Item "$dst\CadMcp.Shared.dll").LastWriteTimeUtc
if ([Math]::Abs(($tBridge - $tShared).TotalSeconds) -gt 60) {
    throw "Bridge/Shared 非同批次（差 $([Math]::Abs(($tBridge - $tShared).TotalSeconds))s）——半新半旧组合会 TypeLoad"
}
Write-Host "  同批次 OK"

Write-Host "== 步骤 4: 时间戳验证 ==" -ForegroundColor Cyan
$now = Get-Date
foreach ($dll in @("CadMcp.Bridge.dll", "CadMcp.Shared.dll", "acad25.dll")) {
    $age = ($now - (Get-Item "$dst\$dll").LastWriteTime).TotalSeconds
    if ($age -gt 120) { throw "$dll 时间戳过早（$age s 前）——复制未生效" }
    Write-Host "  $dll OK"
}

Write-Host "== 部署完成——最终裁决=D4 真机加载 ==" -ForegroundColor Green
