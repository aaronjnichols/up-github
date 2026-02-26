[CmdletBinding()]
param(
    [ValidateSet('dacpac', 'db')]
    [string]$Source = 'dacpac',
    [string]$DacpacPath,
    [string]$ConnectionString,
    [string]$Provider = 'mssql',
    [switch]$AutoUpdateConfig
)

$ErrorActionPreference = 'Stop'

function Write-Step {
    param([string]$Message)
    Write-Host "`n==> $Message" -ForegroundColor Cyan
}

function Get-ProjectTables {
    param(
        [string]$TablesRoot,
        [string]$SqlProjectPath
    )
    if (-not (Test-Path -LiteralPath $SqlProjectPath)) {
        throw "SQL project file not found: $SqlProjectPath"
    }

    [xml]$sqlProject = Get-Content -LiteralPath $SqlProjectPath -Raw
    $tableSqlFiles = @()
    foreach ($buildNode in $sqlProject.Project.ItemGroup.Build) {
        if (-not $buildNode.Include) {
            continue
        }

        $includePath = $buildNode.Include.ToString()
        if ($includePath -like 'Tables\*.sql') {
            $tableSqlFiles += (Join-Path $TablesRoot $includePath.Substring('Tables\'.Length))
        }
    }

    if ($tableSqlFiles.Count -eq 0) {
        throw "No table SQL files found via Build Include entries in: $SqlProjectPath"
    }

    $pattern = [regex]'CREATE\s+TABLE\s+\[([^\]]+)\]\.\[([^\]]+)\]'
    $tableNames = New-Object System.Collections.Generic.HashSet[string] ([System.StringComparer]::OrdinalIgnoreCase)

    $tableSqlFiles | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_)) {
            return
        }
        $content = Get-Content -LiteralPath $_ -Raw
        $match = $pattern.Match($content)
        if ($match.Success) {
            $schema = $match.Groups[1].Value.Trim()
            $table = $match.Groups[2].Value.Trim()
            [void]$tableNames.Add("[$schema].[$table]")
        }
    }

    return @($tableNames) | Sort-Object
}

function Update-RenamingSchemas {
    param(
        [string]$RenamerPath,
        [string[]]$TableNames
    )

    $renamings = @()
    if (Test-Path -LiteralPath $RenamerPath) {
        $renamings = Get-Content -LiteralPath $RenamerPath -Raw | ConvertFrom-Json
    }

    if ($null -eq $renamings) {
        $renamings = @()
    }

    $schemaPattern = [regex]'^\[([^\]]+)\]\.\[[^\]]+\]$'
    $existingSchemas = New-Object System.Collections.Generic.HashSet[string] ([System.StringComparer]::OrdinalIgnoreCase)
    foreach ($item in $renamings) {
        if ($item.SchemaName) {
            [void]$existingSchemas.Add($item.SchemaName)
        }
    }

    $addedSchemas = New-Object System.Collections.Generic.List[string]
    $schemasFromTables = @($TableNames | ForEach-Object {
        $match = $schemaPattern.Match($_)
        if ($match.Success) {
            $match.Groups[1].Value
        }
    } | Sort-Object -Unique)

    foreach ($schema in $schemasFromTables) {
        if ($schema -ieq 'dbo') {
            continue
        }

        if (-not $existingSchemas.Contains($schema)) {
            $renamings += [pscustomobject]@{
                SchemaName = $schema
                UseSchemaName = $true
            }
            [void]$addedSchemas.Add($schema)
        }
    }

    if ($addedSchemas.Count -gt 0) {
        $renamings | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath $RenamerPath -Encoding utf8
    }

    return @($addedSchemas)
}

function Sync-LegacyEfptConfig {
    param(
        [string]$LegacyConfigPath,
        [object[]]$TableEntries,
        [object]$Renamings
    )

    if (-not (Test-Path -LiteralPath $LegacyConfigPath)) {
        return $false
    }

    $legacyConfig = Get-Content -LiteralPath $LegacyConfigPath -Raw | ConvertFrom-Json
    $legacyTables = foreach ($entry in $TableEntries) {
        $legacyTable = [ordered]@{
            Name = $entry.name
            ObjectType = 0
        }
        if ($entry.excludedColumns) {
            $legacyTable.ExcludedColumns = @($entry.excludedColumns)
        }
        $legacyTable
    }

    $legacyConfig.Tables = $legacyTables

    if ($legacyConfig.PSObject.Properties['UseSchemaFolders']) {
        $legacyConfig.UseSchemaFolders = $true
    }

    if ($legacyConfig.PSObject.Properties['UseSchemaNamespaces']) {
        $legacyConfig.UseSchemaNamespaces = $true
    }

    if ($legacyConfig.PSObject.Properties['Renamings'] -and $null -ne $Renamings) {
        $legacyConfig.Renamings = $Renamings
    }

    $legacyConfig | ConvertTo-Json -Depth 40 | Set-Content -LiteralPath $LegacyConfigPath -Encoding utf8
    return $true
}

