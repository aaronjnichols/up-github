# Network Monitor Milestone 1 Implementation Plan

Source architecture: [NETWORK_MONITOR_ARCHITECTURE_PLAN.md](./NETWORK_MONITOR_ARCHITECTURE_PLAN.md)

## Scope

This plan covers **Milestone 1 only**: the pilot-first, site-and-network-focused release for the Unified Platform monorepo.

## Planning Assumptions

- Authentication, portal hosting, and AD group authorization remain inside the existing Unified Platform client and Web API.
- The Unified Platform SQL project remains the control-plane database of record.
- Raw metrics and high-volume telemetry stay out of the main SQL database.
- Milestone 1 includes:
  - office-to-primary-COLO path monitoring
  - 20 manually defined office-to-office paths
  - public internet health per office
  - FortiGate polling
  - Extreme switch polling
  - SMB throughput tests
  - collector health monitoring
  - alerting through Email and Teams
  - six months of retained trends/history
- New network monitor services, including the collector, should align to the repo standard of **.NET 10** (the architecture document references .NET 8, but this repo has already migrated to .NET 10.0 with Central Package Management via `Directory.Packages.props`).

## How the Architecture Should Fit Into Unified Platform

The architecture document assumes a standalone custom platform. Inside this repo, the best fit is:

- **Reuse the existing Angular SPA** for the operator/admin experience.
- **Reuse the existing ASP.NET Core modular monolith** for the control-plane APIs and dashboards.
- **Add a new bounded context** instead of extending Observatory or Notifications directly.
- **Use the existing SQL project only for control-plane state** under a new schema.
- **Introduce dedicated telemetry stores** for metrics and structured events.
- **Introduce dedicated Windows services** for collector execution and central background processing.
- **Follow the current `BaseModule` Web API pattern** for the server module, including `ModuleCode`, `DisplayName`, `RoleTypes`, and module-local authorization policies.
- **Keep human access inside the existing `User`/`Admin` module role model**. Collector access should be implemented with dedicated authorization requirements, not a new module role type.
- **Treat navigation and module security as code + data**. Milestone 1 needs the code changes plus provisioned `dbo.NavigationRoutes` and `dbo.ModuleSecurityGroups` records for each environment.

This preserves the architecture intent while fitting the repo's existing module, routing, auth, and deployment patterns.

## Recommended Solution Shape

### New Server Projects

1. `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\server\UnifiedPlatform.WebApi\Modules\NetworkMonitor`
   
   - Human/admin APIs
   - Collector-facing APIs
   - Dashboard/query APIs
   - Assignment/configuration APIs

2. `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\server\UnifiedPlatform.NetworkMonitor.Service`
   
   - Central background workers
   - Alert evaluation
   - stale collector detection
   - notification routing orchestration
   - rollups/retention jobs
   - command timeout and housekeeping jobs

3. `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\server\UnifiedPlatform.NetworkMonitor.Collector`
   
   - Branch/COLO Windows service
   - Probe runner
   - SMB test runner
   - SNMP poller
   - spooler/uploader
   - command client
   - health agent

4. `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\server\UnifiedPlatform.NetworkMonitor.Common`
   
   - Shared contracts between Web API, service, and collector
   - Config snapshots
   - telemetry DTOs
   - command contracts
   - alert enums/status models

### New Client Module

- `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\client\src\app\modules\networkMonitor`
  - standalone Angular feature module
  - lazy-loaded route at `/network-monitor`
  - AG Grid-backed operational lists
  - ECharts-backed trend visualizations

### New Database Schema

- `NetworkMonitor` schema inside `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\server\UnifiedPlatform.Data`

### New Ops Assets

- `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\scripts\network-monitor`
  - Docker Compose for VictoriaMetrics and PostgreSQL
  - environment templates
  - deployment/readme docs
  - PDQ packaging notes for collectors

### Solution and configuration registration

