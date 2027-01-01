param(
    [Parameter(Mandatory = $true)]
    [string]$ServerOutput,
    [string]$PostgresBin = 'C:\Program Files\PostgreSQL\18\bin',
    [switch]$CheckBackupRestore,
    [switch]$GoldDungeonOnly,
    [switch]$SingleLoginOnly,
    [switch]$AccountLegalOnly,
    [switch]$AccountNicknameOnly,
    [switch]$DraftRerollOnly
)

$ErrorActionPreference = 'Stop'
if ($CheckBackupRestore -and ($GoldDungeonOnly -or $SingleLoginOnly -or $AccountLegalOnly -or $AccountNicknameOnly -or $DraftRerollOnly)) {
    throw 'Backup checks require the full isolated run.'
}
$serverOutputPath = (Resolve-Path -LiteralPath $ServerOutput).Path
$serverDll = Join-Path $serverOutputPath 'Project333.PvpServer.dll'
if (-not (Test-Path -LiteralPath $serverDll -PathType Leaf)) { throw 'A freshly built server output is required.' }
foreach ($tool in @('initdb.exe', 'pg_ctl.exe', 'createdb.exe')) {
    if (-not (Test-Path -LiteralPath (Join-Path $PostgresBin $tool) -PathType Leaf)) { throw "PostgreSQL tool missing: $tool" }
}

