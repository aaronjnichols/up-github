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
│   ├── CLAUDE.md          # Claude compatibility entry point
│   └── AGENTS.md          # Canonical client assistant guidance
├── server/                # .NET 10.0 backend
│   ├── UnifiedPlatform.WebApi/
│   │   └── Modules/       # Feature modules
│   ├── UnifiedPlatform.Service/
│   ├── UnifiedPlatform.DocumentProcessor.Service/
│   ├── UnifiedPlatform.Data/  # SQL Server database project
│   └── CLAUDE.md          # Claude compatibility entry point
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

## VS Code Workspace

The repository includes a pre-configured VS Code workspace file (`Atwell.UnifiedPlatform.code-workspace`) that provides enhanced development experience with automatic terminal setup, debugging configurations, build tasks, and extension recommendations.

### Opening the Workspace

Open the workspace file in VS Code:

```bash
code Atwell.UnifiedPlatform.code-workspace
```

Or from VS Code: File → Open Workspace from File → Select `Atwell.UnifiedPlatform.code-workspace`

**First-time setup:**
- VS Code will prompt to install recommended extensions - click "Install All"

### Terminal Profiles

The workspace includes two pre-configured terminal profiles for easy navigation:
- **Frontend** - Opens in `client/` directory
- **Backend** - Opens in `server/` directory

To use them, click the dropdown arrow next to the + icon in the terminal panel and select "Frontend" or "Backend".

### Debug Configurations

Access via the Run and Debug panel (Ctrl+Shift+D) or press F5:

**Individual configurations:**
- **Debug Angular (Chrome)** - Launch Angular app in Chrome with source maps
- **Debug Angular (Edge)** - Launch Angular app in Edge with source maps
- **Debug .NET WebApi** - Launch and debug the .NET backend
- **Attach to .NET Process** - Attach debugger to a running .NET process

**Full stack debugging:**
- **Debug Full Stack** - Simultaneously debug both Angular and .NET (builds both projects first)

### Build and Development Tasks

Access via Terminal → Run Task or press Ctrl+Shift+B for default build.

**Angular tasks:**
- `Angular: Serve` - Start dev server with watch mode
- `Angular: Build` - Production build
- `Angular: Test (Watch)` - Run tests in watch mode
- `Angular: Test (Single Run)` - Run tests once (for CI)
- `Angular: Lint` - Run ESLint
- `Angular: Format` - Format code with Prettier
- `Angular: Format Check` - Check formatting without changes

**.NET tasks:**
- `.NET: Build Solution` - Build entire solution
- `.NET: Build WebApi` - Build WebApi project only
- `.NET: Run WebApi` - Run WebApi with watch mode
- `.NET: Test` - Run all tests
- `.NET: Format` - Format code with dotnet format
- `.NET: Format Check (Style)` - Check style formatting
- `.NET: Format Check (Analyzers)` - Check analyzer rules

**Full stack tasks:**
- `Build Full Stack` - Build both client and server in parallel (default build task)
- `Test Full Stack` - Run all tests for client and server in parallel (default test task)
- `Format Check Full Stack` - Run all format checks in parallel
- `Run Full Stack (Dev)` - Run both Angular dev server and .NET WebApi simultaneously

### Keyboard Shortcuts

- **F5** - Start debugging (uses selected debug configuration)
- **Ctrl+Shift+B** - Run default build task (Build Full Stack)
- **Ctrl+Shift+T** - Run default test task (Test Full Stack)
- **Ctrl+Shift+P** - Command palette (type "Run Task" to see all tasks)

### Workspace Settings

The workspace includes optimized settings:
- Format on save enabled for all file types
- ESLint auto-fix on save
- File nesting (component files grouped together)
- Search/explorer exclusions for build artifacts
- Language-specific formatters configured
- TypeScript IntelliSense configured

### Extension Recommendations

The workspace recommends essential extensions:
- Angular Language Service
- GitHub Copilot
- GitHub Copilot Chat
- C# Dev Kit
- ESLint & Prettier
- Tailwind CSS IntelliSense
- SQL Server (mssql)
- Azure Storage
- Error Lens
- GitLens

Install all recommended extensions from the Extensions panel when prompted.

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

See `client/AGENTS.md` for detailed conventions. `client/CLAUDE.md` and `client/GEMINI.md` are compatibility entry points that should stay aligned to `AGENTS.md` and the repo Codex config.

