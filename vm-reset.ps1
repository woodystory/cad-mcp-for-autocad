#requires -Version 5.1
<#
  CAD-MCP 完整卸载脚本（干净环境复现用）
  ------------------------------------------------------------------
  默认 DRY-RUN：只列出将要删除/修改的内容，不动任何东西。
  真正执行：加 -Execute

  用法（VM 里）：
    powershell -NoProfile -ExecutionPolicy Bypass -File .\vm-reset.ps1
    powershell -NoProfile -ExecutionPolicy Bypass -File .\vm-reset.ps1 -Execute

  清理范围（只碰本产品相关，别的一概不动）：
    A. 进程      CadMcp.Server.exe 残留
    B. WorkBuddy ~/.workbuddy/connectors/default/mcp.json 的 cad-mcp 条目
                 ~/.workbuddy/mcp.json 的 cad-mcp 条目
                 ~/.workbuddy/mcp-approvals.json 的 cad-mcp 批准
    C. 桥文件    %APPDATA%\Autodesk\ApplicationPlugins\cad-mcp*.bundle*
    D. 发现文件  %LOCALAPPDATA%\cad-mcp-*（discovery / diag / 各 family）
    E. 注册表    AutoCAD R*\ACAD-*\Applications\CadMcpBridge.Acad25
                 AutoCAD R*\ACAD-*\AssemblyMap 的 acad25 值
                 AutoCAD R*\ACAD-*\Loaded\*cad-mcp*.bundle 子树
                 Variables\TRUSTEDPATHS 里的 ApplicationPlugins 路径（恢复原状）
#>
param([switch]$Execute)

$ErrorActionPreference = "Continue"
$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$mode = if ($Execute) { "EXECUTE" } else { "DRY-RUN (nothing is changed)" }
$changed = 0

function Head($t) {
    Write-Host ""
    Write-Host ("=" * 72)
    Write-Host ("  " + $t)
    Write-Host ("=" * 72)
}
function Plan($desc) { Write-Host ("  [plan] " + $desc) }
function WriteJsonNoBom($path, $json) {
    [System.IO.File]::WriteAllText($path, $json, (New-Object System.Text.UTF8Encoding($false)))
}
function Done($desc) { Write-Host ("  [done] " + $desc); $script:changed++ }
function Skip($desc) { Write-Host ("  [skip] " + $desc) }

Write-Host ""
Write-Host "  CAD-MCP full reset      MODE = $mode"

# ---------------------------------------------------------------- A. processes
Head "A) leftover processes"
$srv = Get-Process CadMcp.Server -ErrorAction SilentlyContinue
if ($srv) {
    foreach ($p in $srv) {
        Plan ("kill CadMcp.Server.exe  pid=" + $p.Id)
        if ($Execute) { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue; Done ("killed pid " + $p.Id) }
    }
} else { Skip "no CadMcp.Server.exe running" }

$acad = Get-Process acad -ErrorAction SilentlyContinue
if ($acad) {
    foreach ($p in $acad) { Plan ("WARN acad.exe still running (pid=" + $p.Id + ") - CLOSE IT BEFORE running -Execute, otherwise AutoCAD rewrites the registry on exit") }
} else { Skip "AutoCAD not running (good)" }

# ------------------------------------------------------- B. WorkBuddy connector
Head "B) WorkBuddy connector registration"

# B1. live config
$cfg = Join-Path $env:USERPROFILE ".workbuddy\connectors\default\mcp.json"
if (Test-Path $cfg) {
    $raw = Get-Content $cfg -Raw
    if ($raw -match '"cad-mcp"') {
        Plan ("remove  mcpServers.cad-mcp  from  $cfg")
        if ($Execute) {
            Copy-Item $cfg "$cfg.bak-$stamp" -Force
            $j = $raw | ConvertFrom-Json
            $j.mcpServers.PSObject.Properties.Remove("cad-mcp")
            WriteJsonNoBom $cfg ($j | ConvertTo-Json -Depth 30)
            Done ("cad-mcp removed (backup: mcp.json.bak-$stamp)")
        }
    } else { Skip "cad-mcp not present in connectors/default/mcp.json" }
} else { Skip "connectors/default/mcp.json not found" }

