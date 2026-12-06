[CmdletBinding()]
param(
    [string]$SettingsFile = "",
    [string]$ProjectPath = "C:\Project_333\Server\Project333.PvpServer\Project333.PvpServer.csproj",
    [string]$BuildOutputDirectory = "C:\Project_333\TempBuild\LaptopServer",
    [string]$ListenUrl = "",
    [string]$PublicServerUrl = "",
    [string]$RequiredClientVersion = "",
    [int]$StartupTimeoutSeconds = 45,
    [switch]$Background,
    [switch]$NoBuild,
    [switch]$VerboseTransportLogs,
    [switch]$PrintOnly,
    [switch]$BackgroundWorker,
    [string]$ExecutablePath = "",
    [string]$WorkingDirectory = "",
    [string]$StdOutLog = "",
    [string]$StdErrLog = "",
    [string]$StateFile = ""
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$defaultSettingsFile = Join-Path ([Environment]::GetFolderPath("LocalApplicationData")) "After333\Server\DeploymentSettings-20260909.clixml"
if ([string]::IsNullOrWhiteSpace($SettingsFile)) {
    $SettingsFile = $defaultSettingsFile
}

$defaultStateFile = Join-Path ([Environment]::GetFolderPath("LocalApplicationData")) "After333\Server\laptop-server.json"
if ([string]::IsNullOrWhiteSpace($StateFile)) {
    $StateFile = $defaultStateFile
}

function Unprotect-VaultEntry {
    param(
        [Collections.IDictionary]$Vault,
        [string]$Key
    )

    if (-not $Vault.Contains($Key)) {
        return $null
    }

    $rawValue = $Vault[$Key]
    if ($null -eq $rawValue) {
        return $null
    }

    if ($rawValue -is [Security.SecureString]) {
        $credential = New-Object System.Net.NetworkCredential("", $rawValue)
        try {
            return $credential.Password
        }
        finally {
            $credential = $null
        }
    }

    return [string]$rawValue
}

function Format-MaskedConnectionString {
    param([string]$ConnectionString)

    if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
        return "<not configured>"
    }

    return ($ConnectionString -replace '(?i)(Password|Pwd)=([^;]*)', '$1=****')
}

function Test-LoopbackListenUrl {
    param([string]$Url)

    $uri = [Uri]$Url
    if ($uri.Scheme -ne "http") {
        throw "ListenUrl must start with http:// (actual: '$Url')."
    }

    $listenHost = $uri.Host.ToLowerInvariant()
    if ($listenHost -notin @("127.0.0.1", "localhost", "::1", "[::1]")) {
        throw "ListenUrl must stay loopback-only when using Cloudflare Tunnel (actual: '$Url')."
    }

    return $uri
}

function Test-TcpEndpointOpen {
    param(
        [string]$TargetHost,
        [int]$Port,
        [int]$TimeoutMs = 2000
    )

    $client = New-Object System.Net.Sockets.TcpClient
    try {
        $connectTask = $client.ConnectAsync($TargetHost, $Port)
        if (-not $connectTask.Wait($TimeoutMs)) {
            return $false
        }

        return $client.Connected
    }
    catch {
        return $false
    }
    finally {
        $client.Dispose()
    }
}

function Get-ListeningProcessInfo {
    param([int]$Port)

    $connections = @(Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue)
    if ($connections.Count -eq 0) {
        return $null
    }

    $owningPid = [int]$connections[0].OwningProcess
    $proc = Get-Process -Id $owningPid -ErrorAction SilentlyContinue
    return [pscustomobject]@{
        Pid = $owningPid
        ProcessName = if ($null -ne $proc) { $proc.ProcessName } else { "unknown" }
    }
}

function Load-ServerEnvironmentValues {
    param([string]$Path)

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Saved DPAPI server settings file was not found: $Path"
    }

    $vault = Import-Clixml -LiteralPath $Path
    if ($vault -isnot [Collections.IDictionary]) {
        throw "Saved settings file '$Path' is not a valid dictionary."
    }

    $resolved = [ordered]@{}
    foreach ($key in $vault.Keys) {
        $value = Unprotect-VaultEntry -Vault $vault -Key ([string]$key)
        if ($null -ne $value) {
            $resolved[[string]$key] = $value
        }
    }

    return $resolved
}

