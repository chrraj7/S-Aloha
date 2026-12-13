# 📖 Glossary

> The ITIL, S-Aloha, technical and Malagasy terms used in the interface and the documentation.

<sub>[← Documentation](../readme.md) · [Product](product.md) · [Business rules](business-rules.md) · [Architecture](architecture.md) · [Database](database.md) · [Frontend](frontend.md) · [Operations](operations.md) · [Security](security.md) · [Glossary](glossary.md)</sub>

## ITIL and practices

| Term | Definition |
|---|---|
| **ITIL** | Framework of good practices for IT service management (PeopleCert/Axelos). S-Aloha's practices take up the purposes of the **ITIL practices** ([ADR-0007](../decisions/adr-0007-itil-practices-and-common-core.md)). |
| **Practice** (ITIL) | A set of organisational resources designed to achieve a purpose (incident management, change enablement…). In S-Aloha: a practice, a module. |
| **Process** | A set of ITIL activities (incidents, problems, changes…). In S-Aloha, a practice is implemented by one module. |
| **Incident** | An interruption or degradation of a service; the purpose is to restore it as quickly as possible. |
| **Major incident** | An incident of exceptional impact, followed at the top of the managers' console until it is resolved. |
| **Service request** | A user's predefined request (access, hardware, information), approved then fulfilled. |
| **Problem** | The cause, unknown at first, of one or more incidents. Its root cause is sought. |
| **Known error** | A problem whose root cause is identified and for which a **workaround** is documented. |
| **Workaround** | A way to reduce or remove the impact of a problem while waiting for its permanent resolution. |
| **RCA** (*Root Cause Analysis*) | Root cause analysis. Three methods in S-Aloha: 5 Whys, Ishikawa, FTA. |
| **5 Whys** | A chain of successive “why?” questions down to the root cause. |
| **Ishikawa (6M)** | Fishbone diagram; causes sorted into six families: Method, Machine, Manpower, Milieu, Material, Measurement. |
| **FTA** (*Fault Tree Analysis*) | Fault tree: breakdown of an undesired event into causes combined by **AND** / **OR** gates. |
| **RACI** | Assignment matrix: **R**esponsible (does the work), **A**ccountable (answers for it, only one), **C**onsulted, **I**nformed. |
| **Impact × urgency** | The two axes that set the **priority**, P1 (the highest) to P4. |
| **MTTR** | *Mean Time To Resolve*: average resolution time — in days for problems (creation → closure), in hours for incidents (creation → resolution). |
| **Change** | The addition, modification or removal of anything that could affect a service. Types: **standard** (a template already assessed, pre-authorised), **normal** (assessed and authorised), **emergency** (to be implemented as soon as possible). |
| **Change enablement** | ITIL practice: assess the risks, authorise the changes, manage their schedule. |
| **Change authority** | The person or body that authorises a change; in S-Aloha, a manager. |
| **Change schedule** | The calendar of planned changes. |
| **Back-out plan** | The procedure to return to the previous state if a change fails. |
| **CI** (*Configuration Item*) | A component to manage in order to deliver a service (server, application, database…), related to other CIs. |
| **CMDB** | Configuration management database: the CIs and their relations (Configuration practice). |
| **Application portfolio** | Inventory of the applications, their governance (business owner, IT owner, criticality) and their lifecycle; the applications side of the ITIL *Portfolio management* practice, kept in the CMDB ([configuration](practices/service-configuration-management.md), CFG-43). |
| **Hardware assets** (*IT asset management*) | Inventory of the physical hardware (vendor, serial number, location, warranty, end of support); the hardware side of the ITIL *IT asset management* practice, kept in the CMDB, without the financial side ([configuration](practices/service-configuration-management.md), CFG-44). |
| **Unknown asset** (*Shadow IT*) | A device seen on the network by discovery, with no computer account in the directory and no matched CI (CFG-42). |
| **Staging area** | Waiting area for the automatically discovered assets, matched with the existing CIs before anything enters the CMDB (CFG-40, CFG-41). |
| **Inventory agent** | A service installed on a Windows or Linux workstation that sends this workstation's inventory to the staging area, over outbound HTTPS, on the organisation's network; no user data ([inventory agent](inventory-agent.md), CFG-58 to CFG-64). |
| **Enrolment token** | A `sae_…` secret created by a manager for a perimeter, limited in duration and uses: the agent exchanges it once for its identity, then erases it (CFG-58, CFG-59). |
| **Agent identity** | An identifier and a `saa_…` secret specific to one workstation, returned at enrolment: they only serve to submit its reports and are revoked one by one (CFG-59, CFG-62). |
| **Service catalogue** | The list of services delivered to the business, with their criticality and their service hours. |
| **Mapping** | Drawing of the CMDB in three tiers (Tier 2 Business, Tier 1 Applications and data, Tier 0 Infrastructure and technical components), at the scale of a service, a CI or the filtered CMDB ([mapping and resilience](mapping-and-resilience.md)). |
| **RTO, RPO** | Maximum tolerable downtime (*Recovery Time Objective*) and tolerable data loss (*Recovery Point Objective*), in hours; carried by the applications, the data and, as a target, by the services ([CAR-04](mapping-and-resilience.md#31-modèle-et-carte)). |
| **Critical path** | The longest chain of rebuild durations in a service's dependency graph: it gives the service's estimated rebuild duration ([CAR-18](mapping-and-resilience.md#33-reconstruction)). |
| **SLA** | *Service Level Agreement*: an agreement between the provider and a customer, with targets (availability, resolution times). |
| **Knowledge article** | A solution, procedure, documented known error or FAQ, published after validation and reviewed periodically. |
| **CSI** | *Continual Service Improvement*: continual improvement of the services (ITIL *continual improvement* practice). |
| **NIS 2** | European Directive (EU) 2022/2555 on the cybersecurity of important and essential entities; assessed in S-Aloha by the [NIS 2 compliance](practices/nis2-compliance.md) practice. |
| **ReCyF** | ANSSI's French Cyber Framework: 20 objectives, 4 pillars, 152 requirements that implement NIS 2; only its structure is in the repository ([ADR-0012](../decisions/adr-0012-nis2-framework-versioned-structure-imported-text.md)). |
| **IE / EE** | Important entity / essential entity within the meaning of NIS 2; an “IE/EE” requirement applies to both, an “EE” one to essential entities only. |
| **Regulatory notification** | Notification of a cyber incident to an authority within a legal deadline (NIS 2: ANSSI; GDPR: CNIL), attached to the incident; see [regulatory notifications](practices/regulatory-notifications.md). |
| **Significant incident** | Within the meaning of NIS 2, an incident whose impact on the provision of the services requires it to be notified; the qualification is up to the manager (INC-41). |
| **Awareness** | The moment the organisation learns about the security incident: starting point of the legal notification deadlines, in calendar hours; by default, the reporting of the incident (DRG-10). |
| **Early warning** | The first NIS 2 submission to the authority, within 24 h of becoming aware of a significant incident (DRG-10). |
| **Maturity** | A level from 1 (Initial) to 5 (Optimised) derived from the score of a NIS 2 assessment, on a scale inspired by CMMI (NIS-12). |
| **Gap** | For an assessed requirement: 3 minus the score obtained; the basis of the improvement actions (NIS-13, NIS-15). |
| **Hybrid search** | A search that combines **words** (PostgreSQL full text) and **meaning** (similarity between vectors); see [search](search.md). |
| **Embeddings** | Numeric vectors that represent the meaning of a text; produced by the `bge-m3` model, in the separate `embeddings` service ([ADR-0013](../decisions/adr-0013-hybrid-search-separate-embeddings-service.md)). |
| **Similar cases** | Articles, problems and resolved incidents close to an incident or a problem, offered on its record (RAG-06). |
| **RRF** | *Reciprocal Rank Fusion*: merging two rankings (words, meaning) by the sum of 1 / (k + rank), with k = 60. |
| **CAB** | *Change Advisory Board*: in S-Aloha, two distinct managers who authorise a high-risk normal change ([CHG-20](practices/change-enablement.md)). |
| **Post-implementation review** | Lessons learned after an emergency or failed change: what happened, causes, lessons ([CHG-15](practices/change-enablement.md)). |
| **Freeze period** | A period during which no non-emergency change can be scheduled ([CHG-25](practices/change-enablement.md)). |
| **Service hours** | The time slots during which a service is provided; SLA deadlines are counted in these hours ([SLM-14](practices/service-level-management.md)). |
| **Request template** | A predefined request of the request catalogue: subject, approval required or not, target time, fulfilment group ([REQ-20](practices/service-request-management.md)). |
| **First contact resolution** | An incident resolved without being taken on or changing owner ([INC-23](practices/incident-management.md)). |
| **Continual improvement register** (CIR) | The list of improvement opportunities, with their expected value, their priority and their progress. |
| **Continual improvement model** | The ITIL approach in seven steps: vision, current situation, target, plan, action, check, keep the momentum going. |
| **Resolution code** | The nature of an incident's resolution: fix applied, workaround, resolved without action, not reproducible, duplicate (linked to the incident kept). |
| **Closure code** | The reason for closing a problem: fixed, known error accepted (risk accepted without a fix), duplicate (linked to the problem kept), not pursued. |
| **Reference** | The identifier of a record: practice prefix, year, number (`INC-2026-0001`). Also used to link two records. |

## S-Aloha

| Term | Definition |
|---|---|
| **Core** | Code shared by every practice: authentication, directory, data, steering. |
| **Module** | Implementation of an ITIL practice (`Modules/<Practice>`, `modules/<practice>`). |
| **Registry** | `frontend/src/modules/registry.js`, the single source of the navigation: the practices and their status. |
| **Soon** | Status of a practice declared in the registry but without an interface (`status: 'soon'`). |
| **Steering** | Cross-cutting section of the menu: My console and Reporting. |
| **Practices** | Section of the menu that groups the eight ITIL practices (registers and views), visible to everyone. |
| **Settings** | Section of the menu reserved for managers and administrators: what sets **how the practices work** (catalogues, templates, freeze periods, frameworks). |
| **Administration** | Section of the menu reserved for the administrator: the **platform** itself (users and roles, health, audit log, clean-up). |
| **Optional feature** | A capability that the Admin turns on or off (assisted ticket triage, assisted CMDB, MCP server), run outside the API: in the shared `features` container or, for the MCP server, in its own; turned off, it is absent ([optional features](optional-features.md)). |
| **Proposal** | A change suggested by an optional feature; it is applied only if a user who has the right accepts it, and the audit log keeps its origin ([OPT-14, OPT-15](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)). |
| **Probable outage** | A group of at least three open incidents of one perimeter, linked by their service, their CI or their meaning, reported by assisted triage ([TRI-07](assisted-ticket-triage.md)). |
| **My console** | Home page per role, action-oriented: Urgent, Decisions, Follow-ups, My work and To follow up groups. |
| **✅ / 🔜 rule** | A functional rule implemented (✅) or to implement (🔜), identified by a stable code (`INC-06`); see the [conventions](business-rules.md#3-conventions-de-ce-référentiel). |
| **Batch** | Implementation order of the 🔜 rules: 1 robustness, 2 complete ITIL practice, 3 comfort<!-- site:hors --> ([batch 1 plan](practices/readme.md#plan-dimplémentation-conseillé--lot-1))<!-- /site:hors -->. |

## Technical

| Term | Definition |
|---|---|
| **AD** | Active Directory, the organisation's directory: source of identities and roles. |
| **LDAP / LDAPS** | Protocol for accessing the directory; LDAPS is its encrypted version (port 636). |
| **Bind** | Authentication against the LDAP directory (service account, or a user to validate their password). |
| **`sAMAccountName`** | The Windows sign-in identifier of an AD user; used as the identifier in S-Aloha. |
| **JWT** | A signed token issued at sign-in, carrying the name and the role, sent in the `Authorization: Bearer` header. |
| **Policy** | ASP.NET Core authorisation rule: `User`, `Manager`, `Admin`. |
| **Design token** | A named CSS variable (`--bg-surface`, `--accent-blue`…) redefined per theme. |
| **Proposed relation** | A relation between two staging assets deduced by discovery (“hypervisor Hosts VM”, “client Connects to server”); it enters the CMDB only if the manager accepts it ([CFG-55, CFG-56](practices/service-configuration-management.md)). |
| **Trust on first use** | A host's SSH key or self-signed certificate is kept at the first scan; if it changes later, no credential is sent until the Admin has accepted the new key ([CFG-53](practices/service-configuration-management.md)). |
| **OUI** | *Organizationally Unique Identifier*: the first 24 bits of a MAC address, assigned by the IEEE to a vendor; discovery deduces a device's vendor from it ([CFG-50](practices/service-configuration-management.md)). |
| **Banner** | Text that a network service announces about itself (SSH identification line, HTTP `Server` header), read without authentication to refine a device's system ([CFG-49](practices/service-configuration-management.md)). |
| **SNMP v3 / USM** | The SNMP version that authenticates (SHA-2) and encrypts (AES) the exchanges, per user (*User-based Security Model*); v2c only has a community in clear text ([CFG-51](practices/service-configuration-management.md)). |
| **WinRM / WS-Management** | Remote administration access to Windows, through SOAP messages over HTTPS (port 5986); discovery reads the inventory's WMI classes there ([CFG-57](practices/service-configuration-management.md)). |
| **NTLM** | Windows challenge-response authentication protocol, without sending the password; used by the WinRM inventory. |
| **Language model** | A model that produces text from a prompt; the assisted features query it through a single connector, in the `…/v1/chat/completions` format, and keep only validated proposals from it ([OPT-20 to OPT-28](optional-features.md#4-connecteur-de-modèle-de-langage)). |
| **Pseudonymisation** | Replacing, before sending to the language model, the addresses, host names, serial numbers and accounts with stable tokens (`IP_1`, `HOST_3`), restored in the response ([OPT-24](optional-features.md#4-connecteur-de-modèle-de-langage)). |
| **Assisted drafting** | Optional feature ([assisted drafting](assisted-drafting.md)): on a user's request, a language model prepares the draft of a knowledge article or of a major incident review; its dates, references and numbers are checked by computation, and the draft is applied only if its requester accepts it. |
| **MCP** | *Model Context Protocol*: the protocol through which an assistant (MCP client) calls the tools and reads the resources of a server; S-Aloha's MCP server is read-only ([MCP server](mcp-server.md)). |
| **Personal access token** | A secret created by a user for an MCP client, shown once, limited in time, revocable, valid only on the read routes ([MCP-03](mcp-server.md)). |
| **Internal port** | The API's second port, published nowhere, through which the `features` container of the optional features reads the events and submits its proposals ([OPT-11](optional-features.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)). |
| **ADR** | *Architecture Decision Record*: one structuring decision per file, in [`decisions/`](../decisions/). |

## Malagasy vocabulary

| Term | Meaning |
|---|---|
| **Aloha** | “First, before” — service comes first. |
| **Service alohan'ny zavatra rehetra** | “Service before all else” — explains the name on the sign-in page: *aloha* means “first” in Malagasy. |
| **Ny fahaiza-manao ho amin'ny tolotra tsara kokoa** | “Skills for a better service” — the maxim of the sign-in page, shown with this translation. |