- add the new server projects to `E:\source\Atwell.UnifiedPlatform.worktrees\features-network-monitor\server\UnifiedPlatform.sln`
- add a `NetworkMonitorConfig` class to `UnifiedPlatform.Common/Configuration/` and expose it as a property on `IConfigurationService` (matching the existing `ProjectLocatorConfig`, `NotificationConfig`, etc. pattern)
- add `NetworkMonitor` sections to `appsettings.json` for both the Web API and service hosts
- keep a repo-owned local bootstrap for VictoriaMetrics + PostgreSQL under `scripts\network-monitor` so developers can stand up the same baseline locally
- define feature flags as boolean properties on `NetworkMonitorConfig` (e.g., `EnrollmentEnabled`, `SnmpPollingEnabled`, `SmbTestsEnabled`, `TeamsDeliveryEnabled`, `SignalRLiveUpdatesEnabled`) — these are evaluated at runtime via `IConfigurationService.NetworkMonitorConfig` and do not require a dedicated feature-flag framework

### Service hosting model

- `UnifiedPlatform.NetworkMonitor.Service` should be a standalone Windows Service using `Host.CreateDefaultBuilder` with `UseWindowsService()`, matching the hosting pattern of `UnifiedPlatform.Service`
- use `BackgroundService`-derived workers for each concern (alert evaluation, stale collector detection, retention/rollup, notification routing orchestration)
- each worker should be independently enable/disable-able via `appsettings.json` under a `Workers` section, matching the existing `UnifiedPlatform.Service` convention
- the service reads control-plane state directly from the shared SQL Server database (same connection string) — it does **not** communicate with the Web API over HTTP
- the service writes metrics to VictoriaMetrics and events to PostgreSQL using the same ingestion abstractions as the Web API
- the service can trigger SignalR broadcasts by inserting into a lightweight coordination table or Azure Storage Queue that the Web API polls, since the service does not host the SignalR hub

### CI/CD pipeline considerations

- add a new `azure-pipelines-network-monitor-service.yml` pipeline for the `UnifiedPlatform.NetworkMonitor.Service` project, following the pattern of `azure-pipelines-service.yml`
- trigger on changes to `server/UnifiedPlatform.NetworkMonitor.Service/**` and `server/UnifiedPlatform.NetworkMonitor.Common/**`
- the Web API module and SQL schema changes deploy through the existing `azure-pipelines.yml` pipeline (API + Database artifacts)
- the collector is packaged separately for PDQ Deploy — add a `scripts/network-monitor/build-collector-package.ps1` script
- add `dotnet format` checks for the new projects to the pipeline
- add `dotnet test` for any new test projects

## Recommended Bounded Contexts

### Keep Inside the New `NetworkMonitor` Domain

- sites/offices
- collectors
- devices
- monitored paths
- SMB tests
- SNMP profiles and credential references
- thresholds and overrides
- alert rules and alert state
- assignment history
- collector commands/results
- dashboard query models

### Reuse Existing Platform Capabilities

- **Windows/AD auth for people** via module roles and `ModuleSecurityGroups`
- **Web API module pattern** via `BaseModule`
- **Navigation** via Angular route registration and `dbo.NavigationRoutes`
- **In-app real-time updates** via the existing SignalR hub
- **Email queueing** via existing notification infrastructure
- **Key Vault-backed configuration** via `IConfigurationService`

### Do Not Reuse as the Primary Domain Model

- `ProjectFolderCreator.Offices`
- `Observatory`
- `Notifications` module tables for alert routing policy

Those modules can be integrated with, but the monitoring domain should own its own schema and workflows.

## Central Backend Design

### 1. Web API Module

Create a `NetworkMonitor` module in the existing modular monolith.

Implementation notes:

- implement `Module : BaseModule`
- set `RootPath => "/network-monitor"`
- set `ModuleCode => "NetworkMonitor"`
- set `DisplayName => "Network Monitor"`
- use `RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin]` for human access
- add a `NetworkMonitorAuthorizationPolicies` class with constants for user, admin, and collector policies
- register authorization handlers and policies in `Initialize()` following the existing pattern (e.g., `policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name])` for human policies, custom `IAuthorizationRequirement` + `AuthorizationHandler` for collector policies)
- register module services as scoped in `Initialize()`
- define endpoint groups as static extension methods on `WebApplication` (e.g., `DashboardEndpoints.AddDashboardEndpoints(app, this)`) following the existing pattern in other modules
- use `UrlExtensions.CombineUrlPath(module.RootPath, "/segment")` for all route paths
- keep collector endpoints grouped under a `/collectors/agent` route segment so machine-policy boundaries stay obvious in code and tests

