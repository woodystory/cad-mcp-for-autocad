# VM-CLEAN-VERIFY: check whether all cad-mcp traces are gone (read-only, changes nothing)
# Run:  powershell -NoProfile -ExecutionPolicy Bypass -File "C:\cad-mcp-for-autocad\vm-verify-clean.ps1"
# Prereq: AutoCAD and WorkBuddy must be CLOSED (CAD writes registry back on exit)

$ErrorActionPreference = "SilentlyContinue"
$script:fail = 0
$script:warn = 0

function Chk($name, $ok, $detail) {
    if ($ok) {
        Write-Host "  [PASS] $name"
    } else {
        Write-Host "  [FAIL] $name"
        if ($detail) { Write-Host "         $detail" }
        $script:fail++
    }
}
function Warn($name, $detail) {
    Write-Host "  [WARN] $name"
    if ($detail) { Write-Host "         $detail" }
    $script:warn++
}
function Sec($t) {
    Write-Host ""
    Write-Host ("=" * 68)
    Write-Host $t
    Write-Host ("=" * 68)
}

Write-Host ""
Write-Host "  CAD-MCP clean-room verification   (read-only)"

# ---------------------------------------------------------------- A
Sec "A) Processes"
$p1 = Get-Process acad -ErrorAction SilentlyContinue
Chk "no acad.exe running" (-not $p1) ("still running: PID " + (($p1 | ForEach-Object { $_.Id }) -join ","))
$p2 = Get-Process CadMcp.Server -ErrorAction SilentlyContinue
Chk "no CadMcp.Server.exe running" (-not $p2) ("still running: PID " + (($p2 | ForEach-Object { $_.Id }) -join ","))

# ---------------------------------------------------------------- B
Sec "B) WorkBuddy connector config"
$wb = "$env:USERPROFILE\.workbuddy"
if (Test-Path "$wb\mcp.json") {
    $hit = (Select-String -Path "$wb\mcp.json" -Pattern "cad-mcp" -ErrorAction SilentlyContinue)
    Chk "mcp.json has no cad-mcp" (-not $hit) "found in $wb\mcp.json"
} else { Write-Host "  [PASS] mcp.json not present" }

$cfgs = Get-ChildItem "$wb\connectors" -Recurse -Filter "mcp.json" -ErrorAction SilentlyContinue
$bad = @()
foreach ($c in $cfgs) {
    if (Select-String -Path $c.FullName -Pattern "cad-mcp" -Quiet -ErrorAction SilentlyContinue) { $bad += $c.FullName }
}
Chk "connectors/**/mcp.json has no cad-mcp" ($bad.Count -eq 0) ($bad -join "; ")

if (Test-Path "$wb\mcp-approvals.json") {
    $hit2 = (Select-String -Path "$wb\mcp-approvals.json" -Pattern "cad-mcp" -ErrorAction SilentlyContinue)
    Chk "mcp-approvals.json has no cad-mcp" (-not $hit2) "found approval keys"
} else { Write-Host "  [PASS] mcp-approvals.json not present" }

# ---------------------------------------------------------------- C
Sec "C) Installed bridge bundles"
$rp = "$env:APPDATA\Autodesk\ApplicationPlugins"
$c1 = Get-ChildItem $rp -Filter "cad-mcp*" -ErrorAction SilentlyContinue
Chk "Roaming\ApplicationPlugins has no cad-mcp*" (-not $c1) (($c1 | ForEach-Object { $_.Name }) -join "; ")

$pf = "C:\Program Files\Autodesk\ApplicationPlugins"
# NB: a ".disabled" suffix is inert (AutoCAD only loads *.bundle), so it is not a leftover.
#     "AutoCAD-MCP-Server-2027.bundle.disabled" is an Autodesk-shipped stub, unrelated to this product.
$c2all = @(Get-ChildItem $pf -Filter "*cad-mcp*" -ErrorAction SilentlyContinue)
$c2 = @($c2all | Where-Object { $_.Name -notmatch "\.disabled$" })
Chk "ProgramFiles\ApplicationPlugins has no active cad-mcp*" ($c2.Count -eq 0) (($c2 | ForEach-Object { $_.Name }) -join "; ")
if ($c2all.Count -gt $c2.Count) {
    Write-Host "  (info) disabled/inert, ignorable:"
    @($c2all | Where-Object { $_.Name -match "\.disabled$" }) | ForEach-Object { Write-Host ("         " + $_.Name) }
}

Write-Host "  (info) active bundles still visible to AutoCAD:"
$all = Get-ChildItem $rp, $pf -Filter "*.bundle" -ErrorAction SilentlyContinue
if ($all) { $all | ForEach-Object { Write-Host ("         " + $_.FullName) } }
else { Write-Host "         (none)" }