# Every execution owns a fresh directory and cluster. There is no live-DB/URL argument,
# no drop/delete command, and cleanup stops only processes started by this execution.
$tempPrefix = [IO.Path]::GetFullPath((Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Temp')).TrimEnd('\') + '\'
$runRoot = [IO.Path]::GetFullPath((Join-Path $tempPrefix ('after333-run-authority-check-' + [guid]::NewGuid().ToString('N'))))
if (-not $runRoot.StartsWith($tempPrefix, [StringComparison]::OrdinalIgnoreCase) -or (Test-Path -LiteralPath $runRoot)) {
    throw 'The isolated output directory must be a new child of the OS temporary directory.'
}
$pgData = Join-Path $runRoot 'PgData'
$dbPort = 15439
$httpPort = 17339
foreach ($port in @($dbPort, $httpPort)) {
    $probe = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $port)
    try { $probe.Start() } catch { throw "Isolated test port $port is already in use. No existing process was touched." }
    finally { $probe.Stop() }
}
New-Item -ItemType Directory -Path $runRoot | Out-Null
Write-Output "Isolated artifacts: $runRoot"
Write-Output "Database: fresh PgData under that directory, loopback:$dbPort; HTTP: loopback:$httpPort"

$environment = @{
    PROJECT333_DB_CONNECTION = "Host=127.0.0.1;Port=$dbPort;Database=after333_run_authority;Username=after333_authority_test;Timeout=5"
    PROJECT333_PVP_SERVER_URL = "http://127.0.0.1:$httpPort"
    PROJECT333_PUBLIC_SERVER_URL = "http://127.0.0.1:$httpPort"
    PROJECT333_REQUIRED_CLIENT_VERSION = '0.1.0-dev'
    PROJECT333_ENABLE_PVP_STARTUP_RECOVERY = '0'
    PROJECT333_NEW_ACCOUNT_TICKETS = '2'
    PROJECT333_NEW_ACCOUNT_RESOURCE_GOLD = '0'
    PROJECT333_DEV_MIN_TICKETS = '-1'
    PROJECT333_DRAFT_RUN_TICKET_COST = '1'
    PROJECT333_RUN_REWARD_RESOURCE_GOLD_BASE = '0'
    PROJECT333_RUN_REWARD_RESOURCE_GOLD_PER_WIN = '3'
    PROJECT333_RUN_REWARD_RESOURCE_GOLD_PER_LOSS = '0'
    PROJECT333_RUN_REWARD_TICKETS_BASE = '0'
    PROJECT333_RUN_REWARD_TICKETS_PER_WIN = '0'
    PROJECT333_RUN_REWARD_TICKETS_PER_LOSS = '0'
    PROJECT333_RUN_REWARD_CARD_REWARDS = '{}'
    PROJECT333_RUN_REWARD_PACK_REWARDS = '{}'
    PROJECT333_AUDIT_LOG_DIR = (Join-Path $runRoot 'Audit')
    # Expanded synthetic-account suite; applies only to this isolated child server.
    PROJECT333_AUTH_RATE_LIMIT_PER_WINDOW = '60'
    PROJECT333_ACCOUNT_RATE_LIMIT_PER_WINDOW = '2000'
    PROJECT333_BATTLE_CONNECT_RATE_LIMIT_PER_WINDOW = '100'
    PROJECT333_BATTLE_AUTH_TIMEOUT_SECONDS = '5'
    PROJECT333_BATTLE_PENDING_PER_IP = '8'
    PROJECT333_LEVELPLAY_PRIVATE_KEY = 'loopback-callback-fixture'
    PROJECT333_LEVELPLAY_APP_KEY = 'fixture333'
    PROJECT333_LEVELPLAY_CALLBACK_PER_IP_PER_MINUTE = '24'
    AFTER333_AUTHORITY_TEST_DATA = $pgData
    PROJECT333_BATTLE_RESULT_OUTBOX_DIR = (Join-Path $runRoot 'ServerResultOutbox')
    ASPNETCORE_ENVIRONMENT = 'IsolatedChecks'
    DOTNET_ENVIRONMENT = 'IsolatedChecks'
    TEMP = $tempPrefix.TrimEnd('\')
    TMP = $tempPrefix.TrimEnd('\')
}
# Test children must never inherit production credentials, callbacks or live URLs.
# Save and clear all project settings first; set only the synthetic values above.
$savedEnvironment = @{}
foreach ($entry in Get-ChildItem Env:PROJECT333_*) {
    $savedEnvironment[$entry.Name] = $entry.Value
    [Environment]::SetEnvironmentVariable($entry.Name, $null, 'Process')
}
foreach ($key in $environment.Keys) {
    if (-not $savedEnvironment.ContainsKey($key)) { $savedEnvironment[$key] = [Environment]::GetEnvironmentVariable($key, 'Process') }
    [Environment]::SetEnvironmentVariable($key, $environment[$key], 'Process')
}
$restartClient = $null
$server = $null
$pgStarted = $false
$pg = Join-Path $PostgresBin 'pg_ctl.exe'

function Wait-TestServer([Diagnostics.Process]$Process) {
    for ($i = 0; $i -lt 50; $i++) {
        if ($Process.HasExited) { throw 'Isolated HTTP server exited during startup. See its output logs.' }
        try {
            $health = Invoke-RestMethod -Uri "http://127.0.0.1:$httpPort/health" -TimeoutSec 1
            if ($health.Status -eq 'Ok') { return }
        } catch { }
        Start-Sleep -Milliseconds 200
    }
    throw 'Isolated HTTP server did not become ready.'
}

# The only source and restore target are siblings in this run's loopback cluster.
function Invoke-SyntheticSql([string]$Sql, [string]$Database = 'after333_run_authority', [string]$Role = 'after333_authority_test') {
    $result = $Sql | & (Join-Path $PostgresBin 'psql.exe') -X -w -qAt -v ON_ERROR_STOP=1 -h 127.0.0.1 -p $dbPort -U $Role -d $Database
    if ($LASTEXITCODE -ne 0) { throw 'Isolated PostgreSQL check failed.' }
    return $result
}

function Assert-OwnedTestCluster {
    $path = Invoke-SyntheticSql 'show data_directory;'
    if (!$pgStarted -or !$path -or [IO.Path]::GetFullPath($path) -ne $pgData) { throw 'Unexpected test cluster.' }
}

function Start-TestInstance([string]$Label, [string]$Mode, [string]$User, [string]$Database, [string[]]$Extra = @()) {
    $previous = $env:PROJECT333_DB_CONNECTION
    $previousMode = $env:PROJECT333_DB_SCHEMA_MODE
    try {
        $env:PROJECT333_DB_CONNECTION = "Host=127.0.0.1;Port=$dbPort;Database=$Database;Username=$User;Timeout=5"
        $env:PROJECT333_DB_SCHEMA_MODE = $Mode
        $arguments = @('"' + $serverDll + '"') + $Extra
        return Start-Process dotnet -ArgumentList $arguments -WorkingDirectory $serverOutputPath -WindowStyle Hidden -PassThru `
            -RedirectStandardOutput (Join-Path $runRoot "$Label.out.log") -RedirectStandardError (Join-Path $runRoot "$Label.err.log")
    } finally {
        $env:PROJECT333_DB_CONNECTION = $previous
        $env:PROJECT333_DB_SCHEMA_MODE = $previousMode
    }
}

function Assert-ShortProcess($Child, [int]$Expected) {
    $null = $Child.Handle
    if (!$Child.WaitForExit(30000)) {
        Stop-Process -Id $Child.Id
        throw 'Isolated schema command timed out.'
    }
    $Child.Refresh()
    if ($Child.ExitCode -ne $Expected) { throw "Unexpected schema command exit $($Child.ExitCode), expected $Expected." }
}

function Get-SyntheticSnapshot([string]$Database) {
    # Compare every synthetic public row without printing it. The test server is stopped.
    $sql = @'
SELECT format('SELECT %L, count(*), encode(sha256(convert_to(coalesce(string_agg(row_text, chr(10) ORDER BY row_text COLLATE "C"), ''''), ''UTF8'')), ''hex'') FROM (SELECT to_jsonb(t)::text AS row_text FROM public.%I t) rows;', tablename, tablename)
FROM pg_tables WHERE schemaname = 'public' ORDER BY tablename
\gexec
SELECT sequencename,last_value FROM pg_sequences WHERE schemaname='public' ORDER BY sequencename;
SELECT indexname,indexdef FROM pg_indexes WHERE schemaname='public' ORDER BY indexname;
SELECT count(*),max(version) FROM public.schema_migrations;
'@
    Invoke-SyntheticSql $sql $Database
}

function Test-SyntheticBackup {
    Assert-OwnedTestCluster
    $dump = Join-Path $runRoot 'synthetic.dump'
    $pgArgs = @('-h','127.0.0.1','-p',"$dbPort",'-U','after333_authority_test','-w')
    & (Join-Path $PostgresBin 'pg_dump.exe') @pgArgs -Fc --no-acl --no-owner -f $dump after333_run_authority
    if ($LASTEXITCODE) { throw 'Synthetic dump failed.' }
    & (Join-Path $PostgresBin 'createdb.exe') @pgArgs after333_restore_test
    if ($LASTEXITCODE) { throw 'Cannot create isolated restore database.' }
    & (Join-Path $PostgresBin 'pg_restore.exe') @pgArgs -O -x --single-transaction --exit-on-error -d after333_restore_test $dump
    if ($LASTEXITCODE) { throw 'Synthetic restore failed.' }
    $before = @(Get-SyntheticSnapshot 'after333_run_authority')
    $after = @(Get-SyntheticSnapshot 'after333_restore_test')
    if (!$before.Count -or ($before -join "`n") -cne ($after -join "`n")) { throw 'Restored data or schema differs.' }
    Write-Output "PASS: synthetic backup and restore, matching $($before.Count) table/sequence/index/version records ($($before[-1]))."
    # A release older than the restored DB must not serve traffic.
    Invoke-SyntheticSql "insert into public.schema_migrations(version) values ('synthetic_future');" 'after333_restore_test'
    Assert-ShortProcess (Start-TestInstance 'version-mismatch' 'verify' 'after333_authority_test' 'after333_restore_test') 2
    Write-Output 'PASS: verify mode refuses a newer database.'
}

function Assert-TombstoneWithoutDatabase([string]$Body) {
    try {
        $request = @{ Method = 'Post'; Uri = "http://127.0.0.1:$httpPort/runs/sync-local-record"; TimeoutSec = 5 }
        if ($null -ne $Body -and $Body.Length -gt 0) { $request.Body = $Body; $request.ContentType = 'application/json' }
        Invoke-WebRequest @request -UseBasicParsing | Out-Null
        throw 'No-DB tombstone unexpectedly succeeded.'
    } catch {
        $response = $_.Exception.Response
        if ($null -eq $response -or [int]$response.StatusCode -ne 410) { throw }
        $text = $_.ErrorDetails.Message
        if ([string]::IsNullOrWhiteSpace($text)) {
            $reader = [IO.StreamReader]::new($response.GetResponseStream())
            try { $text = $reader.ReadToEnd() } finally { $reader.Dispose() }
        }
        $payload = $text | ConvertFrom-Json
        if ($payload.error.code -ne 'client_authoritative_run_result_removed') { throw 'No-DB tombstone returned the wrong error code.' }
    }
}

try {
    $harnessArtifacts = Join-Path $runRoot 'HarnessArtifacts'
    & dotnet build (Join-Path $PSScriptRoot 'RunAuthorityChecks.csproj') --configuration Release `
        --artifacts-path $harnessArtifacts --configfile (Join-Path $PSScriptRoot 'offline.NuGet.Config') `
        '-p:NuGetAudit=false' "-p:ServerOutput=$serverOutputPath" --ignore-failed-sources `
        *> (Join-Path $runRoot 'harness-build.log')
    if ($LASTEXITCODE -ne 0) { throw 'Harness build failed. See harness-build.log.' }

    & (Join-Path $PostgresBin 'initdb.exe') -D $pgData -U after333_authority_test `
        --auth-local=trust --auth-host=trust --encoding=UTF8 --no-locale `
        *> (Join-Path $runRoot 'initdb.log')
    if ($LASTEXITCODE -ne 0) { throw 'Fresh synthetic PostgreSQL initialization failed.' }
    # Direct file redirection avoids PowerShell waiting for inherited native pipe handles.
    $pgStart = Start-Process -FilePath $pg -ArgumentList @('-D', ('"' + $pgData + '"'),
        '-l', ('"' + (Join-Path $runRoot 'postgres.log') + '"'), '-o', ('"-h 127.0.0.1 -p ' + $dbPort + '"'),
        '-w', '-t', '15', 'start') -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $runRoot 'postgres-start.log') `
        -RedirectStandardError (Join-Path $runRoot 'postgres-start.err.log')
    # Start-Process -Wait waits for the PostgreSQL child as well; wait for pg_ctl only.
    $null = $pgStart.Handle
    if (-not $pgStart.WaitForExit(20000)) { throw 'Test pg_ctl did not return within 20 seconds.' }
    $pgStart.Refresh()
    if ($pgStart.ExitCode -ne 0) { throw 'Fresh synthetic PostgreSQL startup failed.' }
    $pgStarted = $true
    & (Join-Path $PostgresBin 'createdb.exe') -h 127.0.0.1 -p $dbPort -U after333_authority_test -w after333_run_authority `
        *> (Join-Path $runRoot 'createdb.log')
    if ($LASTEXITCODE -ne 0) { throw 'Synthetic database creation failed.' }

    if ($CheckBackupRestore) {
        Assert-OwnedTestCluster
        Assert-ShortProcess (Start-TestInstance 'migrate' 'auto' 'after333_authority_test' 'after333_run_authority' '--migrate-only') 0
        Invoke-SyntheticSql @'
CREATE ROLE after333_test_runtime LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO after333_test_runtime;
GRANT SELECT ON public.schema_migrations, public.card_upgrade_costs TO after333_test_runtime;
SELECT format('GRANT SELECT,INSERT,UPDATE ON TABLE public.%I TO after333_test_runtime;', tablename)
FROM pg_tables WHERE schemaname='public' AND tablename NOT IN ('schema_migrations','card_upgrade_costs')
\gexec
GRANT DELETE ON public.auth_identities, public.auth_sessions, public.draft_run_picks, public.pvp_match_reservations, public.user_card_collection, public.user_pack_inventory TO after333_test_runtime;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO after333_test_runtime;
'@
        $privileges = Invoke-SyntheticSql -Role after333_test_runtime -Sql @'
SELECT NOT (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls
    OR has_schema_privilege('public','CREATE') OR has_database_privilege(current_database(),'CREATE')
    OR has_table_privilege('public.schema_migrations','INSERT,UPDATE,DELETE,TRUNCATE')
    OR has_table_privilege('public.card_upgrade_costs','INSERT,UPDATE,DELETE,TRUNCATE')
    OR has_table_privilege('public.account_transactions','DELETE,TRUNCATE'))
FROM pg_roles WHERE rolname=current_user;
'@
        if ($privileges -ne 't') { throw 'Runtime fixture has elevated rights.' }
        Write-Output 'PASS: separate migration login and restricted gameplay login.'
        $server = Start-TestInstance 'server' 'verify' 'after333_test_runtime' 'after333_run_authority'
    } else {
        $server = Start-TestInstance 'server' 'auto' 'after333_authority_test' 'after333_run_authority'
    }
    Wait-TestServer $server
    $harnessDll = Join-Path $harnessArtifacts 'bin\RunAuthorityChecks\release\RunAuthorityChecks.dll'
    $harnessArguments = @('"' + $harnessDll + '"')
    if ($GoldDungeonOnly) { $harnessArguments += '--gold-dungeon-only' }
    if ($SingleLoginOnly) { $harnessArguments += '--single-login-only' }
    if ($AccountLegalOnly) { $harnessArguments += '--account-legal-only' }
    if ($AccountNicknameOnly) { $harnessArguments += '--account-nickname-only' }
    if ($DraftRerollOnly) { $harnessArguments += '--draft-reroll-only' }
    $harness = Start-Process dotnet -ArgumentList $harnessArguments -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $runRoot 'checks.log') -RedirectStandardError (Join-Path $runRoot 'checks.err.log')
    $null = $harness.Handle
    $harnessTimer = [Diagnostics.Stopwatch]::StartNew()
    while (-not $harness.WaitForExit(20000)) {
        if ($harnessTimer.Elapsed.TotalSeconds -ge 140) {
            Stop-Process -Id $harness.Id
            throw 'Run authority checks exceeded the bounded execution time.'
        }
    }
    $harness.Refresh()
    if ($harness.ExitCode -ne 0) { throw 'Run authority checks failed. See checks.log and checks.err.log.' }
    foreach ($log in @('server.out.log','server.err.log')) {
        if (Select-String -LiteralPath (Join-Path $runRoot $log) -Pattern 'synthetic-reward-private-marker|SyntheticAdUser333|loopback-callback-fixture' -Quiet) {
            throw 'Synthetic reward callback private marker in server log.'
        }
    }
    Get-Content -LiteralPath (Join-Path $runRoot 'checks.log')
    if ($GoldDungeonOnly -or $SingleLoginOnly -or $AccountLegalOnly -or $AccountNicknameOnly -or $DraftRerollOnly) {
        Write-Output 'Focused checks passed; the runner will stop only its own isolated server and PostgreSQL cluster.'
        return
    }

    # Keep real PvP/PvE sockets connected while the isolated HTTP server is killed.
    $restartClient = Start-Process dotnet -ArgumentList @('"' + $harnessDll + '"', '--server-restart-battles') -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $runRoot 'restart-battles.log') -RedirectStandardError (Join-Path $runRoot 'restart-battles.err.log')
    $null = $restartClient.Handle
    $readyDeadline = [DateTime]::UtcNow.AddSeconds(25)
    while (-not (Test-Path -LiteralPath (Join-Path $runRoot 'restart-battles.ready'))) {
        if ($restartClient.HasExited -or [DateTime]::UtcNow -ge $readyDeadline) { throw 'Restart battle client did not become ready. See restart-battles logs.' }
        Start-Sleep -Milliseconds 100
    }
    # Stop/restart only our isolated process, then retry committed operations with
    # synthetic credentials saved by the harness. No live server or wallet is used.
    Stop-Process -Id $server.Id
    $server.WaitForExit()
    $server = if ($CheckBackupRestore) {
        Start-TestInstance 'restart-server' 'verify' 'after333_test_runtime' 'after333_run_authority'
    } else {
        Start-TestInstance 'restart-server' 'auto' 'after333_authority_test' 'after333_run_authority'
    }
    Wait-TestServer $server
    Set-Content -LiteralPath (Join-Path $runRoot 'restart-battles.resume') -Value 'ready'
    if (-not $restartClient.WaitForExit(45000)) { throw 'Restart battle verification timed out.' }
    $restartClient.Refresh()
    if ($restartClient.ExitCode -ne 0) { throw 'Restart battle verification failed. See restart-battles.err.log.' }
    Get-Content -LiteralPath (Join-Path $runRoot 'restart-battles.log')
    & dotnet $harnessDll --replay-account-operations *> (Join-Path $runRoot 'restart-operation-checks.log')
    if ($LASTEXITCODE -ne 0) { throw 'Account operation replay after restart failed.' }
    Get-Content -LiteralPath (Join-Path $runRoot 'restart-operation-checks.log')

    # The removed route must remain a tombstone even when account persistence is absent.
    Stop-Process -Id $server.Id
    $server.WaitForExit()
    $server = $null
    if ($CheckBackupRestore) { Test-SyntheticBackup }
    [Environment]::SetEnvironmentVariable('PROJECT333_DB_CONNECTION', $null, 'Process')
    $server = Start-Process dotnet -ArgumentList @('"' + $serverDll + '"', '--PROJECT333_DB_CONNECTION=') `
        -WorkingDirectory $serverOutputPath -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput (Join-Path $runRoot 'no-db-server.out.log') `
        -RedirectStandardError (Join-Path $runRoot 'no-db-server.err.log')
    Wait-TestServer $server
    foreach ($body in @('{"wins":33,"losses":0}', '{"wins":0,"losses":3}', '{malformed', '')) {
        Assert-TombstoneWithoutDatabase $body
    }
    'PASS: four valid/malformed/empty uploads return the same HTTP 410 tombstone with no DB configured.' |
        Tee-Object -FilePath (Join-Path $runRoot 'no-db-checks.log')
} finally {
    if ($null -ne $restartClient -and -not $restartClient.HasExited) { Stop-Process -Id $restartClient.Id; $restartClient.WaitForExit() }
    if ($null -ne $server -and -not $server.HasExited) { Stop-Process -Id $server.Id; $server.WaitForExit() }
    if ($pgStarted) {
        $pgStop = Start-Process -FilePath $pg -ArgumentList @('-D', ('"' + $pgData + '"'), '-m', 'fast', '-w', '-t', '15', 'stop') `
            -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $runRoot 'postgres-stop.log') `
            -RedirectStandardError (Join-Path $runRoot 'postgres-stop.err.log')
        $null = $pgStop.Handle
        if (-not $pgStop.WaitForExit(20000)) { Write-Warning 'Synthetic pg_ctl stop exceeded 20 seconds.' }
        $pgStop.Refresh()
        if ($pgStop.HasExited -and $pgStop.ExitCode -ne 0) { Write-Warning 'Synthetic PostgreSQL did not stop cleanly; inspect postgres-stop.log.' }
    }
    foreach ($key in $savedEnvironment.Keys) {
        [Environment]::SetEnvironmentVariable($key, $savedEnvironment[$key], 'Process')
    }
    Write-Output "Preserved test artifacts: $runRoot"
}