function Get-EnvironmentBackup {
    param([string[]]$Keys)

    $backup = @{}
    foreach ($key in $Keys) {
        $backup[$key] = [Environment]::GetEnvironmentVariable($key, "Process")
    }
    return $backup
}

function Restore-EnvironmentBackup {
    param([hashtable]$Backup)

    foreach ($entry in $Backup.GetEnumerator()) {
        [Environment]::SetEnvironmentVariable($entry.Key, $entry.Value, "Process")
    }
}

$envValues = Load-ServerEnvironmentValues -Path $SettingsFile

if ([string]::IsNullOrWhiteSpace($ListenUrl)) {
    if ($envValues.Contains("PROJECT333_PVP_SERVER_URL") -and -not [string]::IsNullOrWhiteSpace([string]$envValues["PROJECT333_PVP_SERVER_URL"])) {
        $ListenUrl = [string]$envValues["PROJECT333_PVP_SERVER_URL"]
    }
    else {
        $ListenUrl = "http://127.0.0.1:7333"
    }
}

if ([string]::IsNullOrWhiteSpace($PublicServerUrl)) {
    if ($envValues.Contains("PROJECT333_PUBLIC_SERVER_URL") -and -not [string]::IsNullOrWhiteSpace([string]$envValues["PROJECT333_PUBLIC_SERVER_URL"])) {
        $PublicServerUrl = [string]$envValues["PROJECT333_PUBLIC_SERVER_URL"]
    }
    else {
        $PublicServerUrl = "https://api.after333.com"
    }
}

if (-not ($PublicServerUrl.StartsWith("https://", [StringComparison]::OrdinalIgnoreCase))) {
    throw "PublicServerUrl must start with https:// (actual: '$PublicServerUrl')."
}

$listenUri = Test-LoopbackListenUrl -Url $ListenUrl
$listenPort = $listenUri.Port
$listenUrlNormalized = $ListenUrl.TrimEnd("/")

if (-not $envValues.Contains("PROJECT333_DB_CONNECTION") -or [string]::IsNullOrWhiteSpace([string]$envValues["PROJECT333_DB_CONNECTION"])) {
    throw "PROJECT333_DB_CONNECTION is missing from '$SettingsFile'."
}

$dbConnection = [string]$envValues["PROJECT333_DB_CONNECTION"]
$dbBuilder = New-Object System.Data.Common.DbConnectionStringBuilder
$dbBuilder.set_ConnectionString($dbConnection)
$rawHost = $dbBuilder.get_Item("Host")
if ($null -eq $rawHost) { $rawHost = $dbBuilder.get_Item("Server") }
$dbHost = if ($null -ne $rawHost -and -not [string]::IsNullOrWhiteSpace([string]$rawHost)) { [string]$rawHost } else { "127.0.0.1" }
$rawPort = $dbBuilder.get_Item("Port")
$dbPort = if ($null -ne $rawPort -and -not [string]::IsNullOrWhiteSpace([string]$rawPort)) { [int]$rawPort } else { 5432 }
$rawDb = $dbBuilder.get_Item("Database")
$dbName = if ($null -ne $rawDb -and -not [string]::IsNullOrWhiteSpace([string]$rawDb)) { [string]$rawDb } else { "<unknown>" }
$dbBuilder.Clear()

$envValues["ASPNETCORE_ENVIRONMENT"] = "Production"
$envValues["DOTNET_ENVIRONMENT"] = "Production"
$envValues["PROJECT333_PVP_SERVER_URL"] = $listenUrlNormalized
$envValues["PROJECT333_PUBLIC_SERVER_URL"] = $PublicServerUrl.TrimEnd("/")
if (-not [string]::IsNullOrWhiteSpace($RequiredClientVersion)) {
    $envValues["PROJECT333_REQUIRED_CLIENT_VERSION"] = $RequiredClientVersion.Trim()
}
if ($VerboseTransportLogs) {
    $envValues["PROJECT333_VERBOSE_TRANSPORT_LOGS"] = "1"
}

