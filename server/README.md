# Atwell Unified Platform - Server

The server portion of the Atwell Unified Platform is a .NET 10.0 modular monolith with multiple services that communicate via Azure Storage Queues. This README provides everything you need to develop, build, test, and deploy the server components.

## Table of Contents

-   [Quick Start](#quick-start)
-   [Architecture Overview](#architecture-overview)
-   [Project Structure](#project-structure)
-   [Development Setup](#development-setup)
-   [Common Development Tasks](#common-development-tasks)
-   [Module Development](#module-development)
-   [Database Development](#database-development)
-   [Testing](#testing)
-   [Configuration](#configuration)
-   [Authentication & Authorization](#authentication--authorization)
-   [Document Processing Pipeline](#document-processing-pipeline)
-   [Troubleshooting](#troubleshooting)

## Quick Start

### Prerequisites

-   .NET 10.0 SDK
-   SQL Server (LocalDB or full instance)
-   Visual Studio 2022 or VS Code
-   Azure Storage Emulator or Azurite (for local development)
-   Python 3.11+ with `uv` package manager (for document processing)

### Build and Run

```bash
# Build the entire solution
dotnet build UnifiedPlatform.sln

# Run the main Web API
dotnet run --project UnifiedPlatform.WebApi/UnifiedPlatform.WebApi.csproj

# Run tests
dotnet test UnifiedPlatform.sln
```

## Architecture Overview

The server is organized as a **modular monolith** with multiple services that work together:

### Services

1. **UnifiedPlatform.WebApi** - Main HTTP API using modular architecture

    - ASP.NET Core Web API with minimal APIs
    - Module-based feature organization
    - Windows Authentication (Negotiate/Kerberos)
    - AD group-based authorization

2. **UnifiedPlatform.Service** - Windows service for project folder creation

    - Polls Azure Storage Queue for folder creation requests
    - Creates project folders based on templates
    - Configurable worker that can be enabled/disabled

3. **UnifiedPlatform.DocumentProcessor.Service** - Document processing service

    - **DoclingWorker**: Processes documents using Python/Docling
    - **EmbeddingWorker**: Generates embeddings using Azure OpenAI
    - Queue-based processing with blob storage

4. **UnifiedPlatform.ProjectLocator.Indexer** - OpenSearch indexing console app
    - Console application using Spectre.Console.Cli
    - Indexes project folders into OpenSearch
    - Supports incremental and full reindexing

### Key Technologies

-   **.NET 10.0** with C# (nullable reference types, implicit usings)
-   **Entity Framework Core 10.0** for ORM
-   **Dapper** for optimized SQL queries
-   **Azure Storage** (Blobs, Queues, Tables)
-   **Azure OpenAI / OpenAI API** for embeddings and chat
-   **OpenSearch** for full-text search
-   **Microsoft Graph API** for user, email, and calendar integration
-   **Python with Docling** for document parsing
-   **Windows Authentication** with AD group authorization
-   **API Key authentication** for indexer service

### Communication Pattern

Services communicate asynchronously via Azure Storage Queues:

```
WebApi → Queue → Worker Service → Process → Queue → Another Worker → Database
```

## Project Structure

```
server/
├── UnifiedPlatform.sln                          # Main solution file
├── Directory.Packages.props                      # Central package management
├── CLAUDE.md                                     # Claude compatibility entry point
│
├── UnifiedPlatform.WebApi/                       # Main Web API
│   ├── Modules/                                  # Feature modules
│   │   ├── DocumentProcessor/
│   │   ├── ProjectLocator/
│   │   ├── PTO/
│   │   ├── ProjectFolderCreator/
│   │   └── Roles/
│   ├── Program.cs                                # Application entry point
│   ├── appsettings.json                          # Configuration
│   └── appsettings.Development.json              # Development overrides
│
├── UnifiedPlatform.Models/                       # EF Core models (auto-generated)
│   ├── UnifiedPlatformDataContext.cs             # Main DbContext
│   └── *.cs                                      # Entity models
│
├── UnifiedPlatform.Common/                       # Shared services
│   ├── Services/
│   │   ├── ConfigurationService.cs               # Strongly-typed configuration
│   │   ├── FileService.cs                        # Azure Blob operations
│   │   ├── UserService.cs                        # Microsoft Graph user operations
│   │   ├── EmailService.cs                       # Microsoft Graph email operations
│   │   └── CalendarService.cs                    # Microsoft Graph calendar operations
│   └── Helpers/
│
├── UnifiedPlatform.Data/                         # SQL Server Database Project
│   ├── dbo/                                      # Core schema
│   ├── DocumentProcessing/                       # Document processing schema
│   ├── ProjectLocator/                           # Project locator schema
│   ├── PTO/                                      # PTO schema
│   └── ProjectFolderCreator/                     # Project folder creator schema
│
├── UnifiedPlatform.Service/                      # Project folder creation service
├── UnifiedPlatform.DocumentProcessor.Service/    # Document processing service
├── UnifiedPlatform.ProjectLocator.Indexer/       # OpenSearch indexer
├── UnifiedPlatform.ProjectLocator.Common/        # Shared ProjectLocator ViewModels
└── UnifiedPlatform.Test/                         # MSTest unit tests
```

## Development Setup

### 1. Database Setup

The database is managed through the `UnifiedPlatform.Data` SQL Server Database Project:

```bash
# Build the database project
msbuild UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release

# Deploy to local database
# Use Visual Studio SQL Server Object Explorer to publish the .dacpac
```

### 2. Configuration

Copy `appsettings.Development.json` and update connection strings:

```json
{
    "ConnectionStrings": {
        "unifiedPlatformConnectionString": "Server=localhost;Database=UnifiedPlatform;Trusted_Connection=True;",
        "azureConnectionString": "UseDevelopmentStorage=true"
    }
}
```

### 3. Azure Storage Emulator

Install and run Azurite for local development:

```bash
npm install -g azurite
azurite --location c:\azurite
```

### 4. Python Environment (for Document Processing)

```bash
# Install uv package manager
pip install uv

# Install dependencies
cd UnifiedPlatform.DocumentProcessor.Service
uv pip install -r requirements.txt
```

## Common Development Tasks

### Building

```bash
# Build entire solution
dotnet build UnifiedPlatform.sln

# Build specific project
dotnet build UnifiedPlatform.WebApi/UnifiedPlatform.WebApi.csproj

# Build in Release mode
dotnet build UnifiedPlatform.sln -c Release
```

### Running Services

```bash
# Run WebApi
dotnet run --project UnifiedPlatform.WebApi/UnifiedPlatform.WebApi.csproj

# Run DocumentProcessor Service
dotnet run --project UnifiedPlatform.DocumentProcessor.Service/UnifiedPlatform.DocumentProcessor.Service.csproj

# Run ProjectFolderCreator Service
dotnet run --project UnifiedPlatform.Service/UnifiedPlatform.Service.csproj

# Run ProjectLocator Indexer
dotnet run --project UnifiedPlatform.ProjectLocator.Indexer/UnifiedPlatform.ProjectLocator.Indexer.csproj -- index
```

### Code Formatting

The solution uses `dotnet format` with strict rules. A pre-commit hook automatically formats staged files:

```bash
# Check formatting (CI uses this)
dotnet format style UnifiedPlatform.sln --severity warn --verify-no-changes
dotnet format analyzers UnifiedPlatform.sln --severity warn --verify-no-changes

# Apply formatting
dotnet format style UnifiedPlatform.sln --severity warn
dotnet format analyzers UnifiedPlatform.sln --severity warn

# Format specific files
dotnet format style UnifiedPlatform.sln --severity warn --include path/to/file.cs
```

### Adding NuGet Packages

The solution uses Central Package Management. Add packages to `Directory.Packages.props`:

```xml
<ItemGroup>
  <PackageVersion Include="PackageName" Version="1.0.0" />
</ItemGroup>
```

Then reference in project files without version:

```xml
<ItemGroup>
  <PackageReference Include="PackageName" />
</ItemGroup>
```

## Module Development

The WebApi uses a module pattern for feature isolation. Each module is self-contained and auto-discovered.

### Module Structure

```
UnifiedPlatform.WebApi/Modules/{ModuleName}/
├── Module.cs                    # IModule implementation
├── Endpoints/                   # Minimal API endpoints
│   └── {Feature}Endpoints.cs
├── Services/                    # Business logic
│   └── {Feature}Service.cs
├── Security/                    # Authorization policies
│   └── {Module}Authorization.cs
└── ViewModels/                  # DTOs
    └── {Feature}ViewModel.cs
```

### Creating a New Module

1. Create the module directory:

```bash
mkdir UnifiedPlatform.WebApi/Modules/MyFeature
```

2. Implement `IModule` in `Module.cs`:

```csharp
public class Module : IModule
{
    public string RootPath => "/api/my-feature";

    public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
    {
        builder.Services.AddScoped<IMyFeatureService, MyFeatureService>();
    }

    public void Configure(WebApplication app)
    {
        var group = app.MapGroup(RootPath);
        MyFeatureEndpoints.Map(group);
    }

    public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
    {
        // Add module-specific claims if needed
    }
}
```

3. Create endpoints in `Endpoints/MyFeatureEndpoints.cs`:

```csharp
public static class MyFeatureEndpoints
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/", GetAll)
            .RequireAuthorization();

        group.MapPost("/", Create)
            .RequireAuthorization("MyFeatureAdmin");
    }

    private static async Task<IResult> GetAll(IMyFeatureService service)
    {
        var results = await service.GetAllAsync();
        return Results.Ok(results);
    }

    private static async Task<IResult> Create(MyFeatureViewModel model, IMyFeatureService service)
    {
        await service.CreateAsync(model);
        return Results.Created();
    }
}
```

4. Implement business logic in `Services/MyFeatureService.cs`

5. The module will be automatically discovered and registered on startup

### Authorization in Modules

Define authorization policies in your module:

```csharp
public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
{
    builder.Services.AddAuthorizationBuilder()
        .AddPolicy("MyFeatureAdmin", policy =>
            policy.RequireClaim("MyFeature.Admin"));
}
```

Add claims based on AD groups:

```csharp
public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
{
    var user = httpContextAccessor.HttpContext?.User;

    if (user?.IsInRole("MyFeature-Admins") == true)
    {
        claims.Add("MyFeature.Admin");
    }
}
```

## Database Development

### Important: Models are Auto-Generated

Entity Framework models in `UnifiedPlatform.Models` are auto-generated from the database using EF Core Power Tools. **Never edit these files manually.**

### Making Database Changes

1. Make schema changes in `UnifiedPlatform.Data` SQL project
2. Regenerate models with the canonical CLI script:
   ```bash
   .\scripts\regenerate-ef-models.ps1
   ```
   The script automatically rebuilds `UnifiedPlatform.Data.dacpac` when the DACPAC is missing or older than the SQL project inputs.
   It also auto-updates `efcpt-config.json` and `efpt.renaming.json` when table/schema drift is detected.
3. If you want drift to fail instead of being auto-corrected, run:
   ```bash
   .\scripts\regenerate-ef-models.ps1 -FailOnConfigDrift
   ```
4. Review generated changes in `UnifiedPlatform.Models`
5. Build and test:
   ```bash
   dotnet build UnifiedPlatform.sln
   dotnet test UnifiedPlatform.sln
   ```
6. Commit both schema and model changes

For live database scaffolding instead of DACPAC:

```bash
.\scripts\regenerate-ef-models.ps1 -Source db -ConnectionString "<connection-string>"
```

### EFPT CLI Tooling Contract

- Tool version is pinned in `server/.config/dotnet-tools.json`.
- Regeneration always uses local tool restore + run via `dotnet tool run efcpt`.
- Canonical config files are `UnifiedPlatform.Models/efcpt-config.json` and `UnifiedPlatform.Models/efpt.renaming.json`.
- Legacy `efpt.config.json` and `efpt-cli.config.json` are compatibility references only.

### Schema Organization

The database uses schema-based domain separation:

-   `dbo` - Core tables (Users, Settings)
-   `DocumentProcessing` - Document chunks, embeddings
-   `ProjectLocator` - Project folders, metadata
-   `PTO` - Paid time off requests
-   `ProjectFolderCreator` - Folder creation queue

### Audit Fields

All entities include standard audit fields:

-   `CreatedBy` - Username who created the record
-   `CreatedUTC` - UTC timestamp in UnixTimeMilliseconds
-   `ModifiedBy` - Username who last modified
-   `ModifiedUTC` - UTC timestamp in UnixTimeMilliseconds
-   `IsDeleted` - Soft delete flag (many tables)

### Querying the Database

Use EF Core for standard CRUD:

```csharp
public class MyService
{
    private readonly UnifiedPlatformDataContext _context;

    public async Task<List<MyEntity>> GetAllAsync()
    {
        return await _context.MyEntities
            .Where(e => !e.IsDeleted)
            .ToListAsync();
    }
}
```

Use Dapper for optimized queries:

```csharp
public async Task<List<MyDto>> GetOptimizedAsync(IDbConnection connection)
{
    var sql = "SELECT Id, Name FROM dbo.MyTable WHERE IsDeleted = 0";
    return (await connection.QueryAsync<MyDto>(sql)).ToList();
}
```

## Testing

### Running Tests

```bash
# Run all tests
dotnet test UnifiedPlatform.sln

# Run specific test project
dotnet test UnifiedPlatform.Test/UnifiedPlatform.Test.csproj

# Run single test
dotnet test --filter "FullyQualifiedName~ClassName.TestMethodName"

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"
```

### Test Structure

Tests use MSTest with Moq for mocking:

```csharp
[TestClass]
public class MyServiceTests
{
    [TestMethod]
    public async Task GetAll_ReturnsAllItems()
    {
        // Arrange
        var mockContext = new Mock<UnifiedPlatformDataContext>();
        var service = new MyService(mockContext.Object);

        // Act
        var results = await service.GetAllAsync();

        // Assert
        Assert.IsNotNull(results);
        Assert.AreEqual(3, results.Count);
    }
}
```

## Configuration

### IConfigurationService

Use `IConfigurationService` for strongly-typed configuration access instead of `IConfiguration`:

```csharp
public class MyService
{
    private readonly string _connectionString;

    public MyService(IConfigurationService configurationService)
    {
        _connectionString = configurationService.GetConnectionString("unifiedPlatformConnectionString");
    }
}
```

### Configuration Files

-   `appsettings.json` - Base configuration (checked into source control)
-   `appsettings.Development.json` - Development overrides (checked into source control)
-   `appsettings.Production.json` - Production settings (generated during CI/CD with secrets from Azure Key Vault)

### Connection Strings

Two main connection strings:

-   `unifiedPlatformConnectionString` - SQL Server database
-   `azureConnectionString` - Azure Storage (Blobs, Queues, Tables)

### Worker Configuration

Enable/disable background workers:

```json
{
    "Workers": {
        "DoclingWorker": {
            "Enabled": true
        },
        "EmbeddingWorker": {
            "Enabled": true
        }
    }
}
```

## Authentication & Authorization

### Windows Authentication

The WebApi uses Windows Authentication (Negotiate/Kerberos) with AD group-based authorization:

```csharp
builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme)
    .AddNegotiate();
```

### Claims-Based Authorization

Claims are added per-module based on AD group membership:

```csharp
public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
{
    var user = httpContextAccessor.HttpContext?.User;

    if (user?.IsInRole("DocumentProcessor-Admins") == true)
    {
        claims.Add("DocumentProcessor.Admin");
    }
}
```

### Endpoint Authorization

Require authorization on endpoints:

```csharp
group.MapGet("/", GetAll)
    .RequireAuthorization();

group.MapPost("/", Create)
    .RequireAuthorization("MyFeature.Admin");
```

## Document Processing Pipeline

The document processing pipeline uses a multi-stage queue-based architecture:

### Pipeline Flow

1. **Upload**: Document uploaded to Azure Blob Storage via WebApi
2. **Queue**: Message added to `docproc` queue
3. **DoclingWorker**: Processes document using Python/Docling
    - Extracts text and structure
    - Chunks document into smaller pieces
    - Stores chunks in blob storage
    - Adds message to `embedding` queue
4. **EmbeddingWorker**: Generates embeddings using Azure OpenAI
    - Reads chunks from blob storage
    - Calls OpenAI API to generate embeddings
    - Stores embeddings in SQL database

### Worker Configuration

Workers poll queues every 60 seconds. Configure in `appsettings.json`:

```json
{
    "Workers": {
        "DoclingWorker": {
            "Enabled": true,
            "PollIntervalSeconds": 60
        },
        "EmbeddingWorker": {
            "Enabled": true,
            "PollIntervalSeconds": 60
        }
    },
    "Docling": {
        "ScriptPath": "path/to/docling_script.py",
        "PythonPath": "path/to/python.exe"
    },
    "OpenAI": {
        "ApiKey": "your-api-key",
        "EmbeddingModel": "text-embedding-3-small"
    }
}
```

### Python Integration

DoclingWorker invokes Python scripts via `PythonScriptRunner`:

```csharp
var result = await _pythonScriptRunner.RunAsync(
    scriptPath,
    new[] { inputPath, outputPath }
);
```

Python dependencies managed by `uv`:

```bash
cd UnifiedPlatform.DocumentProcessor.Service
uv pip install -r requirements.txt
```

## Troubleshooting

### Common Issues

**Build Errors**

```bash
# Clean and rebuild
dotnet clean
dotnet build
```

**Database Connection Issues**

-   Verify connection string in `appsettings.Development.json`
-   Ensure SQL Server / LocalDB is running
-   Check Windows Authentication permissions

**Azure Storage Queue Issues**

-   Ensure Azurite is running for local development
-   Verify `azureConnectionString` in configuration
-   Check queue names match configuration

**Python/Docling Issues**

-   Verify Python 3.11+ is installed
-   Install `uv` package manager: `pip install uv`
-   Install dependencies: `uv pip install -r requirements.txt`
-   Check `Docling.PythonPath` in configuration

**Authentication Issues**

-   Ensure Windows Authentication is enabled in IIS/IIS Express
-   Verify AD group membership
-   Check claims are being added in module's `AddClaims()` method

### Code Quality

**TreatWarningsAsErrors**

The WebApi project treats warnings as errors. Fix all warnings before committing:

```bash
dotnet build UnifiedPlatform.WebApi/UnifiedPlatform.WebApi.csproj
```

**Pre-commit Hook**

A Git pre-commit hook automatically formats code. Install it:

```bash
cd .githooks
./install-hooks.sh  # or install-hooks.bat on Windows
```

### Logging

View logs in console output or configure file logging:

```csharp
builder.Logging.AddFile("logs/app-{Date}.txt");
```

## Additional Resources

-   [.NET 10.0 Documentation](https://docs.microsoft.com/en-us/dotnet/)
-   [Entity Framework Core Documentation](https://docs.microsoft.com/en-us/ef/core/)
-   [Azure Storage Documentation](https://docs.microsoft.com/en-us/azure/storage/)
-   [Microsoft Graph API Documentation](https://docs.microsoft.com/en-us/graph/)
-   [OpenSearch Documentation](https://opensearch.org/docs/)

For AI assistant guidance, use `AGENTS.md` in this directory as the authoritative guidance. `CLAUDE.md` is the compatibility entry point.
