# Atwell Unified Platform

A modern enterprise web application built with Angular and .NET, featuring a modular monolith architecture with queue-based async processing, document processing with AI embeddings, and comprehensive search capabilities.

## Overview

The Atwell Unified Platform is a monorepo containing both client and server applications designed for enterprise project management, document processing, and collaboration. The platform uses Windows Authentication with Active Directory group-based authorization and integrates with Microsoft Graph API for user, email, and calendar functionality.

## Architecture

### Technology Stack

**Client (Angular 21 SPA)**

- Angular 21 with standalone components and zoneless change detection
- TypeScript with strict mode
- Tailwind CSS 4.x + DaisyUI 5.x for styling
- Signals-based state management
- AG Grid, FullCalendar, and ECharts for data visualization

**Server (.NET 10.0)**

- Modular monolith architecture with auto-discovered modules
- Entity Framework Core 10.0 + Dapper for data access
- SQL Server with schema-based domain separation
- Azure Storage (Blobs, Queues, Tables) for cloud storage
- Azure OpenAI / OpenAI API for document embeddings
- OpenSearch for full-text search
- Microsoft Graph API integration

### Services

1. **UnifiedPlatform.WebApi** - Main HTTP API (modular monolith)
2. **UnifiedPlatform.Service** - Windows service for project folder creation
3. **UnifiedPlatform.DocumentProcessor.Service** - Document processing with Python/Docling integration
4. **UnifiedPlatform.ProjectLocator.Indexer** - OpenSearch indexing console app

Services communicate asynchronously via Azure Storage Queues.

## Directory Structure

```
Atwell.UnifiedPlatform/
├── client/                 # Angular 21 SPA
│   ├── src/
│   │   ├── app/
│   │   │   ├── modules/   # Feature modules
│   │   │   ├── services/  # Shared services
│   │   │   └── views/     # Page components
│   │   └── environments/  # Environment configs
│   ├── CLAUDE.md          # Client development guide
│   └── AGENTS.md          # Angular best practices
├── server/                # .NET 10.0 backend
│   ├── UnifiedPlatform.WebApi/
│   │   └── Modules/       # Feature modules
│   ├── UnifiedPlatform.Service/
│   ├── UnifiedPlatform.DocumentProcessor.Service/
│   ├── UnifiedPlatform.Data/  # SQL Server database project
│   └── CLAUDE.md          # Server development guide
├── scripts/               # Deployment scripts
├── azure-pipelines.yml    # Main CI/CD pipeline
└── azure-pipelines-service.yml
```

## Getting Started

### Prerequisites

**Client Development:**

- Node.js (LTS version)
- npm

**Server Development:**

- .NET 10.0 SDK
- SQL Server
- Visual Studio 2022 or Rider (recommended)

**Optional:**

- Azure Storage Emulator (for queue-based features)
- Python 3.x (for document processing service)

### Installation

1. Clone the repository:

```bash
git clone <repository-url>
cd Atwell.UnifiedPlatform
```

2. Install client dependencies:

```bash
cd client
npm ci
```

3. Restore server dependencies:

```bash
cd server
dotnet restore UnifiedPlatform.sln
```

4. Configure application settings:
   - Client: Update `client/src/environments/environment.development.ts`
   - Server: Update `server/UnifiedPlatform.WebApi/appsettings.Development.json`

### Running the Application

**Start the client (development server):**

```bash
cd client
ng serve
```

Navigate to `http://localhost:4200/`

**Start the server:**

```bash
cd server
dotnet run --project UnifiedPlatform.WebApi
```

## Build and Test

### Building

**Client:**

```bash
cd client
npm ci
npm run build                     # Production build
ng build --configuration development  # Development build
```

**Server:**

```bash
cd server
dotnet build UnifiedPlatform.sln
```

**Database:**

```bash
cd server
msbuild UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release
```

### Testing

**Client:**

```bash
cd client
npm test                          # Watch mode
npm run test-no-watch            # Single run (CI)
```

**Server:**

```bash
cd server
dotnet test UnifiedPlatform.sln
```

### Code Quality

**Client:**

```bash
cd client
npm run format:check             # Check formatting
npm run format                   # Apply formatting
ng lint                          # Run ESLint
```

**Server:**

```bash
cd server
dotnet format style UnifiedPlatform.sln --severity warn --verify-no-changes
dotnet format analyzers UnifiedPlatform.sln --severity warn --verify-no-changes
```

## Development Workflow

### Client Development

See `client/CLAUDE.md` for detailed conventions:

- Use standalone components only (no NgModules)
- Use signals for state management
- Follow zoneless change detection patterns
- Use `<app-icon>` component for all icons
- Never add code comments
- Component structure: services → inputs → outputs → local variables

### Server Development

See `server/CLAUDE.md` for detailed conventions:

- Database models are auto-generated - never edit manually
- Use Central Package Management (`Directory.Packages.props`)
- Module-based architecture with `IModule` interface
- Schema-based database organization
- TreatWarningsAsErrors enabled

### Adding a New Feature

1. Create client module in `client/src/app/modules/<feature-name>/`
2. Create server module in `server/UnifiedPlatform.WebApi/Modules/<ModuleName>/`
3. Add database schema in `server/UnifiedPlatform.Data/`
4. Define routes in both client (`*.routes.ts`) and server (`Module.cs`)

### Database Changes

1. Make changes in `UnifiedPlatform.Data` SQL project
2. Deploy to database
3. Regenerate EF Core models using EF Core Power Tools
4. Review and commit generated changes

**Important:** Never manually edit generated model classes.

## CI/CD

The project uses Azure Pipelines for continuous integration and deployment:

### Main Pipeline (`azure-pipelines.yml`)

Builds three artifacts on `main` branch:

1. **API** - UnifiedPlatform.WebApi with Key Vault secrets
2. **Database** - DACPAC for SQL Server deployment
3. **Client** - Angular production build

Pipeline validates:

- Code formatting (dotnet format, Prettier)
- All tests pass
- Successful builds

### Service Pipeline (`azure-pipelines-service.yml`)

Builds the UnifiedPlatform.Service Windows service when changes are detected.

## Authentication & Authorization

- **Authentication:** Windows Authentication (Negotiate/Kerberos)
- **Authorization:** Active Directory group-based claims
- Each module defines its own authorization policies
- Claims are managed per-module via `IModule.AddClaims()`

## Document Processing Pipeline

1. Documents uploaded → Azure Blob Storage
2. Queue message → DoclingWorker (Python/Docling) processes document
3. Processed chunks → Queue message → EmbeddingWorker (OpenAI) generates embeddings
4. Embeddings stored in SQL Server database
5. Documents indexed in OpenSearch for full-text search

## Important Conventions

- **Timestamps:** Always use UnixTimeMilliseconds (never UnixTimeSeconds)
- **Configuration:** Secrets managed via Azure Key Vault
- **Code Formatting:** Enforced via pre-commit hooks
- **Testing:** All tests must pass before merge

## Contributing

1. Create a feature branch from `main`
2. Follow the coding conventions in `client/CLAUDE.md` and `server/CLAUDE.md`
3. Run tests and code quality checks before committing
4. Ensure all CI/CD checks pass
5. Submit a pull request to `main`

## Additional Resources

- Client development guide: `client/CLAUDE.md`
- Client best practices: `client/AGENTS.md`
- Server development guide: `server/CLAUDE.md`
- # CI/CD configuration: `azure-pipelines.yml`
