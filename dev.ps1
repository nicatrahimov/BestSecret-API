#Requires -Version 5.1

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$PSNativeCommandUseErrorActionPreference = $false

function Start-DevProcess {
    param(
        [string]$Command,
        [string]$Arguments,
        [string]$Directory,
        [string]$LogName,
        [hashtable]$Environment
    )

    $original = @{}
    try {
        foreach ($key in $Environment.Keys) {
            $original[$key] = [Environment]::GetEnvironmentVariable($key, 'Process')
            [Environment]::SetEnvironmentVariable($key, $Environment[$key], 'Process')
        }
        $options = @{
            FilePath = $Command
            ArgumentList = $Arguments
            WorkingDirectory = $Directory
            WindowStyle = 'Hidden'
            PassThru = $true
            RedirectStandardOutput = Join-Path $logDir "$LogName.log"
            RedirectStandardError = Join-Path $logDir "$LogName-error.log"
        }
        Start-Process @options
    } finally {
        foreach ($key in $original.Keys) {
            [Environment]::SetEnvironmentVariable($key, $original[$key], 'Process')
        }
    }
}

Push-Location $PSScriptRoot
$processes = @()
try {
    if (-not (Test-Path -LiteralPath .env -PathType Leaf)) {
        throw 'Copy .env.example to .env and fill in the three development credentials.'
    }

    foreach ($command in 'docker', 'dotnet', 'node', 'npm.cmd') {
        Get-Command $command | Out-Null
    }
    $nodeVersion = [version]((node --version).TrimStart('v'))
    if ($nodeVersion.Major -ne 24 -or $nodeVersion.Minor -lt 15) {
        throw 'Use Node 24.15 or newer within Node 24.'
    }
    $busyPorts = @(Get-NetTCPConnection -State Listen -LocalPort 4200,5080 -ErrorAction SilentlyContinue |
        Select-Object -ExpandProperty LocalPort -Unique)
    if ($busyPorts.Count) {
        throw "Port already in use: $($busyPorts -join ', '). Stop the existing development server before running dev.ps1."
    }

    $compose = @('--env-file', '.env', '-f', 'deploy/docker-compose.dev.yml')
    docker compose @compose up -d postgres
    if ($LASTEXITCODE -ne 0) { throw 'Could not start PostgreSQL. Check that Docker Desktop is running.' }

    $frontend = Join-Path $PSScriptRoot 'frontend'
    $api = Join-Path $PSScriptRoot 'backend/src/BestSecret.Api'
    $angular = Join-Path $frontend 'node_modules/@angular/cli/bin/ng.js'
    $installedLock = Join-Path $frontend 'node_modules/.package-lock.json'
    if (-not (Test-Path -LiteralPath $angular) -or -not (Test-Path -LiteralPath $installedLock) -or
        (Get-Item frontend/package-lock.json).LastWriteTimeUtc -gt (Get-Item $installedLock).LastWriteTimeUtc -or
        (Get-Item frontend/package.json).LastWriteTimeUtc -gt (Get-Item $installedLock).LastWriteTimeUtc) {
        npm.cmd --prefix $frontend ci --engine-strict
        if ($LASTEXITCODE -ne 0) { throw 'Could not install frontend dependencies.' }
    }

    $ready = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        docker compose @compose exec -T postgres pg_isready -h 127.0.0.1 -U bestsecret -d bestsecret *> $null
        if ($LASTEXITCODE -eq 0) {
            $ready = $true
            break
        }
        Start-Sleep -Seconds 1
    }
    if (-not $ready) { throw 'PostgreSQL did not become ready.' }

    $logDir = Join-Path ([IO.Path]::GetTempPath()) "bestsecret-dev-$PID"
    New-Item -Path $logDir -ItemType Directory -Force | Out-Null
    Write-Host "Starting Best Secret. Logs are in $logDir"

    $images = if ($env:STORAGE__IMAGESPATH) { $env:STORAGE__IMAGESPATH } else { 'data/images' }
    if (-not [IO.Path]::IsPathRooted($images)) { $images = Join-Path $api $images }
    $processes += Start-DevProcess dotnet 'run --no-launch-profile' $api 'api' @{
        ASPNETCORE_ENVIRONMENT = 'Development'
        DOTNET_ENVIRONMENT = 'Development'
        STORAGE__IMAGESPATH = $images
    }
    $processes += Start-DevProcess node 'node_modules/@angular/cli/bin/ng.js serve --port 4200' $frontend 'web' @{
        DEV_IMAGE_ROOT = $images
    }

    $deadline = [DateTime]::UtcNow.AddMinutes(3)
    $announced = $false
    while ($true) {
        foreach ($process in $processes) {
            if ($process.HasExited) { throw "A development server exited. Check the logs in $logDir." }
        }
        if (-not $announced) {
            try {
                $apiHealth = Invoke-RestMethod 'http://localhost:5080/api/health' -UseBasicParsing -TimeoutSec 2
                if ($apiHealth.database -eq 'ok') {
                    $proxyHealth = Invoke-RestMethod 'http://localhost:4200/api/health' -UseBasicParsing -TimeoutSec 2
                    $announced = $proxyHealth.database -eq 'ok'
                }
            } catch {
                # Angular and the API may still be starting.
            }
            if ($announced) {
                Write-Host 'Storefront http://localhost:4200'
                Write-Host 'Admin      http://localhost:4200/admin'
                Write-Host 'Press Ctrl+C to stop the API and storefront.'
            } elseif ([DateTime]::UtcNow -gt $deadline) {
                throw "The storefront proxy did not reach a healthy API. Check the logs in $logDir."
            }
        }
        Start-Sleep -Seconds 1
    }
} finally {
    foreach ($process in $processes) {
        if (-not $process.HasExited) { taskkill.exe /PID $process.Id /T /F *> $null }
        $process.Dispose()
    }
    Pop-Location
}
