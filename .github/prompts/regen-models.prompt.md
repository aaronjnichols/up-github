Regenerate EF models for Atwell Unified Platform using the canonical CLI workflow.

Workflow:
1. Ensure you are at repo root.
2. Use the canonical regeneration script:
   - default DACPAC workflow: `pwsh -File ./server/scripts/regenerate-ef-models.ps1`
   - live database source only when explicitly requested and available: `pwsh -File ./server/scripts/regenerate-ef-models.ps1 -Source db -ConnectionString "<connection-string>"`
3. Summarize changed files under `server/UnifiedPlatform.Models` and any config changes.
4. Recommend validation:
   - `dotnet build server/UnifiedPlatform.sln`
   - `dotnet test server/UnifiedPlatform.sln`

Notes:
- `ef-model-regeneration` is the canonical workflow after SQL project changes.
- Do not edit generated model files manually.

References:
- [Server AGENTS](../../server/AGENTS.md)
- [Copilot Instructions](../copilot-instructions.md)
