[CmdletBinding()]
param(
    [ValidateSet('dacpac', 'db')]
    [string]$Source = 'dacpac',
    [string]$DacpacPath,
    [string]$ConnectionString,
    [string]$Provider = 'mssql',
    [switch]$AutoUpdateConfig,
    [switch]$FailOnConfigDrift
)

$ErrorActionPreference = 'Stop'

function Write-Step {
    param([string]$Message)
    Write-Host "`n==> $Message" -ForegroundColor Cyan
}

function Get-SqlProjectBuildFiles {
    param(
        [string]$SqlProjectPath,
        [string]$ProjectRoot
    )

    if (-not (Test-Path -LiteralPath $SqlProjectPath)) {
        throw "SQL project file not found: $SqlProjectPath"
    }

    [xml]$sqlProject = Get-Content -LiteralPath $SqlProjectPath -Raw
    $buildFiles = New-Object System.Collections.Generic.List[string]
    $buildNodes = $sqlProject.SelectNodes('//Build[@Include]')
    foreach ($buildNode in $buildNodes) {
        $includeAttribute = $buildNode.Attributes['Include']
        if ($null -eq $includeAttribute -or [string]::IsNullOrWhiteSpace($includeAttribute.Value)) {
            continue
        }

        $includePath = $includeAttribute.Value.Replace('/', '\')
        [void]$buildFiles.Add((Join-Path $ProjectRoot $includePath))
    }

    return @($buildFiles | Sort-Object -Unique)
}

function Get-LatestWriteTimeUtc {
    param([string[]]$Paths)

    $latestWriteTimeUtc = $null
    foreach ($path in $Paths) {
        if (-not (Test-Path -LiteralPath $path)) {
            continue
        }

        $currentWriteTimeUtc = (Get-Item -LiteralPath $path).LastWriteTimeUtc
        if ($null -eq $latestWriteTimeUtc -or $currentWriteTimeUtc -gt $latestWriteTimeUtc) {
            $latestWriteTimeUtc = $currentWriteTimeUtc
        }
    }

    return $latestWriteTimeUtc
}

function Get-ManifestToolVersion {
    param(
        [string]$ManifestPath,
        [string]$PackageId
    )

    if (-not (Test-Path -LiteralPath $ManifestPath)) {
        throw "dotnet tool manifest not found: $ManifestPath"
    }

    $manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
    if ($null -eq $manifest.tools -or $null -eq $manifest.tools.$PackageId) {
        throw "Package '$PackageId' was not found in dotnet tool manifest: $ManifestPath"
    }

    return [string]$manifest.tools.$PackageId.version
}

function Get-EfcptVersion {
    param([string]$VersionOutput)

    if ([string]::IsNullOrWhiteSpace($VersionOutput)) {
        return $null
    }

    $versionMatch = [regex]::Match($VersionOutput, '\b(?<version>\d+\.\d+\.\d+)\b')
    if (-not $versionMatch.Success) {
        return $null
    }

    return $versionMatch.Groups['version'].Value
}

function Ensure-LocalToolVersion {
    param(
        [string]$ManifestPath,
        [string]$PackageId,
        [string]$CommandName
    )

    $expectedVersion = Get-ManifestToolVersion -ManifestPath $ManifestPath -PackageId $PackageId
    $versionOutput = & dotnet tool run $CommandName --version 2>&1
    $versionText = ($versionOutput | Out-String).Trim()
    $actualVersion = Get-EfcptVersion -VersionOutput $versionText

    if ($versionText) {
        Write-Host $versionText
    }

    if ($actualVersion -eq $expectedVersion) {
        return
    }

    $resolvedVersionDisplay = if ([string]::IsNullOrWhiteSpace($actualVersion)) { 'unknown' } else { $actualVersion }
    Write-Host "Expected $PackageId version $expectedVersion but resolved version '$resolvedVersionDisplay'. Updating local tool." -ForegroundColor Yellow
    & dotnet tool update $PackageId --local --tool-manifest $ManifestPath --version $expectedVersion
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to update $PackageId to version $expectedVersion."
    }

    $updatedVersionOutput = & dotnet tool run $CommandName --version 2>&1
    $updatedVersionText = ($updatedVersionOutput | Out-String).Trim()
    $updatedVersion = Get-EfcptVersion -VersionOutput $updatedVersionText

    if ($updatedVersionText) {
        Write-Host $updatedVersionText
    }

    if ($updatedVersion -ne $expectedVersion) {
        throw "Unable to verify $PackageId version $expectedVersion after update."
    }
}

function Invoke-SqlProjectBuild {
    param([string]$SqlProjectPath)

    $buildSucceeded = $false

    Write-Host 'Running dotnet build UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj --configuration Release' -ForegroundColor Yellow
    & dotnet build $SqlProjectPath --configuration Release --nologo
    if ($LASTEXITCODE -eq 0) {
        $buildSucceeded = $true
    }

    if (-not $buildSucceeded) {
        $msbuildCommand = Get-Command -Name msbuild -ErrorAction SilentlyContinue
        if ($null -eq $msbuildCommand) {
            throw 'Failed to build the SQL project with dotnet build, and msbuild was not found in PATH.'
        }

        Write-Host 'dotnet build failed. Falling back to msbuild UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release' -ForegroundColor Yellow
        & $msbuildCommand.Source $SqlProjectPath /p:Configuration=Release /nologo
        if ($LASTEXITCODE -ne 0) {
            throw 'Failed to build UnifiedPlatform.Data with both dotnet build and msbuild.'
        }
    }
}

