# Network Monitor Phase 1 Detailed Implementation Plan

Parent plan: [NETWORK_MONITOR_MILESTONE_1_IMPLEMENTATION_PLAN.md](./NETWORK_MONITOR_MILESTONE_1_IMPLEMENTATION_PLAN.md)

## Purpose

This document expands **Phase 1: SQL schema and module skeleton** into a concrete implementation plan for the Unified Platform monorepo.

Phase 1 should deliver the first repo-native foundation for the Network Monitor domain:

- the `NetworkMonitor` SQL schema
- the smallest collector-registration table set
- regenerated EF models
- the Web API module skeleton
- module security provisioning
- disabled navigation metadata for later UI enablement
- passing build and test validation

## Phase 1 Goal

By the end of Phase 1, the repository should contain a compilable, testable, and deployable **Network Monitor foundation** that is ready for collector registration and system connectivity work.

Phase 1 does **not** need to deliver full telemetry ingestion, alerting, office/path/device catalog management, or Angular screens.

## Success Criteria

Phase 1 is complete when all of the following are true:

1. `UnifiedPlatform.Data` contains a new `NetworkMonitor` schema and the minimal collector-registration table scripts.
2. `UnifiedPlatform.Data.sqlproj` includes every new schema/table script explicitly.
3. `UnifiedPlatform.Models` has regenerated EF models for the new schema.
4. `UnifiedPlatform.WebApi` auto-discovers a new `NetworkMonitor` module at startup.
5. The module has working **user/admin** authorization policies based on `dbo.ModuleSecurityGroups` (user policy includes admin groups via `.Concat()`).
6. The module exposes minimal registration/connectivity endpoints needed to register a collector and inspect its connection state.
7. Environment provisioning scripts exist for module security and navigation metadata (including all required NOT NULL columns).
8. The seeded navigation route is present but **disabled** so users do not see a broken UI route before the Angular module exists.
9. `dotnet build`, SQL project build, EF regeneration, and server-side tests pass.

## Assumed Preconditions

This plan assumes the following items from Phase 0 are already done or accepted:

- `NetworkMonitor` has been approved as a new bounded context.
- The new module code should be `NetworkMonitor`.
- The route root should be `/network-monitor`.
- The new monitoring projects will target **.NET 10**.
- `NetworkMonitorConfig` and any new shared configuration can be added if required for compilation, but collector auth and feature flags are deferred until later phases unless needed immediately.

## Explicit Non-Goals for Phase 1

Do **not** try to complete these in Phase 1:

- collector enrollment or heartbeat processing
- long-running collector auth handlers
- telemetry upload endpoints
- VictoriaMetrics or PostgreSQL integration
- SignalR network-monitor events
- Teams delivery
- Angular feature module implementation
- real dashboard logic
- alert evaluation
- SNMP polling logic
- SMB test execution

Those belong to later phases.

## Deliverables

### SQL Project Deliverables

- `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\server\UnifiedPlatform.Data\Security\Schemas\NetworkMonitor.sql`
- `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\server\UnifiedPlatform.Data\Tables\NetworkMonitor\*.sql`
- `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\server\UnifiedPlatform.Data\UnifiedPlatform.Data.sqlproj` updates

### Model Deliverables

- regenerated `NetworkMonitor` EF model files under `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\server\UnifiedPlatform.Models`
- `efcpt-config.json` updates so the new tables are scaffolded consistently

### Web API Deliverables

- `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\server\UnifiedPlatform.WebApi\Modules\NetworkMonitor\Module.cs`
- `Endpoints\CollectorEndpoints.cs`
- `Security\NetworkMonitorAuthorizationPolicies.cs`
- `Services\INetworkMonitorCollectorService.cs`
- `Services\NetworkMonitorCollectorService.cs`
- `ViewModels\CollectorRegistrationViewModel.cs`
- `ViewModels\CollectorConnectionStatusViewModel.cs`

### Provisioning Deliverables

- `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\scripts\network-monitor\provision-environment.sql`
- optional README in `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\scripts\network-monitor\README.md`

### Test Deliverables

- MSTest + Moq server tests covering authorization and collector registration service wiring
- build instructions documented in the phase plan or README

## Recommended Workstreams

## Workstream 1: Add the SQL Schema and Initial Table Set

