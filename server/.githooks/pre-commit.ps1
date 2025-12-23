param()
$ErrorActionPreference = 'Stop'

Push-Location (git rev-parse --show-toplevel)
try {
  $staged = git diff --cached --name-only --diff-filter=ACMR | Where-Object { $_.ToLower().EndsWith('.cs') }
  if (-not $staged -or $staged.Count -eq 0) {
    Pop-Location
    exit 0
  }

  $includeArgs = @()
  foreach ($f in $staged) { $includeArgs += @('--include', $f) }

  dotnet format style 'UnifiedPlatform.sln' --severity warn @includeArgs
  dotnet format analyzers 'UnifiedPlatform.sln' --severity warn @includeArgs

  git add $staged
}
finally {
  if ($PWD) { Pop-Location }
}