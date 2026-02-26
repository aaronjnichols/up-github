Regenerate EF models for Atwell Unified Platform using the canonical CLI workflow.

Steps:
1. Ensure you are at repo root.
2. Run the canonical command:
- Default (DACPAC): `./server/scripts/regenerate-ef-models.ps1`
- DB source (if requested): `./server/scripts/regenerate-ef-models.ps1 -Source db -ConnectionString "<connection-string>"`
3. If drift is reported and user allows auto-fix, rerun with `-AutoUpdateConfig`.
4. Summarize changed files under `server/UnifiedPlatform.Models` and any config changes.
5. Recommend build/test:
`dotnet build server/UnifiedPlatform.sln`
`dotnet test server/UnifiedPlatform.sln`
