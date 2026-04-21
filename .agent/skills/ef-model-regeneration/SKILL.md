---
name: ef-model-regeneration
description: Regenerate UnifiedPlatform.Models from UnifiedPlatform.Data using the EF Core Power Tools CLI (efcpt) with a deterministic DACPAC-first workflow. Use this when SQL schema changes are made, when EF model drift needs reconciliation, or when developers need repeatable model generation without Visual Studio UI.
---

Use the canonical script only:

`server\scripts\regenerate-ef-models.ps1`

## Prerequisites
- Run from repository root or `server` directory.
- Build the DACPAC before default generation (recommended cross-platform command):
`dotnet build server/UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj --configuration Release`
- If using a Visual Studio Developer shell, `msbuild` is also valid:
`msbuild server/UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release`

## Commands
- From repository root, default (DACPAC source):
`.\server\scripts\regenerate-ef-models.ps1`
- From `server` directory, default (DACPAC source):
`.\scripts\regenerate-ef-models.ps1`
- Live database source:
`.\server\scripts\regenerate-ef-models.ps1 -Source db -ConnectionString "<connection-string>"`
- Allow config auto-updates when drift is detected:
`.\server\scripts\regenerate-ef-models.ps1 -AutoUpdateConfig`

## Drift Behavior
- Default: fail-fast if table/schema drift is found between `UnifiedPlatform.Data` and `UnifiedPlatform.Models\efcpt-config.json`.
- With `-AutoUpdateConfig`: update `efcpt-config.json` table list and add missing schema entries to `efpt.renaming.json`.

## Follow-up
- Review generated diffs in `server\UnifiedPlatform.Models`.
- Build and test:
`dotnet build server\UnifiedPlatform.sln`
`dotnet test server\UnifiedPlatform.sln`

## Failure Triage
- Missing DACPAC: build SQL project first.
- Tool errors: run `dotnet tool restore` in `server` and retry.
- Source mismatch: use `-Source db` with explicit `-ConnectionString` if DACPAC is not the intended source.
