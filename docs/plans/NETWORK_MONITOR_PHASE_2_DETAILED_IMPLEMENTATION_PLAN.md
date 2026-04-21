# Network Monitor Phase 2 Detailed Implementation Plan

Parent plans:

- [NETWORK_MONITOR_ARCHITECTURE_PLAN.md](./NETWORK_MONITOR_ARCHITECTURE_PLAN.md)
- [NETWORK_MONITOR_MILESTONE_1_IMPLEMENTATION_PLAN.md](./NETWORK_MONITOR_MILESTONE_1_IMPLEMENTATION_PLAN.md)
- [NETWORK_MONITOR_PHASE_1_DETAILED_IMPLEMENTATION_PLAN.md](./NETWORK_MONITOR_PHASE_1_DETAILED_IMPLEMENTATION_PLAN.md)

## Purpose

This document expands **Phase 2: initial collector heartbeat and presence** into a current-state-aware implementation plan for the existing branch.

This is **not** a greenfield plan. Phase 1 has already been implemented in this branch, so this document tells the developer exactly how to **refactor, replace, and extend** the current `NetworkMonitor` implementation rather than layering a second design on top of it.

The goal of Phase 2 is to replace the temporary Phase 1 registration/connectivity workflow with the first real collector-to-server control plane:

- a collector Windows service that can run as a Windows Service or from the console during development
- bootstrap-key protected machine endpoints for collector registration and heartbeat ingestion
- a heartbeat log with request deduplication
- server-derived collector presence (`Online`, `Offline`, `Unknown`)
- user/admin query endpoints for current collector status
- removal of superseded Phase 1 enrollment/connection paths and tables

## Current Branch Baseline (What Already Exists)

Before starting Phase 2, assume the following Phase 1 artifacts already exist and are real code that must be refactored:

### Existing SQL artifacts

Current `NetworkMonitor` SQL tables:

- `server/UnifiedPlatform.Data/Tables/NetworkMonitor/Collectors.sql`
- `server/UnifiedPlatform.Data/Tables/NetworkMonitor/CollectorEnrollments.sql`
- `server/UnifiedPlatform.Data/Tables/NetworkMonitor/CollectorConnections.sql`

Current shape of the model is Phase-1-oriented:

- `Collectors` stores `Status` and `LastSeenUtc`
- `CollectorEnrollments` supports a pending enrollment token workflow
- `CollectorConnections` supports connect/disconnect state

### Existing Web API artifacts

Current module files already present:

- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Module.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Endpoints/CollectorEndpoints.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Security/NetworkMonitorAuthorizationPolicies.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Services/INetworkMonitorCollectorService.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Services/NetworkMonitorCollectorService.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/ViewModels/CollectorConnectRequestViewModel.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/ViewModels/CollectorRegistrationRequestViewModel.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/ViewModels/CollectorRegistrationViewModel.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/ViewModels/CollectorConnectionStatusViewModel.cs`

### Existing endpoint behavior

Current endpoint design is Phase-1-oriented:

- `POST /network-monitor/collectors/register`
- `POST /network-monitor/collectors/{collectorIdentifier}/connect`
- `GET /network-monitor/collectors`
- `GET /network-monitor/collectors/{collectorIdentifier}`

This old design uses:

- admin-created registration records
- enrollment tokens
- a connect endpoint
- connection rows rather than heartbeat rows

### Existing tests

Current tests already exist and will need to be rewritten, not just appended to:

- `server/UnifiedPlatform.Test/WebApi/NetworkMonitor/Services/NetworkMonitorCollectorServiceTests.cs`

Those tests currently validate the Phase 1 enrollment/connect flow and should be replaced with tests for the Phase 2 register/heartbeat design.

## Locked Decisions for Phase 2

These decisions are already confirmed and should be treated as requirements, not open questions:

1. Phase 2 must be **current-state-aware** and based on the existing Phase 1 implementation.
2. Phase 2 should **clean up and replace superseded code**, not preserve old legacy paths.
3. The old `/connect` endpoint should be removed entirely.
4. `CollectorEnrollments` and `CollectorConnections` should be removed/replaced.
5. The new collector path should use:
   - `POST /network-monitor/collectors/agent/register`
   - `POST /network-monitor/collectors/agent/heartbeat`
6. A brand-new collector may **create itself automatically** through the new machine registration endpoint.
7. The collector should generate and persist its own stable `CollectorIdentifier` locally.
8. `CollectorIdentifier` should be an opaque **GUID string**.
9. Bootstrap authentication should use a **single shared key from configuration**, not a database-backed key store.
10. Bootstrap authentication should use a **custom HTTP header**, not `Authorization: Bearer`.
11. Presence statuses should be `Online`, `Offline`, and `Unknown`.
12. Heartbeats must support **request deduplication**.
13. The collector may persist local state in a **JSON file under `%ProgramData%`**.
14. Add a new shared contracts project: `server/UnifiedPlatform.NetworkMonitor.Common`.
15. The collector project should use the same Windows Service hosting style as `server/UnifiedPlatform.Service`, which also allows console execution for debugging.
16. Human query endpoints should remain accessible to **NetworkMonitor users and admins**.
17. The human detail endpoint should use the external `CollectorIdentifier` GUID, not the numeric database `Id`.
18. If a Phase 1 artifact is superseded in Phase 2, it should be **removed**, not left behind for compatibility.

## Phase 2 Goal

By the end of Phase 2, the repository should contain a clean, coherent heartbeat-based collector presence implementation with no leftover dependency on Phase 1 enrollment/connect mechanics.

That means:

- a collector can start for the first time, generate a local GUID identifier, and persist it
- the collector can call `register` with a bootstrap key and create or update its own server record
- the collector can send periodic heartbeats with dedupe-safe request IDs
- the server can log heartbeats and maintain fast latest-state fields on the collector row
- user/admin callers can query collector presence from backend endpoints
- stopping heartbeats causes the collector to transition from `Online` to `Offline`
- never-seen registered collectors appear as `Unknown`
- old connect/enrollment concepts are gone from the codebase and SQL schema

## Explicit Non-Goals for Phase 2

Do **not** try to complete these in Phase 2:

- probe execution
- telemetry upload
- config sync or config download
- assignment lifecycle
- SignalR-based presence
- admin approval workflows
- collector commands
- alerting
- Angular UI
- dashboards
- office/device/path catalog expansion
- certificate-based machine authentication
- multi-key bootstrap management
- database-backed collector secrets

Those belong to later phases.

## Architecture Decision Summary

### 1. Identity model

Use two identities:

- `Collectors.Id` = internal SQL primary key
- `Collectors.CollectorIdentifier` = external collector identity used in APIs and in the collector state file

`CollectorIdentifier` should remain the cross-system identity.

### 2. Presence model

Presence is derived from the last accepted heartbeat.

Rules:

- `Unknown` when `LastHeartbeatUtc` is `NULL`
- `Online` when `NowUtc - LastHeartbeatUtc <= OfflineThresholdSeconds * 1000`
- `Offline` otherwise

Do **not** persist a separate long-lived status machine like the Phase 1 `Registered / Connected / Disconnected` model.

### 3. Registration model

Registration is now an upsert, not an approval flow.

That means:

- no enrollment token
- no pending approval
- no connect call
- registration is idempotent by `CollectorIdentifier`

### 4. Heartbeat dedupe model

Every heartbeat request must include a `HeartbeatId` GUID.

Server behavior:

- if the heartbeat has not been seen, insert a new heartbeat log row and update latest-state fields
- if the heartbeat was already processed, do **not** insert a second log row
- a duplicate heartbeat should still return a normal success response

### 5. Configuration authority model

Collector interval scheduling uses the collector's own local configuration.

Server behavior:

- stores server defaults
- returns server defaults in API responses
- stores the latest collector-advertised heartbeat interval for visibility
- does not control the collector loop in Phase 2

### 6. Machine authentication model

Machine endpoints use a custom header:

- `X-NetworkMonitor-BootstrapKey`

This should be implemented using a dedicated authorization requirement/handler similar to the ProjectLocator API key pattern, but scoped only to the Network Monitor machine endpoints.

## Breaking Changes Introduced in Phase 2

Phase 2 is intentionally a breaking cleanup phase for the temporary Phase 1 design.

### Remove these endpoint paths

Delete these routes and their implementation paths:

- `POST /network-monitor/collectors/register`
- `POST /network-monitor/collectors/{collectorIdentifier}/connect`

### Remove these data concepts

Delete these SQL objects from the source model:

- `NetworkMonitor.CollectorEnrollments`
- `NetworkMonitor.CollectorConnections`

### Remove or rename superseded DTOs/view models

These Phase 1 types should be deleted or replaced:

- `CollectorConnectRequestViewModel`
- `CollectorRegistrationRequestViewModel` (Web API phase-1 version)
- `CollectorRegistrationViewModel` (phase-1 response shape)
- `CollectorConnectionStatusViewModel` should be renamed or replaced because "connection status" is no longer the right domain term

### Replace these service methods

The following methods in `INetworkMonitorCollectorService` and `NetworkMonitorCollectorService` should be removed or refactored:

- `RegisterCollectorAsync(...)` (phase 1 human/admin registration semantics)
- `ConnectCollectorAsync(...)`

## Deliverables

### SQL and model deliverables

- update `server/UnifiedPlatform.Data/Tables/NetworkMonitor/Collectors.sql`
- add `server/UnifiedPlatform.Data/Tables/NetworkMonitor/CollectorHeartbeats.sql`
- remove `server/UnifiedPlatform.Data/Tables/NetworkMonitor/CollectorEnrollments.sql`
- remove `server/UnifiedPlatform.Data/Tables/NetworkMonitor/CollectorConnections.sql`
- update `server/UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj`
- regenerate `server/UnifiedPlatform.Models`
- remove generated model files for deleted tables
- add generated model file for `CollectorHeartbeats`

### Shared contracts deliverables

Create a new project:

- `server/UnifiedPlatform.NetworkMonitor.Common/UnifiedPlatform.NetworkMonitor.Common.csproj`

Add shared contract files under a versioned folder structure, for example:

- `server/UnifiedPlatform.NetworkMonitor.Common/Contracts/V1/CollectorRegistrationRequest.cs`
- `server/UnifiedPlatform.NetworkMonitor.Common/Contracts/V1/CollectorRegistrationResponse.cs`
- `server/UnifiedPlatform.NetworkMonitor.Common/Contracts/V1/CollectorHeartbeatRequest.cs`
- `server/UnifiedPlatform.NetworkMonitor.Common/Contracts/V1/CollectorHeartbeatResponse.cs`
- `server/UnifiedPlatform.NetworkMonitor.Common/Contracts/V1/CollectorContractVersions.cs`
- `server/UnifiedPlatform.NetworkMonitor.Common/Contracts/V1/NetworkMonitorHeaderNames.cs`

### Web API deliverables

Update or add:

- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Module.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Endpoints/CollectorEndpoints.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Security/NetworkMonitorAuthorizationPolicies.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Security/NetworkMonitorBootstrapKeyRequirement.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Services/INetworkMonitorCollectorService.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Services/NetworkMonitorCollectorService.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/ViewModels/CollectorStatusViewModel.cs`

