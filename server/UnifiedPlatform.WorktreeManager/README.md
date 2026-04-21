# UnifiedPlatform Worktree Manager

## Overview

`UnifiedPlatform.WorktreeManager` is the local control plane for running multiple isolated Unified Platform environments side by side from Git worktrees.

It manages:

- Git worktree creation and adoption
- Per-instance port allocation
- Per-instance SQL database provisioning
- Per-instance Azurite storage endpoints
- Launching and stopping local processes for:
  - Angular
  - Web API
  - Azurite
  - `UnifiedPlatform.DocumentProcessor.Service`
  - `UnifiedPlatform.Service`
  - `UnifiedPlatform.ProjectLocator.Indexer`
- A Terminal.Gui TUI for day-to-day use
- A CLI for scripting, automation, and diagnostics

Each managed instance gets its own:

- Worktree path
- Instance id
- SQL database name
- Port block
- Azurite data directory
- Process list and log files

The goal is to let one developer run several branches locally at the same time without port conflicts or shared runtime state collisions.

## High-Level Model

The Worktree Manager keeps a registry of "managed instances". A managed instance is a Git worktree plus a small amount of metadata:

- `Id`: short stable identifier such as `inst-4cd7a152`
- `LocalBranch`
- `RemoteBranch`
- `WorktreePath`
- `DatabaseName`
- `Ports`
- `AzuriteDataPath`
- `Processes`

The registry is persisted to:

- `%LOCALAPPDATA%\Atwell\UnifiedPlatform\WorktreeManager\instances.json`

At runtime, dashboard snapshots are built from two sources:

- The registry
- The current Git worktree list and git status for each managed worktree

Runtime status is computed, not guessed:

- `Running` if any tracked managed process is still alive
- `Stopped` if the worktree exists but no managed processes are alive
- `MissingWorktree` if the folder is gone

## Startup Context and State Layout

The manager discovers the active repository root from the current working directory. It also resolves the primary repo root when you run it from inside a linked worktree.

State is stored under:

- `%LOCALAPPDATA%\Atwell\UnifiedPlatform\WorktreeManager`

Important files and folders:

- `instances.json`: persisted registry of managed instances
- `session.lock`: single-session TUI lock file
- `logs\`: stdout/stderr logs for managed child processes
- `pids\`: wrapper scripts, pid files, and stdin redirection files
- `cache\ado\`: cached Azure DevOps responses
- `azurite\`: per-instance Azurite storage directories

Default managed worktrees are created under a sibling folder next to the primary repository:

- `<repo parent>\<repo name>.worktrees\<normalized-branch>`

Example:

- Repo: `C:\Users\amay\Code\Atwell.UnifiedPlatform`
- Default managed worktree root: `C:\Users\amay\Code\Atwell.UnifiedPlatform.worktrees`

## Port Allocation

Each instance gets an 8-port block starting at a candidate base port. The registry tracks the next candidate base and the allocator skips occupied blocks.

Port layout:

- `base + 0`: Angular client
- `base + 1`: Web API HTTP
- `base + 2`: Web API HTTPS
- `base + 3`: Azurite Blob
- `base + 4`: Azurite Queue
- `base + 5`: Azurite Table
- `base + 6`: spare
- `base + 7`: spare

If an instance is started and its reserved block is no longer available, the manager can reassign the whole block before launch.

## How Configuration Is Wired Per Instance

The manager does not rely on each app discovering the correct local resources on its own. It starts each process with instance-specific environment variables.

### SQL database

When an instance is created or adopted, it is assigned a unique database name:

- `UnifiedPlatform_<sanitized-instance-id>`

When a process needs SQL access, the manager builds a connection string from the base development connection string in `server/UnifiedPlatform.WebApi/appsettings.Development.json`, then replaces `Initial Catalog` with the instance database name.

That connection string is passed to child processes through:

- `ConnectionStrings__unifiedPlatformConnectionString`

Consumers:

- Web API
- `UnifiedPlatform.Service`
- Document processor services

### Azurite

The manager starts Azurite with instance-specific ports and a per-instance data directory.

It then builds a matching Azure Storage connection string with endpoints like:

- `BlobEndpoint=http://127.0.0.1:<blob-port>/devstoreaccount1`
- `QueueEndpoint=http://127.0.0.1:<queue-port>/devstoreaccount1`
- `TableEndpoint=http://127.0.0.1:<table-port>/devstoreaccount1`

That connection string is injected into child processes through:

- `ConnectionStrings__azureConnectionString` for Web API and `UnifiedPlatform.Service`
- `AzureStorage__ConnectionString` for document processor workers

