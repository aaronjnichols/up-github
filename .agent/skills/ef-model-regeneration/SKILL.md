---
name: ef-model-regeneration
description: Regenerate UnifiedPlatform.Models from UnifiedPlatform.Data using the EF Core Power Tools CLI (efcpt) with a deterministic DACPAC-first workflow. Use this when SQL schema changes are made, when EF model drift needs reconciliation, or when developers need repeatable model generation without Visual Studio UI.
---

Use the canonical script only:

`server\scripts\regenerate-ef-models.ps1`

## Prerequisites
- Run from repository root or `server` directory.
- For the default DACPAC workflow, the script rebuilds `UnifiedPlatform.Data.dacpac` automatically when it is missing or stale.
- If you need to build it explicitly, the recommended cross-platform command is:
`dotnet build server/UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj --configuration Release`
- In a Visual Studio Developer shell, `msbuild` is also valid:
`msbuild server/UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release`

## Commands
- From repository root, default (DACPAC source):
`.\server\scripts\regenerate-ef-models.ps1`
- From `server` directory, default (DACPAC source):
`.\scripts\regenerate-ef-models.ps1`
- Live database source:
`.\server\scripts\regenerate-ef-models.ps1 -Source db -ConnectionString "<connection-string>"`
- Fail instead of auto-updating config drift:
`.\server\scripts\regenerate-ef-models.ps1 -FailOnConfigDrift`

## Drift Behavior
- Default: update `efcpt-config.json` table list and add missing schema entries to `efpt.renaming.json`.
- With `-FailOnConfigDrift`: fail-fast if table/schema drift is found between `UnifiedPlatform.Data` and `UnifiedPlatform.Models\efcpt-config.json`.

## Follow-up
- Review generated diffs in `server\UnifiedPlatform.Models`.
- Build and test:
`dotnet build server\UnifiedPlatform.sln`
`dotnet test server\UnifiedPlatform.sln`

## Failure Triage
- Missing or stale DACPAC: rerun the script; it rebuilds the SQL project before scaffolding when needed.
- Tool errors: run `dotnet tool restore` in `server` and retry.
- Source mismatch: use `-Source db` with explicit `-ConnectionString` if DACPAC is not the intended source.
