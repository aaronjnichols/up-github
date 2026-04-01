<#
.SYNOPSIS
Restores a completed due diligence output zip from local Azurite storage.

.DESCRIPTION
Looks up a completed due diligence request in the local UnifiedPlatform SQL Server database,
finds the corresponding blob metadata in the local Azurite files, rebuilds the output zip
into server\artifacts\due-diligence\<requestId> by default, and extracts it by default.

.EXAMPLE
.\scripts\restore-due-diligence-output.ps1

Restores the latest completed due diligence output and extracts it.

.EXAMPLE
.\scripts\restore-due-diligence-output.ps1 -RequestId 60

Restores request 60 and extracts it.

.EXAMPLE
.\scripts\restore-due-diligence-output.ps1 -RequestId 60 -OutputFolder C:\temp\dd-output

Restores request 60 into the exact folder you specify.

.EXAMPLE
.\scripts\restore-due-diligence-output.ps1 -ListRecent

Lists recent completed due diligence outputs without restoring anything.
#>
[CmdletBinding(DefaultParameterSetName = 'Restore')]
param(
    [Parameter(ParameterSetName = 'Restore')]
    [int]$RequestId,
    [Parameter(ParameterSetName = 'List')]
    [switch]$ListRecent,
    [Parameter(ParameterSetName = 'List')]
    [ValidateRange(1, 100)]
    [int]$Count = 10,
    [string]$ServerInstance = 'localhost',
    [string]$Database = 'UnifiedPlatform',
    [string]$ContainerName = 'duediligence',
    [Parameter(ParameterSetName = 'Restore')]
    [string]$OutputFolder,
    [string]$DestinationRoot,
    [string]$AzuriteRoot,
    [switch]$NoExtract
)

$ErrorActionPreference = 'Stop'

function Write-Step {
    param([string]$Message)
    Write-Host "`n==> $Message" -ForegroundColor Cyan
}

function Get-RepoRoot {
    return (Split-Path -Parent $PSScriptRoot)
}

function Resolve-DefaultPaths {
    $repoRoot = Get-RepoRoot
    if ([string]::IsNullOrWhiteSpace($OutputFolder) -and [string]::IsNullOrWhiteSpace($DestinationRoot)) {
        $script:DestinationRoot = Join-Path $repoRoot 'server\artifacts\due-diligence'
    }

    if ([string]::IsNullOrWhiteSpace($AzuriteRoot)) {
        $script:AzuriteRoot = Join-Path $repoRoot 'server\azurite'
    }

    if (-not [string]::IsNullOrWhiteSpace($OutputFolder)) {
        $script:OutputFolder = [System.IO.Path]::GetFullPath($OutputFolder)
    }

    if (-not [string]::IsNullOrWhiteSpace($DestinationRoot)) {
        $script:DestinationRoot = [System.IO.Path]::GetFullPath($DestinationRoot)
    }

    if (-not [string]::IsNullOrWhiteSpace($script:DestinationRoot)) {
        $script:DestinationRoot = [System.IO.Path]::GetFullPath($script:DestinationRoot)
    }

    $script:AzuriteRoot = [System.IO.Path]::GetFullPath($script:AzuriteRoot)
}

function Test-CommandAvailable {
    param([string]$Name)
    return $null -ne (Get-Command -Name $Name -ErrorAction SilentlyContinue)
}

function Invoke-DueDiligenceQuery {
    param(
        [string]$Sql,
        [hashtable]$Parameters = @{}
    )

    $connectionString = "Server=$ServerInstance;Database=$Database;Integrated Security=true;Encrypt=true;TrustServerCertificate=true;"
    $connection = New-Object System.Data.SqlClient.SqlConnection $connectionString
    $command = $connection.CreateCommand()
    $command.CommandText = $Sql
    foreach ($entry in $Parameters.GetEnumerator()) {
        $parameter = $command.Parameters.Add("@$($entry.Key)", [System.Data.SqlDbType]::Int)
        $parameter.Value = $entry.Value
    }

    $table = New-Object System.Data.DataTable

    try {
        $connection.Open()
        $reader = $command.ExecuteReader()
        $table.Load($reader)
    }
    finally {
        if ($null -ne $reader) {
            $reader.Dispose()
        }

        $command.Dispose()
        $connection.Dispose()
    }

    return ,$table
}

