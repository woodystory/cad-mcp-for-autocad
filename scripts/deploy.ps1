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

Write-Host "== 步骤 3: 新鲜度验证（部署版 >= 各源码最后修改时间——防部署旧产物）==" -ForegroundColor Cyan
# 2026-11-20 修正：原"同批次"校验把增量编译的正常跳过误判为异常（只改 Bridge 时 Shared 合法不变）
# 改判据：部署 DLL 的 mtime 必须 >= 对应源码目录的最新 mtime
function Get-LatestSourceTime($projDir) {
    $latest = [datetime]::MinValue
    Get-ChildItem "$projDir" -Recurse -Filter "*.cs" | ForEach-Object {
        if ($_.LastWriteTimeUtc -gt $latest) { $latest = $_.LastWriteTimeUtc }
    }
    return $latest
}
foreach ($pair in @(@("CadMcp.Bridge.dll", "src\CadMcp.Bridge"), @("CadMcp.Shared.dll", "src\CadMcp.Shared"))) {
    $dllName = $pair[0]; $projRel = $pair[1]
    $deployed = (Get-Item "$dst\$dllName").LastWriteTimeUtc
    $srcTime = Get-LatestSourceTime "$PSScriptRoot\..\$projRel"
    if ($deployed -lt $srcTime) {
        throw "$dllName 部署版早于源码修改（$($srcTime.ToString('HH:mm:ss'))）——publish 未含最新代码"
    }
    Write-Host "  $dllName 新鲜度 OK"
}

Write-Host "== 步骤 4: 时间戳验证 ==" -ForegroundColor Cyan
$now = Get-Date
foreach ($dll in @("CadMcp.Bridge.dll", "CadMcp.Shared.dll", "acad25.dll")) {
    $age = ($now - (Get-Item "$dst\$dll").LastWriteTime).TotalSeconds
    if ($age -gt 120) { throw "$dll 时间戳过早（$age s 前）——复制未生效" }
    Write-Host "  $dll OK"
}

Write-Host "== 部署完成——最终裁决=D4 真机加载 ==" -ForegroundColor Green
