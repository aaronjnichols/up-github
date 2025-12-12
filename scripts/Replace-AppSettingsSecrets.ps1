param(
    [Parameter(Mandatory = $true)]
    [string]$ArtifactStagingDirectory,
    
    [Parameter(Mandatory = $true)]
    [string]$KeyVaultName
)

$ErrorActionPreference = 'Stop'

# Find appsettings.json in the publish directory
$appSettingsFile = Get-ChildItem -Path $ArtifactStagingDirectory -Filter "appsettings.json" -Recurse | Select-Object -First 1
if (-not $appSettingsFile) {
    Write-Error ('appsettings.json not found in ' + $ArtifactStagingDirectory)
    exit 1
}

$appSettingsFullPath = $appSettingsFile.FullName
Write-Host ('Found appsettings.json at: ' + $appSettingsFullPath)

# Load file content
$fileContent = Get-Content -Path $appSettingsFullPath -Raw

# List all secrets (names) in Key Vault
$secrets = az keyvault secret list --vault-name $KeyVaultName --query "[].name" -o tsv
if (-not $secrets) {
    Write-Warning ('No secrets found in Key Vault ' + "'$KeyVaultName'.")
}

foreach ($name in $secrets) {
    # Get the latest enabled secret value
    $value = az keyvault secret show --vault-name $KeyVaultName --name $name --query "value" -o tsv

    if ([string]::IsNullOrWhiteSpace($value)) {
        Write-Host ('Skipping secret ' + "'$name'" + ' (empty value).')
        continue
    }

    # Replace placeholder variants: exact, upper, lower
    $placeholders = @(
        ('__' + $name + '__'),
        ('__' + ($name.ToUpper()) + '__'),
        ('__' + ($name.ToLower()) + '__')
    )

    $replacedAny = $false
    foreach ($ph in $placeholders) {
        if ($fileContent.Contains($ph)) {
            Write-Host ('Replacing placeholder: ' + $ph)
            $fileContent = $fileContent.Replace($ph, $value)
            $replacedAny = $true
        }
    }

    if (-not $replacedAny) {
        Write-Host ('No matching placeholders found for secret ' + "'$name'.")
    }
}

# Persist updated content
Set-Content -Path $appSettingsFullPath -Value $fileContent -Encoding UTF8

Write-Host 'Successfully updated appsettings.json with Key Vault secrets via az CLI.'
