$ErrorActionPreference = "SilentlyContinue"
function Line($t) {
    Write-Host ""
    Write-Host ("=" * 70)
    Write-Host $t
    Write-Host ("=" * 70)
}

Line "0b) AutoCAD SECURELOAD / TRUSTEDPATHS (why unsigned dll gets blocked)"
try {
    $acadRoot = "HKCU:\Software\Autodesk\AutoCAD"
    if (Test-Path $acadRoot) {
        $found = $false
        Get-ChildItem $acadRoot -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match "^R\d" } | ForEach-Object {
            $ver = $_.PSChildName
            Get-ChildItem $_.PSPath -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match "^ACAD-" } | ForEach-Object {
                $profRoot = Join-Path $_.PSPath "Profiles"
                if (Test-Path $profRoot) {
                    Get-ChildItem $profRoot -ErrorAction SilentlyContinue | ForEach-Object {
                        $vpath = Join-Path $_.PSPath "Variables"
                        if (Test-Path $vpath) {
                            $found = $true
                            $vars = Get-ItemProperty $vpath -ErrorAction SilentlyContinue
                            $sl = $vars.SECURELOAD
                            $tp = $vars.TRUSTEDPATHS
                            Write-Host ("  " + $ver + " / " + $_.PSChildName + "   SECURELOAD=" + $sl)
                            Write-Host ("      TRUSTEDPATHS=" + $tp)
                            if ($tp -and $tp -notmatch "ApplicationPlugins") {
                                Write-Host "      [!] ApplicationPlugins NOT in TRUSTEDPATHS -> unsigned acad25.dll gets blocked at load"
                            }
                        }
                    }
                }
            }
        }
        if (-not $found) { Write-Host "  [?] no Profiles\*\Variables found under HKCU AutoCAD keys" }
    } else { Write-Host "  [?] HKCU:\Software\Autodesk\AutoCAD not found" }
} catch { Write-Host ("  [?] read failed: " + $_.Exception.Message) }

Line "1) AutoCAD process"
$acad = Get-Process acad -ErrorAction SilentlyContinue
if ($acad) {
    $acad | Select-Object Id, ProcessName, StartTime | Format-List
} else {
    Write-Host "  [!] no acad.exe running - step 4 needs AutoCAD started with a drawing open"
}

Line "2) cad-mcp bundle under Roaming (Bootstrap output)"
$root = "$env:APPDATA\Autodesk\ApplicationPlugins"
if (Test-Path $root) {
    $mine = Get-ChildItem $root -Directory -Filter "cad-mcp*"
    if (-not $mine) {
        Write-Host ("  [X] no cad-mcp*.bundle under " + $root)
        Write-Host  "      (other Autodesk bundles present, so the folder itself exists)"
    }
    foreach ($d in $mine) {
        Write-Host ("  DIR: " + $d.FullName + "   [" + $d.LastWriteTime + "]")
        Get-ChildItem $d.FullName -Recurse -File |
            Select-Object @{n = "    file"; e = { $_.FullName.Replace($d.FullName, "") } }, Length, LastWriteTime |
            Format-Table -AutoSize | Out-String -Width 160 | Write-Host
    }
} else {
    Write-Host ("  [X] missing: " + $root + "  -> Bootstrap never ran")
}

Line "3) PackageContents.xml integrity (must start with <?xml)"
Get-ChildItem $root -Recurse -Filter "PackageContents.xml" -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -match "cad-mcp" } | ForEach-Object {
    $head = ((Get-Content $_.FullName -TotalCount 2) -join " | ")
    $ok = if ($head -match "^\s*\W{0,3}<\?xml") { "OK" } else { "BROKEN/ENCRYPTED" }
    Write-Host ("  [" + $ok + "] " + $_.FullName + "  (" + $_.Length + "B)")
    Write-Host ("      " + $head)
}

Line "4) discovery dirs under %LOCALAPPDATA% (bridge writes here)"
$roots = Get-ChildItem "$env:LOCALAPPDATA" -Filter "cad-mcp-*" -Directory -ErrorAction SilentlyContinue
if (-not $roots) {
    Write-Host "  [X] no cad-mcp-* dir under %LOCALAPPDATA% -> bridge never initialized"
}
foreach ($r in $roots) {
    Write-Host ("  DIR: " + $r.FullName)
    $js = Get-ChildItem $r.FullName -Recurse -Filter "*.json" -File
    if (-not $js) { Write-Host "      (no json)" }
    foreach ($f in $js) {
        Write-Host ("      " + $f.FullName + "   " + $f.Length + "B   " + $f.LastWriteTime)
        Write-Host "      --- content ---"
        (Get-Content $f.FullName -Raw) -split "`n" | ForEach-Object { Write-Host ("      " + $_) }
    }
}

Line "4b) bridge boot probe log (new build writes this on load)"
$boot = "$env:LOCALAPPDATA\cad-mcp-diag\boot.log"
if (Test-Path $boot) {
    Write-Host ("  FILE: " + $boot + "  [" + (Get-Item $boot).LastWriteTime + "]")
    Get-Content $boot | ForEach-Object { Write-Host ("      " + $_) }
} else {
    Write-Host ("  [--] no file: " + $boot)
    Write-Host  "       -> acad25.dll never even got loaded by AutoCAD (rejected before code runs)"
}

Line "5) PID alive check (server deletes entries whose pid is dead)"
foreach ($r in $roots) {
    Get-ChildItem $r.FullName -Recurse -Filter "cad-mcp-autocad-*.json" -File | ForEach-Object {
        try {
            $j = Get-Content $_.FullName -Raw | ConvertFrom-Json
            $p = Get-Process -Id $j.pid -ErrorAction SilentlyContinue
            $state = if ($p) { "ALIVE (" + $p.ProcessName + ")" } else { "DEAD -> server treats as orphan and deletes" }
            Write-Host ("  " + $_.Name + "  pid=" + $j.pid + "  " + $state)
            Write-Host ("      endpoint=" + $j.endpoint + "  acad_version=" + $j.acad_version)
        } catch {
            Write-Host ("  " + $_.Name + "  PARSE FAILED")
        }
    }
}

Line "6) .NET runtimes"
$rt = dotnet --list-runtimes 2>$null
if ($rt) { $rt | Select-String "NETCore.App" | ForEach-Object { Write-Host ("  " + $_) } }
else { Write-Host "  [X] dotnet command not available" }

Line "DONE - paste all output back"