### Collector service deliverables

Create a new project:

- `server/UnifiedPlatform.NetworkMonitor.Collector/UnifiedPlatform.NetworkMonitor.Collector.csproj`

Recommended initial file set:

- `server/UnifiedPlatform.NetworkMonitor.Collector/Program.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Configuration/NetworkMonitorCollectorOptions.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Configuration/CollectorStateOptions.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/ICollectorIdentityStore.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/CollectorIdentityStore.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/INetworkMonitorApiClient.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/NetworkMonitorApiClient.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/ICollectorMachineInfoProvider.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/CollectorMachineInfoProvider.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Workers/CollectorHeartbeatWorker.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Models/CollectorLocalState.cs`

### Configuration deliverables

Update:

- `server/UnifiedPlatform.Common/Configuration/NetworkMonitorConfig.cs`
- `server/UnifiedPlatform.Common/Services/IConfigurationService.cs`
- `server/UnifiedPlatform.Common/Services/ConfigurationService.cs`
- `server/UnifiedPlatform.WebApi/appsettings.json`
- `server/UnifiedPlatform.WebApi/appsettings.Development.json`
- collector appsettings files in the new collector project

### Documentation deliverables

Update this file:

- `docs/plans/NETWORK_MONITOR_PHASE_2_DETAILED_IMPLEMENTATION_PLAN.md`

Add operational notes if useful:

- `docs/plans/NETWORK_MONITOR_COLLECTOR_LOCAL_SETUP.md`
- or expand an existing README under `scripts/network-monitor/`

## Detailed Target State

## Workstream 1: Replace the Phase 1 SQL Model With the Phase 2 Presence Model

### 1.1 Keep `Collectors` as the canonical collector row

Do **not** delete `NetworkMonitor.Collectors`.

Instead, refactor it from a phase-1 registration/connection table into the permanent collector latest-state table.

### 1.2 Replace the old collector columns with heartbeat-oriented columns

Current `Collectors` columns are:

- `Id`
- `CollectorIdentifier`
- `DisplayName`
- `HostName`
- `Status`
- `LastSeenUtc`
- audit columns
- `IsDeleted`

Phase 2 target shape should be heartbeat-oriented.

Recommended final columns for `NetworkMonitor.Collectors`:

| Column                     | Type                     | Notes                                                                   |
| -------------------------- | ------------------------ | ----------------------------------------------------------------------- |
| `Id`                       | `INT IDENTITY`           | keep existing PK                                                        |
| `CollectorIdentifier`      | `NVARCHAR(100)`          | keep existing column; store GUID string; continue unique filtered index |
| `DisplayName`              | `NVARCHAR(200)`          | keep                                                                    |
| `HostName`                 | `NVARCHAR(200)`          | keep                                                                    |
| `LastRegistrationUtc`      | `BIGINT NULL`            | server receive time for latest successful register call                 |
| `LastRegistrationAddress`  | `NVARCHAR(45) NULL`      | latest source IP/address for register call                              |
| `LastRegistrationVersion`  | `NVARCHAR(50) NULL`      | collector version from register request                                 |
| `LastHeartbeatUtc`         | `BIGINT NULL`            | latest accepted heartbeat receive time                                  |
| `LastHeartbeatAddress`     | `NVARCHAR(45) NULL`      | latest source IP/address for heartbeat                                  |
| `LastHeartbeatVersion`     | `NVARCHAR(50) NULL`      | latest collector version from heartbeat                                 |
| `HeartbeatIntervalSeconds` | `INT NOT NULL`           | latest collector-advertised heartbeat interval                          |
| `OfflineThresholdSeconds`  | `INT NOT NULL`           | effective server-side threshold for this collector                      |
| `CreatedUtc`               | `BIGINT NOT NULL`        | keep                                                                    |
| `CreatedBy`                | `NVARCHAR(100) NOT NULL` | keep                                                                    |
| `ModifiedUtc`              | `BIGINT NOT NULL`        | keep                                                                    |
| `ModifiedBy`               | `NVARCHAR(100) NOT NULL` | keep                                                                    |
| `IsDeleted`                | `BIT NOT NULL DEFAULT 0` | keep                                                                    |

### 1.3 Remove Phase 1 columns that no longer fit the model

Remove these columns from `Collectors` if present:

- `Status`
- `LastSeenUtc`

Reason:

- presence is now derived from `LastHeartbeatUtc` and `OfflineThresholdSeconds`
- the old status machine (`Registered`, `Connected`, `Disconnected`) is no longer correct

### 1.4 Add the append-only heartbeat log table

Create a new file:

- `server/UnifiedPlatform.Data/Tables/NetworkMonitor/CollectorHeartbeats.sql`

Recommended columns:

| Column                     | Type                        | Notes                            |
| -------------------------- | --------------------------- | -------------------------------- |
| `Id`                       | `BIGINT IDENTITY`           | append-only log, so use `BIGINT` |
| `CollectorId`              | `INT NOT NULL`              | FK to `Collectors.Id`            |
| `HeartbeatId`              | `UNIQUEIDENTIFIER NOT NULL` | dedupe key supplied by collector |
| `CollectorHeartbeatUtc`    | `BIGINT NOT NULL`           | collector-reported send time     |
| `ReceivedUtc`              | `BIGINT NOT NULL`           | server receive time              |
| `RemoteAddress`            | `NVARCHAR(45) NULL`         | source IP/address                |
| `CollectorVersion`         | `NVARCHAR(50) NULL`         | collector version                |
| `HeartbeatIntervalSeconds` | `INT NOT NULL`              | value sent by collector          |
| `CreatedUtc`               | `BIGINT NOT NULL`           | audit convention                 |
| `CreatedBy`                | `NVARCHAR(100) NOT NULL`    | audit convention                 |

