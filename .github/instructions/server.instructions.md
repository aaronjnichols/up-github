---
applyTo: "server/**/*"
---

Use `server/AGENTS.md` as the authoritative server guidance.

Key server rules to preserve:
- database models under `server/UnifiedPlatform.Models` are auto-generated and must not be edited manually
- use Central Package Management conventions already in the repo
- preserve the WebApi module structure and `IModule` pattern
- keep `UnixTimeMilliseconds` for timestamps

Prefer the existing server command surface:
- `dotnet build server/UnifiedPlatform.sln`
- `dotnet test server/UnifiedPlatform.sln`
- `dotnet format style server/UnifiedPlatform.sln --severity warn`
- `dotnet format analyzers server/UnifiedPlatform.sln --severity warn`

Use `pwsh -File ./server/scripts/regenerate-ef-models.ps1` for EF model regeneration when SQL project changes require it.
Do not assume local SQL Server or WorktreeManager-managed database access in GitHub-hosted Copilot sessions unless the task explicitly provides that environment.
