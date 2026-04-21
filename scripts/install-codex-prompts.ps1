[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

function Convert-ToGitPath {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path
    )

    return ($Path -replace '\\', '/').TrimEnd('/')
}

function Add-GitSafeDirectory {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path,
        [Parameter(Mandatory = $true)]
        [System.Collections.Generic.HashSet[string]]$ExistingSafeDirectories
    )

    $normalizedPath = Convert-ToGitPath -Path $Path

    if ($ExistingSafeDirectories.Contains($normalizedPath)) {
        Write-Host "Git safe.directory already configured: $normalizedPath" -ForegroundColor DarkGray
        return
    }

    git config --global --add safe.directory $normalizedPath
    $ExistingSafeDirectories.Add($normalizedPath) | Out-Null
    Write-Host "Configured Git safe.directory: $normalizedPath" -ForegroundColor Green
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$sourcePromptDir = Join-Path $repoRoot 'scripts\codex-prompts'
$targetDir = Join-Path $env:USERPROFILE '.codex\prompts'

if (-not (Test-Path -LiteralPath $sourcePromptDir)) {
    throw "Source prompt directory not found: $sourcePromptDir"
}

$sourcePrompts = Get-ChildItem -LiteralPath $sourcePromptDir -Filter *.md -File | Sort-Object Name

if ($sourcePrompts.Count -eq 0) {
    throw "No Codex prompts found in: $sourcePromptDir"
}

New-Item -ItemType Directory -Force -Path $targetDir | Out-Null

foreach ($sourcePrompt in $sourcePrompts) {
    $targetPrompt = Join-Path $targetDir $sourcePrompt.Name
    Copy-Item -LiteralPath $sourcePrompt.FullName -Destination $targetPrompt -Force
    Write-Host "Installed Codex prompt: $targetPrompt" -ForegroundColor Green
}

$existingSafeDirectories = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
$configuredSafeDirectories = @(git config --global --get-all safe.directory 2>$null)

foreach ($safeDirectory in $configuredSafeDirectories) {
    if (-not [string]::IsNullOrWhiteSpace($safeDirectory)) {
        $existingSafeDirectories.Add((Convert-ToGitPath -Path $safeDirectory)) | Out-Null
    }
}

Add-GitSafeDirectory -Path $repoRoot -ExistingSafeDirectories $existingSafeDirectories

$repoParent = Split-Path -Parent $repoRoot
$repoParentName = Split-Path -Leaf $repoParent

if ($repoParentName -like '*.worktrees') {
    $worktreeWildcard = "$(Convert-ToGitPath -Path $repoParent)/*"
    Add-GitSafeDirectory -Path $worktreeWildcard -ExistingSafeDirectories $existingSafeDirectories
}

$promptNames = $sourcePrompts.BaseName | ForEach-Object { "/$_" }
Write-Host "Installed $($sourcePrompts.Count) Codex prompt(s): $($promptNames -join ', ')" -ForegroundColor Green