- Use standalone components only (no NgModules)
- Use signals for state management
- Follow zoneless change detection patterns
- Use `<app-icon>` component for all icons
- Never add code comments
- Component structure: services → inputs → outputs → local variables

### Server Development

See `server/AGENTS.md` for detailed conventions. `server/CLAUDE.md` is a compatibility entry point; Codex and the `AGENTS.md` files are the source of truth.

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
2. Build the DACPAC:
   ```bash
   cd server
   msbuild UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release
   ```
3. Regenerate EF Core models with the canonical script:
   ```bash
   cd server
   .\scripts\regenerate-ef-models.ps1
   ```
4. If drift is reported, rerun with:
   ```bash
   .\scripts\regenerate-ef-models.ps1 -AutoUpdateConfig
   ```
5. Review and commit generated changes

**Important:** Never manually edit generated model classes.

### Codex Slash Command Setup

Install the repo Codex prompts once per machine:

```bash
cd scripts
.\install-codex-prompts.ps1
```

This installs every prompt in `scripts/codex-prompts`, including `/regen-models` and `/finalize`.
It also configures Git `safe.directory` entries for the current repo and, in the shared `.worktrees` layout, the sibling worktrees directory so Codex does not need to prompt before running safe-directory setup commands during reviews and git operations.
It also installs `/review-branch`, which uses the repo review workflow for findings-first branch review against `origin/main`.

Codex uses the repo-scoped `.codex/config.toml` for this workspace, so developers do not need to manually edit `~/.codex/config.toml`. Codex is the primary harness for this repository, and the `.codex` config plus the repo `AGENTS.md` files are the source of truth that the other harness compatibility files should mirror. That config enables the `ag-grid`, `angular-cli`, `chrome-devtools`, and `playwright` MCP servers, sets reasoning effort to `medium` by default and `high` in Plan mode, points Codex at `.codex/instructions.md` for repo-specific workflow guidance, and sets `approval_policy = "never"` with `sandbox_mode = "danger-full-access"` so Codex does not stop on sandbox-elevation approval prompts in this trusted repo.

Codex only loads project-scoped config for trusted projects, so trust the repository in Codex and reopen the workspace or restart Codex if the MCP servers or updated instructions do not appear immediately.
The repo Codex instructions also encourage one-at-a-time clarifying questions during planning conversations. That is a workflow convention from `.codex/instructions.md`, not a dedicated Plan mode prompt-suffix feature in Codex.

### GitHub Copilot Setup

GitHub Copilot is treated as a compatibility layer around the Codex-managed repo guidance.

- Repository-wide Copilot instructions live in `.github/copilot-instructions.md`.
- Path-specific client and server instructions live under `.github/instructions/`.
- Reusable Copilot prompt files live under `.github/prompts/`.
- GitHub-hosted Copilot coding agent setup lives in `.github/workflows/copilot-setup-steps.yml`.

Use the repo `AGENTS.md` files and the Codex config as the source of truth. The Copilot files should mirror those rules rather than defining a competing policy set.

Local-only workflows such as `db-update` and WorktreeManager-managed database rebuilds remain local/Codex-first. GitHub-hosted Copilot setup intentionally installs only cloud-safe dependencies and should not assume access to developer-local SQL Server instances.

### Codex Review Workflow

Use `.\scripts\review-codex-branch.ps1` from repo root to prepare a consistent review context against `origin/main`. The script resolves the merge-base, writes a review context file with changed files, diff stat, branch diff, and any staged or unstaged working tree diffs, then prints the exact `codex exec` command to run.

Review defaults to `origin/main`. If `origin/main` is not available locally, run `git fetch origin main` and rerun the script. You can either copy the printed `codex exec` command or use the installed `/review-branch` prompt as the entry point for the workflow.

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
2. Follow the coding conventions in the root, `client`, and `server` `AGENTS.md` files
3. Run tests and code quality checks before committing
4. Ensure all CI/CD checks pass
5. Submit a pull request to `main`

## Additional Resources

- Root assistant guidance: `AGENTS.md`
- Client assistant guidance: `client/AGENTS.md`
- Server assistant guidance: `server/AGENTS.md`
- Claude/Gemini compatibility entry points: `CLAUDE.md`, `client/CLAUDE.md`, `server/CLAUDE.md`, `client/GEMINI.md`
- # CI/CD configuration: `azure-pipelines.yml`