# B2. legacy config
$legacy = Join-Path $env:USERPROFILE ".workbuddy\mcp.json"
if (Test-Path $legacy) {
    $raw2 = Get-Content $legacy -Raw
    if ($raw2 -match '"cad-mcp"') {
        Plan ("remove  mcpServers.cad-mcp  from  $legacy  (legacy file)")
        if ($Execute) {
            Copy-Item $legacy "$legacy.bak-$stamp" -Force
            $j2 = $raw2 | ConvertFrom-Json
            $j2.mcpServers.PSObject.Properties.Remove("cad-mcp")
            WriteJsonNoBom $legacy ($j2 | ConvertTo-Json -Depth 30)
            Done "cad-mcp removed from legacy mcp.json"
        }
    } else { Skip "cad-mcp not present in legacy mcp.json" }
} else { Skip "legacy ~/.workbuddy/mcp.json not found" }

# B3. approvals
$appr = Join-Path $env:USERPROFILE ".workbuddy\mcp-approvals.json"
if (Test-Path $appr) {
    $rawA = Get-Content $appr -Raw
    if ($rawA -match 'cad-mcp') {
        Plan ("remove  cad-mcp approval keys  from  $appr")
        if ($Execute) {
            Copy-Item $appr "$appr.bak-$stamp" -Force
            $ja = $rawA | ConvertFrom-Json
            $keys = @($ja.PSObject.Properties.Name | Where-Object { $_ -match 'cad-mcp' })
            foreach ($k in $keys) { $ja.PSObject.Properties.Remove($k) }
            WriteJsonNoBom $appr ($ja | ConvertTo-Json -Depth 10)
            Done ("removed " + $keys.Count + " approval key(s)")
        }
    } else { Skip "no cad-mcp approval key" }
} else { Skip "mcp-approvals.json not found" }

# --------------------------------------------------------------- C. bridge files
Head "C) installed bridge bundles"
$plugRoot = Join-Path $env:APPDATA "Autodesk\ApplicationPlugins"
if (Test-Path $plugRoot) {
    $bundles = Get-ChildItem $plugRoot -Directory -Filter "cad-mcp*" -ErrorAction SilentlyContinue
    if (-not $bundles) { Skip "no cad-mcp*.bundle under $plugRoot" }
    foreach ($b in $bundles) {
        $n = (Get-ChildItem $b.FullName -Recurse -File -ErrorAction SilentlyContinue | Measure-Object).Count
        Plan ("delete dir  " + $b.FullName + "   (" + $n + " files)")
        if ($Execute) { Remove-Item $b.FullName -Recurse -Force -ErrorAction SilentlyContinue; Done ("deleted " + $b.Name) }
    }
} else { Skip "$plugRoot not found" }

# ------------------------------------------------------- D. discovery / diag dirs
Head "D) discovery + diag dirs (%LOCALAPPDATA%)"
$locals = Get-ChildItem $env:LOCALAPPDATA -Directory -Filter "cad-mcp-*" -ErrorAction SilentlyContinue
if (-not $locals) { Skip "no cad-mcp-* dir under %LOCALAPPDATA%" }
foreach ($d in $locals) {
    $n = (Get-ChildItem $d.FullName -Recurse -File -ErrorAction SilentlyContinue | Measure-Object).Count
    Plan ("delete dir  " + $d.FullName + "   (" + $n + " files)")
    if ($Execute) { Remove-Item $d.FullName -Recurse -Force -ErrorAction SilentlyContinue; Done ("deleted " + $d.Name) }
}

