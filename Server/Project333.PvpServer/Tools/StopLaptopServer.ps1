[CmdletBinding()]
param(
    [string]$ListenUrl = "http://127.0.0.1:7333",
    [string]$StateFile = "",
    [int]$WaitSeconds = 10
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$defaultStateFile = Join-Path ([Environment]::GetFolderPath("LocalApplicationData")) "After333\Server\laptop-server.json"
if ([string]::IsNullOrWhiteSpace($StateFile)) {
    $StateFile = $defaultStateFile
}

$listenPort = ([Uri]$ListenUrl).Port

function Test-IsProject333ServerProcess {
    param([int]$ProcessId)

    $proc = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
    if ($null -eq $proc) {
        return $false
    }

    if ($proc.ProcessName -eq "Project333.PvpServer") {
        return $true
    }

    if ($proc.ProcessName -eq "dotnet") {
        $cim = Get-CimInstance Win32_Process -Filter "ProcessId = $ProcessId" -ErrorAction SilentlyContinue
        if ($null -ne $cim -and [string]$cim.CommandLine -match "Project333\.PvpServer") {
            return $true
        }
    }

    return $false
}

function Stop-VerifiedProcess {
    param(
        [int]$ProcessId,
        [string]$Label,
        [int]$TimeoutSeconds
    )

    $proc = Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
    if ($null -eq $proc) {
        return $false
    }

    Write-Host "[After333] Stopping $Label (PID=$ProcessId, Name=$($proc.ProcessName))..."
    Stop-Process -Id $ProcessId -Force
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if ($null -eq (Get-Process -Id $ProcessId -ErrorAction SilentlyContinue)) {
            return $true
        }
        Start-Sleep -Milliseconds 200
    }

    throw "Timed out waiting for $Label (PID=$ProcessId) to exit."
}

$state = $null
if (Test-Path -LiteralPath $StateFile -PathType Leaf) {
    try {
        $state = Get-Content -LiteralPath $StateFile -Raw | ConvertFrom-Json
    }
    catch {
        Write-Warning "[After333] Could not parse state file '$StateFile'; falling back to listener check."
    }
}

$targetServerPids = New-Object System.Collections.Generic.HashSet[int]
if ($null -ne $state -and $null -ne $state.ServerPid) {
    $recordedPid = [int]$state.ServerPid
    if (Test-IsProject333ServerProcess -ProcessId $recordedPid) {
        [void]$targetServerPids.Add($recordedPid)
    }
}

$listeners = @(Get-NetTCPConnection -LocalPort $listenPort -State Listen -ErrorAction SilentlyContinue)
foreach ($conn in $listeners) {
    $listenerPid = [int]$conn.OwningProcess
    if (Test-IsProject333ServerProcess -ProcessId $listenerPid) {
        [void]$targetServerPids.Add($listenerPid)
    }
    elseif ($listenerPid -gt 0) {
        $otherProc = Get-Process -Id $listenerPid -ErrorAction SilentlyContinue
        $otherName = if ($null -ne $otherProc) { $otherProc.ProcessName } else { "unknown" }
        Write-Warning "[After333] Port $listenPort is held by unrelated process PID=$listenerPid ($otherName); leaving it untouched."
    }
}

$stoppedAny = $false
foreach ($serverPid in $targetServerPids) {
    if (Stop-VerifiedProcess -ProcessId $serverPid -Label "Project333.PvpServer" -TimeoutSeconds $WaitSeconds) {
        $stoppedAny = $true
    }
}

if ($null -ne $state -and $null -ne $state.WorkerPid) {
    $workerPid = [int]$state.WorkerPid
    $workerProc = Get-Process -Id $workerPid -ErrorAction SilentlyContinue
    if ($null -ne $workerProc) {
        $cimWorker = Get-CimInstance Win32_Process -Filter "ProcessId = $workerPid" -ErrorAction SilentlyContinue
        if ($null -ne $cimWorker -and [string]$cimWorker.CommandLine -match "StartLaptopServer\.ps1.*-BackgroundWorker") {
            if (Stop-VerifiedProcess -ProcessId $workerPid -Label "LaptopServerWorker" -TimeoutSeconds $WaitSeconds) {
                $stoppedAny = $true
            }
        }
    }
}

if (Test-Path -LiteralPath $StateFile -PathType Leaf) {
    Remove-Item -LiteralPath $StateFile -Force -ErrorAction SilentlyContinue
}

$remaining = @(Get-NetTCPConnection -LocalPort $listenPort -State Listen -ErrorAction SilentlyContinue)
if ($remaining.Count -gt 0) {
    throw "Port $listenPort is still listening (PID=$($remaining[0].OwningProcess))."
}

if ($stoppedAny) {
    Write-Host "[After333] Laptop server stopped cleanly (port $listenPort is free)."
}
else {
    Write-Host "[After333] Laptop server is already stopped (port $listenPort is free)."
}

$cloudflared = Get-Service -Name "Cloudflared" -ErrorAction SilentlyContinue
$postgres = Get-Service -Name "postgresql-x64-18" -ErrorAction SilentlyContinue
Write-Host "  Note: Windows services unchanged -> Cloudflared=$($cloudflared.Status), PostgreSQL=$($postgres.Status)"
