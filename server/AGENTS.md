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

Since models are auto-generated from the database, use one of the following workflows:

### Automated Workflow (Recommended)

1. Make schema changes in `UnifiedPlatform.Data` SQL project
2. Deploy changes to database (right-click project → Publish in Visual Studio)
3. Run model regeneration script:
   ```bash
   cd E:\source\Atwell.UnifiedPlatform\server
   dotnet run scripts/regenerate-models.cs
   ```
4. Review generated changes
5. Build and test:
   ```bash
   dotnet build UnifiedPlatform.sln
   dotnet test UnifiedPlatform.sln
   ```
6. Commit changes:
   ```bash
   git add .
   git commit -m "Add new schema/table and regenerate EF models"
   ```

**Note**: The script automatically detects new database schemas and configures them with `UseSchemaName: true` in the EF Core Power Tools configuration files.

### Manual Workflow (Visual Studio)

If you prefer using Visual Studio UI or the automated script is unavailable:

1. Make schema changes in `UnifiedPlatform.Data` SQL project
2. Deploy changes to database (right-click project → Publish)
3. Right-click `UnifiedPlatform.Models` → EF Core Power Tools → Reverse Engineer
4. **Important**: If you added a new schema:
   - Open `UnifiedPlatform.Models/efpt-cli.config.json`
   - Add to the `Renamings` section:
     ```json
     {
       "SchemaName": "YourNewSchema",
       "UseSchemaName": true
     }
     ```
   - Regenerate again to apply schema naming
5. Review and commit changes

### Prerequisites for Automated Workflow

Ensure EF Core Power Tools CLI is installed:

```bash
# Install EF Core Power Tools CLI
dotnet tool install -g ErikEJ.EFCorePowerTools.Cli

# Verify installation
efpt --version
```

**Note**: The script uses `dotnet run`, which is built into .NET (no additional tools needed).

### Troubleshooting

**Connection string not found**:
- Ensure `UnifiedPlatform.WebApi/appsettings.Development.json` exists with `unifiedPlatformConnectionString`
- Or provide connection string as argument: `dotnet run scripts/regenerate-models.cs -- "your-connection-string"`
- Or set environment variable: `UNIFIED_PLATFORM_CONNECTION_STRING`

**Models not using schema prefix**:
- Check that `efpt-cli.config.json` has the schema with `UseSchemaName: true` in the `Renamings` section
- Run the script again to regenerate

For more details, see `docs/EFPT-Automation-Plan.md`