function Get-ProjectTables {
    param(
        [string]$TablesRoot,
        [string]$SqlProjectPath,
        [string]$SqlProjectRoot
    )

    $tableSqlFiles = @(Get-SqlProjectBuildFiles -SqlProjectPath $SqlProjectPath -ProjectRoot $SqlProjectRoot | Where-Object {
        $_ -like (Join-Path $TablesRoot '*.sql')
    })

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

$cleanupScriptPath = Join-Path $scriptPath 'cleanup-efcpt-usings.ps1'
$configPath = Join-Path $serverRoot 'UnifiedPlatform.Models\efcpt-config.json'
$renamerPath = Join-Path $serverRoot 'UnifiedPlatform.Models\efpt.renaming.json'
$legacyConfigPath = Join-Path $serverRoot 'UnifiedPlatform.Models\efpt.config.json'
$legacyCliConfigPath = Join-Path $serverRoot 'UnifiedPlatform.Models\efpt-cli.config.json'
$tablesRoot = Join-Path $serverRoot 'UnifiedPlatform.Data\Tables'
$sqlProjectPath = Join-Path $serverRoot 'UnifiedPlatform.Data\UnifiedPlatform.Data.sqlproj'
$sqlProjectRoot = Split-Path -Parent $sqlProjectPath
$toolManifestPath = Join-Path $serverRoot '.config\dotnet-tools.json'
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

    Write-Step 'Ensuring EF Core Power Tools CLI matches pinned manifest version'
    Ensure-LocalToolVersion -ManifestPath $toolManifestPath -PackageId 'erikej.efcorepowertools.cli' -CommandName 'efcpt'
    $efcptVersionOutput = & dotnet tool run efcpt --version 2>&1
    $efcptVersionText = ($efcptVersionOutput | Out-String)
    if ($efcptVersionText -notmatch 'efcpt\.') {
        throw 'Unable to run efcpt from local tool manifest.'
    }

    Write-Step 'Checking model config drift against SQL project tables'
    $projectTables = Get-ProjectTables -TablesRoot $tablesRoot -SqlProjectPath $sqlProjectPath -SqlProjectRoot $sqlProjectRoot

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

    $shouldAutoUpdateConfig = -not $FailOnConfigDrift

    if ($hasDrift -and -not $shouldAutoUpdateConfig) {
        Write-Host 'Detected table drift between UnifiedPlatform.Data and UnifiedPlatform.Models/efcpt-config.json.' -ForegroundColor Red

        if ($missingFromConfig.Count -gt 0) {
            Write-Host 'Missing tables in config:' -ForegroundColor Yellow
            $missingFromConfig | ForEach-Object { Write-Host "  + $_" }
        }

        if ($removedFromProject.Count -gt 0) {
            Write-Host 'Tables no longer present in SQL project:' -ForegroundColor Yellow
            $removedFromProject | ForEach-Object { Write-Host "  - $_" }
        }

        $rerunCommand = '.\scripts\regenerate-ef-models.ps1'
        if ($Source -eq 'db') {
            $rerunCommand += ' -Source db -ConnectionString "<your-connection-string>"'
        }

        Write-Host ''
        Write-Host "Re-run without -FailOnConfigDrift to apply automatic config updates: $rerunCommand" -ForegroundColor Cyan
        exit 1
    }

    if ($hasDrift -and $shouldAutoUpdateConfig) {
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
        $sqlProjectBuildFiles = Get-SqlProjectBuildFiles -SqlProjectPath $sqlProjectPath -ProjectRoot $sqlProjectRoot
        $dacpacBuildRequired = -not (Test-Path -LiteralPath $DacpacPath)
        $dacpacReason = if ($dacpacBuildRequired) { 'DACPAC is missing.' } else { $null }

        if (-not $dacpacBuildRequired) {
            $latestSqlInputWriteTimeUtc = Get-LatestWriteTimeUtc -Paths (@($sqlProjectPath) + $sqlProjectBuildFiles)
            $dacpacWriteTimeUtc = (Get-Item -LiteralPath $DacpacPath).LastWriteTimeUtc
            if ($null -ne $latestSqlInputWriteTimeUtc -and $latestSqlInputWriteTimeUtc -gt $dacpacWriteTimeUtc) {
                $dacpacBuildRequired = $true
                $dacpacReason = "DACPAC is stale. Latest SQL project input: $($latestSqlInputWriteTimeUtc.ToLocalTime().ToString('yyyy-MM-dd HH:mm:ss')). Existing DACPAC: $($dacpacWriteTimeUtc.ToLocalTime().ToString('yyyy-MM-dd HH:mm:ss'))."
            }
        }

        if ($dacpacBuildRequired) {
            Write-Step "Building DACPAC before regeneration ($dacpacReason)"
            Invoke-SqlProjectBuild -SqlProjectPath $sqlProjectPath
        }

        if (-not (Test-Path -LiteralPath $DacpacPath)) {
            throw "DACPAC was not found after building: $DacpacPath"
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

    if (Test-Path -LiteralPath $cleanupScriptPath) {
        Write-Step 'Removing unused schema using directives'
        & powershell -NoProfile -ExecutionPolicy Bypass -File $cleanupScriptPath -ModelsPath $modelsOutputRoot
        if ($LASTEXITCODE -ne 0) {
            throw 'EF model using cleanup failed.'
        }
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
