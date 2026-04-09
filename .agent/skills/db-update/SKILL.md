---
name: db-update
description: Rebuild the current managed worktree database from the UnifiedPlatform SQL project through WorktreeManager. Use this skill when the user asks to update the local DB schema, apply DACPAC changes, rebuild the worktree database, or sync the current worktree database for UnifiedPlatform.
---

Run this workflow from the repository root.

## Commands

Resolve the current worktree branch and publish its managed database automatically:

```powershell
$branch = git branch --show-current

if ([string]::IsNullOrWhiteSpace($branch)) {
    throw "Unable to determine the current git branch."
}

dotnet run --project .\server\UnifiedPlatform.WorktreeManager\UnifiedPlatform.WorktreeManager.csproj -- rebuild-db --branch $branch
```

Manual compare-only fallback when you explicitly want a deploy report instead of the default rebuild path:

```powershell
dotnet run --project .\server\UnifiedPlatform.Data.Compare\UnifiedPlatform.Data.Compare.csproj
```

## Behavior

1. Resolve the current git branch from the active worktree.
2. Call `UnifiedPlatform.WorktreeManager` with `rebuild-db --branch <current-branch>`.
3. Publish the SQL project DACPAC directly to the managed database for that worktree branch.
4. Use the database name assigned in WorktreeManager instance metadata rather than any static database name.
5. Fail clearly if the current branch is not a managed WorktreeManager instance yet.

## Requirements

- .NET 10 SDK
- The current worktree must already be created or adopted in `UnifiedPlatform.WorktreeManager`
- SQL Server access for the managed instance database
- `sqlpackage` installed and available on `PATH` (or `%USERPROFILE%\.dotnet\tools`)

Install:

```powershell
dotnet tool install -g microsoft.sqlpackage
```

## Failure guidance

- If `WorktreeManager` reports `No managed instance matches branch`, create or adopt the current worktree in `UnifiedPlatform.WorktreeManager` first.
- The default skill workflow is apply-first. Use `UnifiedPlatform.Data.Compare` manually only when you specifically want to inspect the schema diff output.