if (-not $BackgroundWorker) {
    $pgOpen = Test-TcpEndpointOpen -TargetHost $dbHost -Port $dbPort
    $cloudflaredService = Get-Service -Name "Cloudflared" -ErrorAction SilentlyContinue
    $cloudflaredStatus = if ($null -ne $cloudflaredService) { [string]$cloudflaredService.Status } else { "NotInstalled" }
    $existingListener = Get-ListeningProcessInfo -Port $listenPort

    $googleConfigured = $envValues.Contains("PROJECT333_GOOGLE_CLIENT_IDS") -and -not [string]::IsNullOrWhiteSpace([string]$envValues["PROJECT333_GOOGLE_CLIENT_IDS"])
    $desktopGoogleConfigured = $envValues.Contains("PROJECT333_GOOGLE_DESKTOP_CLIENT_ID") -and -not [string]::IsNullOrWhiteSpace([string]$envValues["PROJECT333_GOOGLE_DESKTOP_CLIENT_ID"]) -and $envValues.Contains("PROJECT333_GOOGLE_DESKTOP_CLIENT_SECRET") -and -not [string]::IsNullOrWhiteSpace([string]$envValues["PROJECT333_GOOGLE_DESKTOP_CLIENT_SECRET"])
    $rewardedAdsConfigured = $envValues.Contains("PROJECT333_LEVELPLAY_PRIVATE_KEY") -and -not [string]::IsNullOrWhiteSpace([string]$envValues["PROJECT333_LEVELPLAY_PRIVATE_KEY"])
    $effectiveClientVersion = if ($envValues.Contains("PROJECT333_REQUIRED_CLIENT_VERSION")) { [string]$envValues["PROJECT333_REQUIRED_CLIENT_VERSION"] } else { "<none>" }

    Write-Host "[After333] Laptop server configuration (DPAPI)"
    Write-Host "  SettingsFile:    $SettingsFile"
    Write-Host "  ListenUrl:       $listenUrlNormalized"
    Write-Host "  PublicServerUrl: $($PublicServerUrl.TrimEnd('/'))"
    Write-Host "  Database:        $(Format-MaskedConnectionString $dbConnection)"
    Write-Host "  PostgresReach:   $pgOpen ($dbHost`:$dbPort / db=$dbName)"
    Write-Host "  CloudflaredSvc:  $cloudflaredStatus"
    Write-Host "  RequiredClient:  $effectiveClientVersion"
    Write-Host "  GoogleAuth:      configured=$googleConfigured desktopConfigured=$desktopGoogleConfigured"
    Write-Host "  RewardedAds:     configured=$rewardedAdsConfigured"
    if ($null -ne $existingListener) {
        Write-Host "  Port${listenPort}Listener: PID=$($existingListener.Pid) ($($existingListener.ProcessName))"
    }
    else {
        Write-Host "  Port${listenPort}Listener: none"
    }

    if ($PrintOnly) {
        return
    }

    if (-not $pgOpen) {
        throw "PostgreSQL is not reachable at ${dbHost}:${dbPort}. Start the PostgreSQL 18 service before starting the server."
    }

    if ($cloudflaredStatus -ne "Running") {
        Write-Warning "[After333] Cloudflared service status is '$cloudflaredStatus'. Local http://$($listenUri.Host):$listenPort will work, but external clients at $($PublicServerUrl.TrimEnd('/')) require Cloudflared running."
    }

    if ($null -ne $existingListener) {
        throw "Port $listenPort is already in use by PID $($existingListener.Pid) ($($existingListener.ProcessName)). Run StopLaptopServer.ps1 first if you want to restart."
    }
}

$managedKeys = @($envValues.Keys)
if ($managedKeys -notcontains "PROJECT333_VERBOSE_TRANSPORT_LOGS") {
    $managedKeys += "PROJECT333_VERBOSE_TRANSPORT_LOGS"
}
$envBackup = Get-EnvironmentBackup -Keys $managedKeys

