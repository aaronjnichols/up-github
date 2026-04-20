# Network Monitor Architecture Plan

## Purpose

Build a fully custom network and infrastructure monitoring platform in C# and .NET for a Windows-centric environment with:

- 70 offices
- 2 COLO locations
- Approximately 150 production assets in the first monitored scope
- 100 Windows servers
- 25 FortiGate firewalls
- 25 Extreme Networks switches
- 1 central vCenter
- 70 Veeam servers
- 70 Nasuni deployments

The first release should focus on site and network visibility, with later milestones adding deeper Windows, virtualization, backup, and storage monitoring.

## Environment Summary

- All servers are Windows servers and domain joined
- Single AD domain
- Collectors will run on existing Windows servers in each office
- Core monitoring platform will run in a COLO
- COLO monitoring will use separate collector servers, not the core platform host
- Shared domain service account is acceptable for collectors
- Secrets should be stored in Azure Key Vault
- `PDQ Deploy` will be used to deploy collector updates
- Authentication and portal hosting are already handled by the existing platform

## Design Goals

- Distributed collection with centralized control
- Low operational complexity for the first release
- Production-only scope
- Polling-first design
- Fixed thresholds in milestone 1
- Alert delivery through Email and Teams only
- Six months of retained trend/history data
- Manual onboarding and approval for the pilot
- Manual reassignment of device/path ownership when a collector fails
- Clear separation between control-plane data and telemetry data

## Capabilities Worth Copying From Existing Products

The custom platform should intentionally borrow proven patterns from current monitoring products:

- `Zabbix`: distributed remote-site collectors/proxies
- `PRTG`: flexible sensor model across Windows, SNMP, VMware, bandwidth, and event sources
- `SolarWinds`: discovery workflow, path-centric monitoring, and dependency-aware alert suppression
- `Veeam ONE`: domain-specific health views for backup and virtualization

Official references:

- Zabbix proxies: <https://www.zabbix.com/documentation/current/en/manual/distributed_monitoring/proxies>
- PRTG sensors: <https://www.paessler.com/prtg/features/sensors>
- FortiGate SNMP: <https://docs.fortinet.com/document/fortigate/7.2.9/administration-guide/62595/snmp>
- FortiGate APIs: <https://docs.fortinet.com/document/fortigate/7.6.2/administration-guide/940602/using-apis>
- vSphere monitoring API: <https://developer.broadcom.com/xapis/vsphere-automation-api/latest/api/appliance/monitoring/query/get/>
- Veeam REST API: <https://helpcenter.veeam.com/docs/backup/vbr_rest/overview.html?ver=120>
- Nasuni APIs: <https://docs.nasuni.com/docs/api-links>

## Recommended High-Level Architecture

Use a hub-and-spoke model.

### Central Platform in the COLO

The central platform should host:

- Collector enrollment and approval
- Configuration and policy management
- Telemetry ingestion
- Alert evaluation and routing
- Inventory and assignment management
- Dashboard and alert history APIs
- Vendor integration workers

### Office Collectors

Each office should run one collector service on an existing Windows server. The collector is responsible for:

- Running active probes locally
- Polling local devices
- Running SMB throughput tests
- Buffering telemetry locally during WAN interruptions
- Uploading telemetry to the central platform
- Accepting centrally issued on-demand actions

### COLO Collectors

Each COLO should also run one or more collectors on separate servers from the core platform host. COLO collectors monitor local FortiGates, switches, path tests, and SMB test endpoints.

## Core Architectural Decision

The collector-to-central model should be:

- Collector-initiated telemetry push
- Collector-initiated command channel for on-demand actions

Recommended pattern:

- Collectors post telemetry over `HTTPS`
- Collectors maintain a lightweight outbound long-poll or persistent command channel to the central platform
- The central platform queues commands such as:
  - run probe now
  - re-poll device now
  - refresh configuration
  - test connectivity
  - pause or resume assigned work

This provides on-demand control without requiring the central platform to directly open inbound sessions to branch-office collectors.

## Core Services

### 1. Collector Registry Service

Responsibilities:

- enrollment
- manual approval
- heartbeat tracking
- version tracking
- collector health state

### 2. Configuration Service

Responsibilities:

- site definitions
- collector assignments
- `SNMPv3` profile definitions
- path policies
- throughput test policies
- thresholds
- schedules
- Teams and Email routing policies

### 3. Inventory Service

Responsibilities:

- manually entered offices, devices, and path objects for the pilot
- later extension to auto-discovery from AD, vCenter, SNMP, and vendor APIs

### 4. Ingestion Service

Responsibilities:

- receive metrics from collectors
- receive structured events
- receive device status
- receive throughput test results
- receive collector self-health and spool health

### 5. Assignment and Command Service

Responsibilities:

- assign ownership of devices, paths, and tests to a single collector
- support manual reassignment
- queue on-demand commands for collectors

### 6. Alert Engine

Responsibilities:

- evaluate fixed thresholds
- apply confirmation windows
- deduplicate repeated failures
- suppress secondary symptoms where possible
- route notifications by severity, office, office group, and alert class

### 7. Notification Service

Responsibilities:

- Email notifications
- Teams notifications
- severity-based routing
- policy-based destination selection

### 8. Vendor Integration Workers

Responsibilities in later milestones:

- `vCenter`
- `Veeam`
- `Nasuni`
- selected FortiGate API integrations

## Collector Design

Each collector should be a Windows Service built in `.NET 8`.

### Collector Modules

#### Probe Runner

Runs:

- `ICMP` latency/loss/jitter probes
- `TCP` reachability tests
- public internet health probes
- office-to-primary-COLO path tests
- manually defined office-to-office path tests

#### SMB Test Runner

Runs:

- one-direction SMB throughput tests
- tests against dedicated shares/files
- tests to Windows-hosted shares and Nasuni-backed shares

Policy inputs:

- source collector
- target share
- file size/profile
- schedule
- blackout windows
- threshold

Stored output in milestone 1:

- computed throughput
- pass/fail
- basic error classification

#### SNMP Poller

Polls:

- FortiGate devices
- Extreme switches

Milestone 1 focus:

- interface status
- bandwidth
- errors
- discards
- CPU
- memory
- hardware or environmental values if exposed

#### Collector Health Agent

Monitors:

- service running state
- heartbeat health
- backlog growth
- upload failures
- probe execution failures
- local disk pressure
- clock skew

#### Local Spooler

Requirements:

- disk-backed queue
- survives reboots
- bounded storage with retention policy
- retries uploads safely

#### Uploader and Command Client

Responsibilities:

- batch telemetry uploads
- compress payloads
- authenticate via certificate or token bootstrap
- maintain outbound command channel for on-demand actions

## Storage Architecture

Use three separate storage tiers.

### 1. SQL Server Express

Use for control-plane data only:

- sites
- collectors
- devices
- credentials references
- `SNMPv3` profiles
- path definitions
- schedules
- thresholds
- alert records
- assignment history
- audit metadata

Do not use it for raw telemetry volume.

### 2. Metrics Store

Recommended: `VictoriaMetrics`

Use for:

- latency
- loss
- jitter
- interface metrics
- device health metrics
- throughput results
- internet health metrics

Reasons:

- license-free
- strong fit for time-series workloads
- operationally simpler than building metric retention in SQL Express

### 3. Structured Event Store

Recommended: `PostgreSQL`

Use for:

- filtered Windows events
- filtered device events
- config-change events
- structured vendor events

Event filtering in milestone 1 should favor structure over full-text search. Operators can filter by:

- office
- collector
- device
- alert class
- severity
- source
- event ID
- time range

## Hosting Recommendation

### Recommended v1

- Central custom `.NET` services on Windows in the COLO
- `SQL Server Express` on Windows
- `VictoriaMetrics` and `PostgreSQL` as Docker-hosted open-source services

This is the main place where Linux provides real benefit if desired later. For v1, containers are acceptable and reduce licensing pressure.

## Security Model

- Shared domain service account for collectors in v1
- Design service identity as configurable so a future move to `gMSA` is easy
- Shared service accounts and API accounts stored in `Azure Key Vault`
- `SNMPv3` profiles assigned manually
- Mutual TLS recommended between collectors and central platform
- Enrollment should require manual approval before a collector becomes active

## Ownership and Assignment Model

Every monitored object in milestone 1 should have exactly one active owner collector:

- device
- path
- throughput test

Requirements:

- manual reassignment in the admin UI
- no rediscovery required for reassignment
- assignment history retained

This keeps the scheduler simple while still allowing operational recovery if a collector fails.

## Milestone 1 Scope

Milestone 1 is a pilot-first, site-and-network-focused release.

### Pilot Size

- 5 offices
- 1 primary COLO platform environment
- 1 or more COLO collectors on separate servers