#### Human/Admin endpoints (Negotiate auth, user/admin policies)

- `GET /network-monitor/dashboard/offices`
- `GET /network-monitor/dashboard/offices/{officeId}`
- `GET /network-monitor/alerts/current`
- `GET /network-monitor/alerts/history`
- `GET /network-monitor/collectors`
- `GET /network-monitor/collectors/{collectorId}`
- `POST /network-monitor/collectors/{collectorId}/approve`
- `POST /network-monitor/collectors/{collectorId}/reject`
- `POST /network-monitor/collectors/{collectorId}/reassign`
- `POST /network-monitor/collectors/{collectorId}/commands`
- `GET /network-monitor/devices`
- `GET /network-monitor/paths`
- `GET /network-monitor/throughput-tests`
- CRUD endpoints for offices, devices, paths, thresholds, notification routes, SNMP profiles, assignments
- maintenance window management

#### Collector agent endpoints (collector key auth, dedicated route segment)

All machine-facing endpoints live under `/network-monitor/collectors/agent` to keep a clear boundary between human and machine authorization policies.

- `POST /network-monitor/collectors/agent/enroll`
- `POST /network-monitor/collectors/agent/heartbeat`
- `GET  /network-monitor/collectors/agent/config`
- `POST /network-monitor/collectors/agent/telemetry`
- `GET  /network-monitor/collectors/agent/commands/next`
- `POST /network-monitor/collectors/agent/commands/{commandId}/result`

Every collector agent request must include `X-Collector-Id`, `X-Collector-Version`, and `X-Config-Version` headers for auditability.

### 2. Auth Model

The current Web API uses Negotiate auth with a fallback policy. Milestone 1 needs a **second auth path** for collectors.

Recommended approach:

- Keep **Negotiate** for all human/admin endpoints.
- Add a **collector auth requirement** for machine endpoints, modeled after the existing ProjectLocator API-key authorization pattern.
- Use a bootstrap flow:
  - installer/collector starts with a one-time enrollment key or bootstrap token
  - admin manually approves the enrollment
  - platform issues a long-lived collector credential reference
  - collector stores the credential securely using Windows DPAPI or cert store
- Design the auth layer so v2 can swap to mTLS without changing endpoint contracts. **Note:** The architecture document specifies mTLS between collectors and the central platform. Milestone 1 defers this in favor of API-key auth (matching the existing ProjectLocator pattern) to reduce deployment complexity. The abstraction should be clean enough that mTLS can be introduced without API changes.
- Do **not** introduce a `Collector` `ModuleRoleType`; the current module-role model is human-facing and should stay that way.
- Make enrollment tokens short-lived and single-use.
- Make long-lived collector credentials individually revocable and rotate them on re-enrollment or suspected compromise.
- Require collector identity, collector version, and config version on every machine call for auditability and supportability.
- Human endpoint handlers should use `ICurrentUserService.GetCurrentUser()` for audit columns, matching the existing platform pattern.

## Control-Plane Data Model in SQL Server

Implement a new `NetworkMonitor` schema in the existing SQL project. This adapts the architecture document's SQL Express recommendation to the Unified Platform reality: we already have a SQL Server database project and generated EF models.

### Core tables

- `NetworkMonitor.Offices`
- `NetworkMonitor.OfficeGroups`
- `NetworkMonitor.Collectors`
- `NetworkMonitor.CollectorEnrollments`
- `NetworkMonitor.CollectorHeartbeats`
- `NetworkMonitor.CollectorAssignments`
- `NetworkMonitor.CollectorCommands`
- `NetworkMonitor.CollectorCommandResults`
- `NetworkMonitor.Devices`
- `NetworkMonitor.DeviceInterfaces`
- `NetworkMonitor.SnmpProfiles`
- `NetworkMonitor.Paths`
- `NetworkMonitor.ThroughputTests`
- `NetworkMonitor.ThresholdProfiles`
- `NetworkMonitor.ThresholdOverrides`
- `NetworkMonitor.NotificationRoutes`
- `NetworkMonitor.AlertStates`
- `NetworkMonitor.AlertHistory`
- `NetworkMonitor.ConfigVersions`
- `NetworkMonitor.TelemetryBatches`
- `NetworkMonitor.MaintenanceWindows`
- `NetworkMonitor.ObjectHealthSnapshots`
- `NetworkMonitor.AssignmentHistory`

