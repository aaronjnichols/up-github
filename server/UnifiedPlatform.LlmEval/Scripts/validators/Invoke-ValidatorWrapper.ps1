param(
    [Parameter(Mandatory = $true)]
    [string]$DisplayName,

    [Parameter(Mandatory = $true)]
    [string]$Family,

    [Parameter(Mandatory = $true)]
    [string]$Command,

    [string]$ExpectedPhases = ""
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Write-ValidatorEvent {
    param(
        [string]$Phase,
        [string]$Detail,
        [string]$Subcommand = ""
    )

    $payload = @{
        displayName = $DisplayName
        family = $Family
        command = $Command
        phase = $Phase
        detail = $Detail
        subcommand = $Subcommand
        expectedPhases = $ExpectedPhases
        timestamp = [DateTimeOffset]::Now.ToString("O")
    } | ConvertTo-Json -Compress

    Write-Output "LLMEVAL_VALIDATOR:$payload"
}

function Invoke-ExternalCommand {
    param(
        [string]$FilePath,
        [string[]]$Arguments,
        [string]$Phase,
        [string]$Description
    )

    $argumentString = if ($Arguments.Count -eq 0) { "" } else { [string]::Join(" ", $Arguments) }
    $humanCommand = if ([string]::IsNullOrWhiteSpace($argumentString)) { $FilePath } else { "$FilePath $argumentString" }
    Write-Output "[llm-eval] $Description"
    Write-ValidatorEvent -Phase $Phase -Detail $Description -Subcommand $humanCommand

    & $FilePath @Arguments 2>&1 | ForEach-Object { Write-Output $_ }
    if ($LASTEXITCODE -ne 0) {
        throw "Command failed during phase '$Phase': $humanCommand"
    }
}

function Get-DotNetTarget {
    $project = Get-ChildItem -Path . -Filter *.csproj | Select-Object -First 1
    if ($null -ne $project) {
        return $project.Name
    }

    $solution = Get-ChildItem -Path . -Filter *.sln | Select-Object -First 1
    if ($null -ne $solution) {
        return $solution.Name
    }

    throw "Could not find a .csproj or .sln in $PWD"
}

function Get-CommandRemainder {
    param(
        [string]$RawCommand,
        [string]$Prefix
    )

    if ($RawCommand.StartsWith($Prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        return $RawCommand.Substring($Prefix.Length).Trim()
    }

    return $RawCommand.Trim()
}

function Invoke-DotNetRunWrapper {
    $target = Get-DotNetTarget
    $remainder = Get-CommandRemainder -RawCommand $Command -Prefix "dotnet run"
    $sharedArgs = @()
    if (-not [string]::IsNullOrWhiteSpace($remainder)) {
        $sharedArgs = [System.Management.Automation.PSParser]::Tokenize($remainder, [ref]$null) |
            Where-Object { $_.Type -eq "CommandArgument" } |
            ForEach-Object { $_.Content }
    }

    Invoke-ExternalCommand -FilePath "dotnet" -Arguments @("restore", $target) + $sharedArgs -Phase "restore" -Description "Restoring project dependencies"
    Invoke-ExternalCommand -FilePath "dotnet" -Arguments @("build", $target, "--no-restore") + $sharedArgs -Phase "build" -Description "Building validator project"
    Invoke-ExternalCommand -FilePath "dotnet" -Arguments @("run", "--project", $target, "--no-build", "--no-restore") + $sharedArgs -Phase "run" -Description "Running validator executable"
}

function Invoke-DotNetTestWrapper {
    $target = Get-DotNetTarget
    $remainder = Get-CommandRemainder -RawCommand $Command -Prefix "dotnet test"
    $sharedArgs = @()
    if (-not [string]::IsNullOrWhiteSpace($remainder)) {
        $sharedArgs = [System.Management.Automation.PSParser]::Tokenize($remainder, [ref]$null) |
            Where-Object { $_.Type -eq "CommandArgument" } |
            ForEach-Object { $_.Content }
    }

    Invoke-ExternalCommand -FilePath "dotnet" -Arguments @("restore", $target) + $sharedArgs -Phase "restore" -Description "Restoring test project dependencies"
    Invoke-ExternalCommand -FilePath "dotnet" -Arguments @("build", $target, "--no-restore") + $sharedArgs -Phase "build" -Description "Building test project"
    Invoke-ExternalCommand -FilePath "dotnet" -Arguments @("test", $target, "--no-build", "--no-restore") + $sharedArgs -Phase "test" -Description "Running test suite"
}

function Invoke-NodeScriptWrapper {
    Write-Output "[llm-eval] Launching node validator"
    Write-ValidatorEvent -Phase "run" -Detail "Running node validator script" -Subcommand $Command
    Invoke-Expression "& $Command"
    if ($LASTEXITCODE -ne 0) {
        throw "Node validator failed: $Command"
    }
}

Write-Output "[llm-eval] Starting validator '$DisplayName'"
Write-ValidatorEvent -Phase "starting" -Detail "Starting validator" -Subcommand $Command

try {
    switch ($Family.ToLowerInvariant()) {
        "dotnet-run" { Invoke-DotNetRunWrapper }
        "dotnet-test" { Invoke-DotNetTestWrapper }
        "node-script" { Invoke-NodeScriptWrapper }
        default {
            Write-Output "[llm-eval] Running generic validator command"
            Write-ValidatorEvent -Phase "run" -Detail "Running generic validator command" -Subcommand $Command
            Invoke-Expression "& $Command"
            if ($LASTEXITCODE -ne 0) {
                throw "Generic validator failed: $Command"
            }
        }
    }

    Write-Output "[llm-eval] Validator completed successfully"
    Write-ValidatorEvent -Phase "completed" -Detail "Validator completed successfully" -Subcommand $Command
    exit 0
}
catch {
    Write-Output $_
    Write-ValidatorEvent -Phase "failed" -Detail $_.Exception.Message -Subcommand $Command
    exit 1
}
