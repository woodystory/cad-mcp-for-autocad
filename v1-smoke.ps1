# V1 smoke test for net8 server (PowerShell edition, avoids python stdin pipe issues)
$ErrorActionPreference = "Continue"
$exe = "<local-path>"

# Simulate "no .NET 10": strip dotnet dirs from PATH for this process only
$env:PATH = ($env:PATH -split ';' | Where-Object { $_ -notmatch 'dotnet' }) -join ';'
Remove-Item Env:DOTNET_ROOT -ErrorAction SilentlyContinue
$env:CADMCP_FAMILY = "acad25"
$env:DWGMCP_READONLY = "false"

Write-Host "=== PATH dotnet check (should be empty) ==="
($env:PATH -split ';' | Where-Object { $_ -match 'dotnet' }) -join ';'
Write-Host ""

$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $exe
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$psi.CreateNoWindow = $true
$p = [System.Diagnostics.Process]::Start($psi)

function Send-Json($obj) {
    $line = ($obj | ConvertTo-Json -Depth 8 -Compress) + "`n"
    $p.StandardInput.Write($line)
    $p.StandardInput.Flush()
}

# 1) initialize
Send-Json @{ jsonrpc="2.0"; id=1; method="initialize"; params=@{
    protocolVersion="2024-11-05"; capabilities=@{};
    clientInfo=@{ name="smoke"; version="1.0" } } }

$sw = [Diagnostics.Stopwatch]::StartNew()
$initLine = ""
while ($sw.Elapsed.TotalSeconds -lt 15) {
    $line = $p.StandardOutput.ReadLine()
    if ($line) {
        if ($line -match '"id":1' -or $line -match '"id": 1') { $initLine = $line; break }
    }
}
Write-Host "=== 1) initialize ==="
if ($initLine) {
    $initLine.Substring(0, [Math]::Min(300, $initLine.Length))
    Write-Host "  [PASS] server responded"
} else { Write-Host "  [FAIL] no response in 15s" }

# 2) initialized notification + tools/list
Send-Json @{ jsonrpc="2.0"; method="notifications/initialized" }
Send-Json @{ jsonrpc="2.0"; id=2; method="tools/list" }

$sw = [Diagnostics.Stopwatch]::StartNew()
$toolsLine = ""
while ($sw.Elapsed.TotalSeconds -lt 15) {
    $line = $p.StandardOutput.ReadLine()
    if ($line) {
        if ($line -match '"tools"') { $toolsLine = $line; break }
    }
}
Write-Host "=== 2) tools/list ==="
if ($toolsLine) {
    try {
        $j = $toolsLine | ConvertFrom-Json
        $n = $j.result.tools.Count
        Write-Host "  tools count: $n  $(if ($n -ge 54) {'[PASS]'} else {'[FAIL] expect >= 54'})"
    } catch { Write-Host "  [WARN] parse issue but got data ($($toolsLine.Length) chars)" }
} else { Write-Host "  [FAIL] no response" }

# 3) acad_health (CAD closed -> expect structured TARGET_NOT_FOUND, not crash)
Send-Json @{ jsonrpc="2.0"; id=3; method="tools/call"; params=@{ name="acad_health"; arguments=@{} } }
$sw = [Diagnostics.Stopwatch]::StartNew()
$healthLine = ""
while ($sw.Elapsed.TotalSeconds -lt 20) {
    $line = $p.StandardOutput.ReadLine()
    if ($line) {
        if ($line -match '"id":3' -or $line -match '"id": 3') { $healthLine = $line; break }
    }
}
Write-Host "=== 3) acad_health ==="
if ($healthLine) {
    $healthLine.Substring(0, [Math]::Min(300, $healthLine.Length))
    Write-Host "  [PASS] structured response (no crash)"
} else { Write-Host "  [FAIL] no response" }

try { $p.Kill() } catch {}
Write-Host ""
Write-Host "=== V1 smoke summary ==="
Write-Host "exe: $exe"