### Modeling notes

- Keep **exactly one active owner collector** per monitored object.
- Use audit columns on every table: `CreatedBy NVARCHAR(50)`, `CreatedUTC BIGINT`, `ModifiedBy NVARCHAR(50)`, `ModifiedUTC BIGINT` (all timestamps are UnixTimeMilliseconds per repo convention).
- Use soft deletes (`IsDeleted BIT NOT NULL DEFAULT 0`) where records should be recoverable, matching the existing platform convention. Tables that are append-only logs (e.g., `AlertHistory`, `TelemetryBatches`, `CollectorHeartbeats`) do not need `IsDeleted`.
- Store **Key Vault references**, not raw secrets.
- Store latest/current status in SQL for fast dashboard reads.
- Keep SQL focused on control-plane and latest-state lookups, not high-volume series data.
- Add filtered unique indexes to enforce one active collector assignment per monitored object and one active alert state per alert identity. Filter on `IsDeleted = 0` where soft deletes apply.
- Make collector upload, enrollment approval, and command-result processing idempotent through stable request keys persisted in SQL.
- Version collector config snapshots with a hash/ETag so unchanged config requests can return a lightweight no-change response.
- Use `NVARCHAR` for string columns. Prefer explicit max lengths matching the domain (e.g., `NVARCHAR(100)` for names, `NVARCHAR(255)` for descriptions, `NVARCHAR(MAX)` for JSON payloads).
- Add `CONSTRAINT` names prefixed with the table name for clarity in migration errors (e.g., `PK_Collectors`, `FK_Devices_OfficeId`, `UQ_Collectors_ActiveAssignment`).

### EF model workflow

After SQL changes:

1. update `UnifiedPlatform.Data` (add `.sql` files under `Tables/NetworkMonitor/`)
2. add the new tables to `server/UnifiedPlatform.Models/efcpt-config.json` in the tables array so the scaffolder picks them up
3. rebuild the DACPAC: `msbuild UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj /p:Configuration=Release`
4. regenerate models with `server/scripts/regenerate-ef-models.ps1` (this uses `efcpt` v10.1.1168 and detects DACPAC drift automatically)
5. review generated changes in `UnifiedPlatform.Models/NetworkMonitor/` (schema-based folders and namespaces are enabled)
6. **never manually edit generated model classes** — they are overwritten on each regeneration

## Telemetry Storage Design

### Metrics Store: VictoriaMetrics

Use VictoriaMetrics for:

- latency
- loss
- jitter
- bandwidth
- interface counters
- CPU/memory metrics
- throughput results
- collector health time series

Recommended ingestion pattern for Milestone 1:

- collector uploads batch telemetry to Web API
- Web API validates and normalizes payloads
- a network monitor ingestion service writes metrics to VictoriaMetrics
- SQL gets only summary/latest-state updates needed for dashboards and alert evaluation

### Ingestion contract rules

- collector upload payloads should be versioned and batched
- every batch should include a stable `batchId`, a collector sequence number, and a created-at timestamp
- the Web API should acknowledge accepted batches so the spooler can delete only after durable acceptance
- accept `gzip` and `deflate` `Content-Encoding` on upload payloads for WAN efficiency; ASP.NET Core request decompression middleware handles this transparently — keep server-side normalization centralized

### Metric cardinality guardrails

- prefer stable dimensions such as `officeId`, `collectorId`, `objectType`, `objectId`, `interfaceId`, and `metricType`
- avoid path names, UNC strings, device display names, or usernames as primary time-series labels when stable ids already exist
- keep rollups and dashboard summary projections out of VictoriaMetrics label space when they can be computed in SQL or query-time transforms

### Structured Event Store: PostgreSQL

Use PostgreSQL for:

- collector fault events
- probe execution errors
- upload failures
- command execution results
- device poll warnings/errors
- normalized operational events needed for filtering

Milestone 1 should keep event usage narrow and operational, not full-text log search.

## Collector Design

Create a dedicated Windows service for branch and COLO deployment.