Recommended indexes/constraints:

- PK on `Id`
- FK to `Collectors`
- unique index on `(CollectorId, HeartbeatId)`
- index on `(CollectorId, ReceivedUtc DESC)`

### 1.5 Remove the old Phase 1 tables from source

Delete from source control and SQL project:

- `CollectorEnrollments.sql`
- `CollectorConnections.sql`

Important note for the junior developer:

Removing SQL files from a SQL project removes them from the DACPAC source model, but whether they are physically dropped from a target database depends on how deployment is performed.

For local development, assume one of these must happen after the SQL change:

- rebuild/recreate the local database, or
- publish with object drops enabled, or
- use the local DB sync workflow that rebuilds the worktree database

Do **not** assume old tables disappear automatically from an already-existing local database just because the files were deleted from the project.

### 1.6 Update `UnifiedPlatform.Data.sqlproj`

This repo uses `EnableDefaultSqlItems=false`, so the SQL project file must be edited manually.

Required changes:

- remove `<Build Include="Tables\NetworkMonitor\CollectorEnrollments.sql" />`
- remove `<Build Include="Tables\NetworkMonitor\CollectorConnections.sql" />`
- add `<Build Include="Tables\NetworkMonitor\CollectorHeartbeats.sql" />`
- keep the `Collectors.sql` include
- keep the `NetworkMonitor` schema include

### 1.7 Keep timestamp conventions consistent

Use `UnixTimeMilliseconds` everywhere.

That means:

- SQL timestamp columns use `BIGINT`
- API DTOs use `long`
- .NET code converts with `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`

Never switch some values to seconds.

## Workstream 2: Regenerate EF Models and Remove the Old Generated Entities

### 2.1 Update the EF Core Power Tools config

Edit:

- `server/UnifiedPlatform.Models/efcpt-config.json`

Remove table entries for:

- `[NetworkMonitor].[CollectorEnrollments]`
- `[NetworkMonitor].[CollectorConnections]`

Add or keep table entries for:

- `[NetworkMonitor].[Collectors]`
- `[NetworkMonitor].[CollectorHeartbeats]`

### 2.2 Build the SQL project before scaffolding

Run from `server`:

```powershell
msbuild UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release
```

If this fails, do **not** try to scaffold anyway. Fix the SQL project first.

### 2.3 Regenerate EF models using the repo workflow

Run from `server`:

```powershell
.\scripts\regenerate-ef-models.ps1
```

### 2.4 Review the generated result

Expected changes:

- `NetworkMonitorCollectorEnrollment` generated entity removed
- `NetworkMonitorCollectorConnection` generated entity removed
- `NetworkMonitorCollectorHeartbeat` generated entity added
- `NetworkMonitorCollector` regenerated with the new heartbeat-oriented columns
- `UnifiedPlatformDataContext` updated accordingly

### 2.5 Review partial classes

Also inspect:

- `server/UnifiedPlatform.Models/Partials/NetworkMonitor/`

Delete any partial classes that only exist for the removed tables or no longer make sense after the refactor.

Do **not** leave dead `CollectorEnrollment` or `CollectorConnection` partial files behind.

## Workstream 3: Add Shared Collector Contracts in `UnifiedPlatform.NetworkMonitor.Common`

### 3.1 Create the new project

Add a new class library project:

- `server/UnifiedPlatform.NetworkMonitor.Common/UnifiedPlatform.NetworkMonitor.Common.csproj`

Recommended characteristics:

- target `net10.0`
- nullable enabled
- implicit usings enabled
- no ASP.NET Core dependency unless absolutely necessary
- keep it lightweight and wire-contract-focused

### 3.2 Keep the contracts versioned from day one

Do **not** add URL versioning infrastructure yet.

Instead, version the code organization and the DTOs themselves.

Recommended structure:

- `Contracts/V1/...`
- a constant such as `CollectorContractVersions.V1 = "v1"`

### 3.3 Define the shared header constant

Add a shared constant for the bootstrap header name:

- `X-NetworkMonitor-BootstrapKey`

Put the constant in the shared project so both the collector and Web API use the exact same header name.

### 3.4 Define the registration request/response DTOs

Recommended request shape:

`CollectorRegistrationRequest`

- `string ContractVersion`
- `string CollectorIdentifier`
- `string DisplayName`
- `string HostName`
- `string CollectorVersion`
- `int HeartbeatIntervalSeconds`

Recommended response shape:

`CollectorRegistrationResponse`

- `string ContractVersion`
- `string CollectorIdentifier`
- `long ServerTimeUtc`
- `int DefaultHeartbeatIntervalSeconds`
- `int DefaultOfflineThresholdSeconds`

### 3.5 Define the heartbeat request/response DTOs

Recommended request shape:

`CollectorHeartbeatRequest`

- `string ContractVersion`
- `string CollectorIdentifier`
- `Guid HeartbeatId`
- `long CollectorHeartbeatUtc`
- `string HostName`
- `string DisplayName`
- `string CollectorVersion`
- `int HeartbeatIntervalSeconds`

Recommended response shape:

`CollectorHeartbeatResponse`