if ($BackgroundWorker) {
    if ([string]::IsNullOrWhiteSpace($ExecutablePath) -or -not (Test-Path -LiteralPath $ExecutablePath -PathType Leaf)) {
        throw "Background worker requires an existing ExecutablePath (got '$ExecutablePath')."
    }
    if ([string]::IsNullOrWhiteSpace($WorkingDirectory) -or -not (Test-Path -LiteralPath $WorkingDirectory -PathType Container)) {
        throw "Background worker requires an existing WorkingDirectory (got '$WorkingDirectory')."
    }

    $serverProcess = $null
    try {
        foreach ($entry in $envValues.GetEnumerator()) {
            [Environment]::SetEnvironmentVariable([string]$entry.Key, [string]$entry.Value, "Process")
        }

        if ($envValues.Contains("PROJECT333_AUDIT_LOG_DIR") -and -not [string]::IsNullOrWhiteSpace([string]$envValues["PROJECT333_AUDIT_LOG_DIR"])) {
            New-Item -ItemType Directory -Path ([string]$envValues["PROJECT333_AUDIT_LOG_DIR"]) -Force | Out-Null
        }

        $serverProcess = Start-Process `
            -FilePath $ExecutablePath `
            -WorkingDirectory $WorkingDirectory `
            -NoNewWindow `
            -PassThru `
            -RedirectStandardOutput $StdOutLog `
            -RedirectStandardError $StdErrLog

        $stateDirectory = Split-Path -Parent $StateFile
        New-Item -ItemType Directory -Path $stateDirectory -Force | Out-Null
        $statePayload = [ordered]@{
            ServerPid = $serverProcess.Id
            WorkerPid = $PID
            ExecutablePath = $ExecutablePath
            ListenUrl = $listenUrlNormalized
            PublicServerUrl = $PublicServerUrl.TrimEnd("/")
            StartedAtUtc = [DateTimeOffset]::UtcNow.ToString("O")
            StdOutLog = $StdOutLog
            StdErrLog = $StdErrLog
        }
        $statePayload | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $StateFile -Encoding UTF8

        $serverProcess.WaitForExit()
    }
    finally {
        Restore-EnvironmentBackup -Backup $envBackup
        if ($null -ne $serverProcess) {
            try {
                if (Test-Path -LiteralPath $StateFile -PathType Leaf) {
                    $currentState = Get-Content -LiteralPath $StateFile -Raw | ConvertFrom-Json
                    if ([int]$currentState.ServerPid -eq $serverProcess.Id) {
                        Remove-Item -LiteralPath $StateFile -Force -ErrorAction SilentlyContinue
                    }
                }
            }
            catch {
            }
            $serverProcess.Dispose()
        }
    }
    return
}