Pilot offices should be chosen to represent different link conditions and complexity.

### Included Monitoring

- office-to-primary-COLO path monitoring
- 20 manually defined office-to-office pairs
- public internet health per office
- FortiGate polling
- Extreme switch polling
- SMB throughput tests on office-to-COLO paths
- SMB throughput tests on selected office-to-office paths
- collector health monitoring

### Included UI Views

Per-office summary rows:

- Internet
- Primary COLO Path
- Office-to-Office Paths
- FortiGate
- Switches
- Collector Health

Other views:

- path list
- device list
- collector list
- current alerts
- alert history
- recent metric trends

### Included Alerting

Supported severities:

- Info
- Warning
- Critical

Milestone 1 notifications should normally focus on `Warning` and `Critical`.

Routing model:

- global defaults
- office or office-group overrides
- severity-based routes
- alert-class-based routes

Destinations:

- Email
- Teams

### Included Threshold Model

Inheritance chain:

- Global Default
- Office Override
- Device or Path Override

Milestone 1 should use:

- fixed thresholds only
- no baseline-derived thresholds yet
- alert confirmation logic targeting approximately 5-minute notification latency

### Included Administrative Workflow

- manual collector approval
- manual office assignment
- manual device entry
- manual path entry
- manual `SNMPv3` profile assignment
- manual collector reassignment

## Milestone 2

Add Windows infrastructure monitoring:

- remote `WinRM`
- `WMI`
- performance counters
- service state
- reboot signals
- filtered Warning and Error events

## Milestone 3

Add centralized integrations:

- `vCenter`
- `Veeam`
- `Nasuni`

Recommended later capabilities:

- VM host, cluster, datastore health
- backup and replication failures
- repository and job duration trends
- Nasuni health and alert normalization

## Milestone 4

Add smarter operational behavior:

- historical baselines
- trend-based warnings
- deeper suppression logic
- configuration change analytics
- optional syslog and SNMP trap intake

## Milestone 5

Potential future enhancements:

- HA for the central platform
- Azure-hosted deployment option
- auto-discovery workflows
- automated collector failover
- broader vendor integrations

## Discovery Plan

Discovery should exist in the architecture, but it does not need to be enabled in the pilot.

Longer-term sources:

- Active Directory
- vCenter
- SNMP
- FortiGate API
- Veeam API
- Nasuni API

Recommended onboarding states:

- Discovered
- Classified
- Approved
- Monitored

## Data Retention

Target retention: 6 months

Recommended retention shape:

- high-resolution metrics for recent troubleshooting
- downsampled or rolled-up metrics for the full retention period
- alerts and assignment history retained across the full period
- only filtered and relevant events retained long term

## Non-Goals for Milestone 1

- full CMDB
- topology visualization
- ticket workflow
- acknowledgements and assignment
- PDF or emailed reports
- NetFlow or IPFIX ingestion
- full-text event log search
- automatic SNMP profile guessing
- automatic collector registration
- automatic failover between collectors

## Implementation Notes

### Why the polling-first model is correct

- simpler to operate
- easier to troubleshoot
- better fit for the pilot
- syslog and traps can be added later without reworking the collector

### Why manual onboarding is correct for the pilot

- lowers early failure modes
- makes credential and office mapping explicit
- keeps rollout noise low
- produces cleaner feedback before auto-discovery is enabled

### Why separate telemetry backends are correct

- metrics and structured events have different write and query patterns
- SQL Express should not become the telemetry bottleneck
- the split keeps control-plane queries responsive

## Recommended First Build Order

1. Collector service framework, spooler, heartbeat, and command channel
2. Central registry, approval flow, assignment model, and policy APIs
3. Path probes and public internet health
4. SMB throughput tests
5. FortiGate and Extreme SNMP polling
6. Alert engine and Email/Teams routing
7. Office/path/device dashboards and alert history
8. Manual reassignment workflow

## Final Recommendation

For the first release, build a pragmatic, polling-first branch monitoring platform with:

- Windows-based `.NET 10` collectors
- Windows-hosted central `.NET` services in the COLO
- `SQL Server Express` for control-plane data
- `VictoriaMetrics` for metrics
- `PostgreSQL` for structured filtered events
- `Azure Key Vault` for secrets
- manual onboarding, manual approval, and manual reassignment

This is the smallest architecture that still fits your environment, your tooling, your licensing constraints, and your milestone 1 goals.
