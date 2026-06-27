$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$runtimePath = Join-Path $root ".run"
$pidFile = Join-Path $runtimePath "dev-pids.txt"

Set-Location $root

if (Test-Path $pidFile) {
    Get-Content $pidFile | ForEach-Object {
        $pidValue = 0
        if ([int]::TryParse($_, [ref]$pidValue)) {
            $process = Get-Process -Id $pidValue -ErrorAction SilentlyContinue
            if ($process) {
                Write-Host "Stopping process $pidValue..."
                Stop-Process -Id $pidValue -Force
            }
        }
    }

    Remove-Item $pidFile -Force
}
else {
    Write-Host "No IdPhoto dev PID file found."
}

$appProcesses = Get-Process IdPhoto.Api, IdPhoto.Web -ErrorAction SilentlyContinue
foreach ($process in $appProcesses) {
    Write-Host "Stopping $($process.ProcessName) process $($process.Id)..."
    Stop-Process -Id $process.Id -Force
}

Write-Host "PostgreSQL is still running. To stop it while keeping data:"
Write-Host "  docker compose stop postgres"
