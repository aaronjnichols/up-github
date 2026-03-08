## Build, Test, and Development Commands

### Build

```bash
# Build entire solution
dotnet build UnifiedPlatform.sln

# Build specific project
dotnet build UnifiedPlatform.WebApi/UnifiedPlatform.WebApi.csproj
```

### Run Tests

```bash
# Run all tests
dotnet test UnifiedPlatform.sln

# Run specific test project
dotnet test UnifiedPlatform.Test/UnifiedPlatform.Test.csproj

# Run single test
dotnet test --filter "FullyQualifiedName~NamespaceOrClassName.TestMethodName"
```

### Code Formatting and Analysis

```bash
# Format code (pre-commit hook runs these automatically)
dotnet format style UnifiedPlatform.sln --severity warn
dotnet format analyzers UnifiedPlatform.sln --severity warn

# Format specific files
dotnet format style UnifiedPlatform.sln --severity warn --include path/to/file.cs
```

### Run Services Locally

```bash
# Run WebApi
dotnet run --project UnifiedPlatform.WebApi/UnifiedPlatform.WebApi.csproj

# Run DocumentProcessor Service
dotnet run --project UnifiedPlatform.DocumentProcessor.Service/UnifiedPlatform.DocumentProcessor.Service.csproj

# Run ProjectFolderCreator Service
dotnet run --project UnifiedPlatform.Service/UnifiedPlatform.Service.csproj

# Run ProjectLocator Indexer
dotnet run --project UnifiedPlatform.ProjectLocator.Indexer/UnifiedPlatform.ProjectLocator.Indexer.csproj -- config show
dotnet run --project UnifiedPlatform.ProjectLocator.Indexer/UnifiedPlatform.ProjectLocator.Indexer.csproj -- index
```

## Architecture Overview

This is a **Modular Monolith** .NET 10.0 solution with multiple services communicating via Azure Storage Queues.

### Project Structure

**Main Services:**

-   **UnifiedPlatform.WebApi** - ASP.NET Core Web API (main HTTP entry point) using modular architecture
-   **UnifiedPlatform.Service** - Windows service for project folder creation worker
-   **UnifiedPlatform.DocumentProcessor.Service** - Windows service with DoclingWorker (Python/Docling) and EmbeddingWorker (OpenAI)
-   **UnifiedPlatform.ProjectLocator.Indexer** - Console app (Spectre.Console.Cli) for indexing projects into OpenSearch

**Shared Libraries:**

-   **UnifiedPlatform.Models** - EF Core DbContext and database models (auto-generated from database via EF Core Power Tools)
-   **UnifiedPlatform.Common** - Shared services (IConfigurationService, IFileService, Microsoft Graph integration)
-   **UnifiedPlatform.ProjectLocator.Common** - Shared ViewModels for ProjectLocator

**Data & Testing:**

-   **UnifiedPlatform.Data** - SQL Server Database Project (.sqlproj)
-   **UnifiedPlatform.Test** - MSTest unit tests

### Module Pattern (WebApi)

The WebApi uses an `IModule` interface pattern for feature isolation. Each module (DocumentProcessor, ProjectLocator, PTO, ProjectFolderCreator, Roles, etc.) lives in `UnifiedPlatform.WebApi/Modules/{ModuleName}/` and implements:

```csharp
public interface IModule
{
    string RootPath { get; }
    void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService);
    void Configure(WebApplication app);
    void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims);
}
```

**Module Structure:**

-   `Module.cs` - Implements IModule, registers services, configures endpoints, manages authorization policies
-   `Endpoints/` - Minimal API endpoint definitions
-   `Services/` - Business logic
-   `Security/` - Authorization policies
-   `ViewModels/` - DTOs

Modules are auto-discovered and registered in `Program.cs` via reflection.

### Database Organization

SQL database uses **schema-based separation** to match domain modules:

-   `dbo` - Core tables
-   `DocumentProcessing` - Document processing and embeddings
-   `ProjectLocator` - Project folder indexing
-   `PTO` - Paid time off
-   `ProjectFolderCreator` - Project folder creation

All entities include audit fields: `CreatedBy`, `CreatedUTC`, `ModifiedBy`, `ModifiedUTC`. Many use soft delete with `IsDeleted` flag.

### Queue-Based Document Processing Pipeline

```
Upload → Blob Storage → Queue (docproc) → DoclingWorker (Python/Docling)
→ Process/Chunk → Blob Storage → Queue (embedding) → EmbeddingWorker (OpenAI)
→ Generate Embeddings → SQL Database
```

Workers poll Azure Storage Queues every 60 seconds. Workers can be enabled/disabled independently via `appsettings.json`:

```json
{
    "Workers": {
        "DoclingWorker": { "Enabled": true },
        "EmbeddingWorker": { "Enabled": true }
    }
}
```

### Key Technologies

