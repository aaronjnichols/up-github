---
name: db-update
description: Run the UnifiedPlatform SQL Data Compare workflow to compare the local database schema against the SQL project and optionally publish changes. Use this skill when the user asks to update local DB schema, run data compare, apply DACPAC changes, or execute database sync for UnifiedPlatform.
---

Run this workflow from the repository root.

## Commands

Compare and prompt before publish:

```powershell
dotnet run --project .\server\UnifiedPlatform.Data.Compare\UnifiedPlatform.Data.Compare.csproj
```

Compare and auto-publish:

```powershell
dotnet run --project .\server\UnifiedPlatform.Data.Compare\UnifiedPlatform.Data.Compare.csproj -- --apply
```

## Behavior

1. Build `server\UnifiedPlatform.Data\UnifiedPlatform.Data.sqlproj` to a DACPAC.
2. Generate and parse a deploy report via `sqlpackage`.
3. Show creates, alters, drops, and data-loss indicators.
4. Interactive terminal: prompt before publish.
5. Non-interactive terminal (CI/agent): skip prompt and do not publish unless `--apply` is used.

## Requirements

- .NET 10 SDK
- SQL Server access via `ConnectionStrings:LocalDatabase`
- `sqlpackage` installed and available on `PATH` (or `%USERPROFILE%\.dotnet\tools`)

Install:

```powershell
dotnet tool install -g microsoft.sqlpackage
```
