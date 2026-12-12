# 🕸️ CMDB mapping and resilience

> <!-- site:hors -->Work stream F19, done: the 21 rules on 2026-12-09, the screenshots the same day, the highlighting on 2026-12-10. <!-- /site:hors -->Until now the CMDB has read like an inventory: registers and
> records. Mapping **draws** it in three tiers: the business (the services) at the top, then
> the applications and their data, then the infrastructure and the technical components. It serves the organisation's
> **resilience**: knowing what an outage affects, what is critical and in which order
> to rebuild a service, with evidence for NIS 2. All the computations are deterministic,
> without a language model. Rule prefix: **CAR**. Decision:
> [ADR-0031](../decisions/adr-0031-mapping-and-resilience.md).

<sub>[← Service configuration management](practices/service-configuration-management.md) · [Service level management](practices/service-level-management.md) · [NIS 2 compliance](practices/nis2-compliance.md)</sub>

## 1. Purpose

After a major incident or a cyberattack, three questions matter: which service is
affected, what does it depend on, in which order should it be rebuilt. The CMDB already holds part of the
answers, but they can only be seen one record at a time. Mapping shows them at once and
adds what is missing for recovery: data as objects, the services' continuity
targets and a rebuild sheet per component.

What already exists, and that it does not redo:

| Existing | Rule |
|---|---|
| Three-layer model: applications, technical infrastructure, hardware | [CFG § 3.1](practices/service-configuration-management.md#31-modèle-à-trois-couches) |
| Directed relations between CIs: *Depends on*, *Hosts*, *Part of*, *Connects to* | [CFG-02, CFG-03](practices/service-configuration-management.md#5-règles-de-gestion) |
| Transitive impact view, upstream and downstream, direction in which an outage spreads | [CFG-04 to CFG-06](practices/service-configuration-management.md#5-règles-de-gestion) |
| Services supported by a CI, services affected, impact of a change, notifications | [CFG-20 to CFG-22](practices/service-configuration-management.md#6-délais-calculs-et-alertes) |
| Application portfolio: criticality, RTO and RPO, business and technical owners | [CFG-43](practices/service-configuration-management.md#5-règles-de-gestion) |
| Service catalogue: criticality, owner, service hours, SLA | [SLM-01](practices/service-level-management.md) |
| Relations proposed by discovery, then by the assisted CMDB | [CFG-55, CFG-56](practices/service-configuration-management.md#5-règles-de-gestion), [assisted CMDB](assisted-cmdb.md) |
| Computed discovery evidence for NIS 2 | [NIS-25](practices/nis2-compliance.md#5-règles-de-gestion) |

## 2. Model

Three tiers, from top to bottom, those of the work stream's proposal (maintainer's decision of
2026-12-09). The arrows follow the direction of the relations (source → target); the spread of an
outage follows CFG-05, completed by CAR-03.

```mermaid
flowchart TD
    subgraph T2 ["Tier 2 — Business"]
        SVC["Catalogue service<br/>criticality, target RTO and RPO"]
    end
    subgraph T1 ["Tier 1 — Applications and data"]
        APP["Application<br/>criticality, RTO, RPO"]
        DATA["Data<br/>RTO, RPO, GDPR"]
    end
    subgraph T0 ["Tier 0 — Infrastructure and technical components"]
        SRV["Servers, VMs, containers"]
        DB["Databases, software"]
        HW["Network, storage, workstations"]
    end

    APP -->|"Supports"| SVC
    APP -->|"Owns, Reads, Writes"| DATA
    SRV -->|"Hosts"| APP
    DATA -->|"Depends on"| DB
    SRV -->|"Connects to"| HW
```

The tiers do not replace the CMDB's three-layer model
([CFG § 3.1](practices/service-configuration-management.md#31-modèle-à-trois-couches)), which stays
as it is: Tier 1 takes up its applications layer, Tier 0 brings together its
“Technical infrastructure” and “Hardware” layers.

Each CI of a service's map can carry a **rebuild sheet** (CAR-15): duration,
recovery site, procedure, automation, confidence, restore tests. From these sheets and
the relations, the rebuild order (CAR-16) and the estimated duration of a service
(CAR-18) are computed. Every dependency is **required**: redundancy (a group that holds as long as *k*
of its *n* members hold) is not modelled in this work stream (ADR-0031).

The map of the Email service from the demo data, with the failure of its storage array simulated and the continuity
gaps above; its rebuild plan; the critical components.

![Map of a service in three tiers, simulated outage](../screenshots/31-cartographie-service.png)

![Rebuild plan of a service, in waves, with the estimated duration](../screenshots/32-plan-de-reconstruction.png)

![Configuration › Resilience: critical components](../screenshots/33-resilience.png)

## 3. Rules

### 3.1. Model and map

| ID | Rule | Status | Batch |
|---|---|---|---|
| CAR-01 | **Tiers**: the map sorts its nodes into three tiers, from top to bottom: **Tier 2 — Business** (the catalogue services, SLM-01); **Tier 1 — Applications and data** (Application and Data types); **Tier 0 — Infrastructure and technical components** (every other type: Server, Database, Network, Storage, Workstation, Software, Other). The tier is deduced from the type; it is not entered | ✅ (2026-12-09: each node of the maps carries its tier, `tier` 2, 1 or 0) | 3 |
| CAR-02 | **“Data” type**: a data set (customer base, data warehouse, document store), distinct from the “Database” type, which designates the engine. Like an application, it carries an RTO, an RPO (hours, positive) and GDPR sensitivity ([CFG § 3.3](practices/service-configuration-management.md#33-portefeuille-applicatif-citype--application)); owner mandatory In service ([CFG-11](practices/service-configuration-management.md#5-règles-de-gestion)) | ✅ (2026-12-09) | 3 |
| CAR-03 | **Data relations**: *Owns*, *Reads* and *Writes*, from an Application CI to a Data CI (400 for another source or target type); a Data CI has at most one owning application (*Owns*; 409 for the second); CFG-03 applies. Spread ([CFG-05](practices/service-configuration-management.md#5-règles-de-gestion)): the loss of the data affects the application that owns, reads or writes it | ✅ (2026-12-09; also for the relations proposed by the assisted CMDB) | 3 |
| CAR-04 | **Continuity of a service**: a service carries a **target RTO** and a **target RPO** (hours, positive, optional), kept by the managers like the rest of the catalogue ([SLM-01](practices/service-level-management.md)); the service record shows them with the consistency state (CAR-13) | ✅ (2026-12-09; the consistency state comes with CAR-13, step 3) | 3 |
| CAR-05 | **Map of a service**: the service, the CIs that support it ([CFG-21](practices/service-configuration-management.md#6-délais-calculs-et-alertes)), then, step by step, everything they depend on within the meaning of CFG-05 (the upstream of CFG-04); each CI once ([CFG-06](practices/service-configuration-management.md#5-règles-de-gestion)), with the relations between these nodes; retired CIs excluded. At most 500 nodes: beyond, the map is truncated and says so, with the number of nodes left out | ✅ (2026-12-09: `GET /api/services/{id}/map`, the service's “Mapping” tab) | 3 |
| CAR-06 | **Map of a CI**: centred on the CI, its upstream and its downstream (CFG-04) down to a chosen depth (1 to 5, 2 by default), and the services affected (CFG-21); same bound as CAR-05 | ✅ (2026-12-09: `GET /api/configuration-items/{id}/map`, “Show on the map”) | 3 |
| CAR-07 | **Map of the CMDB**: the non-retired CIs of the user's perimeters and their relations, filtered by perimeter, environment, tier, type, criticality or service. Beyond 500 nodes, the page asks for a filter instead of drawing | ✅ (2026-12-09: `GET /api/configuration-items/map`, Configuration › Mapping) | 3 |
| CAR-08 | **Perimeters**: a node of a perimeter the user does not see appears as “CI of another perimeter”, without reference, title or link ([PER-08](perimeters.md)); the map continues beyond it, and it counts in the computations (CAR-09, CAR-13, CAR-14, CAR-16, CAR-18). The services, a shared catalogue, are visible to everyone ([PER-05](perimeters.md)) | ✅ (2026-12-09) | 3 |
| CAR-09 | **Degraded service, step by step**: [CFG-18](practices/service-configuration-management.md#5-règles-de-gestion) extends to the service's map. An In service service is degraded as soon as a CI of its map (CAR-05) is Out of service, and no longer only a CI linked to it directly; the service record names the CI and the path that links it to the service | ✅ (2026-12-09) | 3 |
| CAR-10 | **Drawing**: by React Flow (`@xyflow/react`, [ADR-0031](../decisions/adr-0031-mapping-and-resilience.md)), on pages loaded separately (the rest of the interface does not load the library). The three tiers of CAR-01, in horizontal bands; a node shows the type, the reference, the title, the status and the criticality; an edge shows the relation, with an arrow in the direction an outage spreads. Positions computed per layer; moving a node is not saved. Zoom, pan, minimap, search for a node, filters; a click opens the record. Colours taken from the theme's tokens, light and dark ([ADR-0005](../decisions/adr-0005-token-based-visual-language-in-native-css.md)) | ✅ (2026-12-09; within a tier, what a node of the same tier depends on is placed on a row below it; an edge that skips a row goes round at a right angle to the right of the column) | 3 |
| CAR-11 | **Table view**: each map has its table view, with the same content (tier, CI, relation, related CI, distance), usable with the keyboard and a screen reader, exportable as CSV | ✅ (2026-12-09) | 3 |

### 3.2. Resilience

| ID | Rule | Status | Batch |
|---|---|---|---|
| CAR-12 | **“What if this component fails” simulation**: choosing a node highlights what it affects (the downstream of CFG-04) and the services affected, without modifying or notifying anything | ✅ (2026-12-09: on the displayed map; the choice can also be made with the keyboard, through a list) | 3 |
| CAR-13 | **Continuity consistency**, flagged on the map and the service record, without blocking: an application or data of its map whose RTO exceeds the service's target RTO; data whose RPO exceeds its target RPO; an application or data without an RTO, in the map of a service that has a target RTO; an estimated rebuild duration (CAR-18) above the target RTO | ✅ (2026-12-09: in the service's map and Configuration › Resilience; `GET /api/services/continuity`) | 3 |
| CAR-14 | **Critical components**: a CI is critical if it affects (the downstream of CFG-04) at least one service of High criticality or a Vital application. The list ranks them by number of services affected, highest criticality and shortest target RTO, and says whether their rebuild sheet is complete (CAR-15). In the user's perimeters | ✅ (2026-12-09) | 3 |

### 3.3. Rebuild

| ID | Rule | Status | Batch |
|---|---|---|---|
| CAR-15 | **Rebuild sheet** of a CI (“Rebuild” tab): rebuild duration (hours, one decimal, positive), recovery site (text 150), procedure (link to a knowledge article, [KB](practices/knowledge-management.md)), automation (None, Partial, Full) and its tool (text 100), confidence level (Low, Medium, High). Editable by whoever edits the CI; **complete** when the duration, the procedure and a successful restore test less than 12 months old (CAR-17) are there | ✅ (2026-12-09; the procedure is designated by the article's reference; a procedure of another perimeter already chosen is kept) | 3 |
| CAR-16 | **Rebuild order** of a service: the CIs of its map (CAR-05) sorted into **waves**. A CI comes after everything it depends on (CFG-05); wave 1 has no prerequisite. A dependency cycle is flagged, with the CIs involved, and the order is not given. Printable and exportable as CSV (wave, CI, duration, procedure, recovery site) | ✅ (2026-12-09; the service's “Rebuild” tab) | 3 |
| CAR-17 | **Restore tests**: the CI's owner or a Manager records a test (date, Successful or Failed result, comment), like a verification ([CFG-15](practices/service-configuration-management.md#5-règles-de-gestion)); the last test is shown on the rebuild sheet. A CI of a service's map without a successful test for **12 months** is chased with its owner (My work) and the perimeter's managers (Follow-ups) | ✅ (2026-12-09; chasers: My work, Follow-ups, Configuration › Resilience; `GET /api/configuration-items/restoration-due`) | 3 |
| CAR-18 | **Estimated rebuild duration** of a service: the longest chain of durations in the rebuild order (CAR-16), the CIs of one wave being rebuilt in parallel (critical path); the map shows this path. A CI without a duration makes the estimate **incomplete**: the record names the missing ones, never a zero duration | ✅ (2026-12-09) | 3 |

### 3.4. NIS 2 and steering

| ID | Rule | Status | Batch |
|---|---|---|---|
| CAR-19 | **Computed resilience evidence** (like [NIS-25](practices/nis2-compliance.md#5-règles-de-gestion)): on a requirement of the themes “Cartographie des systèmes d'information” (information systems mapping), “Continuité et reprise d'activité” (business continuity and recovery) or “Exercices, tests et entraînements” (exercises, tests and drills), “Attach the resilience state” adds to the answer a piece of evidence **frozen at its date**, computed within the assessment's perimeter: In service services mapped (at least one CI); services with target RTO and RPO, and those whose estimated duration meets the RTO; critical components with a complete rebuild sheet; restore tests less than 12 months old, failed, never done; inconsistencies (CAR-13). One per answer, next to the discovery one; as long as the assessment is not validated; requirement of another theme: 400 | ✅ (2026-12-09: evidence type `resilience`; services of the assessment's perimeter or supported by one of its CIs) | 3 |
| CAR-20 | **Indicators** (configuration reporting, managers, managed perimeters): share of In service services mapped, share with target RTO and RPO, critical components with a complete sheet, restore tests up to date, services whose estimated duration exceeds the target RTO | ✅ (2026-12-09: “Resilience” section of the Configuration and inventory tab, and its export) | 3 |
| CAR-21 | **MCP server**: a read-only `service_map` tool gives the map of a service or a CI and the rebuild order of a service, within the token's perimeters ([MCP server](mcp-server.md)) | ✅ (2026-12-09; the MCP server's “My work” also carries the restore tests to redo) | 3 |

## 4. Interface

| Place | Content | Status |
|---|---|---|
| Practices › Configuration › Mapping (`/configuration/map`) | Map of the CMDB in three tiers (CAR-07) and its filters; map of a CI (`?ci=`, CAR-06); search for an item; switch between map and table, CSV export (CAR-11) | ✅ |
| Practices › Configuration › Resilience (`/configuration/resilience`) | Critical components (CAR-14), restore tests to redo (CAR-17), continuity of the services: estimated duration and gaps (CAR-13, CAR-18) | ✅ |
| Service record | Target RTO and RPO, degradation and path (CAR-04, CAR-09); “Mapping” tab: map, continuity gaps (CAR-13), outage simulation (CAR-12); “Rebuild” tab: waves, estimated duration and critical path, CSV export, printing (CAR-16, CAR-18) | ✅ |
| CI record | “Show on the map” in the “Relations and impact” tab (CAR-06); “Rebuild” tab: sheet and tests (CAR-15, CAR-17); Data type and its relations (CAR-02, CAR-03) | ✅ |
| Reporting › Configuration and inventory | “Resilience” section (managers): services mapped, with target RTO and RPO, whose rebuild exceeds the RTO; critical components with a complete sheet; restore tests up to date (CAR-20) | ✅ |
| Console | Restore tests to redo: My work (owner), Follow-ups (managers) (CAR-17) | ✅ |
| NIS 2 assessment | “Attach the resilience state” on the targeted requirements (CAR-19) | ✅ |

## 5. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/services/{id}/map` | User, service visible | Map of a service (CAR-05, CAR-08), consistency (CAR-13) |
| `GET /api/configuration-items/{id}/map?depth=` | User, CI visible | Map of a CI (CAR-06) |
| `GET /api/configuration-items/map?perimeter=&environment=&tier=&type=&criticality=&service=` | User | Map of the CMDB (CAR-07); beyond 500 nodes, the number only |
| `GET /api/services/{id}/reconstruction` | User, service visible | Waves, estimated duration, critical path, CIs without a duration, possible cycle (CAR-16, CAR-18); `?format=csv` |
| `GET`, `PUT /api/configuration-items/{id}/reconstruction` | User; write: right to edit the CI | Rebuild sheet (CAR-15) |
| `POST /api/configuration-items/{id}/restoration-tests` | CI owner or Manager | Restore test (CAR-17) |
| `GET /api/configuration-items/critical` | User | Critical components (CAR-14) |
| `GET /api/configuration-items/restoration-due` | User | CIs of my perimeters on the map of an In service service, without a successful restore test for 12 months (CAR-17) |
| `GET /api/services/continuity` | User | In service services: target RTO and RPO, estimated duration, continuity gaps, those with gaps first (CAR-13, CAR-18) |
| `POST /api/assessments/{id}/responses/{requirementId}/resilience-evidence` | User | Computed resilience evidence (CAR-19); 400 outside the targeted themes or if the assessment is validated |

## 6. Acceptance scenarios

- **CAR-03** — *Given* an application “Claims Portal” that *reads* the data “Claims Base”, *when* “Claims Base” goes Out of service, *then* the impact view of “Claims Base” cites “Claims Portal” downstream; *when* a second application declares that it *owns* “Claims Base”, *then* 409.
- **CAR-05** — *Given* the service “Claims management” supported by “Claims Portal”, hosted on a VM itself hosted on a physical server, *when* its map is opened, *then* the service is in Tier 2, the application in Tier 1, the VM and the physical server in Tier 0.
- **CAR-08** — *Given* a VM of the Factory perimeter under an application of Headquarters, *when* a user of Headquarters only opens the service's map, *then* the VM appears as “CI of another perimeter”, without a name or a link, and the Headquarters physical server that hosts it appears below.
- **CAR-09** — *Given* a service linked to an application that depends on a database that is Out of service, *when* the service record is opened, *then* it is flagged as degraded, with the database and the path application → database.
- **CAR-13** — *Given* a service with a target RTO of 4 hours, one of whose applications has an RTO of 8 hours, *when* its record is opened, *then* the inconsistency is flagged and nothing is blocked.
- **CAR-16** — *Given* a physical server (2 h), a VM (1 h) that it hosts and an application (3 h) that the VM hosts, *when* the service's rebuild order is requested, *then* three waves in this order and an estimated duration of 6 hours (CAR-18); *when* a relation creates a cycle, *then* the cycle is flagged and no order is given.
- **CAR-18** — *Given* the same map without a duration for the VM, *when* the Rebuild tab is opened, *then* the estimate is said to be incomplete and names the VM.
- **CAR-17** — *Given* a CI of a service's map whose last successful test is 13 months old, *when* its owner opens the console, *then* the CI appears in My work among the restore tests to redo.
- **CAR-19** — *Given* an In progress assessment of the Headquarters perimeter and the requirement `13.1-EI/EE`, *when* a User attaches the resilience state, *then* a piece of evidence dated that day gives the mapped services and the restore tests of Headquarters only; on the requirement `10.A.1-EI/EE`, 400.