- `string ContractVersion`
- `string CollectorIdentifier`
- `long ServerTimeUtc`
- `int DefaultHeartbeatIntervalSeconds`
- `int DefaultOfflineThresholdSeconds`
- `string Status`

### 3.6 Keep human-facing query DTOs separate

Do **not** put user/admin query view models in `UnifiedPlatform.NetworkMonitor.Common` unless another project truly needs them.

For Phase 2, the shared project is for machine-to-machine contracts.

Human query DTOs can remain in the Web API module.

## Workstream 4: Refactor the Web API Module Around Register + Heartbeat

### 4.1 Update `Module.cs`

Current `Module.cs` already exists and already wires user/admin policies.

Phase 2 changes should:

- keep `RootPath => "/network-monitor"`
- keep `ModuleCode => "NetworkMonitor"`
- keep user/admin human authorization policies
- add a bootstrap-key authorization handler and policy for machine endpoints
- keep `INetworkMonitorCollectorService` registration, but refactor the interface implementation to the new methods

### 4.2 Add the machine authorization policy

Add a new policy constant, for example:

- `NetworkMonitorCollectorBootstrapKey`

Add a new requirement/handler pair similar to the ProjectLocator API key pattern.

Suggested file:

- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Security/NetworkMonitorBootstrapKeyRequirement.cs`

Handler behavior:

- read `X-NetworkMonitor-BootstrapKey`
- compare to `IConfigurationService.NetworkMonitorConfig.CollectorBootstrapKey`
- if equal, succeed the requirement
- otherwise do not succeed

Scope this policy only to collector machine endpoints.

### 4.3 Keep human policies as they are

Human query endpoints should still allow both users and admins.

Continue the current pattern where the user policy includes admin groups via `.Concat(...)`.

### 4.4 Replace the endpoint map with Phase 2 routes

`CollectorEndpoints.cs` should be refactored to expose only these phase-2 routes:

Human-facing routes:

- `GET /network-monitor/collectors`
- `GET /network-monitor/collectors/{collectorIdentifier}`

Machine-facing routes:

- `POST /network-monitor/collectors/agent/register`
- `POST /network-monitor/collectors/agent/heartbeat`

Delete the old mapped routes:

- `/collectors/register`
- `/collectors/{collectorIdentifier}/connect`

### 4.5 Recommended route grouping

For clarity, split the endpoint groups inside `CollectorEndpoints.cs` like this:

- root group = `module.RootPath`
- human group = `/collectors` with `NetworkMonitorUserVerification`
- agent group = `/collectors/agent` with `NetworkMonitorCollectorBootstrapKey`

This keeps machine and human semantics separate and easy to follow.

### 4.6 Refactor the service interface

Refactor `INetworkMonitorCollectorService` to something like:

```csharp
public interface INetworkMonitorCollectorService
{
    Task<IReadOnlyList<CollectorStatusViewModel>> GetCollectorsAsync();
    Task<CollectorStatusViewModel?> GetCollectorAsync(string collectorIdentifier);
    Task<CollectorRegistrationResponse> RegisterCollectorAgentAsync(CollectorRegistrationRequest request, string? remoteAddress);
    Task<CollectorHeartbeatResponse?> RecordHeartbeatAsync(CollectorHeartbeatRequest request, string? remoteAddress);
}
```

Exact names can vary, but the old connect/enrollment semantics should disappear from the interface.

### 4.7 Refactor the service implementation

`NetworkMonitorCollectorService` currently contains phase-1 logic for:

- creating enrollments
- hashing enrollment tokens
- approving enrollments during connect
- managing active connection rows

All of that should be removed.

Replace it with three clear responsibilities:

1. query collector latest state for humans
2. upsert collector registration for machine calls
3. log/dedupe heartbeats and update latest-state fields

### 4.8 Registration behavior

`RegisterCollectorAgentAsync` should:

1. validate the request
2. normalize the collector identifier and require it to be a GUID string
3. load the collector by `CollectorIdentifier`
4. create the collector row if it does not exist
5. update mutable fields on every successful register call:
   - `DisplayName`
   - `HostName`
   - `LastRegistrationUtc`
   - `LastRegistrationAddress`
   - `LastRegistrationVersion`
   - `HeartbeatIntervalSeconds`
   - `OfflineThresholdSeconds` using server default
6. save changes
7. return server time plus the server default settings

Registration should be idempotent.

### 4.9 Heartbeat behavior

`RecordHeartbeatAsync` should:

1. validate request fields
2. look up the collector by `CollectorIdentifier`
3. return `null` or a 404-style outcome if the collector does not exist
4. check whether `(CollectorId, HeartbeatId)` already exists
5. if duplicate:
   - do not insert another log row
   - do not corrupt the collector latest-state row
   - return a normal success response using the current collector state
6. if new:
   - insert a `CollectorHeartbeats` row
   - update collector latest-state fields:
     - `DisplayName`
     - `HostName`
     - `LastHeartbeatUtc`
     - `LastHeartbeatAddress`
     - `LastHeartbeatVersion`
     - `HeartbeatIntervalSeconds`
     - `OfflineThresholdSeconds` using server default
7. save changes
8. return server time and current effective defaults

### 4.10 Status derivation logic

Create one private helper in the service that computes the presence status from a collector row.

Recommended logic:

```text
if LastHeartbeatUtc is null => Unknown
else if now - LastHeartbeatUtc <= OfflineThresholdSeconds * 1000 => Online
else => Offline
```

Use that helper consistently for:

- `GetCollectorsAsync`
- `GetCollectorAsync`
- heartbeat responses if they include current status

### 4.11 Replace the old view model

`CollectorConnectionStatusViewModel` no longer fits the new domain.

Replace it with a new `CollectorStatusViewModel`.

Recommended fields:

- `string CollectorIdentifier`
- `string DisplayName`
- `string HostName`
- `string Status`
- `long? LastRegistrationUtc`
- `string? LastRegistrationAddress`
- `string? LastRegistrationVersion`
- `long? LastHeartbeatUtc`
- `string? LastHeartbeatAddress`
- `string? LastHeartbeatVersion`
- `int HeartbeatIntervalSeconds`
- `int OfflineThresholdSeconds`

Do **not** keep old fields like:

- `ConnectionState`
- `ConnectedUtc`
- `DisconnectedUtc`
- `HasPendingEnrollment`
- `EnrollmentRequestedUtc`

### 4.12 Remote address capture

When handling machine calls, pass the remote address into the service.

Use the standard ASP.NET request connection address unless the application already has a trusted forwarded-header setup.

Keep implementation simple and explicit for Phase 2.

## Workstream 5: Add `NetworkMonitorConfig` to Shared Configuration

### 5.1 Add a new configuration type

Create:

- `server/UnifiedPlatform.Common/Configuration/NetworkMonitorConfig.cs`

Recommended properties:

- `string CollectorBootstrapKey`
- `int DefaultHeartbeatIntervalSeconds`
- `int DefaultOfflineThresholdSeconds`
- `bool CollectorEndpointsEnabled`

### 5.2 Add it to `IConfigurationService`

Update:

- `server/UnifiedPlatform.Common/Services/IConfigurationService.cs`

Add:

- `NetworkMonitorConfig NetworkMonitorConfig { get; }`

### 5.3 Populate it in `ConfigurationService`

Update:

- `server/UnifiedPlatform.Common/Services/ConfigurationService.cs`

Bind values from config with safe defaults.

Recommended defaults:

- `DefaultHeartbeatIntervalSeconds = 60`
- `DefaultOfflineThresholdSeconds = 300`
- `CollectorEndpointsEnabled = true`

`CollectorBootstrapKey` should default to empty string only if absolutely necessary for startup, but machine endpoints should not be considered usable when it is empty.

### 5.4 Gate machine endpoints if desired

If `CollectorEndpointsEnabled` is included, use it only as a simple safety flag.

Keep Phase 2 behavior straightforward:

- if disabled, the machine routes can short-circuit with a 404 or simply not be mapped
- do not add a complicated feature flag framework

## Workstream 6: Build the Initial Collector Windows Service

### 6.1 Create the collector worker project

Create:

- `server/UnifiedPlatform.NetworkMonitor.Collector/UnifiedPlatform.NetworkMonitor.Collector.csproj`

Use the Worker SDK and mirror the Windows Service hosting pattern used by:

- `server/UnifiedPlatform.Service/UnifiedPlatform.Service.csproj`
- `server/UnifiedPlatform.Service/Program.cs`

This is important because it gives you:

- proper Windows Service hosting
- easy console execution during local debugging
- a familiar repo pattern

### 6.2 Hosting best practices to follow

The collector should follow the same general .NET worker guidance used by Microsoft for Windows Services:

- use `Host.CreateApplicationBuilder(...)`
- set `ContentRootPath = AppContext.BaseDirectory`
- call `AddWindowsService(...)`
- configure Windows Event Log settings on Windows
- run the heartbeat loop in a hosted `BackgroundService`
- create scopes correctly inside background work when scoped services are needed
- keep startup failure logging explicit

Reference guidance:

- [Create a Windows Service using BackgroundService](https://learn.microsoft.com/en-us/dotnet/core/extensions/windows-service)
- [Worker Services in .NET](https://learn.microsoft.com/en-us/dotnet/core/extensions/workers)
- [Use scoped services within a BackgroundService](https://learn.microsoft.com/en-us/dotnet/core/extensions/scoped-service)
- [AddWindowsService API docs](https://learn.microsoft.com/ga-ie/dotnet/api/microsoft.extensions.hosting.windowsservicelifetimehostbuilderextensions.addwindowsservice?view=net-10.0-pp)

### 6.3 Collector runtime configuration

The collector needs its own appsettings separate from the Web API.

Recommended settings:

```json
{
  "NetworkMonitorCollector": {
    "WebApiBaseUrl": "https://localhost:5001",
    "BootstrapKey": "",
    "HeartbeatIntervalSeconds": 60,
    "RequestTimeoutSeconds": 30,
    "DisplayName": "",
    "StateDirectory": "%ProgramData%\\Atwell\\UnifiedPlatform\\NetworkMonitorCollector"
  }
}
```

Rules:

- `HeartbeatIntervalSeconds` is the collector's local loop interval
- `BootstrapKey` is the shared bootstrap key used in the custom header
- `DisplayName` may be optional; if blank, derive from machine name
- `StateDirectory` should default under `%ProgramData%`

### 6.4 Local persisted state file

Use a small JSON file for persisted identity.

Recommended path:

- `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\collector-state.json`

Recommended state contents:

```json
{
  "collectorIdentifier": "<guid>"
}
```

Keep this file minimal.

Do **not** store:

- bootstrap key
- cached heartbeat history
- large runtime state

The state file exists to persist identity, not to become a local database.

### 6.5 Identity store behavior

Create `ICollectorIdentityStore` and `CollectorIdentityStore`.

Behavior:

1. resolve the state directory
2. create the directory if missing
3. if the state file exists, load `CollectorIdentifier`
4. if missing, generate a new GUID string
5. save it immediately
6. return the same identifier on every future startup

Validation rule:

- if the state file exists but contains an invalid GUID, fail startup loudly instead of silently generating a second identity

That avoids accidentally splitting a single machine into two collectors.

### 6.6 Machine information provider

Create `ICollectorMachineInfoProvider`.

It should provide:

- machine hostname
- default display name
- collector application version

Keep this logic separate from the worker loop so it is easy to test.

### 6.7 Typed API client

Create `INetworkMonitorApiClient` with a typed `HttpClient`.

Responsibilities:

- send register requests
- send heartbeat requests
- set the bootstrap key header
- deserialize shared DTOs from `UnifiedPlatform.NetworkMonitor.Common`
- surface success/failure cleanly

Do not spread raw `HttpClient` calls throughout the worker.

### 6.8 Collector worker loop

Create `CollectorHeartbeatWorker : BackgroundService`.

Recommended lifecycle:

1. start host
2. load or create collector identity
3. build registration request
4. call `agent/register`
5. if registration fails:
   - log error
   - write to Windows Event Log
   - retry with backoff
6. after registration succeeds, enter heartbeat loop
7. on each interval:
   - create new `HeartbeatId`
   - create heartbeat request
   - send heartbeat
   - if success, log recovery if the previous attempt failed
   - if failure, log and retry on next interval
8. stop cleanly on cancellation

### 6.9 Recommended heartbeat loop pseudocode

```text
load or create collectorIdentifier
hasLoggedFailure = false