### Collector components

#### Enrollment + config client

- initial enrollment request
- periodic config refresh
- version reporting
- assignment download

#### Probe runner

- ICMP latency/loss/jitter
- TCP reachability
- public internet probes
- office-to-COLO path tests
- office-to-office path tests

#### SMB test runner

- scheduled transfer tests
- Windows-hosted and Nasuni-backed shares
- result classification
- blackout-window support

#### SNMP poller

- FortiGate polling
- Extreme switch polling
- interface state/bandwidth/errors/discards
- CPU/memory and selected hardware metrics

#### Local spooler

- disk-backed durable queue
- survives restarts
- bounded retention
- backpressure metrics exposed to central platform

#### Command client

- outbound long-poll over HTTPS for v1
- refresh config
- run probe now
- repoll device
- pause/resume assignments
- connectivity test

#### Health agent

- heartbeat age
- spool depth
- upload retry count
- disk pressure
- clock skew
- worker failures

### Service identity

- Collectors run as a Windows Service under a **shared domain service account** (per the architecture plan). This account needs:
  - SMB read/write access to monitored file shares for throughput tests
  - network reachability to SNMP-polled devices (FortiGate, Extreme switches)
  - HTTPS outbound to the central Web API
- Milestone 1 uses a single shared service account; future milestones may migrate to group Managed Service Accounts (gMSA) for per-collector identity
- The service account credentials are **not** stored in the collector config — they are the Windows Service logon identity, managed through Group Policy or PDQ Deploy

### Deployment model

- Package via PDQ Deploy.
- Treat collectors as immutable application packages with environment-specific config delivered at install or first enrollment.
- Include version manifest support so the central UI can show upgrade drift.

### Collector operability requirements

- enable Windows Service recovery actions for restart and retry
- emit structured local logs plus Windows Event Log entries for install, auth, upload, and spool failures
- bound spool size with explicit discard/escalation rules when the disk budget is exhausted
- protect stored credentials and config secrets with DPAPI or the certificate store
- preserve the last-known-good config so the collector can survive a bad config rollout

## Alerting and Notification Design

### Alert engine

Run alert evaluation in `UnifiedPlatform.NetworkMonitor.Service`.

Responsibilities:

- fixed-threshold evaluation against configurable global defaults with office-level and object-level overrides (inheritance chain: Global → Office → Device/Path)
- confirmation windows: default **5 minutes** (configurable per threshold profile) — an alert fires only after the condition has been continuously met for the full window duration; a single recovery sample within the window resets the timer
- deduplication: one active alert state per `(ObjectType, ObjectId, MetricType, Severity)` tuple
- state transitions: `OK → Warning → Critical → OK` with timestamps; every transition is logged to `AlertHistory`
- dependency-aware suppression where feasible in v1 (e.g., suppress device alerts when the collector-to-office path is down)
- routing resolution by severity, office, office group, and alert class
- clock skew detection: flag collectors whose reported timestamps deviate by more than 60 seconds from server time and surface this as a Warning-level health alert

### Notification delivery

Reuse the existing notification system where practical.

Recommended Milestone 1 adaptation:

- continue using existing Email queueing through `dbo.Notifications` — insert rows with `Type = 'Email'`, `Status = 'Pending'`, and the appropriate `Subject`/`Body`/`Recipient` fields; the existing `NotificationWorker` in `UnifiedPlatform.Service` will pick them up via its 30-second poll loop
- add a new `Type = 'Teams'` value to the notification entity and extend `NotificationWorker` (or add a dedicated `TeamsNotificationWorker`) to handle it — this keeps a single queue table while separating delivery logic
- store Teams webhook URLs and channel metadata as JSON in `Metadata` on the notification row, or reference them from `NetworkMonitor.NotificationRoutes`
- keep routing policy in `NetworkMonitor.NotificationRoutes` — the network monitor alert engine resolves routes and inserts the correct `dbo.Notifications` rows; it does not call delivery APIs directly
- make the worker-vs-dispatcher decision explicit during foundation work so delivery contracts stay stable
- add dedupe keys so one alert state transition produces at most one outbound message per route/channel — use a composite key of `(AlertStateId, TransitionTimestamp, Channel)` to prevent duplicates on retry