### Angular runtime configuration

Before startup, the manager writes:

- `client/public/.up-local/client-runtime.json`

This file contains the instance-specific API URL so the Angular app talks to the correct local Web API.

### Web API URL

The Web API is launched with:

- `ASPNETCORE_URLS=https://localhost:<https-port>;http://localhost:<http-port>`

The Angular runtime config points at the HTTPS URL for the selected instance.

### CORS origin

The Web API also gets:

- `ClientOrigins__0=http://localhost:<client-port>`

That allows the instance-specific Angular client to call the matching instance-specific API.

### Service-specific wiring

Examples:

- Web API:
  - `ConnectionStrings__unifiedPlatformConnectionString`
  - `ConnectionStrings__azureConnectionString`
  - `ClientOrigins__0`
  - `ASPNETCORE_URLS`
- `UnifiedPlatform.Service`:
  - `ConnectionStrings__unifiedPlatformConnectionString`
  - `ConnectionStrings__azureConnectionString`
- Document processor service:
  - `AzureStorage__ConnectionString`
  - `AzureStorage__SqlConnectionString`
  - worker enablement flags
- Project Locator indexer:
  - `ApiUrl=http://localhost:<webapi-http-port>/projectlocator`

## Managed Process Launching

Managed services are launched through a wrapper-based process supervisor.

Key behaviors:

- Child process stdout and stderr are redirected to per-instance log files
- Child process stdin is explicitly detached from the TUI console
- Process ids are recorded to pid files during launch
- On cancellation during launch, partially started processes are killed
- On stop, processes are terminated with `taskkill /T /F` on Windows

The stdin detachment is important. Without it, long-lived child processes can interfere with the interactive terminal session used by the TUI.

## Database Provisioning

Starting an instance performs database publish before process startup.

Workflow:

1. Build or reuse `UnifiedPlatform.Data.dacpac`
2. Find `sqlpackage`
3. Publish the schema into the instance database

The tool searches for `sqlpackage` in:

- Visual Studio SQL tooling
- `PATH`
- installed dotnet tools

If `sqlpackage` cannot be found, startup fails with an installation hint.

The manager can also drop the per-instance database when removing an instance with `--drop-db`.

## CLI Usage

Run from the repository root:

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager
```

Default behavior:

- Interactive terminal: launches the TUI
- Non-interactive terminal or redirected output: emits `snapshot` JSON

General form:

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- <command> [options]
```

### Commands

#### `tui`

Launch the interactive dashboard.

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- tui
```

#### `create`

Create a new Git worktree and register it as a managed instance.

Options:

- `--remote-branch <REMOTE_BRANCH>`
- `--branch <BRANCH>`
- `--path <PATH>`

Example:

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- create --remote-branch features/pdq-exception
```

#### `adopt`

Register an existing Git worktree as a managed instance.

Options:

- positional `<PATH>`
- `--remote-branch <REMOTE_BRANCH>`

Example:

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- adopt C:\Users\amay\Code\Atwell.UnifiedPlatform.worktrees\features-pdq-exception
```

#### `start`

Start selected runtime components for an instance.

Selection options:

- `--instance <INSTANCE>`
- `--branch <BRANCH>`

Runtime options:

- `--with-angular`
- `--with-webapi`
- `--with-azurite`
- `--with-workers`
- `--with-service`
- `--with-indexer`

Example:

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- start --branch features/pdq-exception --with-angular --with-webapi --with-azurite
```

#### `stop`

Stop all managed processes for an instance.

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- stop --instance inst-4cd7a152
```

#### `remove`

Stop the instance, remove the Git worktree, unregister it, and optionally drop its database.

Options:

- `--instance <INSTANCE>`
- `--branch <BRANCH>`
- `--drop-db`

Example:

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- remove --instance inst-4cd7a152 --drop-db
```

#### `fetch-pull`

Fetch from the primary repo and pull the selected worktree branch.

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- fetch-pull --branch features/pdq-exception
```

#### `open`

Open the selected instance in another tool.

Targets:

- `browser`
- `shell`
- `explorer`
- `vscode`
- `visualstudio`

Example:

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- open --instance inst-4cd7a152 --target vscode
```

#### `rebuild-db`

Republish the SQL project into the instance database.

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- rebuild-db --instance inst-4cd7a152
```

#### `doctor`

Run dependency and environment checks.

Checks currently include:

- `git`
- `dotnet`
- `node`
- `npm`
- `az`
- `azurite`
- SQL connectivity

Examples:

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- doctor
dotnet run --project server/UnifiedPlatform.WorktreeManager -- doctor --json
```