-   **.NET 10.0** with C# (nullable reference types enabled, implicit usings enabled)
-   **Entity Framework Core 10.0** for ORM (models auto-generated from database)
-   **Dapper** for optimized SQL queries
-   **Azure Storage** (Blobs, Queues, Tables)
-   **Azure OpenAI / OpenAI API** for embeddings and chat
-   **OpenSearch** for project folder search
-   **Microsoft Graph API** for user, email, calendar integration
-   **Windows Authentication** (Negotiate/Kerberos) with AD group-based authorization
-   **API Key authentication** for ProjectLocator indexer
-   **Python with Docling** for document parsing (managed via `uv` package manager)

### Dependency Management

Uses **Central Package Management** (`Directory.Packages.props`). Package versions are defined centrally; projects reference packages without version numbers.

## Important Conventions

### Code Quality

-   **TreatWarningsAsErrors** is enabled in Debug and Release for UnifiedPlatform.WebApi
-   Pre-commit hook automatically runs `dotnet format` on staged C# files
-   Search excludes `**/bin` and `**/obj` (configured in `.vscode/settings.json`)

### Configuration

-   Use `IConfigurationService` for strongly-typed configuration access instead of `IConfiguration` directly
-   Connection strings: `unifiedPlatformConnectionString` (SQL Server), `azureConnectionString` (Azure Storage)

### Entity Framework

-   **Models are auto-generated** from the database using EF Core Power Tools - do not manually edit model classes
-   Use migrations cautiously; models are regenerated from database schema
-   `UnifiedPlatformDataContext` is the main DbContext (registered as scoped)

### Service Registration

-   Modules register their own services in `Module.Initialize()`
-   Common services registered in `Program.cs`: `IConfigurationService`, `IFileService`, `IUserService`, `IEmailService`, `ICalendarService`
-   Use scoped lifetime for EF contexts, singleton for configuration

### Authentication & Authorization

-   WebApi uses Windows Authentication (Negotiate)
-   Modules define authorization policies via `RequirePolicy()` extension
-   Claims are managed per-module via `IModule.AddClaims()`

### Python Integration (DocumentProcessor)

-   Python environment managed by `uv` package manager
-   Docling script invoked via `PythonScriptRunner` service
-   Python dependencies in `requirements.txt`

## Adding a New Module to WebApi

1. Create folder: `UnifiedPlatform.WebApi/Modules/{ModuleName}/`
2. Implement `Module.cs : IModule` with `RootPath`, `Initialize()`, `Configure()`, `AddClaims()`
3. Add `Endpoints/`, `Services/`, `Security/`, `ViewModels/` as needed
4. Register services in `Initialize()` method
5. Map endpoints in `Configure()` using `app.MapGroup(RootPath)`
6. Module will be auto-discovered and registered on startup

## Database Schema Changes

Use the CLI-first regeneration workflow with `efcpt` and the canonical script.

### Automated Workflow (Recommended)

1. Make schema changes in `UnifiedPlatform.Data`.
2. Regenerate models:
   ```bash
   cd server
   .\scripts\regenerate-ef-models.ps1
   ```
   The script automatically rebuilds `UnifiedPlatform.Data.dacpac` when the DACPAC is missing or older than the SQL project inputs.
   It also auto-updates `efcpt-config.json` and `efpt.renaming.json` when table/schema drift is detected.
3. If you want drift to fail instead of being auto-corrected, run:
   ```bash
   .\scripts\regenerate-ef-models.ps1 -FailOnConfigDrift
   ```
4. Review generated changes in `UnifiedPlatform.Models`.
5. Build and test:
   ```bash
   dotnet build UnifiedPlatform.sln
   dotnet test UnifiedPlatform.sln
   ```

### Optional DB Source Workflow

Use this when you need to scaffold from a live SQL Server instead of a DACPAC.

```bash
cd server
.\scripts\regenerate-ef-models.ps1 -Source db -ConnectionString "<connection-string>"
```

### Tooling Contract

- `server/.config/dotnet-tools.json` pins `erikej.efcorepowertools.cli`.
- The regeneration script always runs:
  - `dotnet tool restore`
  - `dotnet tool run efcpt ...`
- Do not run ad-hoc global `efpt`/`efcpt` commands for normal workflow.

### Compatibility Notes

- Canonical config inputs: `UnifiedPlatform.Models/efcpt-config.json` and `UnifiedPlatform.Models/efpt.renaming.json`.
- Legacy files `UnifiedPlatform.Models/efpt.config.json` and `UnifiedPlatform.Models/efpt-cli.config.json` are compatibility references only.
- `scripts/regenerate-models.cs` is deprecated and replaced by `scripts/regenerate-ef-models.ps1`.

### Troubleshooting

- **DACPAC missing or stale**: rerun `.\scripts\regenerate-ef-models.ps1`; it rebuilds the SQL project before scaffolding when needed.
- **Config drift reported**: use `-FailOnConfigDrift` only when you want the script to stop instead of updating the config files.
- **Tool restore fails**: run `dotnet tool restore` from `server` and retry.
- **DB source fails**: verify `-ConnectionString` and SQL access.