This avoids inventing a second notification queue while still allowing network-monitor-specific routing logic.

### Real-time operator updates

Use the existing SignalR hub for:

- live alert list refresh
- alert status changes
- collector health transitions
- dashboard refresh prompts

Collectors should **not** use SignalR in v1; they should use long-poll HTTPS.

#### Server-side SignalR implementation

- Add a `MainHub.NetworkMonitor.cs` partial class following the existing pattern (`MainHub.TaskTracker.cs`, `MainHub.Whiteboard.cs`)
- Use the existing `IMainHubContext` wrapper to send events from services outside the hub
- Prefix all client method names with `NetworkMonitor_` (e.g., `NetworkMonitor_AlertChanged`, `NetworkMonitor_CollectorStatusChanged`, `NetworkMonitor_DashboardRefresh`)
- Use `Clients.Group()` for office-scoped broadcasts and `Clients.All` for global alerts, not per-user targeting

#### Client-side SignalR implementation

- Create a `NetworkMonitorSignalRService` extending `BaseModuleSignalRService` with prefix `'NetworkMonitor'`
- Use the existing `joinGroup()`/`leaveGroup()` pattern to subscribe to office-scoped events when entering an office detail view
- Wire SignalR events as refresh hints that trigger API re-fetches, not as direct state updates

## Angular UI Plan

Create a dedicated `networkMonitor` feature module.

### Route structure

- `/network-monitor`
- `/network-monitor/offices`
- `/network-monitor/offices/:officeId`
- `/network-monitor/paths`
- `/network-monitor/devices`
- `/network-monitor/collectors`
- `/network-monitor/alerts`
- `/network-monitor/admin`

### Views for Milestone 1

#### Office summary view

Row-oriented status view showing:

- Internet
- Primary COLO Path
- Office-to-Office Paths
- FortiGate
- Switches
- Collector Health

#### Office detail view

- current state cards
- recent trend charts
- active alerts
- assigned devices/paths/tests

#### Operational lists

- collectors
- devices
- paths
- throughput tests
- current alerts
- alert history

#### Admin views

- collector approvals
- manual assignments
- thresholds/overrides
- notification routing
- SNMP profile references

### Client implementation notes

- use **standalone components** exclusively (no NgModules) — this is a strict repo convention
- use `ChangeDetectionStrategy.OnPush` on all components (the app uses zoneless change detection)
- use **signals** and **computed signals** for all view state; avoid RxJS subjects for component state
- use the `inject()` function for dependency injection, not constructor injection
- do not add code comments in client code — repo convention
- use the existing shared `<app-table>` wrapper component (`client/src/app/components/table/table.ts`) for AG Grid tables, which handles theming, dark mode, and standard grid configuration
- use ECharts for trend visuals, following the pattern in `esgDashboard/components/chart-preview/` — initialize with `echarts.init()`, handle theme changes via signal effects, and dispose properly
- add a dedicated `network-monitor.routes.ts` exporting `networkMonitorRoutes` and lazy load it from `client/src/app/app.routes.ts` using `loadChildren: () => import('app/modules/networkMonitor/network-monitor.routes').then(m => m.networkMonitorRoutes)`
- keep route views thin and move table/chart state into dedicated services and signals
- use REST endpoints as the source of truth and SignalR as a refresh hint channel
- create a `NetworkMonitorSignalRService` extending `BaseModuleSignalRService` for real-time events
- add navigation entry through `dbo.NavigationRoutes` — this requires a data provisioning step per environment
- use `<app-icon>` component for all icons (Google Material Icons library)
- follow strict component member ordering: services → inputs → outputs → local variables

## Recommended Implementation Sequence

### Phase 0: Foundation and architecture decisions

- document key decisions (service split, auth approach, storage boundaries, Teams-delivery approach) in a plan document under `docs/plans/` — this repo does not use a formal ADR directory
- create solution entries and project scaffolding for `NetworkMonitor.Common`, `NetworkMonitor.Service`, and `NetworkMonitor.Collector`
- define shared contracts in `UnifiedPlatform.NetworkMonitor.Common`
- stand up the local Docker Compose baseline for VictoriaMetrics and PostgreSQL under `scripts/network-monitor/`
- add `NetworkMonitorConfig` to `UnifiedPlatform.Common` and wire it into `IConfigurationService`
- define initial config sections, feature flags, and telemetry payload versioning (start at v1)
- confirm .NET 10 targeting for all new projects (aligning with repo standard)
- add new projects to the CI pipeline and validate `dotnet build` / `dotnet format` / `dotnet test` pass

