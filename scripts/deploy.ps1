# cad-mcp ????????lessons ?? 9 ??????2026-11-20 M2.2 ?? #1 ??????
# ??: .\scripts\deploy.ps1   ?CAD ????????????????????
$ErrorActionPreference = "Stop"

Write-Host "== Step 1: publish ==" -ForegroundColor Cyan
dotnet publish "$PSScriptRoot\..\shells\acad25" -c Release -o "$PSScriptRoot\..\shells\acad25\bundle\Contents"
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

$src = "$PSScriptRoot\..\shells\acad25\bundle\Contents"
$dst = "$env:APPDATA\Autodesk\ApplicationPlugins\cad-mcp.bundle\Contents"

Write-Host "== Step 2: copy 3 DLLs ==" -ForegroundColor Cyan
foreach ($dll in @("CadMcp.Bridge.dll", "CadMcp.Shared.dll", "acad25.dll")) {
    Copy-Item "$src\$dll" "$dst\$dll" -Force
}

Write-Host "== Step 3: freshness check ==" -ForegroundColor Cyan
# 2026-11-20 ????"???"???????????????????? Bridge ? Shared ?????
# ?????? DLL ? mtime ?? >= ????????? mtime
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
        throw "$dllName older than source - publish missing latest code"
    }
    Write-Host "  $dllName freshness OK"
}

Write-Host "== Step 4: timestamp check ==" -ForegroundColor Cyan
$now = Get-Date
foreach ($dll in @("CadMcp.Bridge.dll", "CadMcp.Shared.dll", "acad25.dll")) {
    $age = ($now - (Get-Item "$dst\$dll").LastWriteTime).TotalSeconds
    if ($age -gt 120) { throw "$dll ??????$age s ?????????" }
    Write-Host "  $dll OK"
}

Write-Host "== ??????????=D4 ???? ==" -ForegroundColor Green
