[CmdletBinding()]
param()

# Read-only. Never run a task, open an archive, inspect settings or echo task arguments.
function Test-BackupEvidence($Result, [DateTimeOffset]$TaskUtc, [DateTimeOffset]$NowUtc) {
    $issues = [Collections.Generic.List[string]]::new()
    if ($Result.Status -cne 'CopiedToMyboxDrive' -or $Result.Source -cne 'Lightsail-Seoul' -or
        $Result.Database -cne 'project333_live') { $issues.Add('wrong_target_or_status') }
    if ($Result.MainScriptSha256 -ine '7E6B9EDCC876F2E69DC683609D22B054573914BE14F33E96FA95D97E1F75619E' -or
        $Result.HelperSha256 -ine '2327D983F9C96255E9A494CCD1D62D95C956B3DFAD7688B14788B766BC5D9EC5') {
        $issues.Add('unrecognized_package')
    }
    foreach ($field in 'AutomaticSourceFresh','DownloadVerified','SourceManifestVerified','ArchiveFullyReadable',
                       'EncryptionRoundTripVerified','DriveReadbackVerified','LocalPlaintextRemoved') {
        if ($Result.$field -isnot [bool] -or !$Result.$field) { $issues.Add("missing_$field") }
    }
    $start = [DateTimeOffset]$Result.StartedAtUtc
    $completed = [DateTimeOffset]$Result.CompletedAtUtc
    $end = [DateTimeOffset]$Result.FinishedAtUtc
    if ($start -gt $completed -or $completed -gt $end -or $end -gt $NowUtc.AddMinutes(5) -or
        $start -lt $NowUtc.AddHours(-26)) { $issues.Add('stale_or_invalid_time') }
    if ([Math]::Abs(($start - $TaskUtc).TotalMinutes) -gt 10) { $issues.Add('task_result_time_mismatch') }
    $issues
}

function Read-BackupMetadata([string]$Path) {
    $item = Get-Item -LiteralPath $Path -Force -ErrorAction Stop
    if ($item.PSIsContainer -or $item.Length -gt 1MB) { throw 'Invalid metadata.' }
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Unexpected link.' }
    for ($node = $item.Directory; $null -ne $node; $node = $node.Parent) {
        if ($node.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Unexpected link.' }
    }
    [IO.File]::ReadAllText($Path)
}

function Get-LightsailBackupHealth {
    $ErrorActionPreference = 'Stop'
    $issues = @()
    $completed = $null
    $last = $null
    try {
        $name = 'After333-Encrypted-DB-Backup'
        $task = Get-ScheduledTask -TaskPath '\' -TaskName $name
        $info = Get-ScheduledTaskInfo -TaskPath '\' -TaskName $name
        $last = ([DateTimeOffset]$info.LastRunTime).ToUniversalTime()
        if ($task.State -ne 'Ready' -or $info.LastTaskResult -ne 0 -or !$info.NextRunTime -or
            $info.NextRunTime -le [DateTime]::Now -or $info.NextRunTime -gt [DateTime]::Now.AddHours(26)) {
            $issues += 'schedule_not_ready'
        }
        $root = Join-Path $env:LOCALAPPDATA 'After333\Server'
        $package = [regex]::Escape((Join-Path $root 'CloudBackup\Lightsail\'))
        if (@($task.Actions).Count -ne 1 -or $task.Actions[0].Arguments -notmatch
            ('(?i)-File\s+"?' + $package + '[\w-]+\\BackupLightsailToMybox\.ps1"?(?:\s|$)')) {
            $issues += 'unexpected_task_action'
        }
        $raw = Read-BackupMetadata (Join-Path $root 'CloudBackup\latest-lightsail-result.json')
        $result = $raw | ConvertFrom-Json
        if ($result.RunId -cnotmatch '^\d{8}-\d{6}-[0-9a-f]{8}$') { throw 'Invalid result ID.' }
        $perRun = Read-BackupMetadata (Join-Path $root "LightsailBackups\$($result.RunId)\result.json")
        if ($perRun -cne $raw) { $issues += 'result_mismatch' }
        $issues += @(Test-BackupEvidence $result $last ([DateTimeOffset]::UtcNow))
        $completed = ([DateTimeOffset]$result.CompletedAtUtc).ToUniversalTime().ToString('O')
    } catch {
        $issues += 'metadata_unavailable'
    }
    [pscustomobject]@{ Healthy = $issues.Count -eq 0; LastTaskUtc = $last; LastLightsailCompletionUtc = $completed
        Issues = $issues -join ',' }
}

if ($MyInvocation.InvocationName -ne '.') {
    $health = Get-LightsailBackupHealth
    $health
    if (!$health.Healthy) { throw 'Lightsail backup not confirmed. See issue codes above.' }
}
