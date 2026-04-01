[CmdletBinding()]
param(
    [string]$LogDirectory
)

$ErrorActionPreference = 'Stop'

function Get-RepoRoot {
    Split-Path -Parent $PSScriptRoot
}

function Get-ResolvedLogDirectory {
    param(
        [string]$RepoRoot,
        [string]$LogDirectory
    )

    if ([string]::IsNullOrWhiteSpace($LogDirectory)) {
        return Join-Path $RepoRoot 'client\output\due-diligence-dev'
    }

    return [System.IO.Path]::GetFullPath($LogDirectory)
}

function Stop-ManagedProcess {
    param(
        [string]$DisplayName,
        [string]$PidPath
    )

    if (-not (Test-Path -LiteralPath $PidPath)) {
        Write-Host "$DisplayName was not started by this script." -ForegroundColor Yellow
        return
    }

    $pidValue = Get-Content -LiteralPath $PidPath | Select-Object -First 1
    if ($pidValue) {
        $process = Get-Process -Id ([int]$pidValue) -ErrorAction SilentlyContinue
        if ($null -ne $process) {
            Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
            Write-Host "Stopped $DisplayName. PID: $($process.Id)" -ForegroundColor Green
        }
        else {
            Write-Host "$DisplayName was not running." -ForegroundColor Yellow
        }
    }

    Remove-Item -LiteralPath $PidPath -Force
}

$repoRoot = Get-RepoRoot
$resolvedLogDirectory = Get-ResolvedLogDirectory -RepoRoot $repoRoot -LogDirectory $LogDirectory
Stop-ManagedProcess -DisplayName 'UnifiedPlatform.Service' -PidPath (Join-Path $resolvedLogDirectory 'unifiedplatform-service-dev.pid')
Stop-ManagedProcess -DisplayName 'UnifiedPlatform.WebApi' -PidPath (Join-Path $resolvedLogDirectory 'webapi.pid')
Stop-ManagedProcess -DisplayName 'Angular client' -PidPath (Join-Path $resolvedLogDirectory 'client.pid')
Stop-ManagedProcess -DisplayName 'Azurite' -PidPath (Join-Path $resolvedLogDirectory 'azurite.pid')