### Phase 1: SQL schema and module skeleton

- add `NetworkMonitor` schema to `UnifiedPlatform.Data`
- add core control-plane tables (Offices, Collectors, Devices, Paths, etc.)
- add initial idempotency/config-version tables needed for enrollment and telemetry uploads
- add new tables to `efcpt-config.json` and regenerate EF models
- create Web API module skeleton (`Module : BaseModule`) with user/admin authorization policies
- create endpoint scaffolding with placeholder implementations
- provision environment data:
  - insert `dbo.NavigationRoutes` records for the `/network-monitor` route tree (one row per nav entry per environment)
  - insert `dbo.ModuleSecurityGroups` records mapping `NetworkMonitor` module code + `User`/`Admin` role types to AD security groups (per environment)
  - create a `scripts/network-monitor/provision-environment.sql` seed script for repeatable setup

### Phase 2: Collector lifecycle

- add enrollment, approval, heartbeat, and config endpoints
- implement collector auth requirement
- build collector skeleton with Windows service hosting
- implement local config store and heartbeat loop

### Phase 3: Telemetry ingestion and latest-state model

- build telemetry upload contracts
- write normalized ingestion services
- persist latest object state to SQL
- write metrics to VictoriaMetrics
- write operational events to PostgreSQL
- add upload idempotency, batch acknowledgement, and config-version checks
- add health/status query endpoints

### Phase 4: Path probes and internet health

- implement ICMP/TCP/public internet probes in collector
- wire schedules and assignment ownership
- expose office summary/dashboard APIs
- add first office summary UI

### Phase 5: SMB throughput tests

- implement throughput test definitions and schedules
- add result ingestion and threshold evaluation
- expose path/test detail trends in UI

### Phase 6: SNMP polling

- implement SNMP profile references
- add FortiGate and Extreme polling
- support interface metrics and health rollups
- add device list and device detail UI

### Phase 7: Alerting and notifications

- implement alert evaluation worker
- implement confirmation windows and deduplication
- extend notification delivery with Teams
- finalize whether Teams rides the shared notification worker or a dedicated dispatcher
- add current alerts and alert history UI
- add SignalR refresh events for operators

### Phase 8: Admin operations and pilot hardening

- manual reassignment flows
- command queue and on-demand actions
- stale collector detection and recovery workflow
- retention/downsampling jobs
- collector upgrade/rollback validation
- backup/restore validation for SQL, VictoriaMetrics, and PostgreSQL
- deployment docs and PDQ rollout package
- pilot acceptance testing with 5 offices + COLO collectors

## Testing and Validation Plan

### Server (MSTest + Moq, matching existing `UnifiedPlatform.Test`)

- add a `UnifiedPlatform.NetworkMonitor.Test` project (or extend `UnifiedPlatform.Test`) with coverage for:
  - authorization handlers (collector key validation, user/admin policy evaluation)
  - enrollment and approval workflows
  - assignment rules (one-active-owner invariant)
  - alert evaluation logic (threshold comparison, confirmation window timing, deduplication)
  - routing resolution (severity × office × class → notification routes)
  - latest-state query services
  - telemetry batch idempotency (duplicate batchId handling)
  - config version ETag/hash generation

### Collector (MSTest)

- unit tests for:
  - spooler durability (write → restart → resume)
  - schedule evaluation (next-run calculation, blackout windows)
  - command execution (happy path, timeout, retry)
  - probe result normalization
  - SNMP parser logic (FortiGate and Extreme response parsing)

### Client (Vitest, matching repo convention)

- unit tests for:
  - dashboard view components (signal state, data binding)
  - alert list filtering and sorting
  - admin assignment flows
  - service adapters and error handling
  - SignalR refresh-hint integration

### Integration/smoke tests