### 1.1 Create the schema script

Add:

- `server\UnifiedPlatform.Data\Security\Schemas\NetworkMonitor.sql`

Contents should follow the repo convention used by `Observatory.sql` and others:

- `CREATE SCHEMA [NetworkMonitor] AUTHORIZATION [dbo];`

### 1.2 Add the schema to the SQL project

This repo's SQL project has `EnableDefaultSqlItems=false`, so **new `.sql` files are not auto-included**.

That means `server\UnifiedPlatform.Data\UnifiedPlatform.Data.sqlproj` must be updated manually with:

- a new `<Build Include="Security\Schemas\NetworkMonitor.sql" />`
- new `<Build Include="Tables\NetworkMonitor\..." />` entries for every table file
- a new `<Folder Include="Tables\NetworkMonitor" />`

This is mandatory or the DACPAC build will silently miss the new objects.

### 1.3 Create only the table set needed to register a collector

Phase 1 should create the smallest table set now and intentionally defer all richer monitoring catalog concepts.

#### Create in Phase 1

| Table                                 | Purpose                                       | Key columns                                                                                                    | Important constraints/indexes                           |
| ------------------------------------- | --------------------------------------------- | -------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------- |
| `NetworkMonitor.Collectors`           | Registered collector records                  | `Id`, `CollectorIdentifier`, `DisplayName`, `HostName`, `Status`, `LastSeenUtc`, audit columns                | unique on `CollectorIdentifier`; index on `Status`      |
| `NetworkMonitor.CollectorEnrollments` | Registration/enrollment requests              | `Id`, `CollectorIdentifier`, `HostName`, `RequestedBy`, `Status`, `EnrollmentTokenHash`, `ApprovedBy`, audit/timestamp columns | unique active pending request per collector identifier |
| `NetworkMonitor.CollectorConnections` | Current system connection state per collector | `Id`, `CollectorId`, `ConnectedUtc`, `DisconnectedUtc`, `ConnectionState`, `LastError`, audit columns         | filtered unique index for one active connection row     |

#### Intentionally defer until later phases

Do **not** create these yet unless implementation pressure makes them unavoidable:

- `NetworkMonitor.CollectorHeartbeats`
- `NetworkMonitor.CollectorAssignments`
- `NetworkMonitor.AssignmentHistory`
- `NetworkMonitor.NotificationRoutes`
- `NetworkMonitor.ConfigVersions`
- `NetworkMonitor.TelemetryBatches`
- `NetworkMonitor.MaintenanceWindows`
- `NetworkMonitor.CollectorCommands`
- `NetworkMonitor.CollectorCommandResults`
- `NetworkMonitor.DeviceInterfaces`
- `NetworkMonitor.AlertStates`
- `NetworkMonitor.AlertHistory`
- `NetworkMonitor.ObjectHealthSnapshots`
- `NetworkMonitor.Offices`
- `NetworkMonitor.OfficeGroups`
- `NetworkMonitor.OfficeGroupOffices`
- `NetworkMonitor.Devices`
- `NetworkMonitor.Paths`

Those can arrive with collector lifecycle expansion, telemetry, alerting, command work, and richer monitoring catalog work in later phases.

### 1.4 Column conventions to enforce

All phase-1 tables should follow the repo's SQL conventions:

- use `BIGINT` for all UTC timestamps in **UnixTimeMilliseconds**
- use `NVARCHAR` with explicit lengths
- use `BIT DEFAULT 0/1` for booleans
- use `INT IDENTITY` primary keys for domain tables
- use `BIGINT IDENTITY` primary keys for high-volume append-only tables (e.g., heartbeats, telemetry batches) to avoid the ~2.1B row ceiling — these tables are deferred but the convention should carry forward
- use **PascalCase** audit columns on mutable tables:
  - `CreatedUtc`
  - `CreatedBy`
  - `ModifiedUtc`
  - `ModifiedBy`
- use `IsDeleted BIT NOT NULL DEFAULT 0` on recoverable domain tables
- do **not** add `IsDeleted` to append-only logs

### 1.5 Constraint and index rules

Phase 1 should establish the invariants the rest of the feature depends on:

- one collector record per `CollectorIdentifier`
- one active pending enrollment per collector identifier
- one active connection row per collector