$scriptPath = Split-Path -Parent $PSCommandPath
$serverRoot = Split-Path -Parent $scriptPath
$repoRoot = Split-Path -Parent $serverRoot

$configPath = Join-Path $serverRoot 'UnifiedPlatform.Models\efcpt-config.json'
$renamerPath = Join-Path $serverRoot 'UnifiedPlatform.Models\efpt.renaming.json'
$legacyConfigPath = Join-Path $serverRoot 'UnifiedPlatform.Models\efpt.config.json'
$legacyCliConfigPath = Join-Path $serverRoot 'UnifiedPlatform.Models\efpt-cli.config.json'
$tablesRoot = Join-Path $serverRoot 'UnifiedPlatform.Data\Tables'
$sqlProjectPath = Join-Path $serverRoot 'UnifiedPlatform.Data\UnifiedPlatform.Data.sqlproj'
$modelsRelativePath = 'UnifiedPlatform.Models'
$modelsOutputRoot = Join-Path $serverRoot 'UnifiedPlatform.Models'

if ([string]::IsNullOrWhiteSpace($DacpacPath)) {
    $DacpacPath = Join-Path $serverRoot 'UnifiedPlatform.Data\bin\Release\UnifiedPlatform.Data.dacpac'
}

if (-not (Test-Path -LiteralPath $configPath)) {
    throw "Configuration file not found: $configPath"
}

if (-not (Test-Path -LiteralPath $renamerPath)) {
    throw "Renaming file not found: $renamerPath"
}

Write-Step 'Checking dotnet availability'
try {
    $dotnetVersion = & dotnet --version
    Write-Host "dotnet SDK: $dotnetVersion"
}
catch {
    throw 'dotnet SDK is required but was not found in PATH.'
}

