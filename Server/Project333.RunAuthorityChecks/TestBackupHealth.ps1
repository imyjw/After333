# No scheduler, private settings, backup files or database required.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\Project333.PvpServer\Tools\Test-LightsailBackupHealth.ps1')

$now = [DateTimeOffset]::UtcNow
$fixture = [pscustomobject]@{
    Source = 'Lightsail-Seoul'; Database = 'project333_live'; Status = 'CopiedToMyboxDrive'
    RunId = '20261231-120000-00000000'
    StartedAtUtc = $now.AddMinutes(-3); CompletedAtUtc = $now.AddMinutes(-2); FinishedAtUtc = $now.AddMinutes(-1)
    MainScriptSha256 = '7E6B9EDCC876F2E69DC683609D22B054573914BE14F33E96FA95D97E1F75619E'
    HelperSha256 = '2327D983F9C96255E9A494CCD1D62D95C956B3DFAD7688B14788B766BC5D9EC5'
    AutomaticSourceFresh = $true; DownloadVerified = $true; SourceManifestVerified = $true
    ArchiveFullyReadable = $true; EncryptionRoundTripVerified = $true; DriveReadbackVerified = $true
    LocalPlaintextRemoved = $true
}

function Get-ScheduledTask {
    param($TaskPath,$TaskName)
    [pscustomobject]@{ State = 'Ready'; Actions = @([pscustomobject]@{ Arguments = $action }) }
}
function Get-ScheduledTaskInfo {
    param($TaskPath,$TaskName)
    [pscustomobject]@{ LastRunTime = $now.AddMinutes(-3).LocalDateTime; LastTaskResult = 0; NextRunTime = $now.AddHours(23).LocalDateTime }
}
function Read-BackupMetadata([string]$Path) {
    if ($different -and $Path.EndsWith('\result.json')) { return '{}' }
    $fixture | ConvertTo-Json
}
function Assert-BackupStatus([string]$Expected) {
    $result = Get-LightsailBackupHealth
    if ($result.Healthy -ne (!$Expected) -or ($Expected -and $Expected -notin ($result.Issues -split ','))) {
        throw "Expected '$Expected', got '$($result.Issues)'"
    }
}
$different = $false
$validAction = '-NoProfile -File "' + (Join-Path $env:LOCALAPPDATA 'After333\Server\CloudBackup\Lightsail\20261231-120000-00000000\BackupLightsailToMybox.ps1') + '"'
$action = $validAction
Assert-BackupStatus ''
$action = '-File "BackupPostgresToMybox.ps1"'
Assert-BackupStatus 'unexpected_task_action'
$action = $validAction
$different = $true
Assert-BackupStatus 'result_mismatch'
$different = $false
$fixture.Database = 'project333'
Assert-BackupStatus 'wrong_target_or_status'
$fixture.Database = 'project333_live'
$fixture.DriveReadbackVerified = 'false'
Assert-BackupStatus 'missing_DriveReadbackVerified'
$fixture.DriveReadbackVerified = $true
$fixture.StartedAtUtc = $now.AddMinutes(-30)
Assert-BackupStatus 'task_result_time_mismatch'
$fixture.StartedAtUtc = $now.AddDays(-2)
Assert-BackupStatus 'stale_or_invalid_time'
$fixture.RunId = '../invalid'
Assert-BackupStatus 'metadata_unavailable'
'PASS: 8 isolated backup health cases.'