Use filtered unique indexes where soft deletes or active flags are involved.

Additional invariants for deferred tables (document now, enforce when created):

- one active assignment per `(ObjectType, ObjectId)`
- one telemetry batch per `(CollectorId, BatchId)`
- one config version per `VersionNumber`

### 1.6 Suggested SQL file list

The initial table scripts should be created under:

- `server\UnifiedPlatform.Data\Tables\NetworkMonitor\Collectors.sql`
- `server\UnifiedPlatform.Data\Tables\NetworkMonitor\CollectorEnrollments.sql`
- `server\UnifiedPlatform.Data\Tables\NetworkMonitor\CollectorConnections.sql`

## Workstream 2: Regenerate EF Models Correctly

### 2.1 Update EF scaffold configuration

Because this repo uses the DACPAC-first regeneration workflow, update:

- `server\UnifiedPlatform.Models\efcpt-config.json`

Add the following table entries to the `tables` array (format matches existing entries like `[Observatory].[ObservatoryActivity]`):

```json
{ "name": "[NetworkMonitor].[Collectors]" },
{ "name": "[NetworkMonitor].[CollectorEnrollments]" },
{ "name": "[NetworkMonitor].[CollectorConnections]" }
```

### 2.2 Build the SQL project

Run:

- `msbuild UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release`

This validates that the SQL project contains every required file and reference.

### 2.3 Regenerate models

Run from `server`:

- `.
  scripts\regenerate-ef-models.ps1`

Expected result:

- new generated entities for `NetworkMonitor` tables
- updated `UnifiedPlatformDataContext`
- no hand-edited model files

### 2.4 Review model shape

Review the generated model output for:

- correct schema namespace grouping
- expected foreign keys
- expected collection navigation properties
- no accidental pluralization or missing tables

If drift appears, fix SQL or scaffold config instead of editing generated classes.

## Workstream 3: Build the Web API Module Skeleton

### 3.1 Create the module folder structure

Create:

- `server\UnifiedPlatform.WebApi\Modules\NetworkMonitor\Module.cs`
- `server\UnifiedPlatform.WebApi\Modules\NetworkMonitor\Endpoints\CollectorEndpoints.cs`
- `server\UnifiedPlatform.WebApi\Modules\NetworkMonitor\Security\NetworkMonitorAuthorizationPolicies.cs`
- `server\UnifiedPlatform.WebApi\Modules\NetworkMonitor\Services\INetworkMonitorCollectorService.cs`
- `server\UnifiedPlatform.WebApi\Modules\NetworkMonitor\Services\NetworkMonitorCollectorService.cs`
- `server\UnifiedPlatform.WebApi\Modules\NetworkMonitor\ViewModels\CollectorRegistrationViewModel.cs`
- `server\UnifiedPlatform.WebApi\Modules\NetworkMonitor\ViewModels\CollectorConnectionStatusViewModel.cs`

### 3.2 Implement `Module.cs`

`Module.cs` should follow the established `BaseModule` pattern:

- `RootPath => "/network-monitor"`
- `ModuleCode => "NetworkMonitor"`
- `DisplayName => "Network Monitor"`
- `RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin]`

In `Initialize()`:

- call `base.Initialize(builder, configurationService, moduleSecurityService)`
- add authorization policies using `builder.Services.AddAuthorization(options => { ... })`
- register scoped services: `builder.Services.AddScoped<INetworkMonitorCollectorService, NetworkMonitorCollectorService>()`

In `Configure()`:

- call each endpoint class's static registration method, passing `this` as the `BaseModule` instance:
  - `CollectorEndpoints.AddCollectorEndpoints(app, this);`

### 3.3 Authorization policies for Phase 1

Only add **human** policies in Phase 1:

- `NetworkMonitorUserVerification`
- `NetworkMonitorAdminVerification`

These should resolve module security through the existing `BaseModule`/`ModuleSecurityService` pattern.

The **User** policy should include both User and Admin groups (via `.Concat()`) so that admins have implicit access to user-level endpoints:

```csharp
options.AddPolicy(NetworkMonitorAuthorizationPolicies.NetworkMonitorUserVerification,
    policy => policy.RequireRole(
        SecurityGroups[ModuleRoleType.User.Name]
            .Concat(SecurityGroups[ModuleRoleType.Admin.Name])));

options.AddPolicy(NetworkMonitorAuthorizationPolicies.NetworkMonitorAdminVerification,
    policy => policy.RequireRole(SecurityGroups[ModuleRoleType.Admin.Name]));
```

