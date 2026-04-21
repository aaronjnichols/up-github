---
name: finalize
description: Run and fix the full pre-commit quality gates for the Atwell Unified Platform monorepo. Use when the user asks to finalize work, clean up failures, or run the full server/client validation workflow including dotnet build/format/test and client format/lint/unit/e2e tests.
---

Use this deterministic workflow from repository root.

## Server workflow (`server/`)
1. `Set-Location server`
2. `dotnet build UnifiedPlatform.sln`
3. `dotnet format whitespace UnifiedPlatform.sln --verify-no-changes`
4. `dotnet format style UnifiedPlatform.sln --severity warn --verify-no-changes`
5. `dotnet format analyzers UnifiedPlatform.sln --severity warn --verify-no-changes`
6. `dotnet build UnifiedPlatform.sln`
7. `dotnet test UnifiedPlatform.sln`

If build/test fails, fix code and rerun the failed command until it passes.
If format changes files or `--verify-no-changes` fails, apply formatting fixes, manually fix remaining analyzer/style/whitespace issues, then rerun build and tests.

## Client workflow (`client/`)
1. `Set-Location ..\client`
2. `npm run format`
3. `npm run lint`
4. `npm run test-no-watch`
5. `npm run test:e2e`

If lint fails, run `npm run lint -- --fix`, then rerun `npm run lint`.
If any command fails due to missing dependencies, run `npm install` once, then rerun the failed command.
If e2e fails with a transient browser/network issue, rerun once before treating it as a true failure.

## Fix-loop rules
- Keep iterations focused: fix one failure class at a time, then rerun only what is needed to verify.
- Do not stop at the first failure; continue until all required commands pass or a real blocker remains.
- Preserve unrelated user changes; only modify files necessary to resolve failures.

## Completion output
Report:
- Commands run and pass/fail status.
- Files changed by formatting or fixes.
- Remaining blockers (if any) with exact failing command and error summary.
