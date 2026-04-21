# Network Monitor Collector MSI Detailed Implementation Plan

Parent plan:

- [NETWORK_MONITOR_COLLECTOR_MSI_PACKAGING_PLAN.md](./NETWORK_MONITOR_COLLECTOR_MSI_PACKAGING_PLAN.md)

## Purpose

This document expands the packaging summary into a current-state-aware, file-by-file implementation plan for the existing branch.

It is written so a junior developer can execute the work in order without making design decisions on the fly.

This plan covers:

- collector runtime changes needed for install-time configuration
- server changes needed to support the bootstrap-to-long-lived-token flow described in the packaging summary
- WiX-based MSI creation
- Azure Pipeline changes
- required tests, manual validation, and rollout checks

This is a **server-only** effort. No Angular/client changes are required.

## Current Branch Baseline

Before making changes, assume the repository already has the following behavior:

### Collector project today

Current collector project:

- `server/UnifiedPlatform.NetworkMonitor.Collector/UnifiedPlatform.NetworkMonitor.Collector.csproj`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Program.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/appsettings.json`
- `server/UnifiedPlatform.NetworkMonitor.Collector/appsettings.Development.json`

Current behavior:

- uses `Host.CreateApplicationBuilder(...)`
- runs as a Windows Service via `AddWindowsService(...)`
- uses `appsettings.json` in the repo as its primary config
- stores only `collectorIdentifier` in `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\collector-state.json`
- sends the bootstrap key header on every collector API request
- writes a startup fallback file into `AppContext.BaseDirectory`, which will not be writable after installation to `Program Files`
- does **not** currently load an installed override file from ProgramData
- does **not** currently write rolling file logs to ProgramData

### Shared contracts today

Current contracts live in:

- `server/UnifiedPlatform.NetworkMonitor.Common/Contracts/V1/*`

Current machine auth contract:

- `X-NetworkMonitor-BootstrapKey` exists as `NetworkMonitorHeaderNames.BootstrapKey`
- register and heartbeat currently both rely on the bootstrap key model
- no collector token contract exists yet

### Web API today

Current Network Monitor module files:

- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Module.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Endpoints/CollectorEndpoints.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Security/NetworkMonitorBootstrapKeyRequirement.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Services/INetworkMonitorCollectorService.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Services/NetworkMonitorCollectorService.cs`

Current behavior:

- `/network-monitor/collectors/agent/register` requires the bootstrap key policy
- `/network-monitor/collectors/agent/heartbeat` also requires the bootstrap key policy
- registration upserts a collector row
- heartbeat logs dedupe-safe heartbeat rows
- there is no long-lived collector auth token yet

### Database today

Current collector table source:

- `server/UnifiedPlatform.Data/Tables/NetworkMonitor/Collectors.sql`

Current collector table stores:

- identity, display data, registration metadata, heartbeat metadata, interval values
- no server-issued collector auth token or token hash

### Tests today

Collector tests already exist in:

- `server/UnifiedPlatform.Test/NetworkMonitorCollector/CollectorIdentityStoreTests.cs`
- `server/UnifiedPlatform.Test/NetworkMonitorCollector/NetworkMonitorApiClientTests.cs`
- `server/UnifiedPlatform.Test/WebApi/NetworkMonitor/Endpoints/CollectorEndpointsTests.cs`
- `server/UnifiedPlatform.Test/WebApi/NetworkMonitor/Services/NetworkMonitorCollectorServiceTests.cs`

### Packaging and pipeline today

Current state:

- no installer project exists yet
- no collector MSI pipeline exists yet
- existing service pipeline pattern is in `azure-pipelines-service.yml`

## Locked Requirements From the Summary Plan

Treat the following as already decided:

1. Use a **WiX v5 SDK** installer project under `server/`.
2. Publish the collector as **self-contained `win-x64`**.
3. Install per-machine to `%ProgramFiles%\Atwell\UnifiedPlatform\NetworkMonitorCollector`.
4. Store mutable installed configuration in `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\appsettings.installed.json`.
5. Keep repo `appsettings.json` as the immutable packaged baseline.
6. Preserve `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector` across upgrades and uninstall.
7. Install and manage the Windows Service from the MSI.
8. PDQ passes install properties via public MSI properties.
9. Fresh install requires `WEBAPIBASEURL` and `BOOTSTRAPKEY`.
10. Reinstall or upgrade without those properties must preserve existing values when the override file already exists.
11. The collector must exchange `BOOTSTRAPKEY` for a long-lived token on first registration and then use the token on later starts.
12. Installed logging must go to `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\logs`.
13. Use a dedicated collector pipeline that outputs an MSI artifact suitable for PDQ.
14. Versioning is `Major.Minor.BuildId`, where major/minor come from repo-owned `version.props`.

## Additional Implementation Decisions This Detailed Plan Locks In

The summary plan leaves a few engineering details implicit. This document makes those details explicit so implementation is deterministic.

### 1. How to realize the “long-lived token” requirement

Implement the long-lived token as a **server-generated random token whose SHA-256 hash is stored in SQL**.

Why this choice:

- it avoids introducing JWT/Data Protection complexity
- it does not require a new server signing secret
- the server can invalidate and rotate tokens per collector if needed later
- the collector can store the plaintext token locally in `collector-state.json`

Required SQL additions on `NetworkMonitor.Collectors`:

- `CollectorAuthTokenHash` `NVARCHAR(64)` NULL
- `CollectorAuthTokenIssuedUtc` `BIGINT` NULL

Do **not** store the plaintext token in SQL.

### 2. How heartbeat auth will work

Use two machine auth mechanisms:

- `register` uses `X-NetworkMonitor-BootstrapKey`
- `heartbeat` uses a new header `X-NetworkMonitor-CollectorToken`

Implementation detail:

- keep the register endpoint behind the existing bootstrap-key authorization policy
- remove the bootstrap-key authorization requirement from the heartbeat endpoint
- validate the collector token inside the heartbeat endpoint/service path and return `401 Unauthorized` when missing or invalid

This is simpler than trying to read the JSON body inside an ASP.NET authorization handler before model binding.

### 3. How installed config persistence will work

The MSI will create or update `appsettings.installed.json` by using a **C# custom action assembly** rather than trying to manipulate JSON with MSI tables alone.

Why this choice:

- JSON merge/preserve logic is conditional
- the installer must compare old and new `WEBAPIBASEURL`
- the installer must preserve omitted values during upgrade
- the installer must optionally clear `collector-state.json`

### 4. What the collector state file will contain after this work

Expand `collector-state.json` to include:

- `collectorIdentifier`
- `collectorToken`
- `collectorTokenIssuedUtc`

`collectorToken` is nullable. A first-run machine will not have it until registration succeeds.

### 5. Config precedence order

The collector must use this config precedence order:

1. repo `appsettings.json`
2. repo `appsettings.{Environment}.json`
3. user secrets for local development
4. ProgramData `appsettings.installed.json`
5. environment variables
6. command-line arguments

This preserves local dev flexibility while ensuring installed overrides win over packaged JSON.

## Deliverables

By the end of the work, the branch must contain all of the following:

### New projects/files

- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/UnifiedPlatform.NetworkMonitor.Collector.Installer.csproj`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/version.props`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/*.wxs` authoring files
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer.CustomActions/`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer.CustomActions/UnifiedPlatform.NetworkMonitor.Collector.Installer.CustomActions.csproj`
- `azure-pipelines-network-monitor-collector.yml`

### Collector code changes

- ProgramData installed override loading
- rolling file logging to ProgramData
- state file expanded to store token
- bootstrap-only-on-register logic
- token-on-heartbeat logic
- startup error fallback moved out of Program Files

### Web API and contract changes

- registration returns a collector token
- heartbeat validates collector token
- collector token hash stored server-side
- tests updated for new auth flow

### Database/model changes

- collector auth token hash columns added to SQL project
- EF models regenerated after SQL changes

### Validation artifacts

- updated unit tests
- successful local collector publish + MSI build
- successful `dotnet build` and `dotnet test`
- successful installer artifact publication in CI

## Implementation Sequence

Do the work in the order below. Do **not** jump ahead to installer authoring before the runtime and server contracts are settled.

---

## Phase 0 – Prep and branch hygiene

### Step 0.1 – Confirm affected files before editing

Read these files first:

- `docs/plans/NETWORK_MONITOR_COLLECTOR_MSI_PACKAGING_PLAN.md`
- `server/AGENTS.md`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Program.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/appsettings.json`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/CollectorIdentityStore.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/NetworkMonitorApiClient.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Workers/CollectorHeartbeatWorker.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Endpoints/CollectorEndpoints.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Services/NetworkMonitorCollectorService.cs`
- `server/UnifiedPlatform.Data/Tables/NetworkMonitor/Collectors.sql`
- `azure-pipelines-service.yml`

### Step 0.2 – Keep scope under control

Do **not** add any of the following in this task:

- code signing
- Windows Event Log integration
- client UI work
- deployment scripts outside the new pipeline
- secret rotation tooling
- new admin screens

---

## Phase 1 – Refactor collector runtime for installed configuration and logging

### Goal

Make the collector capable of running correctly from `Program Files` with mutable settings and logs stored in `ProgramData`.

### Files to edit

- `server/Directory.Packages.props`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Program.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/appsettings.json`
- `server/UnifiedPlatform.NetworkMonitor.Collector/appsettings.Development.json`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Configuration/NetworkMonitorCollectorOptions.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Configuration/CollectorStateOptions.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Models/CollectorLocalState.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/ICollectorIdentityStore.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/CollectorIdentityStore.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/INetworkMonitorApiClient.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Services/NetworkMonitorApiClient.cs`
- `server/UnifiedPlatform.NetworkMonitor.Collector/Workers/CollectorHeartbeatWorker.cs`
- `server/UnifiedPlatform.Test/NetworkMonitorCollector/CollectorIdentityStoreTests.cs`
- `server/UnifiedPlatform.Test/NetworkMonitorCollector/NetworkMonitorApiClientTests.cs`

### Step 1.1 – Add required logging packages through central package management

Update `server/Directory.Packages.props` with the Serilog packages required by the worker service.

Use package references for:

- `Serilog.Extensions.Hosting`
- `Serilog.Settings.Configuration`
- `Serilog.Sinks.File`

Then add the corresponding `<PackageReference Include="..." />` entries to `UnifiedPlatform.NetworkMonitor.Collector.csproj`.

Do not hardcode versions in the project file because the repo uses central package management.

### Step 1.2 – Expand collector options to describe installed config and log locations

Add explicit option properties for:

- installed override file path
- log directory
- optional startup error file path if you want it separate from the log sink

Keep `StateDirectory` because it is already used.

Recommended defaults:

- `StateDirectory = %ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector`
- `InstalledSettingsFilePath = %ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\appsettings.installed.json`
- `LogDirectory = %ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\logs`

Do not move these paths into the install directory under `Program Files`.

### Step 1.3 – Change config loading order in `Program.cs`

Refactor startup so config sources are added in the precedence order locked above.

Implementation requirements:

- keep `ContentRootPath = AppContext.BaseDirectory`
- continue to load packaged JSON from the application folder
- load the optional ProgramData override JSON after repo JSON and development JSON
- ensure environment variables and command-line args can still override the installed file
- do not require the override file to exist

Practical implementation guidance:

- do not assume the default builder order already matches the desired order
- make the source order explicit in code so future developers can see it immediately

### Step 1.4 – Replace Event Log-first logging with ProgramData rolling file logging

Add Serilog as the primary logger.

Requirements:

- write to `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\logs\collector-.log`
- use rolling files
- ensure the log directory is created before the logger is initialized
- keep console logging for local interactive development if convenient
- Windows Event Log integration is out of scope for v1, so remove the EventLog-specific setup from `Program.cs`

If Application Insights registration already exists, it may remain as an additional telemetry path, but file logging is the required persistent local diagnostic sink.

### Step 1.5 – Move early-startup failure output out of `AppContext.BaseDirectory`

Today the catch block attempts to write `startup_error.txt` to the app directory.

That is not valid once the app is installed to `Program Files`.

Change this behavior so the fallback file, if still used, is written under ProgramData instead.

Recommended path:

- `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\startup-error.txt`

### Step 1.6 – Expand the local state model

Update `CollectorLocalState` so it can store:

- `CollectorIdentifier`
- `CollectorToken`
- `CollectorTokenIssuedUtc`

Keep property names JSON-friendly and stable.

### Step 1.7 – Refactor `CollectorIdentityStore` into a full local state store

Right now `CollectorIdentityStore` only creates/reads the collector identifier.

Refactor it so it can:

- return the normalized state directory/file paths
- load the full local state object
- create state if missing
- save updated token values after registration
- clear the stored token without deleting the collector identifier
- preserve the collector identifier when only the token changes

Recommended public methods:

- `GetStateOptions()`
- `GetOrCreateStateAsync(...)`
- `SaveStateAsync(...)`
- `ClearCollectorTokenAsync(...)`

You may keep a convenience method for `GetOrCreateCollectorIdentifierAsync(...)` if tests still benefit from it, but the worker should migrate to the full-state API.

### Step 1.8 – Split API client behavior into register-vs-heartbeat auth

Refactor `NetworkMonitorApiClient` so:

- registration requests send `X-NetworkMonitor-BootstrapKey`
- heartbeat requests send `X-NetworkMonitor-CollectorToken`
- heartbeat requests do **not** send the bootstrap key

This likely means:

- changing the client method signatures
- adding a token parameter to heartbeat sends
- updating tests to assert the correct headers per request type

### Step 1.9 – Refactor the worker to bootstrap once and then use the stored token

Update `CollectorHeartbeatWorker` to use the new state model.

Required runtime flow:

1. load or create local state
2. if `CollectorToken` is missing, call register using the bootstrap key
3. save the returned token to `collector-state.json`
4. send heartbeats using the token
5. if heartbeat returns `401 Unauthorized`, clear the token locally, re-register with bootstrap key, save the new token, then continue
6. if registration or heartbeat fails for other reasons, keep the retry/backoff behavior

Important:

- do not regenerate the collector identifier when recovering from token problems
- do not clear the whole state file when only the token is invalid
- keep Unix timestamps in milliseconds

### Step 1.10 – Update collector config files

Update `appsettings.json` and `appsettings.Development.json` so they include the new option fields.

Development config should still be usable for local debugging, including a development bootstrap key.

### Step 1.11 – Update collector unit tests

Expand or replace tests so they cover:

- state file creation with identifier only on first creation
- token persistence after save
- token clearing without changing collector identifier
- invalid state file handling
- register request sends bootstrap header only
- heartbeat request sends collector token header only
- no heartbeat request sends the bootstrap header

### Phase 1 stop condition

Do not move on until these commands pass:

```powershell
Set-Location server
dotnet build UnifiedPlatform.NetworkMonitor.Collector\UnifiedPlatform.NetworkMonitor.Collector.csproj
dotnet test UnifiedPlatform.Test\UnifiedPlatform.Test.csproj --filter "NetworkMonitorCollector"
```

---

## Phase 2 – Add server-side long-lived collector token support

### Goal

Make the Web API issue a long-lived collector token at registration time and require that token for heartbeats.

### Files to edit

- `server/UnifiedPlatform.Data/Tables/NetworkMonitor/Collectors.sql`
- `server/UnifiedPlatform.Data/UnifiedPlatform.Data.sqlproj`
- `server/UnifiedPlatform.Models/*` generated files after regeneration
- `server/UnifiedPlatform.NetworkMonitor.Common/Contracts/V1/NetworkMonitorHeaderNames.cs`
- `server/UnifiedPlatform.NetworkMonitor.Common/Contracts/V1/CollectorRegistrationResponse.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Endpoints/CollectorEndpoints.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Module.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Services/INetworkMonitorCollectorService.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Services/NetworkMonitorCollectorService.cs`
- `server/UnifiedPlatform.Test/WebApi/NetworkMonitor/Endpoints/CollectorEndpointsTests.cs`
- `server/UnifiedPlatform.Test/WebApi/NetworkMonitor/Services/NetworkMonitorCollectorServiceTests.cs`

### New files to add

- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Services/ICollectorTokenService.cs`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/Services/CollectorTokenService.cs`

If you prefer to keep token helpers inside `NetworkMonitorCollectorService`, that is acceptable, but a dedicated service is cleaner and easier to unit test.

### Step 2.1 – Add SQL columns for token storage

Edit `Collectors.sql` and add:

- `CollectorAuthTokenHash` `NVARCHAR(64)` NULL
- `CollectorAuthTokenIssuedUtc` `BIGINT` NULL

Do not add a plaintext token column.

After SQL changes, update the SQL project if needed and regenerate the EF models using the repo-approved workflow.

### Step 2.2 – Regenerate EF models

After the SQL change is committed locally, regenerate models from the SQL project.

Use the repo-standard workflow from `server/AGENTS.md`:

```powershell
Set-Location server
.\scripts\regenerate-ef-models.ps1
```

Then review the generated changes in `server/UnifiedPlatform.Models`.

Do not hand-edit generated model files.

### Step 2.3 – Extend shared contracts

Add a new header constant:

- `NetworkMonitorHeaderNames.CollectorToken = "X-NetworkMonitor-CollectorToken"`

Extend `CollectorRegistrationResponse` so the register response includes the issued token.

Recommended response field names:

- `CollectorToken`
- `CollectorTokenIssuedUtc`

Do not add the token to `CollectorHeartbeatResponse`.

### Step 2.4 – Add a token generation/validation service

Implement a service responsible for:

- generating a high-entropy collector token
- hashing it with SHA-256 to a lowercase hex string
- comparing a presented token against a stored hash

Recommended behavior:

- token generation uses cryptographically secure random bytes
- token is encoded as URL-safe base64 or hex
- hashing implementation is deterministic and unit-testable

### Step 2.5 – Update registration behavior

Modify `RegisterCollectorAgentAsync(...)` so it:

- upserts the collector as it does today
- generates a brand-new collector token on every successful registration
- stores the token hash and issued timestamp on the collector row
- returns the plaintext token in the registration response

This gives the collector a clean recovery path any time it re-registers.

### Step 2.6 – Update heartbeat behavior to require the collector token

Change the heartbeat flow so the endpoint/service receives the token header and validates it.

Implementation details:

- read the header from `HttpContext.Request.Headers[NetworkMonitorHeaderNames.CollectorToken]`
- pass the token string into the service method
- service finds the collector by `CollectorIdentifier`
- if collector does not exist, return `404 Not Found`
- if token is missing or does not match the stored hash, return `401 Unauthorized`
- if token is valid, continue with normal dedupe and heartbeat persistence

### Step 2.7 – Adjust endpoint authorization shape

Update `CollectorEndpoints.cs` and `Module.cs` so:

- `register` remains in the bootstrap-protected machine group
- `heartbeat` is no longer protected by the bootstrap-key policy
- `heartbeat` explicitly returns `401 Unauthorized` for invalid tokens

A clean structure is:

- keep `/collectors/agent/register` inside the policy-protected group
- map `/collectors/agent/heartbeat` separately without the bootstrap policy
- validate the collector token in the endpoint/service path

### Step 2.8 – Update endpoint/service signatures

Update interfaces and implementations so the service method for heartbeat can receive the presented token.

Recommended shape:

- `RecordHeartbeatAsync(request, collectorToken, remoteAddress, cancellationToken)`

### Step 2.9 – Add and update tests

Update Web API tests so they cover:

- register returns a token and stores only the hash
- a second register rotates the token hash
- heartbeat with missing token returns unauthorized
- heartbeat with wrong token returns unauthorized
- heartbeat with correct token succeeds
- duplicate heartbeat with correct token still dedupes to one row
- collector query endpoints remain unchanged for normal user/admin callers

### Phase 2 stop condition

Do not move on until these commands pass:

```powershell
Set-Location server
dotnet build UnifiedPlatform.sln
dotnet test UnifiedPlatform.Test\UnifiedPlatform.Test.csproj --filter "NetworkMonitor"
```

---

## Phase 3 – Create the WiX installer and custom actions

### Goal

Create an MSI that installs the collector service, writes/upgrades installed config in ProgramData, preserves ProgramData on uninstall, and builds directly from the collector publish output.

### New projects/files to add

Create these new directories under `server/`:

- `UnifiedPlatform.NetworkMonitor.Collector.Installer`
- `UnifiedPlatform.NetworkMonitor.Collector.Installer.CustomActions`

Recommended file layout:

- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/UnifiedPlatform.NetworkMonitor.Collector.Installer.csproj`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/version.props`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/Product.wxs`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/Directories.wxs`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/Files.wxs`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/Properties.wxs`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/Package.wxs` if you prefer to split authoring further
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer.CustomActions/UnifiedPlatform.NetworkMonitor.Collector.Installer.CustomActions.csproj`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer.CustomActions/ConfigCustomActions.cs`

Also add both projects to `server/UnifiedPlatform.sln`.

### Step 3.1 – Create `version.props`

Add `version.props` with exactly two committed values:

- `<MajorVersion>`
- `<MinorVersion>`

Do not put the build number in source control.

The pipeline will provide the third version segment.

### Step 3.2 – Create the installer project shell

Create a WiX SDK-style project that:

- consumes a passed-in collector publish directory
- includes the WiX authoring files listed above
- outputs one MSI
- accepts an injected product version and upgrade code

Lock these product-level constants early and do not change them after the first committed installer:

- product name: `Atwell Unified Platform Network Monitor Collector`
- manufacturer: `Atwell`
- stable `UpgradeCode`
- platform: x64
- install scope: per-machine

### Step 3.3 – Define public MSI properties

Author these public properties:

- `WEBAPIBASEURL`
- `BOOTSTRAPKEY`
- `DISPLAYNAME`
- `COLLECTOR_ALREADY_CONFIGURED`

Also define internal properties for the custom action workflow, for example:

- existing config path
- existing values read from disk
- final merged values to write
- a flag indicating whether `collector-state.json` must be cleared

Use uppercase names for any property that must flow into deferred custom actions.

### Step 3.4 – Detect prior configuration by probing the override file

Implement the probe for:

- `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\appsettings.installed.json`

Set `COLLECTOR_ALREADY_CONFIGURED` when the file exists.

Then add launch conditions so:

- fresh install requires non-empty `WEBAPIBASEURL`
- fresh install requires non-empty `BOOTSTRAPKEY`
- reinstall/upgrade with `COLLECTOR_ALREADY_CONFIGURED` does not require either property

### Step 3.5 – Harvest the collector publish output correctly

The collector publish output will contain many files.

Author the installer so it:

- harvests all ordinary publish output files into `INSTALLFOLDER`
- excludes the main collector executable from the generic harvest
- authors the collector executable explicitly in its own component so it can carry `ServiceInstall` and `ServiceControl`

This is important because the service executable cannot be treated like an anonymous harvested file.

### Step 3.6 – Author install directories

Use these directories:

- install folder: `%ProgramFiles%\Atwell\UnifiedPlatform\NetworkMonitorCollector`
- mutable data folder: `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector`

Installer ownership rules:

- binaries are MSI-owned and removed on uninstall
- ProgramData files created by custom action are intentionally not MSI-owned and are preserved on uninstall

### Step 3.7 – Author the Windows Service install behavior

The MSI must:

- install service name `UnifiedPlatformNetworkMonitorCollector`
- set display name `Unified Platform Network Monitor Collector`
- set startup type `Automatic`
- start the service after install
- stop the service during upgrade before replacing binaries
- restart it after upgrade
- remove the service on uninstall

Do not configure service credentials in the MSI.

PDQ or the operator remains responsible for assigning the service logon identity.

### Step 3.8 – Build the custom action assembly

Create a small C# custom action assembly whose only responsibility is ProgramData config/state file management.

It must do all of the following:

1. compute the ProgramData paths
2. create the ProgramData directory if missing
3. read the existing `appsettings.installed.json` if present
4. merge MSI properties with existing JSON values
5. write the final JSON file
6. compare old and new `WEBAPIBASEURL`
7. delete `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\collector-state.json` only when the supplied new base URL differs from the existing one
8. preserve all ProgramData content on uninstall

### Step 3.9 – Lock the override JSON schema

The override file should contain only the mutable collector settings that MSI owns.

Recommended JSON shape:

```json
{
  "NetworkMonitorCollector": {
    "WebApiBaseUrl": "https://server.example/api",
    "BootstrapKey": "...",
    "DisplayName": "Collector A"
  }
}
```

Do not write immutable values such as `StateDirectory`, `InstalledSettingsFilePath`, or `LogDirectory` into the override file unless there is a real future need.

### Step 3.10 – Define exact property merge rules

The custom action must apply these rules exactly:

#### Fresh install, no existing override file

- require `WEBAPIBASEURL`
- require `BOOTSTRAPKEY`
- `DISPLAYNAME` is optional
- create `appsettings.installed.json` with the supplied values

#### Upgrade or reinstall, existing override file present

- if `WEBAPIBASEURL` is omitted, preserve the existing value
- if `BOOTSTRAPKEY` is omitted, preserve the existing value
- if `DISPLAYNAME` is omitted, preserve the existing value
- if `WEBAPIBASEURL` is supplied and differs from the existing value, overwrite it and clear `collector-state.json`
- if `WEBAPIBASEURL` is supplied and is the same value after normalization, overwrite nothing in state
- if `BOOTSTRAPKEY` is supplied, overwrite the stored bootstrap key in the override file
- if only `BOOTSTRAPKEY` changes, do **not** clear `collector-state.json`

### Step 3.11 – Normalize values before comparing or writing

Before comparing URLs, normalize them consistently.

At minimum:

- trim whitespace
- trim trailing slash

For all string MSI properties:

- trim leading/trailing whitespace
- treat empty strings as missing values

### Step 3.12 – Sequence the custom actions correctly

Sequence the custom actions so they run after property resolution but before the service starts.

Required behavior:

- existing config is read before deciding the merged values
- final override JSON is written before the installed service starts
- state clearing, when required, happens before service start
- uninstall skips config/state deletion logic except for normal MSI-owned service/binary removal

### Step 3.13 – Keep ProgramData on uninstall

Do **not** schedule any uninstall custom action that deletes:

- `appsettings.installed.json`
- `collector-state.json`
- `logs\*`
- the ProgramData folder

### Step 3.14 – Build locally from published collector output

Local build workflow must be exactly this:

```powershell
Set-Location server
dotnet publish UnifiedPlatform.NetworkMonitor.Collector\UnifiedPlatform.NetworkMonitor.Collector.csproj -c Release -r win-x64 --self-contained true
# then build the installer project, passing the publish folder and version properties
```

The installer project should accept a publish directory property so local builds and CI builds use the same flow.

### Step 3.15 – Add installer build verification notes to the repo

Add a short README or comment-free markdown note inside the installer folder that tells future developers:

- where `version.props` lives
- how to build the collector publish output
- how to build the MSI locally
- which MSI properties PDQ is expected to supply

### Phase 3 stop condition

Do not move on until you can run a local install build end-to-end:

```powershell
Set-Location server
dotnet publish UnifiedPlatform.NetworkMonitor.Collector\UnifiedPlatform.NetworkMonitor.Collector.csproj -c Release -r win-x64 --self-contained true
# build installer with the publish directory and a test version like 0.1.12345
```

The result must be a single MSI file.

---

## Phase 4 – Add the dedicated Azure Pipeline

### Goal

Create a dedicated pipeline that builds and publishes the MSI artifact for PDQ.

### New file to add

- `azure-pipelines-network-monitor-collector.yml`

### Step 4.1 – Model the new pipeline after `azure-pipelines-service.yml`

Reuse the general repo style:

- `UseDotNet@2` for .NET 10 SDK
- Windows agent pool
- PowerShell-friendly paths
- publish build artifacts at the end

### Step 4.2 – Configure triggers

Trigger on changes to:

- `server/UnifiedPlatform.NetworkMonitor.Collector/**`
- `server/UnifiedPlatform.NetworkMonitor.Common/**`
- `server/UnifiedPlatform.WebApi/Modules/NetworkMonitor/**`
- `server/UnifiedPlatform.Data/Tables/NetworkMonitor/**`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer/**`
- `server/UnifiedPlatform.NetworkMonitor.Collector.Installer.CustomActions/**`
- `server/Directory.Packages.props`
- `server/UnifiedPlatform.sln`
- `azure-pipelines-network-monitor-collector.yml`

If you decide that other shared server code is now required for the collector build, add those paths explicitly.

### Step 4.3 – Define pipeline steps

The pipeline must perform these steps in this order:

1. install NuGet tooling if needed
2. install .NET 10 SDK
3. restore/build the server solution
4. run focused server tests relevant to Network Monitor and collector runtime
5. publish the collector self-contained `win-x64` output to a deterministic staging folder
6. read `version.props`
7. compose `Major.Minor.$(Build.BuildId)`
8. build the installer project, passing:
   - composed version
   - collector publish directory
9. collect the MSI into `$(Build.ArtifactStagingDirectory)`
10. publish the MSI artifact

### Step 4.4 – Compose the version in PowerShell

In the pipeline, read `version.props` and compute:

- `MsiVersion = "{MajorVersion}.{MinorVersion}.$(Build.BuildId)"`

Pass that version into the installer build using an MSBuild property.

Do not hardcode the build number in source-controlled files.

### Step 4.5 – Publish exactly one PDQ-facing MSI artifact

The final artifact should be easy for release consumers to use.

Recommended output contents:

- one `.msi`
- optionally one small README with the expected `msiexec` property names

Avoid publishing the entire raw publish folder unless there is a specific operational requirement.

### Step 4.6 – Keep artifact naming stable

Use a stable artifact name such as:

- `network-monitor-collector-msi`

Use a stable MSI file name pattern such as:

- `Atwell.UnifiedPlatform.NetworkMonitor.Collector.<version>.msi`

### Phase 4 stop condition

Do not move on until the pipeline YAML validates locally by inspection and the project builds with the same commands the pipeline will run.

---

## Phase 5 – Add or update documentation for operators and future developers

### Files to add or edit

- `docs/plans/NETWORK_MONITOR_COLLECTOR_MSI_PACKAGING_PLAN.md` only if the summary needs a short pointer to the new detailed plan
- installer-folder README/notes file
- optionally `README.md` if the repo has a section for deployable services/artifacts

### Step 5.1 – Document PDQ install commands

Provide exact examples for operators.

Example silent install:

```powershell
msiexec /i Atwell.UnifiedPlatform.NetworkMonitor.Collector.1.0.12345.msi /qn /l*v collector-install.log WEBAPIBASEURL="https://portal.atwell.com/api" BOOTSTRAPKEY="<bootstrap-key>" DISPLAYNAME="HQ Collector"
```

Example upgrade preserving existing values:

```powershell
msiexec /i Atwell.UnifiedPlatform.NetworkMonitor.Collector.1.0.12346.msi /qn /l*v collector-upgrade.log
```

Example upgrade that forces re-bootstrap by changing server URL:

```powershell
msiexec /i Atwell.UnifiedPlatform.NetworkMonitor.Collector.1.1.12347.msi /qn /l*v collector-rehome.log WEBAPIBASEURL="https://new-server.atwell.com/api"
```

### Step 5.2 – Document local developer workflow

Document the exact local workflow:

1. build/test server changes
2. publish collector self-contained
3. build MSI
4. install locally with `msiexec`
5. inspect ProgramData config/state/logs
6. uninstall and verify retention behavior

---

## Phase 6 – Validation and test matrix

### Goal

Prove the collector MSI works for fresh install, upgrade, reinstall, uninstall, and CI publishing.

### Automated validation required

Run these before final review:

```powershell
Set-Location server
dotnet build UnifiedPlatform.sln
dotnet test UnifiedPlatform.Test\UnifiedPlatform.Test.csproj
```

If the installer project participates in the solution build, make sure the build still succeeds from the solution root.

### Manual validation matrix

Perform all of the following on a Windows machine or VM.

#### Scenario A – Fresh install

1. Ensure the collector is not installed.
2. Ensure `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector` is absent.
3. Run MSI with `WEBAPIBASEURL` and `BOOTSTRAPKEY`.
4. Verify:
   - files are in `%ProgramFiles%\Atwell\UnifiedPlatform\NetworkMonitorCollector`
   - `appsettings.installed.json` exists in ProgramData
   - `collector-state.json` exists after service starts
   - `collector-state.json` contains `collectorIdentifier` and `collectorToken`
   - logs exist in `logs\`
   - Windows Service exists with the correct name/display name
   - service startup type is Automatic
   - service reaches Running state
   - Web API shows successful registration/heartbeat activity

#### Scenario B – Fresh install missing required properties

1. Start from a clean machine with no ProgramData override file.
2. Run MSI without `WEBAPIBASEURL` and/or without `BOOTSTRAPKEY`.
3. Verify install fails cleanly with the launch condition.

#### Scenario C – Upgrade preserving values

1. Install version N with full properties.
2. Install version N+1 with no properties.
3. Verify:
   - service stops and restarts during upgrade
   - Program Files binaries are replaced
   - existing `appsettings.installed.json` values are unchanged
   - existing `collector-state.json` is unchanged
   - logs remain on disk
   - heartbeats continue without requiring a second bootstrap

#### Scenario D – Upgrade with same `WEBAPIBASEURL`

1. Install version N.
2. Upgrade to version N+1 while passing the same `WEBAPIBASEURL` value.
3. Verify `collector-state.json` is not deleted.

#### Scenario E – Upgrade with changed `WEBAPIBASEURL`

1. Install version N.
2. Upgrade to version N+1 with a different `WEBAPIBASEURL`.
3. Verify:
   - `appsettings.installed.json` has the new URL
   - `collector-state.json` is deleted before service start
   - service re-registers and creates a new token in the new state file
   - collector identifier remains stable if your code preserves it during state recreation

#### Scenario F – Upgrade with `BOOTSTRAPKEY` only

1. Install version N.
2. Upgrade to version N+1 with only a new `BOOTSTRAPKEY`.
3. Verify:
   - override file gets the new bootstrap key
   - `collector-state.json` is not deleted
   - collector does not re-register immediately solely because the bootstrap key changed

#### Scenario G – Uninstall then reinstall with preserved ProgramData

1. Install the collector.
2. Uninstall it.
3. Confirm Program Files content is removed.
4. Confirm ProgramData content remains.
5. Reinstall without passing `WEBAPIBASEURL` or `BOOTSTRAPKEY`.
6. Verify install succeeds because `COLLECTOR_ALREADY_CONFIGURED` is true.
7. Verify the service resumes using preserved local state.

#### Scenario H – Uninstall

1. Uninstall the collector.
2. Verify:
   - service is removed
   - Program Files directory is removed
   - ProgramData override file remains
   - ProgramData state file remains
   - ProgramData logs remain

#### Scenario I – Unauthorized token recovery

1. Install and start the collector.
2. Manually invalidate the collector token server-side by clearing the DB token hash or changing it.
3. Wait for the next heartbeat.
4. Verify:
   - heartbeat gets unauthorized
   - collector clears only the token locally
   - collector re-registers using the stored bootstrap key
   - collector receives and stores a new token
   - collector identifier is unchanged

#### Scenario J – CI artifact

1. Run the dedicated pipeline.
2. Verify:
   - exactly one MSI artifact is published
   - MSI version is `Major.Minor.BuildId`
   - later pipeline runs produce monotonically increasing product versions

## Suggested Commit Breakdown

To keep review manageable, use this commit order:

1. `collector runtime: add installed config loading and ProgramData logging`
2. `network monitor api: add collector token issuance and heartbeat auth`
3. `network monitor data: add collector token hash columns and regenerate models`
4. `collector installer: add wix project and config custom actions`
5. `ci: add network monitor collector msi pipeline`
6. `docs: add operator and developer notes for collector msi`

If SQL regeneration creates noisy model changes, keep the SQL change and model regeneration in the same commit.

## Final Definition of Done

The work is done only when all of the following are true:

- collector can run from `Program Files` without trying to write mutable files there
- installed override JSON is read from ProgramData
- rolling logs are written to ProgramData
- registration exchanges bootstrap key for a long-lived token
- heartbeat uses the collector token, not the bootstrap key
- server stores only the token hash
- fresh install launch conditions work
- reinstall/upgrade preserve existing installed values when properties are omitted
- changed `WEBAPIBASEURL` clears `collector-state.json`
- uninstall removes service and binaries but preserves ProgramData
- local MSI build works without extra scripts
- dedicated pipeline publishes a PDQ-ready MSI artifact
- all relevant unit tests pass
- manual validation scenarios above pass
