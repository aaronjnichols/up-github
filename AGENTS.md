## Repository Overview

This is a **monorepo** containing both client (Angular) and server (.NET) applications for the Atwell Unified Platform. The repository uses a modular architecture where the server is a modular monolith with queue-based communication, and the client is a modern Angular SPA.

**Directory Structure:**

- `client/` - Angular 21 SPA application
- `server/` - .NET 10.0 backend services and API
- `scripts/` - Deployment and build scripts
- `azure-pipelines.yml` - Main CI/CD pipeline
- `azure-pipelines-service.yml` - Service-specific CI/CD pipeline

**Important:** Each subdirectory (`client/` and `server/`) has its own `AGENTS.md` with detailed instructions. Always reference those files when working in those specific areas.

## Development Environment

**Operating System:** Windows

**Shell:** PowerShell (default)

**Important:** All commands in this repository should use Windows-compatible syntax:

- Use PowerShell commands (e.g., `Set-Location`, `Get-ChildItem`) or cross-platform tools (e.g., `cd`, `ls` work in PowerShell)
- Use backslashes `\` or forward slashes `/` for paths (PowerShell accepts both)
- Do NOT use Linux-specific commands like `rm -rf`, `chmod`, `grep`, etc.
- For file operations, prefer PowerShell equivalents or cross-platform tools (npm, dotnet CLI, git)
- Node.js, npm, .NET CLI, and git commands work the same across platforms

**Common command equivalents:**

- `rm -rf folder` → `Remove-Item -Recurse -Force folder` or `rmdir /s /q folder`
- `touch file.txt` → `New-Item file.txt` or `echo $null > file.txt`
- `chmod +x script.sh` → Not needed on Windows
- `cat file.txt` → `Get-Content file.txt` or `type file.txt`
- `grep pattern file` → `Select-String pattern file`

## Build and Test Commands

### Full Stack Build

```bash
# Build client
cd client
npm ci
npm run build

# Build server
cd server
dotnet build UnifiedPlatform.sln

# Build database
cd server
msbuild UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release
```

### Running Tests

```bash
# Client tests (Vitest)
cd client
npm test                           # Watch mode
npm run test-no-watch             # Single run (used in CI)

# Server tests
cd server
dotnet test UnifiedPlatform.sln
```

### Code Quality Checks

```bash
# Client
cd client
npm run format:check              # Check formatting
npm run format                    # Apply formatting
ng lint                           # Run ESLint