Collector-specific requirements and handlers are deferred to Phase 2.

### 3.4 Endpoint skeleton strategy

Phase 1 endpoints should be safe, deterministic, and limited to registration/connectivity workflows.

Each endpoint class should follow the existing repo pattern — a static method that receives `WebApplication` and `BaseModule`, creates a `MapGroup` off `module.RootPath`, and maps handlers:

```csharp
public static class CollectorEndpoints
{
    public static void AddCollectorEndpoints(WebApplication app, BaseModule module)
    {
        var group = app.MapGroup(module.RootPath)
            .WithTags("NetworkMonitor")
            .RequireAuthorization(NetworkMonitorAuthorizationPolicies.NetworkMonitorUserVerification);

        group.MapGet("/collectors", GetCollectors)
            .WithName("GetNetworkMonitorCollectors")
            .Produces<List<CollectorConnectionStatusViewModel>>(StatusCodes.Status200OK);
    }
}
```

Recommended mapped endpoints for Phase 1:

- `GET /network-monitor/collectors`
- `GET /network-monitor/collectors/{collectorIdentifier}`
- `POST /network-monitor/collectors/register`
- `POST /network-monitor/collectors/{collectorIdentifier}/connect`

Recommended behavior in Phase 1:

- return deterministic responses when no data exists
- read and write the actual SQL tables through the collector service, not hardcoded lists
- use `NetworkMonitorUserVerification` for human/admin inspection endpoints
- reserve registration/connect endpoints for the simplest acceptable bootstrap auth model, to be hardened later

### 3.5 What not to map yet

Do **not** map these in Phase 1:

- collector agent endpoints
- approve/reject enrollment endpoints
- telemetry upload endpoints
- command endpoints
- alert endpoints
- admin-only endpoints (no bootstrap-status or similar)

They can be scaffolded as internal service interfaces if useful, but route mapping should wait until the next phase.

### 3.6 Service behavior for the skeleton

Phase 1 uses a single thin collector workflow service using `UnifiedPlatformDataContext`:

- `NetworkMonitorCollectorService` (implements `INetworkMonitorCollectorService`)
  - creates registration requests
  - returns collector connection status
  - records basic connect/disconnect state

The service should:

- use `AsNoTracking()` for read queries
- project directly into view models
- keep mutation logic limited to registration/connectivity state
- avoid business logic that belongs to later phases

## Workstream 4: Environment Provisioning for Security and Navigation

### 4.1 Provision module security groups

Create a manual provisioning script:

- `scripts\network-monitor\provision-environment.sql`

This script should insert `dbo.ModuleSecurityGroups` rows for:

- `ModuleCode = 'NetworkMonitor', RoleType = 'User'`
- `ModuleCode = 'NetworkMonitor', RoleType = 'Admin'`

Populate:

- AD group name in `SecurityGroup` (placeholder value — real groups configured post-deployment per environment)
- `GroupType = 'AD'`
- `EntraGroupId = NULL` (configured post-deployment)
- `IsEnabled = 1`
- audit columns (`CreatedUtc`, `CreatedBy`, `ModifiedUtc`, `ModifiedBy`) using UnixTimeMilliseconds
- `IsDeleted = 0`

Use idempotent SQL so rerunning the script updates existing rows instead of duplicating them.

### 4.2 Provision navigation route metadata

Add a `dbo.NavigationRoutes` row for the main route:

- `Name = 'Network Monitor'`
- `RouteCode = 'network-monitor'`
- `ModuleCode = 'NetworkMonitor'`
- `IconCode = 'monitoring'` or equivalent approved Material icon
- `ExternalURI = '/network-monitor'`
- `SecurityGroups = 'PLACEHOLDER'` (required NOT NULL — real value configured post-deployment)
- `EntraGroupIds = NULL` (configured post-deployment)
- `OpenInNewTab = 0`
- `IsBeta = 1`
- `IsEnabled = 0`

`IsEnabled` should remain `0` in Phase 1 because the Angular route does not exist yet.

### 4.3 Why the route must stay disabled

