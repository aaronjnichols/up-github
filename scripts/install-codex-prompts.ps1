[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$sourcePrompt = Join-Path $repoRoot 'scripts\codex-prompts\regen-models.md'
$targetDir = Join-Path $env:USERPROFILE '.codex\prompts'
$targetPrompt = Join-Path $targetDir 'regen-models.md'

if (-not (Test-Path -LiteralPath $sourcePrompt)) {
    throw "Source prompt not found: $sourcePrompt"
}

New-Item -ItemType Directory -Force -Path $targetDir | Out-Null
Copy-Item -LiteralPath $sourcePrompt -Destination $targetPrompt -Force

Write-Host "Installed Codex prompt: $targetPrompt" -ForegroundColor Green
Write-Host "Use it with /regen-models" -ForegroundColor Green
