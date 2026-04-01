[CmdletBinding()]
param(
    [string]$LogDirectory
)

$ErrorActionPreference = 'Stop'

function Get-RepoRoot {
    Split-Path -Parent $PSScriptRoot
}

function Get-ServiceProcess {
    Get-CimInstance Win32_Process |
        Where-Object {
            $_.Name -eq 'dotnet.exe' -and
            $_.CommandLine -like '*UnifiedPlatform.Service.dll*'
        }
}

$repoRoot = Get-RepoRoot
$resolvedLogDirectory = if ([string]::IsNullOrWhiteSpace($LogDirectory)) {
    Join-Path $repoRoot 'client\output'
}
else {
    [System.IO.Path]::GetFullPath($LogDirectory)
}

$pidPath = Join-Path $resolvedLogDirectory 'unifiedplatform-service-dev.pid'
$stoppedProcessIds = New-Object System.Collections.Generic.List[int]

if (Test-Path -LiteralPath $pidPath) {
    $pidValue = Get-Content -LiteralPath $pidPath | Select-Object -First 1
    if ($pidValue) {
        $process = Get-Process -Id ([int]$pidValue) -ErrorAction SilentlyContinue
        if ($null -ne $process) {
            Stop-Process -Id $process.Id -Force
            $stoppedProcessIds.Add($process.Id)
        }
    }

    Remove-Item -LiteralPath $pidPath -Force
}

$remainingProcesses = @(Get-ServiceProcess)
foreach ($process in $remainingProcesses) {
    if (-not $stoppedProcessIds.Contains($process.ProcessId)) {
        Stop-Process -Id $process.ProcessId -Force -ErrorAction SilentlyContinue
        $stoppedProcessIds.Add($process.ProcessId)
    }
}

if ($stoppedProcessIds.Count -eq 0) {
    Write-Host 'UnifiedPlatform.Service was not running.' -ForegroundColor Yellow
    return
}

$processIds = $stoppedProcessIds -join ', '
Write-Host "Stopped UnifiedPlatform.Service. PID(s): $processIds" -ForegroundColor Green
