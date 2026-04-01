[CmdletBinding()]
param(
    [switch]$BuildService,
    [switch]$BuildWebApi,
    [switch]$ForceRestart,
    [string]$LogDirectory,
    [string]$DueDiligenceEnvFile,
    [switch]$SkipAzurite,
    [switch]$SkipClient,
    [switch]$SkipService,
    [switch]$SkipWebApi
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

function Get-ProcessFromPidFile {
    param([string]$PidPath)

    if (-not (Test-Path -LiteralPath $PidPath)) {
        return $null
    }

    $pidValue = Get-Content -LiteralPath $PidPath | Select-Object -First 1
    if (-not $pidValue) {
        return $null
    }

    return Get-Process -Id ([int]$pidValue) -ErrorAction SilentlyContinue
}

function Remove-IfExists {
    param([string]$Path)

    if (Test-Path -LiteralPath $Path) {
        Remove-Item -LiteralPath $Path -Force
    }
}

function Test-PortListening {
    param([int]$Port)

    return $null -ne (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1)
}

function Test-EndpointAvailable {
    param(
        [string]$Url,
        [switch]$UseDefaultCredentials,
        [switch]$SkipCertificateCheck
    )

    try {
        $invokeParams = @{
            Uri = $Url
            Method = 'Get'
            TimeoutSec = 5
            SkipHttpErrorCheck = $true
        }

        if ($UseDefaultCredentials) {
            $invokeParams.UseDefaultCredentials = $true
        }

        if ($SkipCertificateCheck) {
            $invokeParams.SkipCertificateCheck = $true
        }

        $null = Invoke-WebRequest @invokeParams
        return $true
    }
    catch {
        return $false
    }
}

function Stop-ProcessesByCommandLine {
    param(
        [string]$ProcessName,
        [string[]]$CommandLinePatterns
    )

    $processes = @(Get-CimInstance Win32_Process | Where-Object {
            $_.Name -eq $ProcessName -and $null -ne $_.CommandLine
        })

    foreach ($process in $processes) {
        foreach ($pattern in $CommandLinePatterns) {
            if ($process.CommandLine -like $pattern) {
                Stop-Process -Id $process.ProcessId -Force -ErrorAction SilentlyContinue
                break
            }
        }
    }
}

function Start-ManagedProcess {
    param(
        [string]$DisplayName,
        [string]$FilePath,
        [string[]]$ArgumentList,
        [string]$WorkingDirectory,
        [string]$PidPath,
        [string]$StdoutPath,
        [string]$StderrPath,
        [hashtable]$Environment
    )

    Remove-IfExists -Path $StdoutPath
    Remove-IfExists -Path $StderrPath

    $process = Start-Process $FilePath `
        -ArgumentList $ArgumentList `
        -WorkingDirectory $WorkingDirectory `
        -RedirectStandardOutput $StdoutPath `
        -RedirectStandardError $StderrPath `
        -WindowStyle Hidden `
        -PassThru `
        -Environment $Environment

    Set-Content -LiteralPath $PidPath -Value $process.Id
    Start-Sleep -Seconds 2

    $runningProcess = Get-Process -Id $process.Id -ErrorAction SilentlyContinue
    if ($null -eq $runningProcess) {
        $errorText = if (Test-Path -LiteralPath $StderrPath) {
            Get-Content -LiteralPath $StderrPath -Raw
        }
        else {
            ''
        }

        throw "$DisplayName exited during startup. $errorText"
    }

    Write-Host "Started $DisplayName." -ForegroundColor Green
    Write-Host "PID: $($process.Id)"
    Write-Host "Stdout: $StdoutPath"
    Write-Host "Stderr: $StderrPath"
}

$repoRoot = Get-RepoRoot
$serverRoot = Join-Path $repoRoot 'server'
$clientRoot = Join-Path $repoRoot 'client'
$resolvedLogDirectory = Get-ResolvedLogDirectory -RepoRoot $repoRoot -LogDirectory $LogDirectory
$resolvedDueDiligenceEnvFile = if ([string]::IsNullOrWhiteSpace($DueDiligenceEnvFile)) {
    Join-Path $serverRoot 'UnifiedPlatform.Service\scripts\due_diligence_agent\.env.local'
}
else {
    [System.IO.Path]::GetFullPath($DueDiligenceEnvFile)
}

$azuriteRoot = Join-Path $serverRoot 'azurite'
$azuritePidPath = Join-Path $resolvedLogDirectory 'azurite.pid'
$azuriteStdoutPath = Join-Path $resolvedLogDirectory 'azurite.out.log'
$azuriteStderrPath = Join-Path $resolvedLogDirectory 'azurite.err.log'
$clientPidPath = Join-Path $resolvedLogDirectory 'client.pid'
$clientStdoutPath = Join-Path $resolvedLogDirectory 'client.out.log'
$clientStderrPath = Join-Path $resolvedLogDirectory 'client.err.log'
$webApiPidPath = Join-Path $resolvedLogDirectory 'webapi.pid'
$webApiStdoutPath = Join-Path $resolvedLogDirectory 'webapi.out.log'
$webApiStderrPath = Join-Path $resolvedLogDirectory 'webapi.err.log'
$dotnetPath = (Get-Command dotnet -ErrorAction Stop).Source
$nodePath = (Get-Command node -ErrorAction Stop).Source
$serviceStartScriptPath = Join-Path $repoRoot 'scripts\start-unifiedplatform-service-dev.ps1'
$webApiProjectPath = Join-Path $serverRoot 'UnifiedPlatform.WebApi\UnifiedPlatform.WebApi.csproj'
$webApiProjectArgument = Join-Path 'UnifiedPlatform.WebApi' 'UnifiedPlatform.WebApi.csproj'
$clientCliPath = Join-Path $clientRoot 'node_modules\@angular\cli\bin\ng.js'
$azuriteCmdPath = (Get-Command azurite.cmd -ErrorAction Stop).Source
$azuriteBinDirectory = Split-Path -Parent $azuriteCmdPath
$azuriteCliPath = Join-Path $azuriteBinDirectory 'node_modules\azurite\dist\src\azurite.js'

New-Item -ItemType Directory -Path $resolvedLogDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $azuriteRoot -Force | Out-Null

if (-not (Test-Path -LiteralPath $serviceStartScriptPath)) {
    throw "Service start script not found: $serviceStartScriptPath"
}

if (-not (Test-Path -LiteralPath $clientCliPath)) {
    throw "Angular CLI entry point not found: $clientCliPath"
}

if (-not (Test-Path -LiteralPath $azuriteCliPath)) {
    throw "Azurite CLI entry point not found: $azuriteCliPath"
}

if (-not $SkipAzurite) {
    $azuriteManagedProcess = Get-ProcessFromPidFile -PidPath $azuritePidPath
    $azuriteListening = (Test-PortListening -Port 10000) -and (Test-PortListening -Port 10001) -and (Test-PortListening -Port 10002)

    if (($null -ne $azuriteManagedProcess -or $azuriteListening) -and -not $ForceRestart) {
        Write-Host 'Azurite is already running.' -ForegroundColor Yellow
    }
    else {
        if ($ForceRestart) {
            if ($null -ne $azuriteManagedProcess) {
                Stop-Process -Id $azuriteManagedProcess.Id -Force -ErrorAction SilentlyContinue
            }

            Stop-ProcessesByCommandLine `
                -ProcessName 'node.exe' `
                -CommandLinePatterns @(
                "*$azuriteCliPath*",
                "*azurite.js*--location*$azuriteRoot*"
            )

            Start-Sleep -Seconds 1
        }

        Start-ManagedProcess `
            -DisplayName 'Azurite' `
            -FilePath $nodePath `
            -ArgumentList @($azuriteCliPath, '--location', $azuriteRoot, '--debug', (Join-Path $azuriteRoot 'debug.log')) `
            -WorkingDirectory $repoRoot `
            -PidPath $azuritePidPath `
            -StdoutPath $azuriteStdoutPath `
            -StderrPath $azuriteStderrPath `
            -Environment @{}
    }
}

if (-not $SkipWebApi) {
    $webApiManagedProcess = Get-ProcessFromPidFile -PidPath $webApiPidPath
    $webApiAvailable = Test-EndpointAvailable `
        -Url 'https://localhost:7188/duediligence/files' `
        -UseDefaultCredentials `
        -SkipCertificateCheck

    if (($null -ne $webApiManagedProcess -or $webApiAvailable) -and -not $ForceRestart) {
        Write-Host 'UnifiedPlatform.WebApi is already running.' -ForegroundColor Yellow
    }
    else {
        if ($ForceRestart) {
            if ($null -ne $webApiManagedProcess) {
                Stop-Process -Id $webApiManagedProcess.Id -Force -ErrorAction SilentlyContinue
            }

            Stop-ProcessesByCommandLine `
                -ProcessName 'dotnet.exe' `
                -CommandLinePatterns @(
                '*UnifiedPlatform.WebApi\UnifiedPlatform.WebApi.csproj*',
                '*UnifiedPlatform.WebApi.dll*'
            )

            Start-Sleep -Seconds 1
        }

        if ($BuildWebApi) {
            dotnet build $webApiProjectPath
        }

        Start-ManagedProcess `
            -DisplayName 'UnifiedPlatform.WebApi' `
            -FilePath $dotnetPath `
            -ArgumentList @('run', '--project', $webApiProjectArgument, '--launch-profile', 'https') `
            -WorkingDirectory $serverRoot `
            -PidPath $webApiPidPath `
            -StdoutPath $webApiStdoutPath `
            -StderrPath $webApiStderrPath `
            -Environment @{
                ASPNETCORE_ENVIRONMENT = 'Development'
                DOTNET_ENVIRONMENT = 'Development'
            }
    }
}

if (-not $SkipClient) {
    $clientManagedProcess = Get-ProcessFromPidFile -PidPath $clientPidPath
    $clientAvailable = Test-EndpointAvailable -Url 'http://localhost:4200'

    if (($null -ne $clientManagedProcess -or $clientAvailable) -and -not $ForceRestart) {
        Write-Host 'Angular client is already running.' -ForegroundColor Yellow
    }
    else {
        if ($ForceRestart) {
            if ($null -ne $clientManagedProcess) {
                Stop-Process -Id $clientManagedProcess.Id -Force -ErrorAction SilentlyContinue
            }

            Stop-ProcessesByCommandLine `
                -ProcessName 'node.exe' `
                -CommandLinePatterns @(
                "*$clientCliPath* serve --port 4200*",
                '*npx-cli.js*ng serve --port 4200*'
            )

            Start-Sleep -Seconds 1
        }

        Start-ManagedProcess `
            -DisplayName 'Angular client' `
            -FilePath $nodePath `
            -ArgumentList @($clientCliPath, 'serve', '--port', '4200') `
            -WorkingDirectory $clientRoot `
            -PidPath $clientPidPath `
            -StdoutPath $clientStdoutPath `
            -StderrPath $clientStderrPath `
            -Environment @{}
    }
}

if (-not $SkipService) {
    $serviceStartParams = @{
        ForceRestart = $ForceRestart
        EnableDueDiligenceWorker = $true
        LogDirectory = $resolvedLogDirectory
    }

    if ($BuildService) {
        $serviceStartParams.Build = $true
    }

    if (Test-Path -LiteralPath $resolvedDueDiligenceEnvFile) {
        $serviceStartParams.EnvironmentFile = $resolvedDueDiligenceEnvFile
    }
    else {
        Write-Host "Due diligence env file not found at $resolvedDueDiligenceEnvFile" -ForegroundColor Yellow
        Write-Host 'The worker will still start, but LLM-powered report generation may fail until that file exists.' -ForegroundColor Yellow
    }

    & $serviceStartScriptPath @serviceStartParams
}

Write-Host ''
Write-Host 'Due diligence dev stack is ready.' -ForegroundColor Green
Write-Host "Logs: $resolvedLogDirectory"
Write-Host "Stop command: .\scripts\stop-due-diligence-dev-stack.ps1 -LogDirectory `"$resolvedLogDirectory`""