function Get-RecentCompletedOutputs {
    param([int]$TopCount)

    $sql = @"
SELECT TOP (@TopCount)
    r.Id,
    r.ProjectName,
    r.Status,
    r.ProcessingCompletedUTC,
    o.FileName,
    o.FileUrl,
    o.FileSize
FROM [DueDiligence].[ReportRequests] r
INNER JOIN [DueDiligence].[ReportRequestOutputs] o
    ON o.ReportRequestId = r.Id
    AND o.IsDeleted = 0
WHERE r.IsDeleted = 0
    AND r.ProcessingCompletedUTC IS NOT NULL
ORDER BY r.Id DESC, o.CreatedUTC DESC;
"@

    return Invoke-DueDiligenceQuery -Sql $sql -Parameters @{ TopCount = $TopCount }
}

function Get-OutputRecord {
    param([int]$SpecificRequestId)

    $recentOutputs = Get-RecentCompletedOutputs -TopCount 5000
    if ($recentOutputs.Rows.Count -eq 0) {
        throw 'No completed due diligence outputs were found.'
    }

    if ($SpecificRequestId -gt 0) {
        foreach ($row in $recentOutputs.Rows) {
            if ([int]$row['Id'] -eq $SpecificRequestId) {
                return $row
            }
        }

        throw "No completed due diligence output was found for request $SpecificRequestId."
    }

    return $recentOutputs.Rows[0]
}

function Get-AzuriteCollections {
    $blobDbPath = Join-Path $AzuriteRoot '__azurite_db_blob__.json'
    $blobExtentDbPath = Join-Path $AzuriteRoot '__azurite_db_blob_extent__.json'

    if (-not (Test-Path -LiteralPath $blobDbPath)) {
        throw "Azurite blob database was not found at $blobDbPath."
    }

    if (-not (Test-Path -LiteralPath $blobExtentDbPath)) {
        throw "Azurite blob extent database was not found at $blobExtentDbPath."
    }

    $blobDb = Get-Content -LiteralPath $blobDbPath -Raw | ConvertFrom-Json
    $extentDb = Get-Content -LiteralPath $blobExtentDbPath -Raw | ConvertFrom-Json

    $blobCollection = $blobDb.collections | Where-Object { $_.name -eq '$BLOBS_COLLECTION$' } | Select-Object -First 1
    $extentCollection = $extentDb.collections | Where-Object { $_.name -eq '$EXTENTS_COLLECTION$' } | Select-Object -First 1

    if ($null -eq $blobCollection) {
        throw 'The Azurite blob database did not contain the blob collection.'
    }

    if ($null -eq $extentCollection) {
        throw 'The Azurite blob extent database did not contain the extent collection.'
    }

    return @{
        BlobCollection = $blobCollection
        ExtentCollection = $extentCollection
    }
}