while not stopping:
    ensure registration succeeded
    build heartbeat request with new HeartbeatId
    send heartbeat

    if success:
        if hasLoggedFailure:
            log recovery
            hasLoggedFailure = false
        delay HeartbeatIntervalSeconds
    else:
        log failure
        hasLoggedFailure = true
        delay retry interval
```

### 6.10 Retry strategy

Keep the retry behavior simple for Phase 2.

Recommended approach:

- registration retries until success
- heartbeat failures do not crash the process
- use a capped backoff, for example:
  - first failure: 5 seconds
  - then 15 seconds
  - then 30 seconds
  - max 60 seconds
- once a request succeeds, reset the backoff

Do **not** add an overengineered resilience framework unless the implementation truly needs it.

### 6.11 Logging expectations

The collector must log these events clearly:

- service startup
- state file creation/loading
- successful registration
- registration failure
- successful first heartbeat after startup
- heartbeat failure
- recovery after failures
- shutdown

Important errors should also be written to Windows Event Log when running on Windows.

## Workstream 7: Solution and Project Wiring

### 7.1 Add new projects to the solution

Add to `server/UnifiedPlatform.sln`:

- `UnifiedPlatform.NetworkMonitor.Common`
- `UnifiedPlatform.NetworkMonitor.Collector`

### 7.2 Add project references

Recommended references:

`UnifiedPlatform.WebApi` should reference:

- `UnifiedPlatform.NetworkMonitor.Common`

`UnifiedPlatform.NetworkMonitor.Collector` should reference:

- `UnifiedPlatform.NetworkMonitor.Common`
- `UnifiedPlatform.Common`

Only reference `UnifiedPlatform.Models` from the collector if implementation truly needs it. In Phase 2, it probably should not.

### 7.3 Keep the collector lightweight

The collector should not take unnecessary dependencies on:

- EF Core
- SQL access
- Graph
- Azure Storage

It is an HTTP client and a local stateful worker in Phase 2. Keep it that way.

## Workstream 8: Appsettings and Local Setup

### 8.1 Web API appsettings

Add a `NetworkMonitor` section to the Web API appsettings files.

Recommended shape:

```json
{
  "NetworkMonitor": {
    "CollectorBootstrapKey": "",
    "DefaultHeartbeatIntervalSeconds": 60,
    "DefaultOfflineThresholdSeconds": 300,
    "CollectorEndpointsEnabled": true
  }
}
```

### 8.2 Collector appsettings

Add the collector project appsettings files with a clear default local developer setup.

Document exactly which values the developer must change locally:

- `WebApiBaseUrl`
- `BootstrapKey`
- optional `DisplayName`

### 8.3 Local setup documentation

Document these steps for a junior developer:

1. set the same bootstrap key in Web API and collector config
2. start the Web API
3. start the collector from the console
4. verify register succeeds
5. verify heartbeats appear in query results
6. stop the collector and wait for offline threshold expiry
7. verify collector becomes `Offline`

## Workstream 9: Tests

### 9.1 Replace the current service tests

The current test file:

- `server/UnifiedPlatform.Test/WebApi/NetworkMonitor/Services/NetworkMonitorCollectorServiceTests.cs`

is phase-1-specific and should be rewritten.

Delete or replace tests that mention:

- enrollment tokens
- pending/approved enrollment status
- connect/disconnect rows
- superseding pending enrollments

### 9.2 New Web API service test cases

Add tests for:

#### Registration tests

- register creates collector when none exists
- register updates existing collector when identifier already exists
- register requires a valid GUID identifier
- register updates `LastRegistrationUtc`, `LastRegistrationAddress`, and `LastRegistrationVersion`
- register stores the collector-advertised heartbeat interval
- register stores the server default offline threshold

#### Heartbeat tests

- heartbeat for existing collector inserts a heartbeat row
- heartbeat updates collector latest heartbeat fields
- duplicate heartbeat with same `HeartbeatId` does not insert a second row
- duplicate heartbeat still returns success
- heartbeat for unknown collector fails cleanly

#### Presence tests

- collector with no heartbeat is `Unknown`
- collector with recent heartbeat is `Online`
- collector with stale heartbeat is `Offline`
- list endpoint and detail endpoint compute the same status logic

### 9.3 Authorization tests

Add tests for:

- bootstrap key policy succeeds when `X-NetworkMonitor-BootstrapKey` matches config
- bootstrap key policy fails when header is missing
- bootstrap key policy fails when header is wrong
- human query endpoints require NetworkMonitor user/admin policy

### 9.4 Collector project tests

Create tests for:

- identity store creates a state file on first run
- identity store reuses existing GUID on second run
- identity store fails on malformed stored GUID
- collector worker retries registration after transient HTTP failure
- collector worker sends heartbeats on schedule
- typed API client sends the bootstrap header
- typed API client serializes shared DTOs correctly

### 9.5 Integration smoke test checklist

At minimum, validate this manually:

1. start Web API with bootstrap key configured
2. start collector with matching bootstrap key
3. collector creates local GUID file
4. collector registers automatically
5. collector appears in `GET /network-monitor/collectors`
6. repeated heartbeats keep it `Online`
7. stop collector
8. wait longer than `OfflineThresholdSeconds`
9. collector becomes `Offline`

## Workstream 10: Cleanup of Superseded Phase 1 Artifacts

This is mandatory. Do not leave old code in place "just in case."

### 10.1 Delete old view models and request models

Remove the files that are no longer used:

- `CollectorConnectRequestViewModel.cs`
- phase-1-only registration/request response models
- any connection/enrollment-specific DTOs

### 10.2 Remove old service code paths

Delete:

- enrollment token generation
- token hashing logic
- enrollment approval logic
- connect/disconnect connection row management
- connection-state constants
- enrollment-status constants

### 10.3 Remove old generated models after EF regeneration

Delete any generated or partial files for:

- `NetworkMonitorCollectorEnrollment`
- `NetworkMonitorCollectorConnection`

### 10.4 Remove dead tests

Delete obsolete tests instead of marking them ignored.

A Phase 1 test that validates a removed concept should not remain in the repo.

## Recommended Implementation Order

### Slice 1: SQL refactor first

1. update `Collectors.sql`
2. add `CollectorHeartbeats.sql`
3. remove `CollectorEnrollments.sql` and `CollectorConnections.sql`
4. update `UnifiedPlatform.Data.sqlproj`
5. build SQL project

### Slice 2: EF regeneration

1. update `efcpt-config.json`
2. run regeneration script
3. remove stale generated/partial files
4. build solution to catch compile fallout early

### Slice 3: shared contracts + configuration

1. create `UnifiedPlatform.NetworkMonitor.Common`
2. add v1 contracts and header constant
3. add `NetworkMonitorConfig`
4. update `IConfigurationService` and `ConfigurationService`

### Slice 4: Web API refactor

1. add bootstrap auth requirement/handler
2. replace endpoint mapping with new `/agent/register` and `/agent/heartbeat` routes
3. refactor service interface and implementation
4. replace old view model with `CollectorStatusViewModel`
5. remove dead phase-1 code

### Slice 5: collector worker project

1. create collector project
2. wire Program.cs like `UnifiedPlatform.Service`
3. add options + state file logic
4. add API client
5. add heartbeat worker
6. run local console smoke test

### Slice 6: tests and final cleanup

1. rewrite NetworkMonitor service tests
2. add auth tests
3. add collector tests
4. run build/test validation
5. verify no enrollment/connect artifacts remain

## Definition of Done

Phase 2 is complete when all of the following are true:

1. `CollectorEnrollments` and `CollectorConnections` are removed from the source SQL model.
2. `CollectorHeartbeats` exists as an append-only heartbeat log.
3. `Collectors` stores latest registration and heartbeat state rather than phase-1 connection state.
4. EF models regenerate cleanly with no manual edits.
5. `UnifiedPlatform.NetworkMonitor.Common` exists and contains the shared collector wire contracts.
6. `POST /network-monitor/collectors/agent/register` exists and upserts collectors automatically.
7. `POST /network-monitor/collectors/agent/heartbeat` exists and supports dedupe by `HeartbeatId`.
8. old endpoints `/collectors/register` and `/collectors/{collectorIdentifier}/connect` are removed.
9. machine endpoints are protected by `X-NetworkMonitor-BootstrapKey`.
10. human query endpoints return `Online`, `Offline`, or `Unknown` based on the heartbeat freshness rule.
11. the new collector worker can run locally from the console and as a Windows Service.
12. the collector persists its GUID identity in a JSON file under `%ProgramData%`.
13. the collector registers itself automatically on first startup.
14. repeated heartbeats keep the collector online.
15. stopping the collector eventually makes it offline after the configured threshold.
16. superseded Phase 1 DTOs, service code, tests, and generated models are removed.
17. `dotnet build UnifiedPlatform.sln` passes.
18. `dotnet test UnifiedPlatform.sln` passes.
19. the SQL project builds successfully.

## Notes for Phase 3 Handoff

When Phase 2 is complete, the next phase should be able to build on a clean heartbeat-first control plane without revisiting temporary enrollment/connect concepts.

Phase 3 should be able to assume:

- stable collector identity already exists
- collector presence already exists
- shared machine contracts already exist
- machine bootstrap authentication already exists
- query endpoints already show collector status
- later features can extend the collector around a stable register/heartbeat core

Likely next-phase areas:

- config sync
- assignments
- probe execution
- telemetry upload
- command polling
- richer collector diagnostics
- admin workflows
- UI
