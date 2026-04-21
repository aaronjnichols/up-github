# Network Monitor Collector MSI Packaging Plan

## Summary

Add a dedicated collector packaging flow that produces a PDQ-ready MSI from `UnifiedPlatform.NetworkMonitor.Collector.csproj` using:

- a WiX v5 SDK installer project consumed directly by MSBuild
- a dedicated Azure Pipeline that publishes the MSI artifact

The MSI installs the collector as a Windows Service, publishes the app as self-contained `win-x64`, accepts PDQ-supplied install properties for environment-specific settings, persists those settings in ProgramData so upgrades do not clobber them, and preserves ProgramData on uninstall so the collector identity remains stable across reinstall and upgrade flows.

## Implementation Changes

### Packaging and installer

- Add a new WiX v5 SDK installer project under `server`, e.g. `UnifiedPlatform.NetworkMonitor.Collector.Installer`.
- No standalone orchestration script. The installer project consumes the collector publish output directly via MSBuild so that a local build is `dotnet publish` on the collector followed by `dotnet build` on the installer project, and the pipeline does the same.
- Installer project responsibilities:
  - reference the collector project so the publish output feeds the WiX harvest
  - declare the product, package, upgrade code, and feature layout
  - own the service install, start, stop, and uninstall behavior
  - own the ProgramData override file lifecycle

### Collector runtime and config integration

- Update the collector host bootstrap so it loads an optional machine-local override JSON from `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\appsettings.installed.json`.
- Keep the repo `appsettings.json` as the immutable packaged baseline.
- Continue storing collector identity and state in `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\collector-state.json`.
- `BOOTSTRAPKEY` is a one-time credential. On first service start, the collector exchanges it with the WebApi for a long-lived token and writes that token to `collector-state.json`. Subsequent starts use the token directly.
- The installer writes or updates the override file from MSI properties; upgrades preserve it unless new property values are explicitly supplied.
- Plaintext storage of the override JSON in ProgramData is acceptable for this deployment. The collector is installed on servers with existing access controls, not on end-user workstations, so the installer does not apply custom ACLs to the override file.

### Logging