# Server
cd server
dotnet format style UnifiedPlatform.sln --severity warn --verify-no-changes
dotnet format analyzers UnifiedPlatform.sln --severity warn --verify-no-changes
```

## Architecture Overview

### Client-Server Communication

- Client runs on port 4200 (development)
- Server API runs on configured port (see `server/UnifiedPlatform.WebApi/appsettings.json`)
- Authentication: Windows Authentication (Negotiate/Kerberos) with AD group-based authorization
- Client uses HTTP interceptor for credentials (`app/services/credentials-interceptor.ts`)

### Multi-Service Architecture

**Main Services:**

1. **UnifiedPlatform.WebApi** - Main HTTP API (modular monolith)
2. **UnifiedPlatform.Service** - Windows service for project folder creation
3. **UnifiedPlatform.DocumentProcessor.Service** - Document processing with Python/Docling integration
4. **UnifiedPlatform.ProjectLocator.Indexer** - OpenSearch indexing console app

**Communication:** Services communicate via Azure Storage Queues for async processing

### Key Technology Stack

**Client:**

- Angular 21 (standalone components, zoneless change detection)
- TypeScript with strict mode
- Tailwind CSS 4.x + DaisyUI 5.x
- Signals for state management
- AG Grid, FullCalendar, ECharts for data visualization

**Server:**

- .NET 10.0 with C#
- Entity Framework Core 10.0 + Dapper
- SQL Server with schema-based domain separation
- Azure Storage (Blobs, Queues, Tables)
- Azure OpenAI / OpenAI API for embeddings
- OpenSearch for search functionality
- Microsoft Graph API for user/email/calendar integration

## Development Workflow

### Client Development

See `client/AGENTS.md` for detailed Angular-specific conventions. Key points:

- Use standalone components (never NgModules)
- Signals for state management
- Zoneless change detection
- Follow strict component structure conventions (services → inputs → outputs → local variables)
- Never add code comments
- Use `<app-icon>` component for icons (Google Material Icons)

### Server Development

See `server/AGENTS.md` for detailed .NET-specific conventions. Key points:

- Uses Central Package Management (`Directory.Packages.props`)
- Database models are **auto-generated** from database - never edit manually
- Module-based architecture in WebApi using `IModule` interface
- Schema-based database organization matching domain modules
- TreatWarningsAsErrors enabled for WebApi project

### Working with Modules (WebApi)

Each WebApi module is self-contained with:

- `Module.cs` implementing `IModule`
- `Endpoints/` - Minimal API endpoint definitions
- `Services/` - Business logic
- `Security/` - Authorization policies
- `ViewModels/` - DTOs

Modules are auto-discovered via reflection on startup. See `server/AGENTS.md` for how to add new modules.

## CI/CD Pipeline

### Main Pipeline (`azure-pipelines.yml`)

Builds three artifacts on `main` branch:

1. **API** - UnifiedPlatform.WebApi with secrets replaced from Key Vault
2. **Database** - DACPAC for SQL Server deployment
3. **Client** - Angular production build

**Pipeline steps:**

- Verify code formatting (`dotnet format` for server, `npm run format:check` for client)
- Run tests
- Build artifacts
- Replace appsettings.json placeholders with Key Vault secrets using `scripts/Replace-AppSettingsSecrets.ps1`
- Publish artifacts

### Service Pipeline (`azure-pipelines-service.yml`)

Builds the UnifiedPlatform.Service Windows service when changes are detected in `server/UnifiedPlatform.Service/**`.

## Important Conventions

### Timestamps

- **Always use UnixTimeMilliseconds** for timestamps, never UnixTimeSeconds (applies to both client and server)

### Configuration Management

- Server: Use `IConfigurationService` for strongly-typed configuration access
- Client: Environment-specific settings in `src/environments/`
- Secrets managed via Azure Key Vault (replaced during CI/CD)

### Database Schema Changes

1. Make changes in `UnifiedPlatform.Data` SQL project
2. Deploy to database
3. Regenerate EF Core models using EF Core Power Tools
4. Review and commit generated changes

**Do not manually edit model classes** - they are auto-generated from the database.

### Testing Strategy

- Client: Jasmine + Karma, run tests after component changes
- Server: MSTest with Moq for mocking
- Both: CI pipeline enforces test passage

### Code Formatting

- Client: Prettier with plugins for import sorting and Tailwind class ordering
- Server: `dotnet format` with style and analyzer rules
- Both: Pre-commit hooks enforce formatting (client has pre-commit hook in `.githooks/`)

## Common Development Scenarios

### Adding a New Feature Module

1. Create module in `client/src/app/modules/<feature-name>/` following structure in `client/AGENTS.md`
2. Create corresponding server module in `server/UnifiedPlatform.WebApi/Modules/<ModuleName>/` following structure in `server/AGENTS.md`
3. Add database schema if needed in `server/UnifiedPlatform.Data/`
4. Create routes in both client (`*.routes.ts`) and server (`Module.cs`)

### Working with the Document Processing Pipeline

1. Documents uploaded → Azure Blob Storage
2. Queue message triggers DoclingWorker (Python/Docling)
3. Processed chunks stored → Queue message triggers EmbeddingWorker (OpenAI)
4. Embeddings stored in SQL database
5. Workers configured in `appsettings.json` under `Workers` section

### Working with Authentication

- Server uses Windows Authentication (Negotiate)
- Authorization via AD group claims
- Each module defines its own authorization policies
- Claims managed per-module via `IModule.AddClaims()`

## Reference Documentation

For detailed information:

- Client-specific guidance: `client/AGENTS.md`
- Server-specific guidance: `server/AGENTS.md`
- CI/CD configuration: `azure-pipelines.yml` and `azure-pipelines-service.yml`
