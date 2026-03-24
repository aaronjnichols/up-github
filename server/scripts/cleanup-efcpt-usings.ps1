[CmdletBinding()]
param(
    [string]$ModelsPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($ModelsPath)) {
    $ModelsPath = Join-Path $PSScriptRoot '..\UnifiedPlatform.Models'
}

function Write-FileWithRetry {
    param(
        [string]$Path,
        [string]$Content
    )

    $utf8Encoding = New-Object System.Text.UTF8Encoding($false)
    for ($attempt = 1; $attempt -le 5; $attempt++) {
        try {
            [System.IO.File]::WriteAllText($Path, $Content, $utf8Encoding)
            return
        }
        catch {
            if ($attempt -eq 5) {
                throw
            }

            Start-Sleep -Milliseconds (200 * $attempt)
        }
    }
}

$resolvedModelsPath = (Resolve-Path -LiteralPath $ModelsPath).Path
$modelFiles = Get-ChildItem -Path $resolvedModelsPath -Recurse -Filter '*.cs' -File |
    Where-Object {
        $_.FullName -notmatch '\\bin\\' -and
        $_.FullName -notmatch '\\obj\\' -and
        $_.Name -ne 'IModel.cs'
    }

$typeMap = @{}
foreach ($file in $modelFiles) {
    $content = Get-Content -LiteralPath $file.FullName -Raw
    $namespaceMatch = [regex]::Match($content, '(?m)^namespace\s+([A-Za-z0-9_.]+);')
    if (-not $namespaceMatch.Success) {
        continue
    }

    $classMatches = [regex]::Matches($content, '(?m)^public\s+partial\s+class\s+([A-Za-z0-9_]+)\b')
    foreach ($classMatch in $classMatches) {
        $typeName = $classMatch.Groups[1].Value
        $typeMap[$typeName] = $namespaceMatch.Groups[1].Value
    }
}

foreach ($file in $modelFiles) {
    $content = Get-Content -LiteralPath $file.FullName -Raw
    $namespaceMatch = [regex]::Match($content, '(?m)^namespace\s+([A-Za-z0-9_.]+);')
    if (-not $namespaceMatch.Success) {
        continue
    }

    $currentNamespace = $namespaceMatch.Groups[1].Value
    $updatedContent = $content
    $schemaUsingMatches = [regex]::Matches($content, '(?m)^using\s+(UnifiedPlatform\.Models\.[A-Za-z0-9_]+Schema);(\r?\n)')
    foreach ($usingMatch in $schemaUsingMatches) {
        $namespaceToCheck = $usingMatch.Groups[1].Value
        if ($namespaceToCheck -eq $currentNamespace) {
            $updatedContent = $updatedContent.Replace($usingMatch.Value, '')
            continue
        }

        $typesInNamespace = @($typeMap.GetEnumerator() | Where-Object { $_.Value -eq $namespaceToCheck } | ForEach-Object { $_.Key })
        if ($typesInNamespace.Count -eq 0) {
            $updatedContent = $updatedContent.Replace($usingMatch.Value, '')
            continue
        }

        $isUsed = $false
        foreach ($typeName in $typesInNamespace) {
            if ($updatedContent -match "(?<!\.)\b$([regex]::Escape($typeName))\b") {
                $isUsed = $true
                break
            }
        }

        if (-not $isUsed) {
            $updatedContent = $updatedContent.Replace($usingMatch.Value, '')
        }
    }

    $updatedContent = [regex]::Replace($updatedContent, "(\r?\n){3,}namespace ", "`r`n`r`nnamespace ")
    if ($updatedContent -cne $content) {
        Write-FileWithRetry -Path $file.FullName -Content $updatedContent
    }
}
