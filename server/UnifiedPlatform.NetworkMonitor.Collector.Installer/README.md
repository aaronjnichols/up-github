# Network Monitor Collector MSI

## Overview

This WiX-based MSI installer deploys the Atwell Unified Platform Network Monitor Collector as a Windows Service.

## Local Build

### Prerequisites

- .NET 10.0 SDK
- WiX Toolset v5.0.2 (installed via NuGet)

### Build Steps

1. Publish the collector self-contained:

```powershell
Set-Location server
dotnet publish UnifiedPlatform.NetworkMonitor.Collector\UnifiedPlatform.NetworkMonitor.Collector.csproj `
  -c Release -r win-x64 --self-contained true
```

2. Build the MSI:

```powershell
dotnet build UnifiedPlatform.NetworkMonitor.Collector.Installer\UnifiedPlatform.NetworkMonitor.Collector.Installer.csproj `
  -c Release `
  /p:PublishDir=..\UnifiedPlatform.NetworkMonitor.Collector\bin\Release\net10.0\win-x64\publish\
```

## MSI Properties

The installer accepts the following public properties via `msiexec`:

- `WEBAPIBASEURL` - Base URL of the Web API (required for fresh install)
- `BOOTSTRAPKEY` - Bootstrap authentication key (required for fresh install)
- `DISPLAYNAME` - Optional display name for this collector

## Silent Installation Examples

### Fresh Install

```powershell
msiexec /i Atwell.UnifiedPlatform.NetworkMonitor.Collector.1.0.12345.msi `
  /qn /l*v collector-install.log `
  WEBAPIBASEURL="https://portal.atwell.com/api" `
  BOOTSTRAPKEY="<bootstrap-key>" `
  DISPLAYNAME="HQ Collector"
```

### Upgrade (preserves existing settings)

```powershell
msiexec /i Atwell.UnifiedPlatform.NetworkMonitor.Collector.1.0.12346.msi `
  /qn /l*v collector-upgrade.log
```

### Upgrade with new Web API URL (triggers re-registration)

```powershell
msiexec /i Atwell.UnifiedPlatform.NetworkMonitor.Collector.1.1.12347.msi `
  /qn /l*v collector-rehome.log `
  WEBAPIBASEURL="https://new-server.atwell.com/api"
```

### Uninstall

```powershell
msiexec /x Atwell.UnifiedPlatform.NetworkMonitor.Collector.1.0.12345.msi /qn
```

## Installation Directories

- **Program Files**: `%ProgramFiles%\Atwell\UnifiedPlatform\NetworkMonitorCollector`
- **ProgramData**: `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector`
  - `appsettings.installed.json` - Mutable configuration
  - `collector-state.json` - Collector identity and token (preserved across upgrades)
  - `logs\` - Rolling log files (preserved across upgrades)

## Versioning

The MSI version follows `Major.Minor.BuildId` format:
- Major/Minor: Defined in `version.props`
- BuildId: Azure DevOps build number

## Service Configuration

- **Service Name**: `UnifiedPlatformNetworkMonitorCollector`
- **Display Name**: `Unified Platform Network Monitor Collector`
- **Startup Type**: Automatic
- **Account**: LocalSystem (configurable post-install)