if ($Background) {
    if (-not (Test-Path -LiteralPath $ProjectPath -PathType Leaf)) {
        throw "Server project file not found: $ProjectPath"
    }

    $serverWorkingDirectory = Split-Path -Parent $ProjectPath
    if (-not $NoBuild) {
        Write-Host "[After333] Building Project333.PvpServer (Release) -> $BuildOutputDirectory"
        & dotnet build $ProjectPath -c Release -o $BuildOutputDirectory --nologo
        if ($LASTEXITCODE -ne 0) {
            throw "dotnet build failed with exit code $LASTEXITCODE."
        }
    }

    $serverExe = Join-Path $BuildOutputDirectory "Project333.PvpServer.exe"
    if (-not (Test-Path -LiteralPath $serverExe -PathType Leaf)) {
        throw "Built server executable not found: $serverExe. Run without -NoBuild first."
    }

    $logDirectory = "C:\Project_333\Logs\Server"
    if (-not (Test-Path -LiteralPath $logDirectory)) {
        New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
    }
    $stamp = (Get-Date).ToString("yyyyMMdd_HHmmss")
    $outLogPath = Join-Path $logDirectory "laptop-server_$stamp.out.log"
    $errLogPath = Join-Path $logDirectory "laptop-server_$stamp.err.log"

    $workerArgs = @(
        "-NoProfile",
        "-ExecutionPolicy", "Bypass",
        "-File", $PSCommandPath,
        "-BackgroundWorker",
        "-SettingsFile", $SettingsFile,
        "-ExecutablePath", $serverExe,
        "-WorkingDirectory", $serverWorkingDirectory,
        "-ListenUrl", $listenUrlNormalized,
        "-PublicServerUrl", $PublicServerUrl.TrimEnd("/"),
        "-StateFile", $StateFile,
        "-StdOutLog", $outLogPath,
        "-StdErrLog", $errLogPath
    )
    if (-not [string]::IsNullOrWhiteSpace($RequiredClientVersion)) {
        $workerArgs += @("-RequiredClientVersion", $RequiredClientVersion.Trim())
    }
    if ($VerboseTransportLogs) {
        $workerArgs += "-VerboseTransportLogs"
    }

    $workerProcess = Start-Process `
        -FilePath "powershell.exe" `
        -ArgumentList $workerArgs `
        -WindowStyle Hidden `
        -PassThru

    Write-Host "[After333] Waiting for laptop server readiness (timeout=${StartupTimeoutSeconds}s)..."
    $deadline = (Get-Date).AddSeconds($StartupTimeoutSeconds)
    $ready = $false
    while ((Get-Date) -lt $deadline) {
        if ($workerProcess.HasExited) {
            break
        }

        try {
            $health = Invoke-RestMethod -Method Get -Uri "$listenUrlNormalized/health" -TimeoutSec 2
            if ($null -ne $health -and $health.status -eq "ok") {
                $ready = $true
                break
            }
        }
        catch {
        }

        Start-Sleep -Milliseconds 400
    }

    if (-not $ready) {
        $errTail = ""
        if (Test-Path -LiteralPath $errLogPath -PathType Leaf) {
            $errTail = (Get-Content -LiteralPath $errLogPath -Tail 20 -ErrorAction SilentlyContinue) -join [Environment]::NewLine
        }
        throw "Laptop server failed to become healthy within ${StartupTimeoutSeconds}s. WorkerExited=$($workerProcess.HasExited)`n$errTail"
    }

    $status = Invoke-RestMethod -Method Get -Uri "$listenUrlNormalized/server/status" -TimeoutSec 5
    $stateInfo = if (Test-Path -LiteralPath $StateFile -PathType Leaf) { Get-Content -LiteralPath $StateFile -Raw | ConvertFrom-Json } else { $null }
    $serverPid = if ($null -ne $stateInfo) { $stateInfo.ServerPid } else { "unknown" }

    Write-Host "[After333] Laptop server is RUNNING"
    Write-Host "  ServerPid:       $serverPid"
    Write-Host "  ListenUrl:       $listenUrlNormalized"
    Write-Host "  PublicServerUrl: $($PublicServerUrl.TrimEnd('/'))"
    Write-Host "  Mode / Ready:    $($status.deployment.mode) / $($status.deployment.ready)"
    Write-Host "  Migrations:      $($status.database.appliedMigrationCount) ($($status.database.latestMigration))"
    Write-Host "  Cards:           $($status.cards.cardCount) (status=$($status.cards.status))"
    Write-Host "  Logs:            $outLogPath"
    Write-Host "  Stop command:    .\Server\Project333.PvpServer\Tools\StopLaptopServer.ps1"
    return
}

# Foreground mode: invoke RunServer_CloudflareTunnel.ps1 in-process and clean up env on Ctrl+C exit.
$tunnelScript = Join-Path $PSScriptRoot "RunServer_CloudflareTunnel.ps1"
if (-not (Test-Path -LiteralPath $tunnelScript -PathType Leaf)) {
    throw "Required helper script not found: $tunnelScript"
}

