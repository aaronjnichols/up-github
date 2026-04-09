[CmdletBinding()]
param(
    [string]$BaseRef = 'origin/main',
    [string]$OutputPath,
    [switch]$RunCodex
)

$ErrorActionPreference = 'Stop'

function Invoke-Git {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    $output = & git @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "git $($Arguments -join ' ') failed.`n$output"
    }

    return $output
}

function Test-GitRefExists {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Ref
    )

    & git rev-parse --verify --quiet $Ref *> $null
    return $LASTEXITCODE -eq 0
}

$repoRoot = Invoke-Git -Arguments @('rev-parse', '--show-toplevel')
$repoRoot = ($repoRoot | Select-Object -First 1).Trim()

if ([string]::IsNullOrWhiteSpace($repoRoot)) {
    throw 'Unable to determine git repository root.'
}

if (-not (Test-GitRefExists -Ref $BaseRef)) {
    throw "Git ref '$BaseRef' was not found locally. Run 'git fetch origin main' and retry."
}

$branchName = Invoke-Git -Arguments @('branch', '--show-current')
$branchName = ($branchName | Select-Object -First 1).Trim()

if ([string]::IsNullOrWhiteSpace($branchName)) {
    $branchName = 'detached-head'
}

$mergeBase = Invoke-Git -Arguments @('merge-base', 'HEAD', $BaseRef)
$mergeBase = ($mergeBase | Select-Object -First 1).Trim()

if ([string]::IsNullOrWhiteSpace($mergeBase)) {
    throw "Unable to determine merge-base between HEAD and '$BaseRef'."
}

if (-not $OutputPath) {
    $safeBranchName = ($branchName -replace '[^A-Za-z0-9._-]', '-')
    $OutputPath = Join-Path $env:TEMP "codex-review-$safeBranchName.txt"
}

$changedFiles = Invoke-Git -Arguments @('diff', '--name-status', "$mergeBase..HEAD")
$diffStat = Invoke-Git -Arguments @('diff', '--stat', "$mergeBase..HEAD")
$branchDiff = Invoke-Git -Arguments @('diff', '--no-ext-diff', '--find-renames', "$mergeBase..HEAD")
$workingTreeNameOnly = Invoke-Git -Arguments @('status', '--short')
$stagedDiff = Invoke-Git -Arguments @('diff', '--cached', '--no-ext-diff', '--find-renames')
$unstagedDiff = Invoke-Git -Arguments @('diff', '--no-ext-diff', '--find-renames')

$workingTreeHasChanges = -not [string]::IsNullOrWhiteSpace(($workingTreeNameOnly -join [Environment]::NewLine).Trim())
$branchDiffHasChanges = -not [string]::IsNullOrWhiteSpace(($branchDiff -join [Environment]::NewLine).Trim())

$content = @(
    '# Codex Branch Review Context'
    ''
    '## Repository'
    "Root: $repoRoot"
    "Branch: $branchName"
    "Base ref: $BaseRef"
    "Merge base: $mergeBase"
    ''
    '## Review Scope'
    'Review the branch diff against the merge-base with the base ref.'
    ''
    '## Changed Files'
    if ($changedFiles.Count -gt 0) { $changedFiles } else { '(no committed branch changes)' }
    ''
    '## Diff Stat'
    if ($diffStat.Count -gt 0) { $diffStat } else { '(no committed branch changes)' }
    ''
    '## Branch Diff'
    if ($branchDiffHasChanges) { $branchDiff } else { '(no committed branch changes)' }
    ''
    '## Working Tree Status'
    if ($workingTreeHasChanges) { $workingTreeNameOnly } else { '(working tree clean)' }
    ''
    '## Staged Working Tree Diff'
    if (-not [string]::IsNullOrWhiteSpace(($stagedDiff -join [Environment]::NewLine).Trim())) { $stagedDiff } else { '(no staged working tree changes)' }
    ''
    '## Unstaged Working Tree Diff'
    if (-not [string]::IsNullOrWhiteSpace(($unstagedDiff -join [Environment]::NewLine).Trim())) { $unstagedDiff } else { '(no unstaged working tree changes)' }
) -join [Environment]::NewLine

[System.IO.File]::WriteAllText($OutputPath, $content, [System.Text.UTF8Encoding]::new($false))

$reviewPrompt = @'
Review this branch diff against origin/main using the attached context file.

Prioritize findings first:
- bugs
- behavioral regressions
- missing or inadequate tests
- risky assumptions or rollout issues

Keep summaries brief and secondary.
Reference files and line numbers whenever possible.
If there are no findings, say that explicitly and mention any residual risk or testing gaps.
'@

$codexCommand = 'codex exec -C "{0}" "{1}" < "{2}"' -f $repoRoot, ($reviewPrompt -replace '"', '\"'), $OutputPath

Write-Host "Wrote review context: $OutputPath" -ForegroundColor Green
Write-Host "Base ref: $BaseRef" -ForegroundColor Green
Write-Host "Merge base: $mergeBase" -ForegroundColor Green
Write-Host ''
Write-Host 'Run this review command:' -ForegroundColor Cyan
Write-Host $codexCommand

if ($RunCodex) {
    Write-Host ''
    Write-Host 'Running Codex review...' -ForegroundColor Cyan
    Get-Content -LiteralPath $OutputPath | codex exec -C $repoRoot $reviewPrompt
}