function Get-AzuriteBlobPayload {
    param(
        [object]$BlobCollection,
        [object]$ExtentCollection,
        [string]$BlobName
    )

    $blobRecord = $BlobCollection.data |
        Where-Object {
            $_.accountName -eq 'devstoreaccount1' -and
            $_.containerName -eq $ContainerName -and
            $_.name -eq $BlobName -and
            -not $_.deleted
        } |
        Sort-Object { $_.meta.created } -Descending |
        Select-Object -First 1

    if ($null -eq $blobRecord) {
        throw "Blob '$BlobName' was not found in the Azurite metadata for container '$ContainerName'."
    }

    $blobStorageRoot = Join-Path $AzuriteRoot '__blobstorage__'
    $blocks = @()

    if ($null -ne $blobRecord.persistency -and -not [string]::IsNullOrWhiteSpace($blobRecord.persistency.id)) {
        $extentRecord = $ExtentCollection.data |
            Where-Object { $_.id -eq $blobRecord.persistency.id } |
            Select-Object -First 1

        if ($null -eq $extentRecord) {
            throw "Extent '$($blobRecord.persistency.id)' was not found for blob '$BlobName'."
        }

        $extentPath = Join-Path $blobStorageRoot $extentRecord.path

        if (-not (Test-Path -LiteralPath $extentPath)) {
            throw "Extent file '$extentPath' was not found for blob '$BlobName'."
        }

        $blocks += [pscustomobject]@{
            SourcePath = [System.IO.Path]::GetFullPath($extentPath)
            Offset = [long]$blobRecord.persistency.offset
            Count = [long]$blobRecord.persistency.count
        }
    }
    elseif ($blobRecord.committedBlocksInOrder.Count -gt 0) {
        foreach ($block in $blobRecord.committedBlocksInOrder) {
            $extentRecord = $ExtentCollection.data |
                Where-Object { $_.id -eq $block.persistency.id } |
                Select-Object -First 1

            if ($null -eq $extentRecord) {
                throw "Extent '$($block.persistency.id)' was not found for block '$($block.name)' in blob '$BlobName'."
            }

            $extentPath = Join-Path $blobStorageRoot $extentRecord.path

            if (-not (Test-Path -LiteralPath $extentPath)) {
                throw "Extent file '$extentPath' was not found for block '$($block.name)' in blob '$BlobName'."
            }

            $blocks += [pscustomobject]@{
                SourcePath = [System.IO.Path]::GetFullPath($extentPath)
                Offset = [long]$block.persistency.offset
                Count = [long]$block.persistency.count
            }
        }
    }
    else {
        throw "Blob '$BlobName' did not contain supported Azurite persistency metadata."
    }

    return [pscustomobject]@{
        BlobName = $BlobName
        Blocks = $blocks
        ContentLength = [long]$blobRecord.properties.contentLength
        FileUrl = [string]$blobRecord.name
    }
}