#### `snapshot`

Emit the current dashboard snapshot as JSON.

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- snapshot
```

#### `branches`

Emit available remote branches as JSON.

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- branches
```

#### `refresh`

Refresh process metadata and pull request metadata for one instance or all instances.

Options:

- `--instance <INSTANCE>`

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- refresh
```

#### `cleanup`

Refresh stored process records and optionally remove registry entries whose worktree folders no longer exist.

Options:

- `--prune-missing`

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- cleanup --prune-missing
```

## TUI Usage

The TUI is the primary day-to-day interface. It shows:

- managed instances
- runtime and git details
- process list
- live log preview

The TUI requires an interactive terminal. If stdin or stdout is redirected, the tool refuses to start the TUI and suggests a non-interactive command instead.

There is also a global single-session lock, so only one TUI session can run against the shared state directory at a time.

### Main shortcuts

- `1`, `2`, `3`, `4`: focus panels
- `Tab`, `Shift+Tab`: move between visible panels
- `:`: open command palette
- `?`: open help
- `r`: refresh dashboard and metadata
- `q`: quit
- `t`: theme picker

Context-sensitive shortcuts:

- Instances panel:
  - `c`: create
  - `a`: adopt
  - `s`: start instance
  - `x`: stop instance
  - `m`: remove instance
  - `f`: fetch and pull
- Details panel:
  - `o`: open target
  - `b`: rebuild database
  - `d`: doctor
- Processes panel:
  - `s`: start selected process
  - `x`: stop selected process
  - `p`: restart selected process
  - `l`: cycle logs
- Logs panel:
  - `Enter`: open a larger log inspector

While a cancelable startup is in progress, `q` requests cancellation and exits after cleanup completes.

## Typical Workflow

### Create and start a new branch environment

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- create --remote-branch features/pdq-exception
dotnet run --project server/UnifiedPlatform.WorktreeManager -- start --branch features/pdq-exception --with-angular --with-webapi --with-azurite
```

This will:

1. Fetch from origin
2. Create a new Git worktree
3. Allocate a port block
4. Assign a unique database name
5. Write Angular runtime config
6. Publish the SQL schema to the instance database
7. Start the requested local services
8. Persist the updated process list

### Adopt an existing worktree

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- adopt C:\path\to\existing\worktree
```

This does not create the Git worktree. It only registers it and allocates local resources for manager-driven startup.

### Clean up stale entries

```powershell
dotnet run --project server/UnifiedPlatform.WorktreeManager -- cleanup --prune-missing
```

Use this when registry entries remain after folders were deleted manually.

## Logs and Troubleshooting

### Process logs

Each managed process writes:

- stdout log
- stderr log

Logs are stored under:

- `%LOCALAPPDATA%\Atwell\UnifiedPlatform\WorktreeManager\logs\<instance-id>\`

The TUI log panel and log inspector read from these files.

### Common issues

#### `sqlpackage` not found

Install it and restart the terminal:

```powershell
dotnet tool install -g microsoft.sqlpackage
```

#### TUI says an operation is busy

The TUI serializes background actions. Wait for completion or cancel the active startup before launching another action.

#### Worktree remove fails because files are in use

The manager already tries to stop managed processes and other processes using files under the worktree path. If removal still fails, close external terminals, editors, Explorer windows, or spawned tools that are rooted in that worktree.

#### TUI does not launch

Use a normal interactive PowerShell or Windows Terminal session. The TUI will not start when input or output is redirected.

### Crash logging

Unexpected startup failures are written to the configured error log, and fatal startup exceptions are also printed to stderr by `Program.cs`.

## Implementation Notes

The main moving parts are:

- `Program.cs`
  - dependency wiring and command registration
- `WorktreeManagerCore.cs`
  - CLI settings, workflow orchestration, startup context, process supervision, database provisioning, git integration
- `WorktreeManagerBackend.cs`
  - in-process backend and CLI argument builders
- `WorktreeManagerTuiApp.cs`
  - interactive Terminal.Gui application
- `Models.cs`
  - persisted and presentation-facing data model
- `WorktreeManagerInteraction.cs`
  - command catalog, keyboard routing, panel context

The TUI and the CLI share the same backend and workflow layer. The TUI does not have a separate service API; it calls the same orchestration code in-process.

## Summary

Worktree Manager is a local multi-instance environment manager for Unified Platform. It combines Git worktree operations, port and database isolation, Azurite wiring, process supervision, and an interactive TUI into one tool so multiple branches can be developed and tested side by side without manual local configuration.
