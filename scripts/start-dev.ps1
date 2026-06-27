param(
    [switch]$SkipBrowser
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$runtimePath = Join-Path $root ".run"
$apiOutLog = Join-Path $runtimePath "api.out.log"
$apiErrLog = Join-Path $runtimePath "api.err.log"
$webOutLog = Join-Path $runtimePath "web.out.log"
$webErrLog = Join-Path $runtimePath "web.err.log"
$pidFile = Join-Path $runtimePath "dev-pids.txt"

Set-Location $root
New-Item -ItemType Directory -Force -Path $runtimePath | Out-Null

if (Test-Path $pidFile) {
    Write-Host "Stopping previously started API/Web processes..."
    Get-Content $pidFile | ForEach-Object {
        if ([int]::TryParse($_, [ref]$null)) {
            $process = Get-Process -Id ([int]$_) -ErrorAction SilentlyContinue
            if ($process) {
                Stop-Process -Id $process.Id -Force
            }
        }
    }
    Remove-Item $pidFile -Force
}

Write-Host "Starting PostgreSQL..."
docker compose up -d postgres

Write-Host "Waiting for PostgreSQL to become healthy..."
$postgresContainer = docker compose ps -q postgres
if ([string]::IsNullOrWhiteSpace($postgresContainer)) {
    throw "PostgreSQL container was not created."
}

for ($attempt = 1; $attempt -le 30; $attempt++) {
    $health = docker inspect --format='{{.State.Health.Status}}' $postgresContainer
    if ($health -eq "healthy") {
        break
    }

    if ($attempt -eq 30) {
        throw "PostgreSQL did not become healthy in time. Current health: $health"
    }

    Start-Sleep -Seconds 2
}

Write-Host "Starting API on http://localhost:5216..."
$api = Start-Process -FilePath dotnet `
    -ArgumentList @("run", "--project", "src\IdPhoto.Api\IdPhoto.Api.csproj", "--no-restore", "--launch-profile", "http") `
    -WorkingDirectory $root `
    -RedirectStandardOutput $apiOutLog `
    -RedirectStandardError $apiErrLog `
    -WindowStyle Hidden `
    -PassThru

Write-Host "Waiting for API..."
for ($attempt = 1; $attempt -le 45; $attempt++) {
    if ($api.HasExited) {
        Write-Host "API failed to start. Last API output:"
        Get-Content $apiOutLog -Tail 40 -ErrorAction SilentlyContinue
        Get-Content $apiErrLog -Tail 40 -ErrorAction SilentlyContinue
        throw "API process exited with code $($api.ExitCode)."
    }

    try {
        $response = Invoke-WebRequest -UseBasicParsing "http://localhost:5216/openapi/v1.json" -TimeoutSec 2
        if ($response.StatusCode -eq 200) {
            break
        }
    }
    catch {
        Start-Sleep -Seconds 1
    }

    if ($attempt -eq 45) {
        Write-Host "API did not respond in time. Last API output:"
        Get-Content $apiOutLog -Tail 40 -ErrorAction SilentlyContinue
        Get-Content $apiErrLog -Tail 40 -ErrorAction SilentlyContinue
        throw "API did not become ready."
    }
}

Write-Host "Starting Web app on http://localhost:5121..."
$web = Start-Process -FilePath dotnet `
    -ArgumentList @("run", "--project", "src\IdPhoto.Web\IdPhoto.Web.csproj", "--no-restore", "--launch-profile", "http") `
    -WorkingDirectory $root `
    -RedirectStandardOutput $webOutLog `
    -RedirectStandardError $webErrLog `
    -WindowStyle Hidden `
    -PassThru

Set-Content -Path $pidFile -Value @($api.Id, $web.Id)

Write-Host "Waiting for Web app..."
for ($attempt = 1; $attempt -le 45; $attempt++) {
    if ($web.HasExited) {
        Write-Host "Web app failed to start. Last Web output:"
        Get-Content $webOutLog -Tail 40 -ErrorAction SilentlyContinue
        Get-Content $webErrLog -Tail 40 -ErrorAction SilentlyContinue
        throw "Web process exited with code $($web.ExitCode)."
    }

    try {
        $response = Invoke-WebRequest -UseBasicParsing "http://localhost:5121" -TimeoutSec 2
        if ($response.StatusCode -eq 200) {
            break
        }
    }
    catch {
        Start-Sleep -Seconds 1
    }

    if ($attempt -eq 45) {
        Write-Host "Web app did not respond in time. Last Web output:"
        Get-Content $webOutLog -Tail 40 -ErrorAction SilentlyContinue
        Get-Content $webErrLog -Tail 40 -ErrorAction SilentlyContinue
        throw "Web app did not become ready."
    }
}

if (-not $SkipBrowser) {
    Start-Process "http://localhost:5121"
}

Write-Host ""
Write-Host "IdPhoto is starting:"
Write-Host "  API: $($api.Id) http://localhost:5216"
Write-Host "  Web: $($web.Id) http://localhost:5121"
Write-Host ""
Write-Host "The API applies EF Core migrations automatically in Development."
Write-Host "Logs:"
Write-Host "  API: $apiOutLog"
Write-Host "  Web: $webOutLog"
Write-Host ""
Write-Host "To stop the app processes:"
Write-Host "  .\scripts\stop-dev.ps1"
Write-Host ""
Write-Host "To stop PostgreSQL while keeping data:"
Write-Host "  docker compose stop postgres"