function Assert-PathWithinRoot {
    param(
        [string]$RootPath,
        [string]$CandidatePath
    )

    $resolvedRoot = [System.IO.Path]::GetFullPath($RootPath).TrimEnd('\')
    $resolvedCandidate = [System.IO.Path]::GetFullPath($CandidatePath)
    $comparison = [System.StringComparison]::OrdinalIgnoreCase

    if (
        -not $resolvedCandidate.Equals($resolvedRoot, $comparison) -and
        -not $resolvedCandidate.StartsWith($resolvedRoot + '\', $comparison)
    ) {
        throw "Path '$resolvedCandidate' is outside '$resolvedRoot'."
    }
}

function Remove-IfExists {
    param([string]$Path)

    if (Test-Path -LiteralPath $Path) {
        Remove-Item -LiteralPath $Path -Recurse -Force
    }
}

function Copy-ExtentRangesToFile {
    param(
        [object[]]$Blocks,
        [string]$DestinationPath
    )

    $bufferSize = 4MB
    $buffer = New-Object byte[] $bufferSize
    $destinationStream = [System.IO.File]::Create($DestinationPath)

    try {
        foreach ($block in $Blocks) {
            $sourceStream = [System.IO.File]::Open($block.SourcePath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)

            try {
                [void]$sourceStream.Seek($block.Offset, [System.IO.SeekOrigin]::Begin)
                $remaining = $block.Count

                while ($remaining -gt 0) {
                    $readLength = [int][Math]::Min($bufferSize, $remaining)
                    $bytesRead = $sourceStream.Read($buffer, 0, $readLength)

                    if ($bytesRead -le 0) {
                        throw "Unexpected end of file while reading '$($block.SourcePath)'."
                    }

                    $destinationStream.Write($buffer, 0, $bytesRead)
                    $remaining -= $bytesRead
                }
            }
            finally {
                $sourceStream.Dispose()
            }
        }
    }
    finally {
        $destinationStream.Dispose()
    }
}

function Get-TopLevelEntries {
    param([string]$Path)

    if (-not (Test-Path -LiteralPath $Path)) {
        return @()
    }

    return Get-ChildItem -LiteralPath $Path | Select-Object -ExpandProperty Name
}

Resolve-DefaultPaths

if (-not [string]::IsNullOrWhiteSpace($DestinationRoot) -and -not (Test-Path -LiteralPath $DestinationRoot)) {
    [void](New-Item -ItemType Directory -Path $DestinationRoot -Force)
}

if (-not (Test-Path -LiteralPath $AzuriteRoot)) {
    throw "Azurite root was not found at $AzuriteRoot."
}

if ($ListRecent) {
    Write-Step "Listing the $Count most recent completed due diligence outputs"
    $recent = Get-RecentCompletedOutputs -TopCount $Count

    if ($recent.Rows.Count -eq 0) {
        Write-Host 'No completed due diligence outputs were found.'
        exit 0
    }

    $recent |
        Select-Object @{
            Name = 'RequestId'
            Expression = { $_.Id }
        }, ProjectName, Status, ProcessingCompletedUTC, FileName, FileSize |
        Format-Table -AutoSize
    exit 0
}

$outputRecord = Get-OutputRecord -SpecificRequestId $RequestId
$requestIdValue = [int]$outputRecord['Id']
$blobName = [string]$outputRecord['FileName']

if (-not [string]::IsNullOrWhiteSpace($OutputFolder)) {
    $requestOutputRoot = $OutputFolder
    $pathSafetyRoot = $OutputFolder
}
else {
    $requestOutputRoot = Join-Path $DestinationRoot $requestIdValue
    $pathSafetyRoot = $DestinationRoot
}

$zipPath = Join-Path $requestOutputRoot $blobName
$extractPath = Join-Path $requestOutputRoot 'extracted'

Assert-PathWithinRoot -RootPath $pathSafetyRoot -CandidatePath $requestOutputRoot
Assert-PathWithinRoot -RootPath $pathSafetyRoot -CandidatePath $zipPath
Assert-PathWithinRoot -RootPath $pathSafetyRoot -CandidatePath $extractPath

Write-Step "Restoring due diligence output for request $requestIdValue"
Write-Host "Project: $($outputRecord['ProjectName'])"
Write-Host "Blob: $blobName"

$collections = Get-AzuriteCollections
$blobPayload = Get-AzuriteBlobPayload -BlobCollection $collections.BlobCollection -ExtentCollection $collections.ExtentCollection -BlobName $blobName

if (-not (Test-Path -LiteralPath $requestOutputRoot)) {
    [void](New-Item -ItemType Directory -Path $requestOutputRoot -Force)
}

if (Test-Path -LiteralPath $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}

if (-not $NoExtract) {
    Remove-IfExists -Path $extractPath
}

Write-Step 'Copying blob bytes from Azurite extent storage'
Copy-ExtentRangesToFile -Blocks $blobPayload.Blocks -DestinationPath $zipPath

if (-not $NoExtract) {
    Write-Step 'Extracting zip contents'
    Expand-Archive -LiteralPath $zipPath -DestinationPath $extractPath -Force
}

$zipInfo = Get-Item -LiteralPath $zipPath
$topLevelEntries = Get-TopLevelEntries -Path $extractPath

Write-Step 'Done'
Write-Host "Request ID: $requestIdValue"
Write-Host "Zip: $zipPath"
Write-Host "Zip size: $($zipInfo.Length) bytes"

if (-not $NoExtract) {
    Write-Host "Extracted: $extractPath"
    if ($topLevelEntries.Count -gt 0) {
        Write-Host "Top-level contents: $($topLevelEntries -join ', ')"
    }
}
