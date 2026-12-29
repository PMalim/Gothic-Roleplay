# Starts the gamemode's own PostgreSQL (127.0.0.1 only). The first run creates the cluster in <server>/database/data,
# the database, its user with a random password and <server>/config/postgres.env, which the gamemode reads.
param(
    [string]$ServerDirectory = (Split-Path -Parent $PSScriptRoot),
    [int]$Port = 5434,
    [string]$PostgresBin = '',
    [switch]$Stop
)
$ErrorActionPreference = 'Stop'

$root = Join-Path $ServerDirectory 'database'
$data = Join-Path $root 'data'
$envFile = Join-Path $ServerDirectory 'config/postgres.env'
$adminFile = Join-Path $root 'admin-password.txt'

function Find-PostgresBin {
    $installed = Get-ChildItem -Path "$env:ProgramFiles\PostgreSQL" -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^\d+$' -and (Test-Path (Join-Path $_.FullName 'bin\initdb.exe')) } |
        Sort-Object { [int]$_.Name } -Descending
    # An existing cluster needs the major version that created it.
    $versionFile = Join-Path $data 'PG_VERSION'
    if (Test-Path -LiteralPath $versionFile) {
        $version = (Get-Content -LiteralPath $versionFile -TotalCount 1).Trim()
        $installed = $installed | Where-Object { $_.Name -eq $version }
    }
    $found = $installed | Select-Object -First 1
    if (!$found) { throw 'PostgreSQL was not found. Install it or give -PostgresBin <bin folder>.' }
    return Join-Path $found.FullName 'bin'
}

function New-Password {
    $bytes = New-Object byte[] 24
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $random.GetBytes($bytes) } finally { $random.Dispose() }
    return -join ($bytes | ForEach-Object { $_.ToString('x2') })
}

function Invoke-Postgres([string]$Tool, [string[]]$Arguments) {
    & (Join-Path $PostgresBin $Tool) @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Tool ended with code $LASTEXITCODE." }
}

if (!$PostgresBin) { $PostgresBin = Find-PostgresBin }

if ($Stop) {
    Invoke-Postgres 'pg_ctl.exe' @('stop', '-D', $data, '-m', 'fast', '-w')
    return
}

if (!(Test-Path -LiteralPath (Join-Path $data 'PG_VERSION'))) {
    New-Item -ItemType Directory -Force -Path $root, (Split-Path -Parent $envFile) | Out-Null
    $adminPassword = New-Password
    [IO.File]::WriteAllText($adminFile, $adminPassword)
    Invoke-Postgres 'initdb.exe' @('-D', $data, '-U', 'postgres', '-A', 'scram-sha-256', "--pwfile=$adminFile", '-E', 'UTF8', '--no-locale')
    Add-Content -LiteralPath (Join-Path $data 'postgresql.conf') -Encoding ascii -Value @(
        "listen_addresses = '127.0.0.1'",
        "port = $Port",
        'max_connections = 30'
    )
}

& (Join-Path $PostgresBin 'pg_ctl.exe') status -D $data | Out-Null
if ($LASTEXITCODE -ne 0) {
    # Start-Process: a server started directly by this console would keep its output handles open.
    $arguments = 'start -D "{0}" -l "{1}" -w' -f $data, (Join-Path $root 'postgres.log')
    $started = Start-Process -FilePath (Join-Path $PostgresBin 'pg_ctl.exe') -ArgumentList $arguments -WindowStyle Hidden -PassThru
    if (!$started.WaitForExit(60000) -or $started.ExitCode -ne 0) { throw "PostgreSQL did not start, details: $root\postgres.log" }
}

# pg_ctl can return before the server accepts connections.
$ready = $false
for ($attempt = 0; $attempt -lt 60 -and !$ready; $attempt++) {
    & (Join-Path $PostgresBin 'pg_isready.exe') -h 127.0.0.1 -p $Port -q
    $ready = $LASTEXITCODE -eq 0
    if (!$ready) { Start-Sleep -Milliseconds 500 }
}
if (!$ready) { throw "PostgreSQL accepts no connections on port $Port, details: $root\postgres.log" }

if (!(Test-Path -LiteralPath $envFile)) {
    $env:PGPASSWORD = [IO.File]::ReadAllText($adminFile)
    try {
        $password = New-Password
        $connection = @('-h', '127.0.0.1', '-p', "$Port", '-U', 'postgres', '-d', 'postgres', '-v', 'ON_ERROR_STOP=1', '-q')
        # A lost postgres.env: the role and the data stay, only the password is new.
        $hasRole = & (Join-Path $PostgresBin 'psql.exe') @connection '-tAc' "SELECT 1 FROM pg_roles WHERE rolname = 'gothic_roleplay'"
        $verb = if ($hasRole) { 'ALTER' } else { 'CREATE' }
        Invoke-Postgres 'psql.exe' ($connection + @('-c', "$verb ROLE gothic_roleplay LOGIN PASSWORD '$password'"))
        $hasDatabase = & (Join-Path $PostgresBin 'psql.exe') @connection '-tAc' "SELECT 1 FROM pg_database WHERE datname = 'gothic_roleplay'"
        if (!$hasDatabase) {
            Invoke-Postgres 'psql.exe' ($connection + @('-c', 'CREATE DATABASE gothic_roleplay OWNER gothic_roleplay'))
        }
        [IO.File]::WriteAllLines($envFile, @(
            'POSTGRES_HOST=127.0.0.1',
            "POSTGRES_PORT=$Port",
            'POSTGRES_DB=gothic_roleplay',
            'POSTGRES_USER=gothic_roleplay',
            "POSTGRES_PASSWORD=$password"
        ))
    } finally {
        Remove-Item Env:PGPASSWORD
    }
}
Write-Host "PostgreSQL is running, configuration: $envFile"
