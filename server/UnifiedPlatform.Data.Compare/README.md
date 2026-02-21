# UnifiedPlatform.Data.Compare

`UnifiedPlatform.Data.Compare` is a terminal tool for local database schema compare and publish.
It builds the `UnifiedPlatform.Data.sqlproj` DACPAC, compares it to your local SQL database, shows a categorized change summary, and optionally publishes the changes.

## Prerequisites

- .NET 10.0 SDK
- SQL Server instance you can connect to locally
- `sqlpackage` installed and available on `PATH` (or in `%USERPROFILE%\.dotnet\tools`)

Install `sqlpackage` as a global .NET tool:

```powershell
dotnet tool install -g microsoft.sqlpackage
```

## Configuration

The tool reads `appsettings.json` and then overlays `appsettings.{DOTNET_ENVIRONMENT}.json` if present.

Default `DOTNET_ENVIRONMENT` is `Production`.

`appsettings.json`:

```json
{
  "ConnectionStrings": {
    "LocalDatabase": "Server=localhost;Database=UnifiedPlatform;Integrated Security=True;TrustServerCertificate=True;"
  },
  "DataProject": {
    "SqlProjPath": "UnifiedPlatform.Data\\UnifiedPlatform.Data.sqlproj"
  }
}
```

### Required settings

- `ConnectionStrings:LocalDatabase`
  Target database connection string.
- `DataProject:SqlProjPath`
  Path to the SQL project (`.sqlproj`). Relative paths are resolved from the running app directory upward.

## Usage

From `server/`:

```powershell
dotnet run --project .\UnifiedPlatform.Data.Compare\UnifiedPlatform.Data.Compare.csproj
```

Help:

```powershell
dotnet run --project .\UnifiedPlatform.Data.Compare\UnifiedPlatform.Data.Compare.csproj -- --help
```

Apply detected schema changes without interactive confirmation:

```powershell
dotnet run --project .\UnifiedPlatform.Data.Compare\UnifiedPlatform.Data.Compare.csproj -- --apply
```

## What it does

1. Builds the SQL project into a DACPAC (`Debug` configuration).
2. Runs `sqlpackage /Action:DeployReport` to generate a deploy report.
3. Parses changes into `CREATE`, `ALTER`, and `DROP`, including data-loss detection.
4. Prompts for confirmation before publish.
5. If confirmed, runs `sqlpackage /Action:Publish` with `BlockOnPossibleDataLoss=false`.

If there are no schema changes, it exits without publishing.

`--apply` skips the confirmation prompt and publishes immediately when changes are detected.

## Safety notes

- The tool can apply destructive changes.
- If `DROP` operations or data-loss operations are detected, it shows a warning before confirmation.
- Default confirmation is `No`.

## Troubleshooting

- `sqlpackage was not found`:
  Install with `dotnet tool install -g microsoft.sqlpackage` and restart your terminal.
- `SQL project not found`:
  Verify `DataProject:SqlProjPath` points to `UnifiedPlatform.Data\UnifiedPlatform.Data.sqlproj`.
- `dotnet build failed`:
  Build the SQL project manually to inspect errors:
  `dotnet build .\UnifiedPlatform.Data\UnifiedPlatform.Data.sqlproj --configuration Debug`.