# ---------------------------------------------------------------- D
Sec "D) Local data dirs"
$d = Get-ChildItem "$env:LOCALAPPDATA" -Filter "cad-mcp-*" -Directory -ErrorAction SilentlyContinue
Chk "no cad-mcp-* dir under LOCALAPPDATA" (-not $d) (($d | ForEach-Object { $_.FullName }) -join "; ")

# ---------------------------------------------------------------- E
Sec "E) AutoCAD registry traces"
$root = "HKCU:\Software\Autodesk\AutoCAD"
$verKeys = Get-ChildItem $root -ErrorAction SilentlyContinue
if (-not $verKeys) {
    Write-Host "  [PASS] no HKCU AutoCAD key at all"
} else {
    # E1: Loaded\*  (autoloader registration logs)
    $loadedHits = @()
    Get-ChildItem $root -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match "cad-mcp" -and $_.Name -match "Loaded" } |
        ForEach-Object { $loadedHits += $_.Name }
    Chk "no Loaded\*cad-mcp* keys" ($loadedHits.Count -eq 0) ($loadedHits -join "; ")

    # E2: Applications\CadMcp*  (the working autoload mechanism)
    $appHits = @()
    Get-ChildItem $root -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.PSChildName -match "^CadMcp" } |
        ForEach-Object { $appHits += $_.Name }
    Chk "no Applications\CadMcp* keys" ($appHits.Count -eq 0) ($appHits -join "; ")

    # E3: AssemblyMap value 'acad25'
    $mapHits = @()
    Get-ChildItem $root -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.PSChildName -eq "AssemblyMap" } |
        ForEach-Object {
            $it = Get-Item $_.PSPath
            if ($it.GetValueNames() -contains "acad25") { $mapHits += $_.Name }
        }
    Chk "no AssemblyMap\acad25 value" ($mapHits.Count -eq 0) ($mapHits -join "; ")

    # E4: TRUSTEDPATHS must be clean in BOTH config-level and profile-level
    $tpBad = @()
    $tpTotal = 0
    foreach ($vk in $verKeys) {
        $acads = Get-ChildItem $vk.PSPath -ErrorAction SilentlyContinue |
                 Where-Object { $_.PSChildName -match "^ACAD-" }
        foreach ($a in $acads) {
            $targets = @()
            $targets += @{ label = ($a.Name + " \ Variables(config)"); path = (Join-Path $a.PSPath "Variables") }
            Get-ChildItem (Join-Path $a.PSPath "Profiles") -ErrorAction SilentlyContinue | ForEach-Object {
                $targets += @{ label = ($a.Name + " \ Variables(profile " + $_.PSChildName + ")"); path = (Join-Path $_.PSPath "Variables") }
            }
            foreach ($t in $targets) {
                if (-not (Test-Path $t.path)) { continue }
                $tpTotal++
                $v = (Get-ItemProperty $t.path -ErrorAction SilentlyContinue).TRUSTEDPATHS
                if ($v -and $v -match "ApplicationPlugins") {
                    $tpBad += ($t.label + " = [" + $v + "]")
                }
            }
        }
    }
    Chk "TRUSTEDPATHS clean everywhere ($tpTotal locations checked)" ($tpBad.Count -eq 0) ($tpBad -join " | ")
}

# ---------------------------------------------------------------- F
Sec "F) Non-blocking leftovers"
$tl = "$wb\mcp-tool-list.json"
if (Test-Path $tl) {
    $n = (Select-String -Path $tl -Pattern "cad-mcp" -AllMatches -ErrorAction SilentlyContinue).Matches.Count
    if ($n -gt 0) { Warn "mcp-tool-list.json still caches cad-mcp ($n hits)" "harmless: refreshes on reconnect" }
    else { Write-Host "  [PASS] mcp-tool-list.json has no cad-mcp" }
}
Write-Host "  (info) the existing cad-mcp-for-autocad folder is the INSTALL SOURCE, keep it"
Write-Host "         C:\cad-mcp-for-autocad  ->  expected to exist, not a leftover"

# ---------------------------------------------------------------- summary
Sec "SUMMARY"
Write-Host ("  FAIL: " + $script:fail + "    WARN: " + $script:warn)
Write-Host ""
if ($script:fail -eq 0) {
    Write-Host "  RESULT: CLEAN - this is a factory-fresh state."
    Write-Host "  You may start the clean-room install (phase B)."
    Write-Host ""
    Write-Host "  REMINDER: keep AutoCAD CLOSED until the first connector message"
    Write-Host "            has been sent (that is when trust + autoload get written)."
} else {
    Write-Host "  RESULT: NOT CLEAN - fix the [FAIL] items above before reinstalling."
    Write-Host "  Re-run vm-reset.ps1 with -Execute, then run this check again."
}
Write-Host ""