- approved collector can enroll, heartbeat, fetch config, and upload telemetry
- collector outage surfaces in dashboard and alert engine
- alert notifications can send Email and Teams
- reassignment does not require rediscovery
- six-month retention policies can be validated in telemetry stores

### Contract and resiliency tests

- repeated telemetry batch uploads with the same `batchId` do not create duplicate metrics, events, or alerts
- collector restart with a non-empty spool resumes uploads without losing ordering or duplicating accepted batches
- config download returns no-change when the collector already has the active config version
- command polling and command-result submission are safe to retry after transient HTTP failures

### Operational validation

- local Docker Compose stack can support the pilot dev/test workflow
- service health, collector queue depth, and ingestion failures are observable from central dashboards/logs
- Teams-delivery failure paths do not block Email delivery for the same alert transition

## Key Design Decisions

### 1. Use the existing Unified Platform SQL database for control plane

The original architecture proposed SQL Server Express. In this repo, the right adaptation is a new schema in the existing SQL project so that EF regeneration, deployment, and backup practices stay consistent.

### 2. Keep raw telemetry out of SQL

This is non-negotiable for Milestone 1. SQL should store configuration, assignments, alert state, and latest snapshots only.

### 3. Build a dedicated monitoring domain, not an Observatory extension

Observatory tracks portal activity. Network monitoring needs machine auth, device models, time-series metrics, and alerting workflows. It should be its own module.

### 4. Add a dedicated central worker service instead of overloading `UnifiedPlatform.Service`

The monitoring workload has different cadence, dependencies, and failure modes. Isolating it will simplify deployment, scaling, and troubleshooting.

### 5. Start with long-poll collector commands

This is the smallest reliable implementation that satisfies the architecture plan and avoids inbound connectivity to branch collectors.

### 6. Deviate from mTLS to API-key auth for Milestone 1

The architecture plan specifies mTLS between collectors and the central platform. API-key auth (modeled on the ProjectLocator pattern) is simpler to deploy through PDQ and does not require certificate infrastructure. The endpoint contract is designed so mTLS can be layered in without API changes.

### 7. Start with SQL schema and module skeleton, not collector-first

The architecture plan recommends building the collector service framework first. Inside the Unified Platform monorepo, the schema, EF models, and Web API module are prerequisites for any collector interaction, so the implementation sequence starts with those.

## Operational readiness requirements

- structured logging and correlation ids across collector, Web API, and background services
- health checks and dashboards for the ingest path, worker loops, VictoriaMetrics, PostgreSQL, and collector backlog
- documented backup/restore expectations for SQL Server, VictoriaMetrics, and PostgreSQL
- a pilot runbook covering enrollment approval, credential rotation, collector reassignment, and stuck-batch recovery

## Risks and Mitigations

### Risk: second auth model inside Web API adds complexity

Mitigation:

- mirror the existing ProjectLocator API-key policy pattern first
- isolate collector auth to network-monitor endpoints
- keep a clean abstraction for future mTLS

### Risk: Teams support crosses the shared notification subsystem

Mitigation:

- extend notification contracts in a backwards-compatible way
- keep Teams metadata JSON-driven
- gate the new channel behind config flags

### Risk: telemetry-store operational overhead

Mitigation:

- ship a repo-owned Docker Compose baseline
- document backup/retention defaults
- keep VictoriaMetrics and PostgreSQL behind ingestion abstractions

### Risk: SNMP variability across devices

Mitigation:

- limit Milestone 1 to FortiGate and Extreme-specific polling profiles
- normalize only the metrics needed for pilot dashboards and alerts

## Milestone 1 Definition of Done

Milestone 1 is complete when the Unified Platform can:

- onboard and manually approve collectors
- assign offices, devices, paths, and tests to exactly one active collector
- collect and display path, internet, SMB, and SNMP health for the pilot scope
- retain metrics in VictoriaMetrics and operational events in PostgreSQL
- evaluate fixed thresholds with confirmation windows
- route Warning/Critical alerts to Email and Teams
- display office summary, lists, current alerts, alert history, and recent trends in the Angular app
- version and hash collector configs so unchanged config pulls are lightweight
- process telemetry uploads idempotently so collector or service restarts do not create duplicate alerts
- support manual collector reassignment without rediscovery
- ship pilot deployment, backup, rollback, and credential-rotation documentation
