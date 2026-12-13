# 🧩 Service configuration management

> ITIL practice *Service configuration management*. Code:
> `backend/Modules/ServiceConfigurationManagement`,
> `frontend/src/modules/service-configuration-management`. Rule prefix: **CFG**.
> Common core and conventions (✅ / 🔜, batches): [business rules](../business-rules.md).
> Optional feature that plugs into it: [assisted CMDB](../assisted-cmdb.md)
> (renaming, normalisation, type, merge and relation suggestions, help with the staging area; CMA rules).
> It is drawn and prepared for rebuilding by
> [mapping and resilience](../mapping-and-resilience.md) (CAR rules).

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md)</sub>

## 1. Purpose and scope

*ITIL purpose: ensure that accurate and reliable information about the configuration
of services, and the configuration items that support them, is available
when and where it is needed.*

A **configuration item (CI)** is any component that needs to be managed to deliver a service:
application, server, database, network device… The database of CIs and their
**relationships** (CMDB) serves the impact analysis of incidents and changes. It is
fed in a hybrid way: manual entry and automatic network discovery, which goes
through a staging area (§ 4.2, workstream F13 of the [action plan](../../action-plan.md)).

The platform keeps two registers in it, which take on the configuration side of two
other ITIL practices (§ 3.1):

- the **application portfolio** (ITIL practice *Portfolio
  management*): the inventory of the applications, their governance and their life cycle;
- the **hardware assets** (ITIL practice *IT asset management*): the inventory of the
  physical hardware, its identification and its life cycle.

Out of scope: the financial side of asset management (costs, contracts, depreciation)
and portfolio arbitration (investment choices between applications or projects).

## 2. Roles and rights

| ITIL role | Application role | Responsibilities |
|---|---|---|
| Configuration manager | Manager | Accountable for the accuracy of the CMDB, verifications, retirements, scans and reconciliation of the staging area, end of support |
| CI owner | AD owner of the CI | Keeps the record up to date, verifies it |
| Contributor | User | Creates and updates the CIs and relationships |
| Administrator | Admin | Manager rights, deletion, import, credential vault |