# ------------------------------------------------------------------- E. registry
Head "E) AutoCAD registry traces"
$acadKey = "HKCU:\Software\Autodesk\AutoCAD"
if (-not (Test-Path $acadKey)) { Skip "HKCU:\Software\Autodesk\AutoCAD not found" }
else {
    $vers = Get-ChildItem $acadKey -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match "^R\d" }
    foreach ($v in $vers) {
        $prods = Get-ChildItem $v.PSPath -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match "^ACAD-" }
        foreach ($prod in $prods) {
            $pname = $v.PSChildName + "\" + $prod.PSChildName

            # E1. Applications\CadMcpBridge.*
            $apps = Join-Path $prod.PSPath "Applications"
            if (Test-Path $apps) {
                Get-ChildItem $apps -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match "CadMcp" } | ForEach-Object {
                    Plan ("delete key  " + $pname + "\Applications\" + $_.PSChildName)
                    if ($Execute) { Remove-Item $_.PSPath -Recurse -Force -ErrorAction SilentlyContinue; Done ("removed Applications\" + $_.PSChildName) }
                }
            }

            # E2. AssemblyMap\acad25
            $am = Join-Path $prod.PSPath "AssemblyMap"
            if (Test-Path $am) {
                $amProps = Get-ItemProperty $am -ErrorAction SilentlyContinue
                if ($amProps -and ($amProps.PSObject.Properties.Name -contains "acad25")) {
                    Plan ("delete value  " + $pname + "\AssemblyMap\acad25 = " + $amProps.acad25)
                    if ($Execute) { Remove-ItemProperty $am -Name "acad25" -Force -ErrorAction SilentlyContinue; Done "removed AssemblyMap\acad25" }
                }
            }

            # E3. Loaded\<path>*cad-mcp*
            $loaded = Join-Path $prod.PSPath "Loaded"
            if (Test-Path $loaded) {
                Get-ChildItem $loaded -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match "cad-mcp" } | ForEach-Object {
                    Plan ("delete key  " + $pname + "\Loaded\" + $_.PSChildName)
                    if ($Execute) { Remove-Item $_.PSPath -Recurse -Force -ErrorAction SilentlyContinue; Done ("removed Loaded\" + $_.PSChildName) }
                }
            }

            # E4. TRUSTEDPATHS - restore (BOTH places: config-level + profile-level)
            $varKeys = @()
            $cfgVars = Join-Path $prod.PSPath "Variables"
            if (Test-Path $cfgVars) { $varKeys += [pscustomobject]@{ Path = $cfgVars; Label = "config" } }
            $profRoot = Join-Path $prod.PSPath "Profiles"
            if (Test-Path $profRoot) {
                Get-ChildItem $profRoot -ErrorAction SilentlyContinue | ForEach-Object {
                    $vp = Join-Path $_.PSPath "Variables"
                    if (Test-Path $vp) { $varKeys += [pscustomobject]@{ Path = $vp; Label = ("profile " + $_.PSChildName) } }
                }
            }
            foreach ($vk in $varKeys) {
                $vars = Get-ItemProperty $vk.Path -ErrorAction SilentlyContinue
                $tp = $vars.TRUSTEDPATHS
                $label = $pname + " \ Variables(" + $vk.Label + ")"
                if ($tp -and $tp -match "ApplicationPlugins") {
                    $kept = @($tp.Split(";") | Where-Object { $_.Trim() -ne "" -and $_.Trim() -notmatch "ApplicationPlugins" })
                    $newTp = ($kept -join ";")
                    Plan ("TRUSTEDPATHS [" + $label + "]:  '" + $tp + "'  ->  '" + $newTp + "'")
                    if ($Execute) {
                        if ($newTp -eq "") { Remove-ItemProperty $vk.Path -Name "TRUSTEDPATHS" -Force -ErrorAction SilentlyContinue }
                        else { Set-ItemProperty $vk.Path -Name "TRUSTEDPATHS" -Value $newTp -Force }
                        Done ("TRUSTEDPATHS restored: " + $label)
                    }
                } else {
                    Skip ("TRUSTEDPATHS clean: " + $label + "  (value=" + $tp + ")")
                }
            }
        }
    }
}

# ------------------------------------------------------------------------ exit
Head "SUMMARY"
if ($Execute) {
    Write-Host ("  changed items: " + $changed)
    Write-Host ""
    Write-Host "  NEXT (clean-room test):"
    Write-Host "   1. fully quit WorkBuddy (tray icon too) and restart it"
    Write-Host "   2. verify connector list no longer shows cad-mcp"
    Write-Host "   3. follow the from-scratch install steps"
} else {
    Write-Host "  DRY-RUN finished - nothing changed."
    Write-Host "  Re-run with -Execute to apply, e.g.:"
    Write-Host "    powershell -NoProfile -ExecutionPolicy Bypass -File .\vm-reset.ps1 -Execute"
}
Write-Host ""
