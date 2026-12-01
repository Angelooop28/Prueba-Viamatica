param(
    [switch]$StopOnly
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$stateDir = Join-Path $env:LOCALAPPDATA "ViamaticaIsp"
$pgData = Join-Path $stateDir "pgdata"
New-Item -ItemType Directory -Force -Path $stateDir | Out-Null

function Stop-PortListener([int]$port) {
    $conns = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
    foreach ($c in $conns) {
        if ($c.OwningProcess -gt 4) {
            Stop-Process -Id $c.OwningProcess -Force -ErrorAction SilentlyContinue
        }
    }
}

if ($StopOnly) {
    Stop-PortListener 4200
    Stop-PortListener 5000
    $pgCtl = Get-ChildItem "C:\Program Files\PostgreSQL\*\bin\pg_ctl.exe" -ErrorAction SilentlyContinue | Select-Object -Last 1
    if ($pgCtl -and (Test-Path "$pgData\postmaster.pid")) {
        & $pgCtl.FullName -D $pgData stop -m fast | Out-Null
    }
    Stop-PortListener 55432
    Write-Host "Servicios detenidos correctamente."
    exit 0
}

# 1. PostgreSQL (port 55432 isolated local cluster)
$pgBinDir = Get-ChildItem "C:\Program Files\PostgreSQL\*\bin" -Directory -ErrorAction SilentlyContinue | Select-Object -Last 1
if (-not $pgBinDir) {
    throw "No se encontró una instalación local de PostgreSQL en C:\Program Files\PostgreSQL."
}
$pgBin = $pgBinDir.FullName

if (-not (Get-NetTCPConnection -LocalPort 55432 -State Listen -ErrorAction SilentlyContinue)) {
    if (-not (Test-Path "$pgData\PG_VERSION")) {
        & "$pgBin\initdb.exe" -D $pgData -U postgres -A trust --encoding=UTF8 --locale=C | Out-Null
    } else {
        Remove-Item -Force "$pgData\postmaster.pid" -ErrorAction SilentlyContinue
    }
    Start-Process -FilePath "$pgBin\postgres.exe" -ArgumentList "-D `"$pgData`" -p 55432 -h 127.0.0.1" -WindowStyle Hidden | Out-Null
    for ($i = 0; $i -lt 30; $i++) {
        Start-Sleep -Milliseconds 500
        & "$pgBin\pg_isready.exe" -h 127.0.0.1 -p 55432 -U postgres | Out-Null
        if ($LASTEXITCODE -eq 0) { break }
    }
}

$dbExists = & "$pgBin\psql.exe" -h 127.0.0.1 -p 55432 -U postgres -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='viamatica_isp'"
if ($dbExists -ne "1") {
    & "$pgBin\psql.exe" -h 127.0.0.1 -p 55432 -U postgres -d postgres -c "CREATE DATABASE viamatica_isp;" | Out-Null
}

# 2. Build Release artifacts if missing
$apiDll = Join-Path $repoRoot "Backend\src\Isp.API\bin\Release\net8.0\Isp.API.dll"
if (-not (Test-Path $apiDll)) {
    Push-Location (Join-Path $repoRoot "Backend")
    dotnet build Isp.sln -c Release -p:UseSharedCompilation=false -m:1 | Out-Null
    Pop-Location
}

$spaIndex = Join-Path $repoRoot "Frontend\dist\isp-frontend\browser\index.html"
if (-not (Test-Path $spaIndex)) {
    Push-Location (Join-Path $repoRoot "Frontend")
    npm run build | Out-Null
    Pop-Location
}

# 3. Backend API (port 5000)
if (-not (Get-NetTCPConnection -LocalPort 5000 -State Listen -ErrorAction SilentlyContinue)) {
    $apiWorkDir = Split-Path -Parent $apiDll
    $env:ConnectionStrings__DefaultConnection = "Host=127.0.0.1;Port=55432;Database=viamatica_isp;Username=postgres;Password="
    $env:ASPNETCORE_URLS = "http://0.0.0.0:5000"
    $env:ASPNETCORE_ENVIRONMENT = "Production"
    Start-Process -FilePath "dotnet" -ArgumentList "Isp.API.dll" -WorkingDirectory $apiWorkDir -WindowStyle Hidden | Out-Null

    for ($i = 0; $i -lt 30; $i++) {
        Start-Sleep -Seconds 1
        try {
            $h = Invoke-RestMethod -Uri "http://127.0.0.1:5000/health" -TimeoutSec 2
            if ($h.status -eq "healthy") { break }
        } catch {}
    }
}

# 4. Frontend SPA + Proxy (port 4200)
if (-not (Get-NetTCPConnection -LocalPort 4200 -State Listen -ErrorAction SilentlyContinue)) {
    $env:PORT = "4200"
    $env:API_HOST = "127.0.0.1"
    $env:API_PORT = "5000"
    Start-Process -FilePath "node" -ArgumentList "server.js" -WorkingDirectory (Join-Path $repoRoot "Frontend") -WindowStyle Hidden | Out-Null
    Start-Sleep -Seconds 1
}

Write-Host "Aplicativo Viamatica ISP operativo y estable:"
Write-Host "  Frontend: http://localhost:4200"
Write-Host "  Swagger:  http://localhost:5000/swagger"