Push-Location -LiteralPath $serverRoot
try {
    Write-Step 'Restoring local dotnet tools'
    & dotnet tool restore
    if ($LASTEXITCODE -ne 0) {
        throw 'dotnet tool restore failed.'
    }

    Write-Step 'Verifying EF Core Power Tools CLI'
    $efcptVersionOutput = & dotnet tool run efcpt --version 2>&1
    $efcptVersionText = ($efcptVersionOutput | Out-String)
    Write-Host $efcptVersionText.Trim()
    if ($efcptVersionText -notmatch 'efcpt\.') {
        throw 'Unable to run efcpt from local tool manifest.'
    }

    Write-Step 'Checking model config drift against SQL project tables'
    $projectTables = Get-ProjectTables -TablesRoot $tablesRoot -SqlProjectPath $sqlProjectPath

    $configJson = Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json
    if ($null -eq $configJson.tables) {
        $configJson | Add-Member -NotePropertyName tables -NotePropertyValue @()
    }

    $existingTablesByName = @{}
    foreach ($entry in $configJson.tables) {
        if ($entry.name) {
            $existingTablesByName[$entry.name] = $entry
        }
    }

    $configTableNames = @($existingTablesByName.Keys | Sort-Object)
    $missingFromConfig = @($projectTables | Where-Object { $_ -notin $configTableNames })
    $removedFromProject = @($configTableNames | Where-Object { $_ -notin $projectTables })

    $hasDrift = ($missingFromConfig.Count -gt 0) -or ($removedFromProject.Count -gt 0)

    if ($hasDrift -and -not $AutoUpdateConfig) {
        Write-Host 'Detected table drift between UnifiedPlatform.Data and UnifiedPlatform.Models/efcpt-config.json.' -ForegroundColor Red

        if ($missingFromConfig.Count -gt 0) {
            Write-Host 'Missing tables in config:' -ForegroundColor Yellow
            $missingFromConfig | ForEach-Object { Write-Host "  + $_" }
        }

        if ($removedFromProject.Count -gt 0) {
            Write-Host 'Tables no longer present in SQL project:' -ForegroundColor Yellow
            $removedFromProject | ForEach-Object { Write-Host "  - $_" }
        }

        $rerunCommand = '.\scripts\regenerate-ef-models.ps1 -AutoUpdateConfig'
        if ($Source -eq 'db') {
            $rerunCommand += ' -Source db -ConnectionString "<your-connection-string>"'
        }

        Write-Host ''
        Write-Host "Re-run with automatic config updates: $rerunCommand" -ForegroundColor Cyan
        exit 1
    }

    if ($hasDrift -and $AutoUpdateConfig) {
        Write-Step 'Updating efcpt-config.json, efpt.renaming.json, and legacy efpt config files'

        $newTableEntries = foreach ($tableName in $projectTables) {
            $existingEntry = $existingTablesByName[$tableName]
            if ($null -ne $existingEntry -and $existingEntry.excludedColumns) {
                [ordered]@{
                    name = $tableName
                    excludedColumns = @($existingEntry.excludedColumns)
                }
            }
            else {
                [ordered]@{
                    name = $tableName
                }
            }
        }

        if ($null -eq $configJson.'file-layout') {
            $configJson | Add-Member -NotePropertyName 'file-layout' -NotePropertyValue ([pscustomobject]@{})
        }

        if (-not $configJson.'file-layout'.PSObject.Properties['use-schema-folders-preview']) {
            $configJson.'file-layout' | Add-Member -NotePropertyName 'use-schema-folders-preview' -NotePropertyValue $true
        }
        else {
            $configJson.'file-layout'.'use-schema-folders-preview' = $true
        }

        if (-not $configJson.'file-layout'.PSObject.Properties['use-schema-namespaces-preview']) {
            $configJson.'file-layout' | Add-Member -NotePropertyName 'use-schema-namespaces-preview' -NotePropertyValue $true
        }
        else {
            $configJson.'file-layout'.'use-schema-namespaces-preview' = $true
        }

        $configJson.tables = $newTableEntries
        $configJson | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath $configPath -Encoding utf8

        $addedSchemas = @()
        $addedSchemas = Update-RenamingSchemas -RenamerPath $renamerPath -TableNames $projectTables
        if ($addedSchemas.Count -gt 0) {
            Write-Host 'Added renaming schema entries:' -ForegroundColor Yellow
            $addedSchemas | ForEach-Object { Write-Host "  + $_" }
        }

        $renamings = Get-Content -LiteralPath $renamerPath -Raw | ConvertFrom-Json
        $updatedLegacyConfig = Sync-LegacyEfptConfig -LegacyConfigPath $legacyConfigPath -TableEntries $newTableEntries -Renamings $renamings
        $updatedLegacyCliConfig = Sync-LegacyEfptConfig -LegacyConfigPath $legacyCliConfigPath -TableEntries $newTableEntries -Renamings $renamings
        if ($updatedLegacyConfig -or $updatedLegacyCliConfig) {
            Write-Host 'Updated legacy EF Core Power Tools config file(s).' -ForegroundColor Yellow
        }
    }

    $inputValue = $null
    if ($Source -eq 'dacpac') {
        if (-not (Test-Path -LiteralPath $DacpacPath)) {
            Write-Host "DACPAC not found: $DacpacPath" -ForegroundColor Red
            Write-Host ''
            Write-Host 'Build DACPAC with:' -ForegroundColor Yellow
            Write-Host '  msbuild UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release' -ForegroundColor Yellow
            exit 1
        }

        $inputValue = (Resolve-Path -LiteralPath $DacpacPath).Path
    }
    else {
        if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
            Write-Host 'ConnectionString is required when -Source db is used.' -ForegroundColor Red
            exit 1
        }

        $inputValue = $ConnectionString
    }

    Write-Step 'Running efcpt regeneration'
    $efcptArgs = @(
        'tool', 'run', 'efcpt',
        $inputValue,
        $Provider,
        '-o', $modelsOutputRoot,
        '-i', $configPath,
        '-r', $renamerPath
    )

    if ($PSBoundParameters.ContainsKey('Verbose')) {
        $efcptArgs += '-v'
    }

    & dotnet @efcptArgs
    if ($LASTEXITCODE -ne 0) {
        throw 'efcpt generation failed.'
    }

    Write-Step 'Model changes'
    & git status --porcelain -- $modelsRelativePath
    if ($LASTEXITCODE -ne 0) {
        throw 'git status failed.'
    }

    Write-Host ''
    Write-Host 'EF model regeneration completed.' -ForegroundColor Green
}
finally {
    Pop-Location
}