| Action | User | Manager | Admin | Status |
|---|---|---|---|---|
| Create, change a CI, manage its relationships | ✔ | ✔ | ✔ | ✅ |
| Move a CI to **Retired**, or create it with that status | ✘ | ✔ | ✔ | ✅ CFG-12 |
| Record a verification | Owner | ✔ | ✔ | ✅ CFG-15 |
| Change the rebuild sheet | ✔ | ✔ | ✔ | ✅ [CAR-15](../mapping-and-resilience.md#33-rebuild) |
| Record a restoration test | Owner | ✔ | ✔ | ✅ [CAR-17](../mapping-and-resilience.md#33-rebuild) |
| View the inventory report | ✔ | ✔ | ✔ | ✅ CFG-39 |
| View the staging area | ✘ | ✔ | ✔ | ✅ CFG-40 |
| Reconcile, create as a CI, ignore, restore or delete an asset of the staging area | ✘ | ✔ | ✔ | ✅ CFG-40 |
| Create, change, run a scan job without a vault credential (IP sweep, directory through the API's service account) | ✘ | ✔ | ✔ | ✅ CFG-46 |
| Create a job that uses a vault credential, or change its type, target, port or credential | ✘ | ✘ | ✔ | ✅ CFG-46 |
| Rename, schedule (frequency, window), switch on or off, run a job that uses a vault credential | ✘ | ✔ | ✔ | ✅ CFG-46 |
| Delete a scan job | ✘ | ✘ | ✔ | ✅ |
| Read the vault list (names and types, never the secrets) | ✘ | ✔ | ✔ | ✅ CFG-45 |
| Create, change, replace the secret of, delete a vault credential | ✘ | ✘ | ✔ | ✅ CFG-45 |
| Maintain the end-of-support register | ✘ | ✔ | ✔ | ✅ CFG-47, PER-13 |
| Import the vendor database (IEEE OUI register) | ✘ | ✘ | ✔ | ✅ CFG-50 |
| View the retained SSH host keys and certificates | ✘ | ✔ | ✔ | ✅ CFG-53 |
| Accept a changed key or certificate, forget a host | ✘ | ✘ | ✔ | ✅ CFG-53 |
| Accept or dismiss a relationship suggested by the discovery | ✘ | ✔ | ✔ | ✅ CFG-55 |
| Create, revoke an enrolment token for inventory agents | ✘ | ✔ | ✔ | ✅ CFG-58 |
| View, revoke the inventory agents; set their reporting frequency | ✘ | ✔ | ✔ | ✅ CFG-61, CFG-62 |
| Bulk import | ✘ | ✘ | ✔ | ✅ CFG-30 |
| Delete a CI | ✘ | ✘ | ✔ | ✅ |

Discovered assets, scan jobs and credentials carry a perimeter, like the CIs:
a manager sees and handles only those of the perimeters they manage
([perimeters](../perimeters.md), PER-06). The end-of-support register is shared.

## 3. Data

Common fields (reference `CI-YYYY-NNNN`, name = title, description, status, AD
owner, creator, dates): [common core](../business-rules.md#5-rules-shared-by-the-practices).

### 3.1. Three-layer model

For a CMDB to stay readable at scale (a portfolio of more than 1,000
applications), the CIs are arranged in three layers, connected by the relationships of § 3.2:

1. **Applications (application portfolio, § 3.3)**: logical applications, application
   code, user department, governance pair, criticality, RTO / RPO, NIS 2.
2. **Technical infrastructure**: servers, VMs, containers, databases, middleware and
   APIs, connected to the applications by *Hosts*, *Depends on* and *Connects to*.
3. **Hardware (hardware assets, § 3.4)**: chassis, physical servers, switches,
   racks, workstations; vendor, serial number, warranty, location.

```mermaid
flowchart TD
    subgraph Layer1 ["1. Applications (application portfolio)"]
        APP["Application<br/>Code, department, business owner, RTO / RPO, criticality"]
    end

    subgraph Layer2 ["2. Technical infrastructure"]
        SRV["Servers / VMs / containers"]
        DB["Databases"]
        MW["Middleware / APIs / certificates"]
    end

    subgraph Layer3 ["3. Hardware (hardware assets)"]
        HW["Chassis / hypervisors / racks / workstations"]
    end

    SRV -->|"Hosts"| APP
    APP -->|"Depends on"| DB
    APP -->|"Connects to"| MW
    HW -->|"Hosts"| SRV
```

The arrows follow the direction of the relationships (source → target); the propagation of an outage
follows CFG-05.

The [map](../mapping-and-resilience.md) (✅, F19) draws the CMDB in three tiers, without
changing this model: Tier 2 Business (the catalogue's services), Tier 1 Applications and data,
Tier 0 Infrastructure and technical components, which brings together layers 2 and 3 (CAR-01).

### 3.2. Common core of the CI (`ConfigurationItem`)

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `CiType` | text 30 | ✔ | Application, Server, Database, Network, Storage, Workstation, Software, Other; Data (dataset, [CAR-02](../mapping-and-resilience.md#31-model-and-map)) | ✅ |
| `Environment` | text 20 | ✔ | Production, Acceptance, Development, Other | ✅ |
| `Location` | text 150 | | Location; for physical hardware: Site > Building > Room > Rack > U (CFG-44) | ✅ |
| `Status` | text 30 | ✔ | Scheduled, In service, Out of service, Retired; chosen at creation (default In service) | ✅ |
| `Owner…` | AD | In service | Owner of the CI (CFG-11) | ✅ |
| `IpAddress`, `MacAddress` | text 45, 17 | | Types Server, Network, Storage, Workstation. Valid IPv4 or IPv6; MAC normalised `00:1A:2B:3C:4D:5E` (entry with hyphens, dots or no separator accepted); 400 otherwise. Reconciliation criteria (CFG-41) | ✅ |
| `OperatingSystem` | text 150 | | System or firmware; updated by the discovery; compared with the end-of-support register (CFG-47) | ✅ |
| `Attributes` | key/value (jsonb) | | Other type-specific attributes (version, publisher, CPU, memory…); keys defined per type, numbers and addresses checked | ✅ CFG-16 |
| `LastVerifiedAt`, `LastVerifiedBy` | date, AD | auto | Last verification | ✅ CFG-15 |
| Services supported | CI ↔ service links | | The catalogue services linked to the CI (Links tab) | ✅ CFG-21 |
| `RebuildHours`, `RecoverySite`, `ProcedureArticleId`, `RebuildAutomation`, `AutomationTool`, `RebuildConfidence` | decimal, texts, link | | Rebuild sheet: duration (hours, one decimal), recovery site, procedure (a knowledge article), automation and its tool, confidence level; restoration tests separately (`RestorationTests`) | ✅ API and "Rebuild" tab of the CI record ([CAR-15, CAR-17](../mapping-and-resilience.md#33-rebuild)) |

**Relationship** (`CiRelationships`): source, target, directed type — *Depends on*, *Hosts*,
*Part of*, *Connects to*. ✅ *Owns*, *Reads*, *Writes*, from an application to data
([CAR-03](../mapping-and-resilience.md#31-model-and-map)). ✅

The register's search also covers the application code, the serial number and
the IP address. ✅

### 3.3. Application portfolio (`CiType` = Application)

Governance fields of the applications, in dedicated columns (CFG-43, CFG-48), specific to the
Application type (ignored for another type). "In service": mandatory for a CI In
service or Out of service, like the owner (CFG-11); a Scheduled CI can do without them.

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `AppCode` | text 20 | In service | Application code, in capitals, unique among non-retired CIs (e.g. `FIN` or `APP-FIN-001`) | ✅ CFG-43 |
| `BusinessUnit` | text 100 | In service | User business department (e.g. Finance department, HR) | ✅ CFG-43 |
| `BusinessOwner…` | AD | In service | Business owner (Product Owner / business sponsor), user or group | ✅ CFG-43 |
| `TechnicalOwner…` | AD | In service | IT technical lead (Tech Lead / application maintenance / operations); may be the owner of the CI | ✅ CFG-43 |
| `Criticality` | text 10 | In service | Vital, Major, Standard, Minor | ✅ CFG-43 |
| `RtoHours`, `RpoHours` | integer | | RTO (maximum tolerable interruption) and RPO (acceptable data loss), in hours, positive | ✅ |
| `GdprSensitive` | boolean | | Processing of personal or sensitive data within the meaning of the GDPR | ✅ |
| `Nis2Scope` | boolean | | Application within the organisation's NIS 2 scope; the entity category (essential, important) belongs to the [compliance assessment](nis2-compliance.md) (NIS-01) | ✅ |
| `AppLifecycle` | text 30 | auto | Study, Development, Accreditation, In production, Deprecated, Retired; empty, deduced from the status; consistent with `Status` (§ 4.3, CFG-48) | ✅ CFG-48 |

### 3.4. Hardware assets (types Server, Network, Storage, Workstation)

Identification and life cycle fields of the hardware, in dedicated columns (CFG-44),
specific to these types (ignored for another type). They are required only for the types
Network, Storage and Workstation: a Server CI may be a VM.

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `Vendor` | text 100 | In service | Vendor (e.g. Cisco, Dell, HP, Fortinet, Synology) | ✅ CFG-44 |
| `Model` | text 100 | | Commercial model and vendor part number | ✅ |
| `SerialNumber` | text 100 | In service | Serial number or asset tag, unique among non-retired CIs (case-insensitive); first reconciliation criterion (CFG-41) | ✅ CFG-44 |
| `PurchaseDate` | date | | Acquisition date | ✅ |
| `WarrantyExpiry` | date | | End of the vendor warranty | ✅ CFG-39 |
| `EndOfSupport` | date | | Vendor end of support (EOL / EOS, CFG-47) | ✅ |

The precise physical location is entered in `Location` (§ 3.2).

### 3.5. Discovery and staging area

| Object | Main fields | Use | Status |
|---|---|---|---|
| Discovered asset (`DiscoveredAssets`) | `IpAddress`, `MacAddress`, `Hostname`, `SerialNumber`, `Vendor`, `Model`, `DetectedOs`, `DetectedType` (values of `CiType`), `Location`, `OpenPorts`, `Banners` (SSH and HTTP banners, CFG-49), `Interfaces` (interfaces read through SNMP, CFG-51), `Services` and `ListeningPorts` (collected through SSH, CFG-52), `Sources` (IpSweep, Snmp, ActiveDirectory: list of the sources that saw it), `InDirectory`, `Status` (To reconcile, In conflict, Reconciled, Ignored), `ConfidenceScore` (0 to 100), `MatchRule`, `SuggestedAction` (UpdateExisting, Conflict, CreateNew), `ConflictReason`, `MatchedCiId`, `JobId`, `FirstSeenAt`, `LastSeenAt`, `ReconciledAt`, `ReconciledBy`, perimeter | Staging area before reconciliation (CFG-40) | ✅ |
| Scan job (`DiscoveryJobs`) | `Name`, `ScanType` (IpSweep, Snmp, ActiveDirectory, Ssh, Proxmox, VCenter, WinRm), `TargetRange` (CIDR or IP; optional BaseDN for the directory; https URL of a hypervisor's API), `PortList` (sweep; SSH port, 22 by default; WinRM port, 5986 by default), `CredentialId`, `FrequencyHours` (0: manual), `WindowStart`, `WindowEnd`, `IsActive`, `LastRunAt`, `LastStatus` (Never run, Queued, In progress, Succeeded, Failed), `LastError`, `LastFoundCount`, perimeter | Scheduling and monitoring of the scans (CFG-46) | ✅ |
| Vault credential (`DiscoveryCredentials`) | `Name`, `CredentialType` (SnmpV2c, SnmpV3, WindowsDomain, Ssh, ProxmoxToken, VCenter), `Username` (domain account, SNMP v3 user, SSH account, Proxmox token identifier, vCenter account), `Domain`, `AuthProtocol` and `PrivProtocol` (SNMP v3, CFG-51), `EncryptedSecret`, `SecretChangedAt`, perimeter | Secrets encrypted at rest, never returned (CFG-45) | ✅ |
| End of support (`EndOfLifeRules`) | `Product` (unique, case-insensitive), `EndOfSupport`, `Notes` | Shared obsolescence register (CFG-47) | ✅ |
| Suggested relationship (`RelationProposals`) | `SourceAssetId`, `TargetAssetId` (staging assets, cascade delete), `Type` ("Hosts", "Connects to"), `Reason`, `Status` (Proposed, Accepted, Dismissed), `LastSeenAt`, `DecidedAt`, `DecidedBy`, `RelationId`, perimeter | Deduced relationship, validated by the manager (CFG-55, CFG-56) | ✅ |
| Discovered software (`DiscoveredSoftware`) | `AssetId` (staging asset, cascade delete), `Name`, `Version` | Installed software collected through SSH, replaced at each collection (CFG-52) | ✅ |
| SSH host key or TLS certificate (`SshHostKeys`) | `Protocol` (ssh, tls), `Host`, `Port` (unique per perimeter and protocol), `Algorithm`, `Fingerprint` (SHA-256), `FirstSeenAt`, `LastSeenAt`, `PendingAlgorithm`, `PendingFingerprint`, `PendingSeenAt`, `AcceptedAt`, `AcceptedBy`, perimeter | Trust on first use (CFG-53) | ✅ |
| Enrolment token (`AgentEnrollmentTokens`) | `Name`, `Hash` (hashed token, never kept in clear), `ExpiresAt`, `MaxUses`, `Uses`, `RevokedAt`, `CreatedBy`, perimeter | Enrolment of the inventory agents (CFG-58) | ✅ |
| Inventory agent (`DiscoveryAgents`) | `Hostname`, `OperatingSystem`, `AgentVersion`, `SecretHash`, `TokenId`, `EnrolledAt`, `LastReportAt`, `AssetId` (staging asset), `RevokedAt`, `RevokedBy`, perimeter; perimeter setting `AgentIntervalHours` (column of `Perimeters`, 24 by default) | Identity, reports and monitoring of the agents (CFG-59 to CFG-62); their assets carry the source "Agent" | ✅ |
| Vendor by MAC prefix (`MacVendors`) | `Prefix` (OUI, 6 hexadecimal digits, key), `Organization` (without legal form), `ImportedAt` | Vendor of a discovered asset without SNMP (CFG-50); imported database, not supplied | ✅ |

Scan and credential types to come with their collectors: cloud APIs 🔜. The inventory agent
(phase 4 of workstream F13) is not a scan job: it submits its reports itself,
from the organisation's network (CFG-58 to CFG-64, [ADR-0026](../../decisions/adr-0026-nomadic-inventory-agent.md)). API side ✅
(CFG-58 to CFG-62); the executable ✅ (CFG-63: architecture, flows, data collected,
installation and troubleshooting in [Inventory agent](../inventory-agent.md)); its distribution ✅ (CFG-64).

## 4. Life cycle

### 4.1. CI

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Scheduled
    [*] --> InService
    Scheduled --> InService : commissioning
    InService --> OutOfService : outage, maintenance
    OutOfService --> InService : back into service
    InService --> Retired : Manager
    OutOfService --> Retired : Manager
    Scheduled --> Retired : abandonment
    InService : In service
    OutOfService : Out of service
```

Status chosen at creation; only the transitions below are allowed (CFG-10,
SOC-05). The life cycles of the application portfolio and of the hardware assets (§ 4.3, § 4.4) are read from
these same statuses.

| From → To | Who | Conditions (400 otherwise) | Effects | Status |
|---|---|---|---|---|
| — → Scheduled or In service | Everyone | Name, type, environment; In service: owner (CFG-11) and "In service" fields of § 3.3 and 3.4 | Reference | ✅ |
| — → Retired | Manager | As for retirement: a User who creates a CI with status Retired receives 403 | Reference | ✅ CFG-12 |
| Scheduled → In service | Everyone | Owner filled in (CFG-11); "In service" fields of § 3.3 and 3.4 (CFG-43, CFG-44) | Application life cycle aligned (CFG-48) | ✅ |
| In service ⇄ Out of service | Everyone | "In service" fields of § 3.3 and 3.4 | | ✅ |
| In service, Out of service, Scheduled → Retired | Manager | No open incident or change linked (CFG-13) | Relationships kept (history), CI excluded from new links (CFG-14); application life cycle "Retired" | ✅ CFG-12 |
| Retired → … | — | Final status | | ✅ CFG-10 |

### 4.2. Discovery and staging area

The discovery engine is a background service of the API, asynchronous and non-intrusive
(one job at a time, limited concurrency, CFG-46), which draws its secrets from the credential
vault (CFG-45). No discovered data enters the CMDB directly: each
asset passes through the **staging** area (`DiscoveredAssets`), where the
reconciliation engine matches it with existing CIs (CFG-41). The optional [assisted CMDB](../assisted-cmdb.md)
adds suggestions there for the assets that the exact rules did not
match ([CMA-08](../assisted-cmdb.md)); the decision remains that of CFG-40.

```mermaid
flowchart TD
    subgraph Sources ["Discovery sources"]
        AD["Active Directory (LDAP / LDAPS)"]
        NET["Local network (ICMP / TCP / SNMP v2c and v3)"]
        SYS["Remote systems (SSH / WinRM)"]
        VIRT["Hypervisors (Proxmox VE / vCenter)"]
        AGT["Inventory agent (HTTPS, internal network)"]
    end

    subgraph Engine ["Discovery engine (background service)"]
        SCHED["Scheduler and scan windows"]
        VAULT["Credential vault (encrypted)"]
        WORKER["Asynchronous collectors (limited concurrency)"]
        SCHED --> WORKER
        VAULT --> WORKER
    end

    AD --> WORKER
    NET --> WORKER
    SYS --> WORKER
    VIRT --> WORKER
    AGT -.-> WORKER

    subgraph StagingZone ["Staging area"]
        RAW[("Discovered assets (DiscoveredAssets)")]
        MATCH["Reconciliation (matching and deduplication)"]
        WORKER --> RAW
        RAW --> MATCH
    end

    subgraph CMDB ["CMDB and ITIL practices"]
        CI[("CIs (ConfigurationItems)")]
        REL[("Relationships (CiRelationships)")]
        NIS["NIS 2 / ReCyF (shadow IT, obsolescence)"]
        ITIL["Incidents / changes / problems"]
        MATCH -->|"Automatic rule or Manager's validation"| CI
        MATCH -.->|"Suggested relationships, validated by the manager"| REL
        MATCH -->|"Gap detected"| NIS
        CI --> ITIL
    end
```

Collectors, by phase of workstream F13: AD directory and IP sweep (ping, sentinel TCP
ports, reverse DNS, local ARP table) ✅; read-only SNMP v2c (MIB-II, serial
number and model from the ENTITY-MIB) ✅; SSH and HTTP banners (CFG-49) and vendor by
MAC prefix (CFG-50) ✅; SNMP v3 and interface table (CFG-51) ✅;
SSH inventory (CFG-52, CFG-53) ✅; Proxmox VE and vCenter hypervisors, "Hosts" relationship
suggested (CFG-54, CFG-55) ✅; network flows suggested as "Connects to" (CFG-56) ✅; WinRM inventory (CFG-57) ✅, to be validated on
a real Windows host (phase 3); inventory agent: API ✅ (CFG-58 to CFG-62), executable ✅ (CFG-63)
(phase 4).

```mermaid
stateDiagram-v2
    direction LR
    [*] --> ToReconcile : discovery
    ToReconcile --> Reconciled : safe match or Manager's decision
    ToReconcile --> Ignored : exclusion
    ToReconcile --> InConflict : mismatch
    InConflict --> Reconciled : Manager's arbitration
    InConflict --> Ignored : exclusion
    Ignored --> ToReconcile : restoration
    Reconciled --> [*]
    ToReconcile : To reconcile
    InConflict : In conflict
```

| From → To | Who | Conditions | Effects | Status |
|---|---|---|---|---|
| — → To reconcile | System | Device seen by a job (known IP, MAC, hostname or serial number) | Asset created with its score (CFG-41). A device already present in the perimeter (same serial, same MAC, same hostname, or same IP without contrary evidence) is updated, not duplicated: sources merged, `LastSeenAt`, IP, ports; the most precise system wins (directory and SNMP before the sweep), an FQDN replaces a short name | ✅ CFG-40 |
| To reconcile → Reconciled | System | Score ≥ 80 and action UpdateExisting (serial, MAC or hostname), `Discovery:AutoReconcile` on (default) | Technical identification of the CI updated; never an automatic creation | ✅ CFG-41 |
| To reconcile → Reconciled | Manager | Decision on the asset's record: suggested CI, other CI or creation | Update of the chosen CI (same perimeter, not retired, server or device), or creation of a CI subject to the register's rules (CFG-11, CFG-17, CFG-43, CFG-44) in the asset's perimeter; `ReconciledBy`, `ReconciledAt` | ✅ CFG-40 |
| — → In conflict | System | Match on the IP alone (score 50), contradictory criteria (same name or same MAC, another serial number), or serial number already carried by another CI | Reason (`ConflictReason`) shown on the record; nothing is changed in the CMDB | ✅ CFG-41 |
| In conflict → Reconciled | Manager | Arbitration on the target CI | Update or creation of the CI, as above | ✅ CFG-40 |
| To reconcile, In conflict → Ignored | Manager | Personal or guest device, or outside the CMDB | Asset kept (a new scan does not recreate it), no longer offered for reconciliation | ✅ CFG-40 |
| Ignored → To reconcile | Manager | Exclusion made by mistake | The next scan recalculates its match | ✅ CFG-40 |
| Reconciled (next scan) | System | The reconciled CI exists, is not retired and stays in the asset's perimeter | Technical identification of the CI kept up to date; a deleted CI, or one moved to another perimeter (PER-07), returns the asset to reconciliation in its own perimeter only; the staging area does not describe a CI that the manager does not see (PER-05) | ✅ CFG-41 |

An asset can be deleted from the staging area (manager); it will come back at the next scan if it is still
present.

### 4.3. Application portfolio

An application goes through a longer governance cycle than a machine. It is carried
by `AppLifecycle`, which stays consistent with the CI's status (CFG-48):

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Study : scoping
    Study --> Development : project validated
    Development --> Accreditation : business acceptance
    Accreditation --> InProduction : go-live
    InProduction --> Deprecated : replacement planned
    Deprecated --> Retired : decommissioning
    Retired --> [*]
    InProduction : In production
```

| `AppLifecycle` | CI status | Role in the IT department | Expected use |
|---|---|---|---|
| **Study** | Scheduled | Project in scoping, budget allocation | Linked to projects |
| **Development** | Scheduled | Application under construction | Linked to projects |
| **Accreditation** | Scheduled | Functional acceptance, acceptance tests | Pre-production changes |
| **In production** | In service or Out of service | Active application | Incidents, changes, problems, SLAs |
| **Deprecated** | In service or Out of service | Maintained, due to be replaced | Incidents; no new project |
| **Retired** | Retired | Stopped and archived | No new link (CFG-14) |

Only the last use is enforced (CFG-14); the others are indicative.

### 4.4. Hardware assets

Physical devices follow the CI's cycle (§ 4.1), read as stages of the life cycle
of an asset:

| Asset stage | CI status |
|---|---|
| Received, in stock | Scheduled |
| Deployed, cabled | In service |
| Faulty, under maintenance | Out of service |
| Decommissioned (WEEE, obsolescence, irreparable failure) | Retired |

## 5. Business rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| CFG-01 | A CI carries a name, a type, an environment, a location and an owner; status chosen at creation ("In service" by default) | ✅ | |
| CFG-02 | Directed **relationships** between CIs (*Depends on*, *Hosts*, *Part of*, *Connects to*); the record shows the outgoing and incoming relationships | ✅ (*Owns*, *Reads*, *Writes*: [CAR-03](../mapping-and-resilience.md#31-model-and-map), 2026-12-09) | |
| CFG-03 | No relationship from a CI to itself (400), nor a duplicate with the same source, target and type (409) | ✅ | |
| CFG-04 | Transitive **impact view**: **downstream**, the CIs affected if this CI goes down; **upstream**, those it depends on | ✅ | |
| CFG-05 | **Direction of propagation** of an outage: "A *depends on* / *connects to* B" — the outage of B affects A; "A *hosts* / *is part of* B" — the outage of A affects B | ✅; "A *owns* / *reads* / *writes* B" — the outage of B affects A ([CAR-03](../mapping-and-resilience.md#31-model-and-map), 2026-12-09) | |
| CFG-06 | In the impact view, each CI appears only once, at its shortest distance, with the relationship through which it is reached; a cycle does not loop | ✅ | |
| CFG-07 | Register filterable by type (`type`), status and text; the text also searches the application code, the serial number and the IP address | ✅ | |
| CFG-10 | **Constrained transitions** per § 4.1 (SOC-05); Retired is final | ✅ | 1 |
| CFG-11 | The **owner** is mandatory for a CI In service | ✅ | 1 |
| CFG-12 | **Retiring** a CI, or creating it with status Retired: Manager only | ✅ | 1 |
| CFG-13 | A CI linked to an **open incident or change** cannot be retired (400, with the references at fault) | ✅ | 1 |
| CFG-14 | A **Retired** CI can no longer be linked to a new incident, change or CI (400); its existing links stay visible | ✅ | 1 |
| CFG-15 | **Verification**: the owner or a Manager attests that the record is accurate (`LastVerifiedAt`); a CI In service not verified for **12 months** comes up as a follow-up to the owner. Verification through `POST /api/configuration-items/{id}/verify`; follow-up by notification (periodic sweep). | ✅ | |
| CFG-16 | **Attributes per type**: each CI type defines optional attributes (Server: CPU, memory; Application: version, publisher, URL; Workstation: user…). The technical identification, the application portfolio and the hardware assets (§ 3.2 to 3.4) are dedicated columns, outside these attributes | ✅ (catalogue `GET /api/configuration-items/attribute-types`: Server — processors, memory, disk, hypervisor, role; Application — version, publisher, address, licence; Database — engine, version, size, instance; Network — firmware, ports, role; Storage — capacity, protocol, RAID; Workstation — user, processors, memory; Software — version, publisher, licence, installations; Other — none. Unknown key, invalid number or address: 400; empty value removed; entry without attributes: kept; change of type: only those of the new type remain. "Attributes" box on the record) | 3 |
| CFG-17 | **Uniqueness**: two non-retired CIs cannot have the same name in the same environment (409) | ✅ | 1 |
| CFG-18 | A CI **Out of service** linked to a service In service, directly or step by step (its map, CAR-05), flags this service as "degraded" on the service's record, with the CIs at fault and their path (`GET /api/services/{id}/degradation`) | ✅ (extended on 2026-12-09 to the service's whole map, with the path: [CAR-09](../mapping-and-resilience.md#31-model-and-map)) | 2 |

Rules of workstream F13 (automatic discovery and augmented CMDB, [action
plan](../../action-plan.md#découverte-automatique-et-cmdb-augmentée-f13)):

| ID | Rule | Status | Batch |
|---|---|---|---|
| CFG-39 | **Inventory report**: application portfolio (code, department, governance pair, criticality, life cycle, RTO / RPO, GDPR, NIS 2, governance complete or not) and hardware assets (vendor, model, serial, location, IP, system, warranty, end of support), over the user's perimeters, retired CIs excluded by default; summary (governed applications, assets without a serial number, end of support passed or near, expired warranties), CSV export and printing. Warranty state: Expired, Expiring soon (less than 6 months), Under warranty, Not specified | ✅ | 3 |
| CFG-40 | **Mandatory staging area**: every discovered asset enters `DiscoveredAssets` with status To reconcile; no CI is created or changed by the discovery without reconciliation (§ 4.2). A CI created from the staging area follows the register's rules (CFG-11, CFG-17, CFG-43, CFG-44) and informs its owner (SOC-21) | ✅ | 3 |
| CFG-41 | **Matching and deduplication**: an asset is compared with the non-retired CIs of its perimeter of type Server, Network, Storage or Workstation (an application with the same name as a host is never matched), in this order: 1. serial number (score 100), 2. MAC address (90), 3. hostname, short or FQDN, compared with the CI's name (80), 4. IP address (50); the first criterion that succeeds wins. Suggested action: *UpdateExisting* (score ≥ 80), *Conflict* (IP alone, or contradictory serial number), *CreateNew* (no match, Manager's decision required). Reconciling updates the CI's IP, MAC and system; vendor, model and serial number only if they are missing (an entry is not overwritten); a serial number already carried by another CI is a conflict (409 in manual reconciliation) | ✅ | 3 |
| CFG-42 | **Shadow IT detection**: an asset seen on the network, without a computer account in the directory and without a reconciled CI, to reconcile or in conflict, is flagged "unknown asset" (staging area, dashboard, console) | ✅ | 3 |
| CFG-43 | **Application portfolio**: an Application CI In service or Out of service carries a unique application code (`AppCode`, 409 if duplicate), a user department, a criticality and a governance pair (business owner and IT lead); 400 listing what is missing otherwise | ✅ | 3 |
| CFG-44 | **Hardware assets**: a Network, Storage or Workstation CI In service or Out of service carries a vendor, a unique serial number (409 if duplicate, whatever the type) and a physical location (`Location`); 400 listing what is missing otherwise | ✅ | 3 |
| CFG-45 | **Credential vault**: the scan secrets (`DiscoveryCredentials`) are encrypted at rest with AES-256-GCM, with a key kept outside the database (`Discovery:VaultKey`, at least 32 characters); a secret altered in the database is refused at decryption. The API never returns a secret, only its presence and its change date; a secret supplied on change replaces it (rotation), empty it is kept. Vault not configured: 503 on saving. A credential used by a job cannot be deleted (409) and does not change type | ✅ | 3 |
| CFG-46 | **Restraint and scan windows**: the scans run in the background, one job at a time, with limited concurrency (`Discovery:MaxConcurrency`, 10 hosts at a time by default), a range of /24 at the widest, 50 ports at most, a bounded duration (`Discovery:JobTimeoutMinutes`, 30 min); a scheduled job starts every `FrequencyHours` hours, within its window in local time (`Discovery:TimeZone`, a window may cross midnight, 20:00–06:00 by default). Manual run outside the window (202); a job already queued or running ⇒ 400. An SNMP scan requires an SNMP v2c community, the directory accepts a domain account, the sweep no credential; the credential is in the same perimeter as the job. A job that uses a vault credential is created by the Admin, who alone changes its type, target, port or credential (403 for the manager, since 2026-12-05): the manager, who never reads the secrets (CFG-45), cannot have them sent to a host of their choice; they rename it, schedule it, switch it on or off and run it. A failure records its reason, never the secret; a scan interrupted by a stop of the API is recorded as failed at restart; with the assisted CMDB switched on, a job can carry the option "Analyse with the Assisted CMDB" ([CMA-08](../assisted-cmdb.md#3-rules)): at its end, a candidate CI or a type is suggested for the assets left in the staging area, decided at reconciliation | ✅ | 3 |
| CFG-47 | **Obsolescence detection (NIS 2)**: the end of support of a hardware asset is the date on its record or that of the end-of-support register whose product appears in its system, vendor or model — the nearest wins. State: End of support passed, End of support near (less than 6 months), Supported, Not specified; shown in the inventory and the dashboard. Evidence in the NIS 2 assessment: [NIS-25](nis2-compliance.md#5-business-rules) | ✅ | 3 |
| CFG-48 | **Consistent application life cycle**: `AppLifecycle` Study, Development, Accreditation ⇔ CI Scheduled; In production, Deprecated ⇔ In service or Out of service; Retired ⇔ Retired (400 otherwise, § 4.3). With no life cycle entered, that of the status (Study, In production, Retired); when only the status changes, a life cycle that has become incompatible is aligned likewise | ✅ | 3 |
| CFG-49 | **Banners (passive fingerprint)**: on the open ports of an IP sweep, the discovery reads the identification line of an SSH server (port 22, sent on connection) and the `Server` header of a response to `HEAD /` on the plain HTTP ports (80, 8000, 8008, 8080), within 1.5 s at most, without authentication. Banner reduced to 120 printable characters, kept on the asset; it specifies the system (Ubuntu, Debian, Windows…), the vendor and the type when it names them. HTTPS (certificate): phase 3 | ✅ | 3 |
| CFG-50 | **Vendor by MAC prefix (OUI)**: an asset without a vendor known through SNMP receives the one of its MAC address prefix in the `MacVendors` database. The database is not supplied: the Admin imports the IEEE's public MA-L register (`oui.csv`), which replaces it; rows of another register or malformed ones discarded and counted. Locally administered (random) or group address: no vendor | ✅ | 3 |
| CFG-51 | **SNMP v3 and interfaces**: an SNMP scan uses a v2c community or a v3 user from the vault (USM security, RFC 3414: SHA-256 authentication by default, SHA-384, SHA-512 or SHA-1; AES-128 encryption by default, AES-192, AES-256, or none). MD5 and DES, broken, are refused (400). The two passphrases (at least 8 characters) are encrypted together in the vault (CFG-45); replacing one keeps the other. An agent that refuses access (user, passphrase or protocol) is treated as silent. The scan also reads the interface table (`ifTable`: name, kind, state, speed, MAC address; loopback excluded, 128 at most), kept on the asset; the first Ethernet interface with a vendor-assigned address gives the MAC address of the asset that has none | ✅ | 3 |
| CFG-52 | **SSH inventory (Linux, Unix)**: an SSH scan connects, with an SSH account from the vault (password, or OpenSSH or PEM private key and its passphrase), to the hosts of the range that open the job's port (22 by default, a single port), and runs a read-only script, without sudo: system (`os-release`, otherwise `uname`), hostname, vendor, model and serial number from the DMI when readable, installed software (dpkg, rpm or apk; 3,000 at most), active systemd services, TCP ports listening outside loopback, established TCP connections (CFG-56). The collection enters the staging area like the other sources (CFG-40); the software list is replaced at each collection. Account refused or silent host: no asset | ✅ | 3 |
| CFG-53 | **SSH host key: trust on first use**: the key of a host (algorithm, SHA-256 fingerprint) — or the TLS certificate of a hypervisor's API that the certificate authority does not vouch for (CFG-54) — is retained at the first inventory, per perimeter, address and port. A different key afterwards stops the connection before the credential is sent; the host is no longer inventoried and appears as "Key changed" (new fingerprint shown) until the Admin accepts the new key; they can also forget the host (the next key is then retained). The managers view the keys of their perimeters. As a security signal (possible interception), a changed key or certificate appears in "Urgent" of the console of the perimeter's managers and is notified to them, once per new fingerprint, email included (link to the keys tab) | ✅ (console and notification: F15, 2026-12-01) | 3 |
| CFG-54 | **Hypervisors**: a Proxmox VE scan (API token, PVEAuditor role) or a VMware vCenter scan (read-only account, vSphere Automation API, vCenter 7 and later) targets the https URL of the API and collects the nodes or ESXi hosts, and the virtual machines and containers (1,000 at most) with their MAC address, their system and, for vCenter with VMware Tools, their name and IP address; each machine carries its host. The certificate is checked by the certificate authority; failing that (self-signed), it is retained on first use (CFG-53). Access refused: the job fails with its reason, without the secret; the vCenter session is closed at the end of the scan | ✅ | 3 |
| CFG-55 | **Suggested relationships**: the discovery suggests "host Hosts machine" for each machine whose host is seen by the same job; nothing enters the CMDB without a decision. The perimeter's manager accepts the suggestion once both assets are reconciled with non-retired CIs of the suggestion's perimeter (a CI moved to another perimeter, PER-07, can no longer be linked and is no longer described to whoever does not see it, PER-05) — the relationship is then created (or recognised if it exists) — or dismisses it; an accepted or dismissed suggestion is not suggested again by later scans | ✅ | 3 |
| CFG-56 | **Network flows**: the SSH inventory collects the host's established TCP connections (outside loopback, 200 at most). A connection from a local listening port is inbound ("peer Connects to host", on that port), otherwise outbound ("host Connects to peer", on the peer's port). Inbound connections on the inventory's SSH port (the discovery's session, administration) are discarded. Only a peer that is a staging asset of the same perimeter (same IP address) gives a suggested relationship, validated as in CFG-55; the reason brings together the ports seen | ✅ | 3 |
| CFG-57 | **WinRM inventory (Windows)**: a WinRM scan queries, in WS-Management over HTTPS (port 5986 by default, a single port; HTTP not supported), the hosts of the range that open this port, with a Windows account from the vault (domain or local, member of "Remote Management Users") authenticated by NTLM — Basic is never offered. CIM classes read: system (`Win32_OperatingSystem`: name, version, server or workstation), DNS name and domain, vendor and model (`Win32_ComputerSystem`), serial number (`Win32_BIOS`), MAC address of the adapter that carries the scanned address, software (`Win32_InstalledWin32Program`), active services (`Win32_Service`), listening ports and established connections (`MSFT_NetTCPConnection`, flows of CFG-56; inbound on the WinRM and remote desktop ports discarded). An absent class (older Windows) is ignored. Certificate retained on first use (CFG-53). All hosts refuse the account: the job fails with its reason. **To be validated on a real Windows host**: tested against a fake WS-Management server (NTLM exchange, Enumerate and Pull) | ✅ (to be validated on real Windows) | 3 |
| CFG-58 | **Enrolment token** for inventory agents: a manager of the perimeter creates it (name, perimeter, validity from 1 to 90 days, 7 by default, number of enrolments allowed from 1 to 10,000, 100 by default); the token, prefixed `sae_`, is shown only once and is kept only hashed (SHA-256); it can be revoked. The list gives name, perimeter, author, expiry, enrolments made and allowed, state (active, expired, exhausted, revoked), never the token or its fingerprint. An enrolment token never submits a report | ✅ | 3 |
| CFG-59 | **Enrolment**: the agent exchanges the token once for its own **agent identity** (`POST /api/agent/enroll`, without a session, with the token, the hostname, the system and the agent's version): 201 with the agent's identifier and secret, returned only once, the secret kept hashed; unknown, expired, exhausted or revoked token: 401 without detail; beyond 10 refused attempts within the minute per address, 429 until the end of the minute (successful enrolments do not count: a mass deployment goes through; behind a proxy, the address seen is the proxy's). The same hostname re-enrolled in the same perimeter replaces the previous identity, revoked, and keeps its staging asset | ✅ | 3 |
| CFG-60 | **Report** (`POST /api/agent/report`, header `Authorization: Agent <identifier>.<secret>`, without a session; unknown, wrong or revoked identity: 401 without detail): JSON of 1 MiB at most (413 beyond, 400 if malformed or without a hostname) — hostname, FQDN and domain, system and version, type (`server` or `workstation`), vendor, model, serial number, interfaces (name, MAC, addresses; the asset's address is the first IPv4 outside loopback and link-local), installed software (name, version; 5,000 at most), active services (300 at most), agent version. It creates or updates the staging asset of the agent's perimeter, source "Agent", matched like the others (CFG-41, CFG-42, CFG-47); its software replaces the previous list; nothing is written to the CMDB. A report less than 30 minutes after the previous one: 429 with `Retry-After` | ✅ | 3 |
| CFG-61 | **Frequency**: the response to the report gives the perimeter's interval (24 hours by default, from 1 to 168, set by a manager); the agent sends when the service starts, then at this interval with 10 % jitter; without a network, it retries with an increasing delay (5 minutes, doubled up to 1 hour) and keeps only its last collection | ✅ (interval set and returned by the API; sending at start-up, jitter and retries by the agent, `Schedule.cs`; a 429 is waited out according to `Retry-After`) | 3 |
| CFG-62 | **Monitoring and revocation**: list of the perimeter's agents (hostname, system, version, enrolment, last report, staging asset); an agent **silent** for more than 30 days, or of a version older than the API's, is flagged (list, managers' Follow-ups console); a manager revokes it: 401 at its next report, the asset stays in the staging area. Screen: Network discovery, "Inventory agents" tab (tokens, agents, frequency) | ✅ | 3 |
| CFG-63 | **The agent**: self-contained single-file .NET executable, Windows x64 and Linux x64, installed as a service (Windows service under `LocalService`, systemd unit under a dedicated system user; the installation makes the root-only DMI files readable by its group alone, for the serial number). Configuration: S-Aloha's address and enrolment token, erased after enrolment; agent secret protected (machine DPAPI under Windows, file readable only by the agent's account under Linux). **HTTPS only**: certificate validated by the system store or by the authority supplied at installation; an `http://` address is refused. **Organisation's network only** (decision of 2026-12-05): the agent reaches the API on site or through the organisation's VPN; S-Aloha does not expose its routes on the Internet, and a workstation that never comes back to the network is not inventoried. It collects **no user data** (no logged-in account, files or browsing); its local log contains no secret | ✅ (2026-12-07: `agent/SAloha.Agent`, commands `run`, `once`, `inventory`, `version`; Windows inventory through the registry and the SMBIOS table, without WMI, Linux through os-release, DMI, dpkg, rpm or apk and systemctl; installation through `agent/install/`; see [Inventory agent](../inventory-agent.md)) | 3 |
| CFG-64 | **Distribution**: at each version, the agent's binaries (Windows x64 with an installation script, Linux x64 as an archive with the systemd unit) are published with their SHA-256 sums and a **provenance attestation** from the CI, verifiable by the organisation; neither Authenticode signature supplied nor automatic update: the organisation signs if it wishes and deploys through its own tools ([ADR-0026](../../decisions/adr-0026-nomadic-inventory-agent.md)) | ✅ (2026-12-07: workflow `agent.yml` on publication of a release, `scripts/publier-agent.sh`, `actions/attest-build-provenance`; archives `saloha-agent-<version>-linux-x64.tar.gz` and `-win-x64.zip`, `SHA256SUMS`; first publication with the next release; see [Inventory agent](../inventory-agent.md#6-installation-and-commands)) | 3 |

## 6. Deadlines, calculations and alerts

| ID | Rule | Status | Batch |
|---|---|---|---|
| CFG-20 | **Impact analysis of a change**: the record of a change shows, for its CIs, the downstream impact view and the services affected (CFG-21). "Impact" tab of a change's record: linked CIs, CIs affected downstream, services. | ✅ | |
| CFG-21 | **CI ↔ service attachment** (F5): a CI supports one or more catalogue services; the downstream impact view of a CI lists the services affected. A CI supports the services it is linked to; the impact view lists the services of the CI and of the CIs downstream. | ✅ | |
| CFG-22 | Notifications (SOC-21): CI moved to Out of service → owner and owners of the services affected | ✅ | |

## 7. Links with other practices

| Link | Direction | Rule | Status |
|---|---|---|---|
| CI → CI | Dependencies between applications, infrastructure and hardware (a physical server *hosts* a VM, which *hosts* an application) | CFG-02 to CFG-06 | ✅ |
| CI → Service | Services supported (CI ↔ service link) | CFG-21 | ✅ |
| CI → [Mapping](../mapping-and-resilience.md) | Map of a service, a CI or the CMDB; critical components; rebuild sheet, order and duration | CAR-01 to CAR-21 | ✅ |
| Incident → CI | Affected CI (application or server) | CFG-14 | ✅ |
| Change → CI | CI changed; schedule conflicts; upstream and downstream impact analysis | CHG-09, CFG-20 | ✅ |
| Problem → CI | CI at fault | Manual link | ✅ |
| Discovery → [NIS 2 compliance](nis2-compliance.md) | ReCyF inventory evidence (objectives 1 and 5: inventory, mapping, operational and security maintenance): state of discovery attached to an answer — CIs, staging area, shadow IT, obsolescence, agents | CFG-42, CFG-47, CFG-62, [NIS-25](nis2-compliance.md#5-business-rules) | ✅ |
| Discovery → [Continual improvement](continual-improvement.md) | Suggestion of a corrective action on an obsolete or unsecured asset | CFG-47 | 🔜 |

## 8. Console and indicators

Console: my CIs (My work) ✅; staging assets in conflict or to reconcile,
including unknown assets (Decisions, managers, CFG-40) ✅; CIs to verify — CIs In service
not verified for 12 months, same calculation as the follow-up: those I own,
groups included (My work), and those of the managed perimeters (Follow-ups, managers), with the
date of the last verification (CFG-15) ✅; inventory agents to follow up, silent for more
than 30 days or of a version older than the API (Follow-ups, managers, CFG-62) ✅; restoration tests to redo —
CIs on the map of a service In service without a successful test for 12 months: those I own (My work) and
those of the managed perimeters (Follow-ups, managers), with the date of the last successful test ([CAR-17](../mapping-and-resilience.md#33-rebuild)) ✅. To come: CIs Out of service for more than 7 days
(Follow-ups, managers, batch 2).

Pages of the practice: CI register ✅, inventory (CFG-39) ✅, staging area and record
of an asset (managers, CFG-40) ✅; discovery settings (jobs, vault, end of
support) ✅; "Verification" and "Discovery" (reconciled assets, managers) in the context column of a CI's record ✅.
Dashboard indicators: [Configuration & inventory](../reporting.md#8-configuration-and-inventory) tab
(REP-50 to REP-53).

| Indicator | Calculation | Status |
|---|---|---|
| Volume by status | Number of CIs per status | ✅ |
| CIs by type and environment | Distribution by `CiType` and `Environment` (REP-50) | ✅ CFG-31 |
| CMDB accuracy | Share of CIs In service verified less than 12 months ago | ✅ CFG-32 ([REP-54](../reporting.md#8-configuration-and-inventory)) |
| Most involved CIs | CIs linked to the most incidents over the period | ✅ CFG-33 (REP-54) |
| CIs without an owner or a relationship | Data quality | ✅ CFG-34 (REP-54) |
| Application portfolio coverage | Share of non-retired applications with their governance complete (CFG-43, REP-51) | ✅ CFG-35 |
| Assets in staging | Number of assets to reconcile and in conflict (managers, REP-53) | ✅ CFG-36 |
| Shadow IT | Number of unknown assets (CFG-42, REP-53) | ✅ CFG-37 |
| Asset obsolescence | Number of hardware assets past or near end of support (CFG-47, REP-52) | ✅ CFG-38 |

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/configuration-items` (filters `status`, `q`, `owner`, `type`, `perimeter`), `GET /api/configuration-items/{id}` | User | Register, record (relationships) |
| `GET /api/configuration-items/{id}/impact` | User | Upstream and downstream impact view, services affected (CFG-21); open incidents and changes linked to the CI and visible to the user, oldest first (`openIncidents`, `openChanges`, tool `ci_impact` of the [MCP server](../mcp-server.md)) |
| `GET /api/configuration-items/impact-of?type=&id=` | User | Impact of a record (change): linked CIs, CIs downstream, services (CFG-20) |
| `GET /api/configuration-items/inventory` (`retired=true`: retired included) | User | Inventory report (CFG-39) |
| `POST /api/configuration-items/{id}/verify` | User (owner) or Manager | Marks the record verified (CFG-15) |
| `POST /api/configuration-items`, `PUT /api/configuration-items/{id}` | User | Creation, change |
| `POST /api/configuration-items/{id}/relations`, `DELETE /api/configuration-items/relations/{id}` | User | Relationships |
| `DELETE /api/configuration-items/{id}` | Admin | Deletion |
| `POST /api/configuration-items/import` (`csv`, `perimeterId`; `?dryRun=true`: check only) | Admin | CSV import: all or nothing, report of the refused rows (CFG-30) |
| `GET /api/configuration-items/attribute-types` | User | Attributes defined per CI type (CFG-16) |
| `GET /api/discovery/staging` (filters `status`, `source`, `q`, `unknown`, `ci`, `perimeter`), `GET …/staging/summary`, `GET …/staging/{id}` | User, manager of the perimeter | Staging assets, counters; the record gives the recalculated match and the prefilled CI (CFG-40, CFG-41) |
| `POST …/staging/{id}/reconcile` (`action`: `update` + `targetCiId`, or `create` + `ci`), `POST …/staging/{id}/ignore`, `POST …/staging/{id}/restore`, `DELETE …/staging/{id}` | User, manager of the perimeter | Reconciliation, exclusion, restoration, deletion (CFG-40) |
| `GET /api/discovery/jobs`, `GET …/jobs/{id}`, `POST …/jobs`, `PUT …/jobs/{id}`, `POST …/jobs/{id}/run` | User, manager of the perimeter | Scan jobs, immediate run (202, CFG-46) |
| `DELETE /api/discovery/jobs/{id}` | Admin | Deletion of a job (refused while it runs) |
| `GET /api/discovery/credentials` | User, manager of a perimeter | List of the vault of their perimeters, without secrets (CFG-45) |
| `POST /api/discovery/credentials`, `PUT …/credentials/{id}`, `DELETE …/credentials/{id}` | Admin | Vault: creation, change and rotation of the secret, deletion (CFG-45) |
| `GET /api/discovery/end-of-life` | User | End-of-support register (CFG-47) |
| `POST /api/discovery/end-of-life`, `PUT …/end-of-life/{id}`, `DELETE …/end-of-life/{id}` | manager of a perimeter ([PER-13](../perimeters.md)) | Maintaining the register (CFG-47) |
| `GET /api/discovery/agent-tokens`, `POST …/agent-tokens`, `DELETE …/agent-tokens/{id}` | manager of the perimeter | Agent enrolment tokens: list, creation (token returned once), revocation (CFG-58) |
| `GET /api/discovery/agents`, `DELETE …/agents/{id}`, `PUT …/agents/settings` (`perimeterId`, `intervalHours`) | manager of the perimeter | Inventory agents: monitoring, revocation, reporting frequency (CFG-61, CFG-62) |
| `POST /api/agent/enroll`, `POST /api/agent/report` | enrolment token, then the agent's identity; without a session | Enrolment and reports of the agents (CFG-59 to CFG-61), reached from the organisation's network only ([ADR-0026](../../decisions/adr-0026-nomadic-inventory-agent.md)) |
| `GET /api/discovery/mac-vendors` | User | State of the vendor database: number of prefixes, last import (CFG-50) |
| `GET /api/discovery/ssh-host-keys` | User, manager of a perimeter | Retained SSH host keys, changed keys first (CFG-53) |
| `POST /api/discovery/ssh-host-keys/{id}/accept`, `DELETE …/ssh-host-keys/{id}` | Admin | Acceptance of a changed key, forgetting a host (CFG-53) |
| `GET /api/discovery/relations` (filters `status`, `asset`) | User, manager of the perimeter | Suggested relationships, with the CIs reconciled on each side and `ready` (CFG-55) |
| `POST /api/discovery/relations/{id}/accept`, `POST …/relations/{id}/dismiss` | User, manager of the perimeter | Acceptance (relationship created in the CMDB) or rejection of a suggestion (CFG-55) |
| `POST /api/discovery/mac-vendors/import` (`csv`: content of `oui.csv`, 12 MB at most; nginx allows 16 MB on `/api/`) | Admin | Import of the IEEE OUI register, replaces the database (CFG-50) |

API configuration (`Discovery` section): `VaultKey` (vault key, to be set before the
first credential and never changed afterwards), `IntervalMinutes` (sweep of due jobs,
5; 0: no scheduled run), `MaxConcurrency` (10), `JobTimeoutMinutes` (30),
`TimeZone` (Europe/Paris), `AutoReconcile` (true).

| ID | Rule | Status | Batch |
|---|---|---|---|
| CFG-30 | **Bulk import** (CSV: name, type, environment, location, owner, status): row-by-row validation, report of the refused rows, no partial save in case of a format error | ✅ (Admin; separator ";" or ",", BOM accepted, header mandatory, name and type required, status Scheduled and environment Production by default, owner = AD account; each row goes through the rules of a creation, including the uniqueness of the name per environment, also between rows of the file; a single refused row and nothing is created; check only possible; 5,000 rows at most; creations recorded in the audit log. "Import CIs" card of the register) | 3 |

## 10. Acceptance scenarios

- **CFG-03** — *When* a CI is linked to itself, *then* 400; an identical relationship already present, 409.
- **CFG-05** — *Given* `SRV-MAIL-01` *depends on* `FW-HQ-01`, *then* the downstream view of `FW-HQ-01` contains `SRV-MAIL-01`, and the upstream view of `SRV-MAIL-01` contains `FW-HQ-01`.
- **CFG-06** — *Given* A depends on B and B depends on A, *then* the impact view of A ends and lists B only once.
- **CFG-13** — *Given* a CI linked to an In progress incident, *when* a Manager retires it, *then* 400 citing the incident.
- **CFG-14** — *Given* a Retired CI, *when* it is linked to a new change, *then* 400.
- **CFG-17** — *Given* a CI `SRV-MAIL-01` in Production, *when* a second one with the same name is created in Production, *then* 409; in Acceptance, accepted.
- **CFG-39** — *Given* a server whose system contains "Windows Server 2008" and an end of support of that product that has passed, *when* the inventory is opened, *then* it is "End of support passed", source "Windows Server 2008"; a server whose record carries an end of support in 2 months is "End of support near", source "CI record".
- **CFG-40** — *Given* an asset discovered by a network scan without a matching CI, *when* the scan ends, *then* the asset is To reconcile in `DiscoveredAssets` and no CI has been created; a second scan that finds it again updates `LastSeenAt` without duplicating it. *When* the manager creates it as a Workstation CI In service without a serial number, *then* 400 (CFG-44).
- **CFG-41** — *Given* a staging asset with serial number `SN-48291`, equal to that of an existing CI, *when* the match is calculated, *then* the score is 100, the asset is Reconciled and the CI receives its IP address; matched by its IP alone, score 50 and In conflict; same hostname as a CI but another serial number, In conflict with the reason.
- **CFG-42** — *Given* a machine that answers ping and has open ports, absent from Active Directory and without a reconciled CI, *then* it is flagged as an unknown asset; *when* the next directory scan finds its computer account, *then* it no longer is.
- **CFG-43** — *When* an Application CI In service is created without an application code or without a business owner, *then* 400 listing what is missing; Scheduled, accepted; a second non-retired CI with the same code, 409.
- **CFG-45** — *Given* a credential saved in the vault, *when* a manager lists the vault, *then* the response does not contain the secret, only its existence; they cannot create one (403); the value stored in the database is encrypted ("v1:"…), and the scan receives the decrypted secret.
- **CFG-46** — *When* a job is created on a /16 network, *then* 400; *given* a running job, *when* it is run again, *then* 400.
- **CFG-48** — *Given* an application In service "In production", *when* it is retired without changing its life cycle, *then* it moves to "Retired"; *when* it is given the life cycle "Study" without changing status, *then* 400.
- **CFG-49** — *Given* a host that announces "SSH-2.0-OpenSSH_9.6p1 Ubuntu-3ubuntu13.5" on port 22, *when* the sweep finds it, *then* the asset carries this banner and the system "Linux Ubuntu".
- **CFG-50** — *Given* the OUI database imported with the prefix `0C5050`, *when* an asset with address `0c:50:50:00:00:10` is discovered without SNMP, *then* it receives the vendor of this prefix; a locally administered address receives none; a manager cannot import (403).
- **CFG-51** — *Given* an agent with a v3 user (SHA-256, AES), *when* a scan uses this user from the vault, *then* the asset carries the agent's name, location and interfaces; with a wrong passphrase, no asset; an MD5 or DES credential is refused (400).
- **CFG-52** — *Given* a Linux server and an SSH account without administrative rights in the vault, *when* the SSH scan runs, *then* the asset carries the system, the installed software (with its version), the active services and the listening ports; with a wrong password, no asset.
- **CFG-53** — *Given* a host already inventoried, *when* it presents another host key, *then* no credential is sent, no asset is collected and the host is "Key changed"; a manager cannot accept the key (403); after acceptance by the Admin, the inventory resumes.
- **CFG-54** — *Given* a Proxmox VE with a self-signed certificate and a token in the vault, *when* the scan runs, *then* the node, the VM and the container enter the staging area, each machine with its MAC address and its node, and the certificate is retained; with a wrong token, the job fails ("Access refused…"); if the certificate changes, the connection is refused.
- **CFG-55** — *Given* a node and a VM seen by the same scan, *then* "node Hosts VM" is suggested and no relationship is created; accepting before the VM is reconciled with a CI: 400; afterwards, the relationship exists in the CMDB; a dismissed suggestion is not suggested again. *Given* one of the two CIs moved to a perimeter the manager does not see, *then* the suggestion no longer describes that CI, is no longer ready, and accepting it returns 400.
- **CFG-56** — *Given* an application server connected to its database on ports 5432 and 6379, and a proxy connected to its port 443, *when* the SSH inventory runs, *then* "application Connects to database" (reason: ports 5432, 6379) and "proxy Connects to application" are suggested; an address outside the staging area gives nothing.
- **CFG-57** — *Given* a Windows server that accepts WinRM over HTTPS and an account in the vault, *when* the WinRM scan runs, *then* the asset carries the system and its version, the vendor, the model, the serial number, the software (over several enumeration pages), the active services and the listening ports; an inbound connection on the WinRM port is not a flow; a refused account makes the job fail without citing the secret.
- **CFG-58 / CFG-59** — *Given* an enrolment token allowed for 2 enrolments, *when* three workstations enrol, *then* the first two receive their identity (201) and the third 401; with the token revoked, a new enrolment returns 401 without detail.
- **CFG-60** — *Given* an agent enrolled in the "Head office" perimeter and a CI with serial number `SN-48291` in this perimeter, *when* the agent sends a report with this number, *then* the staging asset, with source "Agent", is matched with the CI (score 100) and its software is saved; a second report ten minutes later returns 429 with `Retry-After`.
- **CFG-62** — *Given* an agent revoked by a manager, *when* it sends a report, *then* 401 and its asset stays in the staging area; an agent without a report for 31 days appears in the manager's Follow-ups.
