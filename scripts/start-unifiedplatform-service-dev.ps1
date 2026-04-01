[CmdletBinding()]
param(
    [switch]$Build,
    [switch]$ForceRestart,
    [string]$LogDirectory,
    [switch]$EnableDueDiligenceWorker,
    [string]$EnvironmentFile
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

function Stop-ServiceProcesses {
    param([object[]]$Processes)

    foreach ($process in $Processes) {
        try {
            Stop-Process -Id $process.ProcessId -Force -ErrorAction Stop
        }
        catch {
        }
    }
}

function Read-EnvironmentFile {
    param([string]$Path)

    $resolvedPath = [System.IO.Path]::GetFullPath($Path)
    if (-not (Test-Path -LiteralPath $resolvedPath)) {
        throw "Environment file not found: $resolvedPath"
    }

    $values = @{}
    $lines = Get-Content -LiteralPath $resolvedPath

    foreach ($line in $lines) {
        $trimmedLine = $line.Trim()
        if ([string]::IsNullOrWhiteSpace($trimmedLine) -or $trimmedLine.StartsWith('#')) {
            continue
        }

        $separatorIndex = $trimmedLine.IndexOf('=')
        if ($separatorIndex -lt 1) {
            throw "Invalid environment file entry: $trimmedLine"
        }

        $key = $trimmedLine.Substring(0, $separatorIndex).Trim()
        $value = $trimmedLine.Substring($separatorIndex + 1).Trim()

        if ($value.Length -ge 2) {
            $startsWithDoubleQuote = $value.StartsWith('"')
            $endsWithDoubleQuote = $value.EndsWith('"')
            $startsWithSingleQuote = $value.StartsWith("'")
            $endsWithSingleQuote = $value.EndsWith("'")

            if (($startsWithDoubleQuote -and $endsWithDoubleQuote) -or ($startsWithSingleQuote -and $endsWithSingleQuote)) {
                $value = $value.Substring(1, $value.Length - 2)
            }
        }

        $values[$key] = $value
    }

    return $values
}

$repoRoot = Get-RepoRoot
$serverRoot = Join-Path $repoRoot 'server'
$projectPath = Join-Path $serverRoot 'UnifiedPlatform.Service\UnifiedPlatform.Service.csproj'
$dllPath = Join-Path $serverRoot 'UnifiedPlatform.Service\bin\Debug\net10.0\UnifiedPlatform.Service.dll'
$dotnetPath = (Get-Command dotnet -ErrorAction Stop).Source
$resolvedLogDirectory = if ([string]::IsNullOrWhiteSpace($LogDirectory)) {
    Join-Path $repoRoot 'client\output'
}
else {
    [System.IO.Path]::GetFullPath($LogDirectory)
}

New-Item -ItemType Directory -Path $resolvedLogDirectory -Force | Out-Null

$pidPath = Join-Path $resolvedLogDirectory 'unifiedplatform-service-dev.pid'
$stdoutPath = Join-Path $resolvedLogDirectory 'unifiedplatform-service-dev.out.log'
$stderrPath = Join-Path $resolvedLogDirectory 'unifiedplatform-service-dev.err.log'
$environmentOverrides = @{
    DOTNET_ENVIRONMENT = 'Development'
}

if ($EnableDueDiligenceWorker) {
    $environmentOverrides['Workers__DueDiligenceWorker__Enabled'] = 'true'
}

if (-not [string]::IsNullOrWhiteSpace($EnvironmentFile)) {
    $environmentFileValues = Read-EnvironmentFile -Path $EnvironmentFile
    foreach ($entry in $environmentFileValues.GetEnumerator()) {
        $environmentOverrides[$entry.Key] = $entry.Value
    }
}

if ($Build -or -not (Test-Path -LiteralPath $dllPath)) {
    dotnet build $projectPath
}

if (-not (Test-Path -LiteralPath $dllPath)) {
    throw "Service DLL not found at $dllPath."
}

$existingProcesses = @(Get-ServiceProcess)
if ($existingProcesses.Count -gt 0 -and -not $ForceRestart) {
    $processIds = ($existingProcesses | Select-Object -ExpandProperty ProcessId) -join ', '
    Write-Host "UnifiedPlatform.Service is already running. PID(s): $processIds" -ForegroundColor Yellow
    Write-Host "Use -ForceRestart to replace the existing process." -ForegroundColor Yellow
    return
}

if ($existingProcesses.Count -gt 0) {
    Stop-ServiceProcesses -Processes $existingProcesses
    Start-Sleep -Seconds 1
}

if (Test-Path -LiteralPath $stdoutPath) {
    Remove-Item -LiteralPath $stdoutPath -Force
}

if (Test-Path -LiteralPath $stderrPath) {
    Remove-Item -LiteralPath $stderrPath -Force
}

$process = Start-Process $dotnetPath `
    -ArgumentList @($dllPath) `
    -WorkingDirectory $serverRoot `
    -RedirectStandardOutput $stdoutPath `
    -RedirectStandardError $stderrPath `
    -WindowStyle Hidden `
    -PassThru `
    -Environment $environmentOverrides

Set-Content -LiteralPath $pidPath -Value $process.Id

Start-Sleep -Seconds 3
$runningProcess = Get-Process -Id $process.Id -ErrorAction SilentlyContinue

if ($null -eq $runningProcess) {
    $errorText = if (Test-Path -LiteralPath $stderrPath) {
        Get-Content -LiteralPath $stderrPath -Raw
    }
    else {
        ''
    }

    throw "UnifiedPlatform.Service exited during startup. $errorText"
}

Write-Host "Started UnifiedPlatform.Service in Development mode." -ForegroundColor Green
Write-Host "PID: $($process.Id)"
Write-Host "Stdout: $stdoutPath"
Write-Host "Stderr: $stderrPath"
if ($EnableDueDiligenceWorker) {
    Write-Host 'DueDiligenceWorker override: enabled for this process.' -ForegroundColor Green
}
if (-not [string]::IsNullOrWhiteSpace($EnvironmentFile)) {
    $resolvedEnvironmentFile = [System.IO.Path]::GetFullPath($EnvironmentFile)
    Write-Host "Loaded environment variables from: $resolvedEnvironmentFile" -ForegroundColor Green
}