try {
    foreach ($entry in $envValues.GetEnumerator()) {
        [Environment]::SetEnvironmentVariable([string]$entry.Key, [string]$entry.Value, "Process")
    }

    if ($envValues.Contains("PROJECT333_AUDIT_LOG_DIR") -and -not [string]::IsNullOrWhiteSpace([string]$envValues["PROJECT333_AUDIT_LOG_DIR"])) {
        New-Item -ItemType Directory -Path ([string]$envValues["PROJECT333_AUDIT_LOG_DIR"]) -Force | Out-Null
    }

    $tunnelArgs = @{
        ProjectPath = $ProjectPath
        ListenUrl = $listenUrlNormalized
        PublicServerUrl = $PublicServerUrl.TrimEnd("/")
        DatabaseConnection = $dbConnection
        RequiredClientVersion = if ($envValues.Contains("PROJECT333_REQUIRED_CLIENT_VERSION")) { [string]$envValues["PROJECT333_REQUIRED_CLIENT_VERSION"] } else { "" }
        RecommendedClientVersion = if ($envValues.Contains("PROJECT333_RECOMMENDED_CLIENT_VERSION")) { [string]$envValues["PROJECT333_RECOMMENDED_CLIENT_VERSION"] } else { "" }
        CardDefinitionVersion = if ($envValues.Contains("PROJECT333_CARD_DEFINITION_VERSION")) { [string]$envValues["PROJECT333_CARD_DEFINITION_VERSION"] } else { "" }
        GoogleClientIds = if ($envValues.Contains("PROJECT333_GOOGLE_CLIENT_IDS")) { [string]$envValues["PROJECT333_GOOGLE_CLIENT_IDS"] } else { "" }
        GoogleDesktopClientId = if ($envValues.Contains("PROJECT333_GOOGLE_DESKTOP_CLIENT_ID")) { [string]$envValues["PROJECT333_GOOGLE_DESKTOP_CLIENT_ID"] } else { "" }
        GoogleDesktopClientSecret = if ($envValues.Contains("PROJECT333_GOOGLE_DESKTOP_CLIENT_SECRET")) { [string]$envValues["PROJECT333_GOOGLE_DESKTOP_CLIENT_SECRET"] } else { "" }
        LevelPlayAppKey = if ($envValues.Contains("PROJECT333_LEVELPLAY_APP_KEY")) { [string]$envValues["PROJECT333_LEVELPLAY_APP_KEY"] } else { "" }
        LevelPlayPrivateKey = if ($envValues.Contains("PROJECT333_LEVELPLAY_PRIVATE_KEY")) { [string]$envValues["PROJECT333_LEVELPLAY_PRIVATE_KEY"] } else { "" }
        VerboseTransportLogs = [bool]$VerboseTransportLogs
    }
    if ($envValues.Contains("PROJECT333_TICKET_PURCHASE_GOLD_COST")) { $tunnelArgs["TicketPurchaseGoldCost"] = [int]$envValues["PROJECT333_TICKET_PURCHASE_GOLD_COST"] }
    if ($envValues.Contains("PROJECT333_SESSION_TOKEN_DAYS")) { $tunnelArgs["SessionTokenDays"] = [int]$envValues["PROJECT333_SESSION_TOKEN_DAYS"] }
    if ($envValues.Contains("PROJECT333_REFRESH_TOKEN_DAYS")) { $tunnelArgs["RefreshTokenDays"] = [int]$envValues["PROJECT333_REFRESH_TOKEN_DAYS"] }
    if ($envValues.Contains("PROJECT333_LEVELPLAY_REWARDED_PLACEMENT")) { $tunnelArgs["LevelPlayRewardedPlacement"] = [string]$envValues["PROJECT333_LEVELPLAY_REWARDED_PLACEMENT"] }
    if ($envValues.Contains("PROJECT333_REWARDED_AD_DAILY_LIMIT")) { $tunnelArgs["RewardedAdDailyLimit"] = [int]$envValues["PROJECT333_REWARDED_AD_DAILY_LIMIT"] }
    if ($envValues.Contains("PROJECT333_REWARDED_AD_COOLDOWN_SECONDS")) { $tunnelArgs["RewardedAdCooldownSeconds"] = [int]$envValues["PROJECT333_REWARDED_AD_COOLDOWN_SECONDS"] }
    if ($envValues.Contains("PROJECT333_REWARDED_AD_REWARD_TICKETS")) { $tunnelArgs["RewardedAdRewardTickets"] = [int]$envValues["PROJECT333_REWARDED_AD_REWARD_TICKETS"] }

    & $tunnelScript @tunnelArgs
}
finally {
    Restore-EnvironmentBackup -Backup $envBackup
}