- The installed collector writes rolling file logs to `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\logs\` via Serilog.
- Log files are preserved across upgrade and uninstall, matching the ProgramData retention policy for config and state.
- No Windows Event Log integration in v1.

### MSI behavior

- Install to `%ProgramFiles%\Atwell\UnifiedPlatform\NetworkMonitorCollector` (64-bit, per-machine).
- Create and manage the Windows Service:
  - service name: `UnifiedPlatformNetworkMonitorCollector`
  - display name: `Unified Platform Network Monitor Collector`
  - startup type: Automatic
  - stop during upgrade, replace binaries, then auto-start
  - remove service on uninstall
- Do not manage Windows Service credentials in the MSI; PDQ remains responsible for logon identity and account assignment.
- Uninstall behavior:
  - remove installed binaries and service
  - preserve ProgramData override config, collector identity, and logs

#### Fresh-install vs already-configured detection

- The installer probes for `%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\appsettings.installed.json` and sets a `COLLECTOR_ALREADY_CONFIGURED` property accordingly.
- Launch conditions that require `WEBAPIBASEURL` and `BOOTSTRAPKEY` gate on `NOT COLLECTOR_ALREADY_CONFIGURED`.
- This approach treats "the machine already has an override file" as the true signal of "already registered," which correctly handles uninstall-then-reinstall (ProgramData is preserved, so the reinstall is not gated on re-supplying the bootstrap key).

## Public Interfaces and Contract Additions

### MSI public properties

Expose these MSI properties for PDQ to pass via `msiexec`:

- `WEBAPIBASEURL` — required when `COLLECTOR_ALREADY_CONFIGURED` is false
- `BOOTSTRAPKEY` — required when `COLLECTOR_ALREADY_CONFIGURED` is false
- `DISPLAYNAME` — optional

Behavior:

- fresh install (no existing override file): fail cleanly via launch condition if required values are missing
- already-configured install or upgrade: if properties are omitted, preserve existing override values
- if `WEBAPIBASEURL` is supplied on upgrade and **differs from the existing value**, the installer clears `collector-state.json` so the collector re-bootstraps against the new server on next start; a same-value supply is a no-op
- if `BOOTSTRAPKEY` is supplied on upgrade, the installer writes it to the override file but the collector only consumes it when no existing token is present. Re-supplying a bootstrap key by itself does not force re-registration; operators who want to re-register pair it with a changed `WEBAPIBASEURL` or uninstall-then-install

### Versioning

- The installer project owns a `version.props` file with `<MajorVersion>` and `<MinorVersion>` elements committed to the repo.
- The pipeline appends `$(Build.BuildId)` as the third field and passes the composed 3-part MSI product version into the WiX build.
- Major/minor bumps are explicit human-controlled edits; the build number guarantees monotonic upgrade ordering regardless.
- The WiX project keeps a stable `UpgradeCode` so PDQ upgrades behave as major upgrades instead of side-by-side installs.

## CI/CD

- Add a dedicated pipeline, e.g. `azure-pipelines-network-monitor-collector.yml`.
- Trigger it on changes to:
  - the collector project and its source
  - Network Monitor common contracts
  - the installer project (including `version.props`)
  - the pipeline file itself
- Pipeline should:
  - install or use .NET 10 SDK (consistent with [azure-pipelines-service.yml](../../azure-pipelines-service.yml))
  - run relevant server tests and checks
  - `dotnet publish` the collector as self-contained `win-x64`
  - compose the 3-part MSI version from `version.props` + `Build.BuildId` and pass it into the installer build
  - `dotnet build` the installer project, producing the MSI
  - publish the MSI as a build artifact for PDQ consumption

## Test Plan

- Installer project builds a collector publish folder and produces an MSI locally and in CI with no extra scripts.
- MSI installs successfully on a clean Windows server:
  - files land in Program Files
  - override config is created in ProgramData
  - logs directory is created in ProgramData and the service writes to it on start
  - service is created with the expected service name and display name, and starts successfully
  - collector successfully exchanges `BOOTSTRAPKEY` for a long-lived token and writes it to `collector-state.json`
- Uninstall-then-reinstall on a machine that retains ProgramData:
  - reinstall without `BOOTSTRAPKEY`/`WEBAPIBASEURL` succeeds because `COLLECTOR_ALREADY_CONFIGURED` is true
  - collector resumes using the preserved token without a second bootstrap
- Upgrade scenarios:
  - service stops, binaries update, service restarts
  - ProgramData config, collector identity, and logs are preserved
  - omitted properties preserve existing values
  - supplying a changed `WEBAPIBASEURL` clears `collector-state.json` and the collector re-bootstraps against the new server
  - supplying `WEBAPIBASEURL` with the same value is a no-op
  - supplying `BOOTSTRAPKEY` alone does not force re-registration
- Uninstall scenario:
  - service and Program Files contents are removed
  - ProgramData override, state, and logs remain
- CI publishes a single collector MSI artifact suitable for PDQ deployment, and MSI product versions increase monotonically across pipeline runs.

## Assumptions and Defaults

- Installer technology: WiX v5 SDK, driven directly by MSBuild (no separate orchestration script)
- Packaging mode: self-contained `win-x64`
- Install scope: per-machine, 64-bit
- Pipeline shape: dedicated collector pipeline
- Service ownership: MSI manages service lifecycle; PDQ manages logon identity
- Config delivery: PDQ passes MSI properties via `msiexec`
- Installed config location: plaintext JSON under ProgramData, no custom ACLs
- Service start behavior: auto-start after install and upgrade
- Uninstall data policy: preserve ProgramData (config, state, logs)
- Bootstrap credential model: `BOOTSTRAPKEY` is one-time-use, exchanged on first run for a long-lived token stored in `collector-state.json`
- Versioning source: repo-owned `version.props` (major/minor) + `Build.BuildId` (build)

## Out of Scope

- Code signing of the MSI and collector binaries. If signing becomes required later, it will be added as a pipeline step consuming a certificate from Key Vault; it does not affect the installer project shape.
- Windows Event Log integration for collector logs.