If the route is enabled before the Angular module exists, users will get broken navigation. Phase 1 should provision the metadata but keep it hidden until the client implementation is ready.

## Workstream 5: Tests and Validation

### 5.1 SQL and model validation

Run:

- `msbuild UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release`
- `server\scripts\regenerate-ef-models.ps1`
- `dotnet build UnifiedPlatform.sln`

### 5.2 Web API tests

Tests should use **MSTest** (`[TestClass]` / `[TestMethod]`) with **Moq** for mocking, matching the existing repo convention.

Add tests covering:

- module discovery/startup succeeds
- user policy is applied to collector inspection endpoints
- registration/connectivity endpoints return expected success codes
- collector inspection endpoints return empty arrays when tables are empty

### 5.3 Recommended test file locations

Either extend `UnifiedPlatform.Test` or create new test files under it, for example:

- `server\UnifiedPlatform.Test\WebApi\NetworkMonitor\ModuleTests.cs`
- `server\UnifiedPlatform.Test\WebApi\NetworkMonitor\Services\NetworkMonitorCollectorServiceTests.cs`

## Recommended Implementation Order

### Slice 1: SQL schema foundation

1. add `Security\Schemas\NetworkMonitor.sql`
2. add minimal collector-registration table scripts
3. update `UnifiedPlatform.Data.sqlproj`
4. build the SQL project

### Slice 2: EF regeneration

1. update `efcpt-config.json`
2. regenerate EF models
3. verify generated context and entities

### Slice 3: Web API module skeleton

1. create module folder structure
2. implement `Module.cs` with Concat-based user/admin authorization policies
3. add `NetworkMonitorAuthorizationPolicies` constants
4. add `INetworkMonitorCollectorService` / `NetworkMonitorCollectorService` and view models
5. map collector registration/connectivity endpoints
6. build and run tests

### Slice 4: Environment provisioning

1. create `scripts\network-monitor\provision-environment.sql`
2. add idempotent inserts/updates for module security
3. add disabled navigation route metadata
4. document required AD group values per environment

### Slice 5: Final validation

1. `dotnet build UnifiedPlatform.sln`
2. `dotnet test UnifiedPlatform.sln`
3. smoke-test the new endpoints locally
4. confirm the module is discovered and policies resolve from seeded rows

## Suggested Commit Boundaries

To keep review manageable, split the implementation into small commits:

1. `network-monitor sql schema + table foundation`
2. `network-monitor ef regeneration`
3. `network-monitor webapi module skeleton`
4. `network-monitor provisioning script + tests`

## Detailed Definition of Done

Phase 1 is done when:

- the SQL project builds with the new `NetworkMonitor` schema and the minimal collector-registration table scripts
- the SQL project file explicitly includes all new artifacts (`Build Include` and `Folder Include`)
- EF models regenerate cleanly with no manual edits (collector-registration table entries in `efcpt-config.json`)
- the Web API starts with the new `NetworkMonitor` module auto-discovered
- user policy resolves from `dbo.ModuleSecurityGroups` and includes admin groups via `.Concat()`
- admin policy resolves from admin groups only
- collector registration/connectivity endpoints return valid results
- environment provisioning script exists, is idempotent, and populates all required NOT NULL columns
- the navigation route exists but remains disabled (`IsEnabled = 0`)
- all relevant builds and MSTest tests pass
- the repo is ready to begin Phase 2 collector lifecycle work without revisiting schema basics

## Notes for Phase 2 Handoff

When Phase 1 is complete, the next phase should be able to immediately start on:

- collector-related table expansion (`CollectorHeartbeats`, `CollectorAssignments`, `AssignmentHistory`, `ConfigVersions`)
- collector enrollment endpoints
- collector auth requirements and handlers
- heartbeat processing
- config-version download semantics
- assignment lifecycle logic
- remaining deferred tables (`NotificationRoutes`, `TelemetryBatches`, `MaintenanceWindows`)
- office/device/path inventory tables when monitoring scope expands beyond collector connectivity
- `NetworkMonitorConfig` additions to `IConfigurationService` when collector secrets or telemetry store settings are needed

That handoff only works cleanly if Phase 1 keeps the schema and module skeleton intentionally focused and avoids mixing in partially implemented collector behaviors.
