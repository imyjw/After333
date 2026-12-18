param(
    [string]$DatabaseConnection = $env:PROJECT333_DB_CONNECTION,
    [int]$Days = 7,
    [string]$EndUtc = "",
    [string]$PostgresBinPath = "C:\Program Files\PostgreSQL\18\bin",
    [string]$OutputFile = ""
)

$ErrorActionPreference = "Stop"

if ($Days -lt 1 -or $Days -gt 365) {
    throw "Days must be between 1 and 365."
}

if ([string]::IsNullOrWhiteSpace($DatabaseConnection)) {
    throw "GetWeeklyEconomyReport.ps1 requires -DatabaseConnection or PROJECT333_DB_CONNECTION."
}

function ConvertFrom-Project333ConnectionString {
    param([string]$ConnectionString)

    $settings = @{}
    foreach ($part in $ConnectionString -split ';') {
        if ([string]::IsNullOrWhiteSpace($part)) {
            continue
        }

        $index = $part.IndexOf('=')
        if ($index -lt 1) {
            continue
        }

        $key = $part.Substring(0, $index).Trim().ToLowerInvariant()
        $value = $part.Substring($index + 1).Trim()
        $settings[$key] = $value
    }

    return [pscustomobject]@{
        Host = if ($settings.ContainsKey("host")) { $settings["host"] } elseif ($settings.ContainsKey("server")) { $settings["server"] } else { "127.0.0.1" }
        Port = if ($settings.ContainsKey("port")) { $settings["port"] } else { "5432" }
        Database = if ($settings.ContainsKey("database")) { $settings["database"] } elseif ($settings.ContainsKey("dbname")) { $settings["dbname"] } else { "" }
        Username = if ($settings.ContainsKey("username")) { $settings["username"] } elseif ($settings.ContainsKey("user id")) { $settings["user id"] } elseif ($settings.ContainsKey("user")) { $settings["user"] } else { "" }
        Password = if ($settings.ContainsKey("password")) { $settings["password"] } elseif ($settings.ContainsKey("pwd")) { $settings["pwd"] } else { "" }
    }
}

function Resolve-Project333PostgresTool {
    param(
        [string]$ToolName,
        [string]$BinPath
    )

    if (-not [string]::IsNullOrWhiteSpace($BinPath)) {
        $candidate = Join-Path $BinPath $ToolName
        if (Test-Path -LiteralPath $candidate) {
            return $candidate
        }
    }

    $command = Get-Command $ToolName -ErrorAction SilentlyContinue
    if ($command -ne $null) {
        return $command.Source
    }

    throw "$ToolName was not found. Pass -PostgresBinPath, for example: C:\Program Files\PostgreSQL\18\bin"
}

$connection = ConvertFrom-Project333ConnectionString $DatabaseConnection
if ([string]::IsNullOrWhiteSpace($connection.Database)) {
    throw "DatabaseConnection is missing Database=..."
}
if ([string]::IsNullOrWhiteSpace($connection.Username)) {
    throw "DatabaseConnection is missing Username=..."
}

$psql = Resolve-Project333PostgresTool "psql.exe" $PostgresBinPath
$sqlPath = Join-Path $PSScriptRoot "WeeklyEconomyReport.sql"
if (-not (Test-Path -LiteralPath $sqlPath)) {
    throw "Report SQL file not found: $sqlPath"
}

$arguments = @(
    "--no-psqlrc",
    "-X",
    "-h", $connection.Host,
    "-p", $connection.Port,
    "-U", $connection.Username,
    "-d", $connection.Database,
    "-v", "ON_ERROR_STOP=1",
    "-v", "days=$Days",
    "-v", "end_utc=$EndUtc",
    "-f", $sqlPath
)

$previousPassword = $env:PGPASSWORD
$previousClientEncoding = $env:PGCLIENTENCODING
try {
    $env:PGPASSWORD = $connection.Password
    $env:PGCLIENTENCODING = "UTF8"

    if (-not [string]::IsNullOrWhiteSpace($OutputFile)) {
        $parent = Split-Path -Parent $OutputFile
        if (-not [string]::IsNullOrWhiteSpace($parent) -and -not (Test-Path -LiteralPath $parent)) {
            New-Item -ItemType Directory -Path $parent -Force | Out-Null
        }
        $lines = & $psql @arguments
        if ($LASTEXITCODE -ne 0) {
            throw "psql failed with exit code $LASTEXITCODE."
        }
        $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
        [System.IO.File]::WriteAllLines($OutputFile, $lines, $utf8NoBom)
        Write-Host "Weekly economy report written to: $OutputFile"
    }
    else {
        & $psql @arguments
        if ($LASTEXITCODE -ne 0) {
            throw "psql failed with exit code $LASTEXITCODE."
        }
    }
}
finally {
    if ($null -eq $previousPassword) {
        Remove-Item Env:PGPASSWORD -ErrorAction SilentlyContinue
    }
    else {
        $env:PGPASSWORD = $previousPassword
    }

    if ($null -eq $previousClientEncoding) {
        Remove-Item Env:PGCLIENTENCODING -ErrorAction SilentlyContinue
    }
    else {
        $env:PGCLIENTENCODING = $previousClientEncoding
    }
}
