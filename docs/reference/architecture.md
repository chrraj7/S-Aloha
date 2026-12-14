# 🏗️ Architecture

> How S-Aloha is built: containers, core and modules, authentication, API.

<sub>[← Documentation](../readme.md) · [Product](product.md) · [Business rules](business-rules.md) · [Architecture](architecture.md) · [Database](database.md) · [Frontend](frontend.md) · [Operations](operations.md) · [Security](security.md) · [Glossary](glossary.md)</sub>

## 1. Overview

```mermaid
flowchart LR
    U(["Browser<br/>React"]) -- HTTP --> W["web<br/>nginx"]
    MO(["S-Aloha Mobile<br/>iOS · Android"]) -- "HTTPS, Bearer" --> W
    W -- "/api/" --> A["api<br/>ASP.NET Core 11"]
    W -. "/mcp, optional" .-> MC["mcp<br/>MCP server"]
    MC -. "the user's token" .-> A
    F["features<br/>triage, assisted CMDB"] -. "internal port 8081, optional" .-> A
    A -- "EF Core" --> D[("db<br/>PostgreSQL 16 · pgvector")]
    A -- "LDAP(S) 389/636" --> AD[["Active Directory<br/>on-premises"]]
    A -. "HTTP 11434, optional" .-> E["embeddings<br/>Ollama · bge-m3"]
    A -. "S3, optional" .-> G["garage<br/>attachments"]
    AG(["Inventory agent<br/>Windows · Linux workstations"]) -. "outbound HTTPS, /api/agent/, optional" .-> W
```

Four base containers, orchestrated by `docker-compose.yml`: **web** (nginx serves the React build and proxies `/api/` to the API), **api** (ASP.NET Core 11), **db** (PostgreSQL 16 with the pgvector extension, [ADR-0022](../decisions/adr-0022-pgvector-similarity-in-postgresql.md), persistent `pgdata` volume) and **embeddings** (Ollama, `bge-m3` model, internal network only), optional: without it, search stays lexical ([search](search.md), [ADR-0013](../decisions/adr-0013-hybrid-search-separate-embeddings-service.md)). Three others only start with their profile: **garage** (`pieces-jointes`, S3-compatible storage of the attachments, [ADR-0020](../decisions/adr-0020-configurable-s3-attachments-and-smtp.md)), **features** (`fonctionnalites`, assisted triage and assisted CMDB, which only calls the API's internal port) and **mcp** (`mcp`, read-only MCP server, forwarded by nginx on `/mcp`) ([optional features](optional-features.md)).

Two clients use the API: the web interface, through the session cookie, and the mobile
app [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile) (iOS and Android, Expo,
separate repository), which asks for the token at sign-in and sends it as `Authorization: Bearer`
(§ 4). The mobile app carries no business rule: the API remains the sole judge of sessions,
rights and data.

Outside the containers, the **[inventory agent](inventory-agent.md)** (`agent/SAloha.Agent`,
[ADR-0026](../decisions/adr-0026-nomadic-inventory-agent.md)) is a service installed on
the organisation's Windows and Linux workstations: it enrols with a perimeter token, then
submits the workstation's inventory through `POST /api/agent/report`, over outbound HTTPS, on the
organisation's network; the report enters the staging area like the other discovered assets.

## 2. Stack

| Layer | Choice | Notes |
|---|---|---|
| Frontend | React 19 + Vite 8, react-router 7 | Static build served by nginx; no heavy UI dependency (native CSS with tokens, see [frontend.md](frontend.md)); React Flow (`@xyflow/react`) for the CMDB maps only, in a chunk loaded the first time a map is shown ([ADR-0031](../decisions/adr-0031-mapping-and-resilience.md)) |
| Backend | ASP.NET Core 11 Web API (.NET 11, supported until November 2028) | REST controllers, Swagger exposed on `/swagger` (Swashbuckle 11, OpenAPI 3) |
| ORM | Entity Framework Core 11 (11.0.1) | Npgsql provider; schema through EF migrations, applied at startup ([ADR-0008](../decisions/adr-0008-ef-migrations.md)) |
| Database | PostgreSQL 16 (Npgsql EF provider 11.0.0) | Replaceable by SQL Server (EF provider + compose image) |
| Directory | Novell.Directory.Ldap.NETStandard 4 (asynchronous API) | Service bind for the search, user bind for authentication; AD referrals ignored, including in the list of members of the role groups (ADM-10) and discovery's directory reading; directory unreachable (server absent, service account refused, `Ldap:TimeoutSeconds` timeout): 503 “Directory unreachable” at sign-in and search, never “invalid credentials” (R6, R7) |
| SNMP discovery | Lextm.SharpSnmpLib 12.5 (MIT licence) | Encoding of SNMP v2c and v3 messages and USM security (authentication, encryption); sending and waiting for responses bounded by a timeout, in `SnmpSession` (CFG-51) |
| SSH inventory | SSH.NET 2026.0 (MIT licence) | Connection by password or private key, host key check before authentication (CFG-53), read-only inventory script (CFG-52) |
| WinRM inventory | WS-Management (DSP0226) written in `WsManClient`, `HttpClient` and .NET's managed NTLM | Enumeration of CIM classes (Enumerate, Pull) over HTTPS; no GSSAPI library required in the image (CFG-57) |
| API auth | JWT Bearer (HS256, JwtBearer 11.0.1) | Claims: name, displayName, role, `adgroup` (one per direct AD group, SOC-10); configurable expiry |

Observability ([ADR-0017](../decisions/adr-0017-observability-json-log-and-opentelemetry.md)): JSON log
outside development, `traceparent` header on each response, OpenTelemetry traces and metrics
exported as OTLP if a collector is configured (`Core/Observability/Telemetry.cs`,
`ActivitySource` and `Meter` “SAloha”).

## 3. Code organisation: core and modules

S-Aloha is a **modular platform**: a **core** shared by every ITIL practice, and one **module** per practice. The ten modules of the registry are implemented (eight ITIL practices, Projects, NIS 2 compliance), all on a shared record core (`Record`, `RecordController`; problems moved onto it on 2026-10-12, their analyses and actions keep their own controllers) (see [product.md](product.md) and [ADR-0007](../decisions/adr-0007-itil-practices-and-common-core.md)).

```
backend/                              # SAloha.Api project (namespace SAloha.Api.*)
├── Program.cs                        # DI, JWT, policies, CORS, migrations at startup
├── Core/                             # core — depends on no module
│   ├── Administration/               # AdminController (users, health, global audit log), Duplicates (duplicates, ADM-40 to ADM-42), LastLogin, Heartbeats
│   ├── Attachments/                  # Attachment, AttachmentsController (attachments, S3 storage, SOC-25)
│   ├── Audit/                        # AuditEntry, AuditInterceptor (SOC-20 log), AuditController, ForcedTransition
│   ├── Auth/                         # AuthController, LdapService (also IUserDirectory: role of another account, INC-13), TokenService, AuthDtos
│   ├── Data/                         # AppDbContext, References (XXX-YYYY-NNNN), DatabaseSchema + Migrations/
│   ├── Comments/                     # Comment, CommentsController (comment thread, SOC-24)
│   ├── Directory/                    # DirectoryController, DirectoryEntry (AD search)
│   ├── Features/                     # optional features (ADR-0023): FeatureCatalog, FeatureGate and [RequiresFeature], ContainerProbe, FeaturesClient (calls to the container, OPT-16), FeatureStatus, FeaturesController; internal port and container token (InternalContract), event feed (FeatureEvents), proposals (Proposals, InternalProposalsController)
│   ├── Itil/                         # Priority (impact × urgency matrix → P1–P4)
│   ├── Links/                        # ItemLink, ItemLinks registry, LinksController (links between practices)
│   ├── Notifications/                # Notification, NotificationRead, Notifier (emission), DatedEvents (dated events), NotificationsController (SOC-21)
│   ├── Organisation/                 # OrganisationSettings, OrganisationLogo, LogoImage (PNG/WebP signature), OrganisationClock (organisation time, UtcClock), OrganisationController (ADR-0029)
│   ├── Observability/                # DatabaseReady (`/health/ready` probe), Telemetry
│   ├── Perimeters/                   # Perimeter, PerimeterAssignment, PerimeterAccess (effective role), PerimetersController (ADR-0014)
│   ├── Pilotage/                     # ConsoleController, ReportsController, DashboardController (cross-cutting views)
│   ├── Platform/                     # PlatformSettings, PlatformSettingsController (mail and storage), MailSender, ObjectStorage
│   ├── Search/                       # SearchController, HybridSearch, SearchIndexer, IndexQueue, Chunker, EmbeddingClient (hybrid search)
│   └── Records/                      # Record (base entity), RecordController<T,TDto>, Allowed, Dates
└── Modules/
    ├── ProblemManagement/            # Problem management: Problems, Analyses, Actions
    ├── IncidentManagement/           # Incident management: Incidents
    ├── ServiceRequestManagement/     # Service request management: ServiceRequests
    ├── ChangeEnablement/             # Change enablement: Changes (+ schedule)
    ├── ServiceConfigurationManagement/ # Service configuration: ConfigurationItems (+ relations), discovery (Discovery/: collectors, staging area, vault)
    ├── ServiceLevelManagement/       # Service levels: Services, Agreements
    ├── KnowledgeManagement/          # Knowledge: Knowledge
    ├── ContinualImprovement/         # Continual improvement: Improvements
    ├── ComplianceAssessment/         # NIS 2 compliance: Assessments, framework
    └── ProjectManagement/            # Projects: Projects and their components (phases, sprints, work items…)
        # each module: Controllers/ and Models/ (Entities.cs: entities and input DTOs; Views.cs: response DTOs)
        # a practice's internal reads for the features container: Controllers/Internal*Controller.cs (OPT-13)

features/SAloha.Features/             # features container, outside the API (ADR-0023), without database access
├── AssistedCmdb/                     # assisted CMDB: AssistedCmdb (analysis → batches → proposals, reports), CmdbTasks (instructions, schemas, input, reading)
├── AssistedDrafting/                 # assisted drafting: AssistedDrafting (request → sources → draft, reports), DraftingSources (RED-05), DraftingTasks (instructions, schemas, RED-08), Facts (RED-07)
├── Host/                             # ContainerHost (token, /health), ApiClient (the API's internal port), EventLoop (feed, one queue per feature), EmbeddingClient
├── LanguageModel/                    # language model connector (OPT-21 to OPT-28): LanguageModelClient, ModelGate (one request at a time, requests first), Pseudonymizer (tokens), SchemaCheck (output), LanguageModelEssay (test, OPT-26)
└── TicketTriage/                     # assisted ticket triage: TicketTriage (feed → proposals, outages), TriageRules (vote, impact, reasons), OpenIncidents (index of open incidents, correlation)

features/SAloha.Mcp/                  # mcp container, read-only MCP server (ADR-0024): no database, no secret, no internal port
├── McpHost.cs                        # /health, then on /mcp: origin (403), limit per token (429), token recognised by the API (404, 401, 503)
├── PublicApi.cs                      # the API's public read routes, with the user's token (MCP-02)
├── ReadTools.cs                      # the seven tools (MCP-05, including service_map, CAR-21) and their log line (MCP-09)
└── Shaper.cs                         # entered fields under “userEntered” (MCP-07), lists and texts cut (MCP-08)

agent/                                # inventory agent (CFG-63, ADR-0026), installed on the workstations: see inventory-agent.md
├── SAloha.Agent/                     # standalone executable: AgentWorker (service), AgentRunner (cycle), AgentApi (HTTPS), AgentConfig, IdentityStore, Schedule
│   └── Inventory/                    # collection: Inventory (name, interfaces), LinuxInventory, WindowsInventory, Smbios
├── install/                          # linux/ (install.sh, systemd unit, tmpfiles rule), windows/ (install.ps1)
└── README.md                         # attached to the archives published with each release (scripts/publier-agent.sh, agent.yml workflow, CFG-64)
```

### Shared core of the practices (`Core/Records`)

The practices other than problems inherit from the same core:

- **`Record`** — unmapped base class (one table per practice): `Id`, `Reference`,
  `Title`, `Description`, `Status`, AD owner (`OwnerType`, `OwnerId`,
  `OwnerDisplayName`), traceability (`CreatedBy`, `CreatedAt`, `UpdatedAt`).
- **`RecordController<T, TDto, TView>`** — shared CRUD API; `TView` is the response (DTO, `View(e)`), never the entity ([ADR-0016](../decisions/adr-0016-api-responses-as-dtos.md)); a JSON converter (`Core/Data/EntityGuard.cs`) refuses any EF entity in a response or a request, and `OpenApiTests` freezes the views' fields (`tests/SAloha.Api.Tests/openapi-reponses.json`): list (`status`, `q`, `owner=me`; `page` and `size`, 25 by default and 200 at most, return a page and its total in the `X-Total-Count` header, without `page` the list stays whole; `sort` chooses the order — `reference`, `status` (lifecycle order), `priority` for incidents and problems, `dueDate` for requests and improvements, `-` prefix for descending order, a missing date last; without `sort` or with an unknown key, from the most recent to the oldest; filters specific to a practice: `Filter`, and `MemoryFilter` for a computed state, applied before the page),
  detail, creation with a reference (`References.CreateAsync`), modification with a check
  of the status, deletion (Admin, links included). A module only declares its prefix,
  its statuses and its rules: `Transitions` (graph of the allowed transitions, SOC-05,
  served by `GET …/transitions`; 400 refusal “Transition from A to B not allowed” with the
  reachable statuses), `Apply` (fields and closed values), `RequiresManager`
  (reserved statuses — `IsManager` applies on the record's perimeter, PER-06), `CheckStatus` (conditions of the status, checked at each
  save), `OnStatusChanged` (timestamps), `ConflictAsync` (forbidden duplicate,
  409 refusal: unique CI name per environment), `StatusAfterEdit` (status to which
  a non-manager's modification brings the record back), `RequiresManager(from, to)` (status reserved according to the original status: reactivating an archived article), `InitialStatus`, `ManagerOnly`
  (catalogues), `CanCreate` and `CanEdit` (right to create, to modify a record
  according to its saved values: a project is modified by its project manager; by default
  `ManagerOnly`), `OnNotify` (notified events of the practice, SOC-21; the assignment to the owner is notified by the core), `OnCreatedAsync` (dependent objects created after the save: proposed
  phases of a project), `BeforeSaveAsync` (computed values that query the database, just
  before the save: an incident's SLA deadline, INC-21), `Filter`/`Search`/`WithDetails`, `ListItems` (columns of the register).
  The `[MaxLength]` lengths are checked before the save (`Lengths`).
- **`References.CreateAsync`** — yearly reference `XXX-YYYY-NNNN` (highest number + 1,
  new attempt on a collision of the unique index); also used by problems.
- **Proposals of the optional features** ([OPT-15](optional-features.md#3-contract-between-the-api-and-the-features-container)) — each
  register serves `GET …/{id}/proposals` and `POST …/{id}/proposals/{proposal}/reject`; a `PUT`
  that carries `X-S-Aloha-Proposal` applies the proposal through the normal path (rights, `Fill`,
  transitions, conflicts), under the feature's origin in the audit log
  (`AuditOrigin.Use`), then marks it accepted or corrected. Deletion takes the proposals with it.

**Scope by perimeter** (`Core/Perimeters/PerimeterAccess`, [PER-03 to PER-07](perimeters.md)):
the user's effective role on each perimeter, loaded once per request. The core
filters the registers (`InScopeAsync`), answers 404 out of scope (`VisibleAsync`, also for a
module's own routes), evaluates `IsManager` on the record's perimeter
(`ActOn`) and checks the choice (`ChooseAsync`) and the change (`CheckMoveAsync`) of
perimeter. `SharedWithAll` declares a catalogue readable by everyone (service catalogue,
published articles). The cross-cutting views follow the same scope (PER-08, PER-09): links
(`LinkTarget.PerimeterId`, `Shared`), search (filter after ranking), console (steering
limited to the managed perimeters) and reporting (`Core/Pilotage/ReportScope`, `perimeter` parameter).

Dependency rules:
- a **module** can use the core (auth, directory, `AppDbContext`);
- the **core** does not import a module's code, except `Core/Pilotage`, `Core/Data` and `Core/Links`, which aggregate the modules' data (console, reporting, `DbSet`, registry of linkable types);
- a module does not call another module directly: the links between practices go through `Core/Links` (`ItemLinks` table).

Adding a module: create `Modules/<Practice>/{Controllers,Models}` — entity derived from `Record`, DTO implementing `IRecordDto`, controller derived from `RecordController` —, declare its `DbSet` and the unique index of its reference in `AppDbContext`, register it in `ItemLinks.Kinds` if it can be linked, then its interface on the frontend side (see [frontend.md](frontend.md) § Adding a module).

## 4. Authentication and authorisation

```mermaid
sequenceDiagram
    participant N as Browser
    participant A as API
    participant AD as Active Directory
    N->>A: POST /api/auth/login (identifier, password)
    A->>AD: service account bind, user lookup
    A->>AD: bind with the user's DN and password
    AD-->>A: OK + memberOf groups
    A-->>N: HttpOnly saloha_session cookie (JWT), displayed profile
    N->>A: requests with the cookie and the X-S-Aloha header
```

1. `POST /api/auth/login`: the API connects to AD with the **service account** (`Ldap:BindUser`), looks up the user (`Ldap:UserFilter`), then validates the password with a **bind with the user's DN**.
2. The `memberOf` groups are compared with the `Ldap:Groups` mapping (Admin > Manager > User). No matching group ⇒ sign-in refused.
3. A **JWT** is issued with the role as a claim; it carries the `sAMAccountName` returned by the directory, not the identifier as typed (like `LoginResponse.username`). Comparisons of identifiers (console “My …”, `assignee` filter of `GET /api/actions`) ignore case. The token also carries the user's **direct AD groups** (`adgroup` claims, short name): “mine” (`owner=me`, console, actions of which I am R, A, C or I) includes what is assigned to one of their groups (SOC-10, PRB-26; `Core/Auth/Principals.cs`). It is set in an `HttpOnly` `saloha_session` **cookie**, `SameSite=Strict`, limited to `/api`, `Secure` over HTTPS (`X-Forwarded-Proto` behind nginx): the frontend never reads it; it only keeps the displayed profile, and finds the session again through `GET /api/auth/me`. A modification carried by the cookie requires the `X-S-Aloha: 1` header (CSRF, 403 otherwise). An API client (script, [mobile app](https://github.com/chrraj7/S-Aloha-mobile)) asks for the token at sign-in (`returnToken`) and sends it as `Authorization: Bearer` ([ADR-0018](../decisions/adr-0018-token-in-httponly-cookie-and-csp.md)).
4. On the API side, three nested policies: `User` (every role), `Manager` (Manager + Admin), `Admin`.
5. The console (`GET /api/console`) builds its response **on the server side** according to the token's role; the frontend only receives the authorised blocks, sorted to put what can be acted on first.

Security model and hardening points: [`security.md`](security.md).

## 5. Data model

One PostgreSQL database, a single `AppDbContext` declaring the entities of every module.
Problem management module: `Problem 1──∞ RcaAnalysis`, `Problem 1──∞ CorrectiveAction 1──∞ RaciAssignment`,
RCA analyses stored as JSON (`DataJson`) to add a method without a schema
change. Other practices: one table per entity derived from `Record`, plus
`CiRelationships` (CI ↔ CI) and `Agreements → Services`; links between practices in `ItemLinks`. Detail of the tables, constraints and JSON formats: [`database.md`](database.md).

The API's JSON serialisation: `ReferenceHandler.IgnoreCycles` (`backend/Program.cs`), as
a safety net; responses are DTOs (ADR-0016), never EF entities with their navigations.

## 6. API (summary)

| Method / Route | Policy | Business role | Location |
|---|---|---|---|
| GET `/api/admin/users`, GET `/api/admin/health`, GET `/api/admin/audit`, GET `/api/admin/audit/export`, GET `/api/admin/duplicates`, POST `…/duplicates/merge`, POST `…/duplicates/dismiss` | Admin | Users and roles (directory, ADM-10 to ADM-13), duplicates (detection, merge, ADM-40 to ADM-42), platform health, global audit log and CSV export (ADM-20 to ADM-31) | Core/Administration |
| POST `/internal/proposals` | `features` container token, internal port | Submission of a proposal, checked (OPT-14) | Core/Features |
| GET, PUT `/internal/assisted-cmdb/analyses/{id}`; GET `/internal/configuration-items?perimeter=&after=` | `features` container token, internal port, assisted CMDB turned on | Assisted CMDB analysis: reading by the container, reports (In progress, Done, Failed with a reason); CIs of a perimeter, page after page (CMA-01, OPT-13) | Modules/ServiceConfigurationManagement |
| POST `/internal/outages` | `features` container token, internal port, triage turned on | Report of a probable outage by assisted triage: group formed (managers notified once), updated or closed; a single perimeter (TRI-07, TRI-11) | Modules/IncidentManagement |
| GET `/api/incidents/{id}/triage` | User, incident visible, triage turned on (404 otherwise) | The incident's probable outage for the banner: number, since, link, visible members, proposed parent, major declaration possible (TRI-07) | Modules/IncidentManagement |
| POST `/api/triage/suggest` | User, triage turned on (404 otherwise) | Suggestions while an incident is entered, forwarded to the `features` container within 2 s at most (OPT-16), in the agent's perimeters; visible sources and close incidents only (TRI-02, TRI-11) | Modules/IncidentManagement |
| GET `/internal/incidents/{id}`, `/internal/incidents/open`, POST `/internal/search/similar`; GET `/internal/configuration-items?ids=`, `/internal/services`, `/internal/categories?practice=` | `features` container token, internal port, a feature that uses it turned on (403 otherwise: `[InternalFeature]`) | Assisted triage reads in the views of the public API: incident and linked CIs, resolved neighbours in the given perimeters, CIs, services, categories (OPT-13, [triage § 5](assisted-ticket-triage.md#5-api)) | Modules/IncidentManagement, Modules/ServiceConfigurationManagement, Modules/ServiceLevelManagement, Core/Itil |
| GET `/api/<practice>/{id}/proposals`, POST `…/{id}/proposals/{proposal}/reject`; PUT `/api/<practice>/{id}` with `X-S-Aloha-Proposal` | User, right to modify | A record's proposals, rejection, acceptance through the practice's route (OPT-15) | Core/Records |
| GET `/internal/events` | `features` container token, internal port 8081 only | Event feed of the optional features, cursor, purge at 7 days (OPT-10 to OPT-12) | Core/Features |
| GET `/api/features` | User | Keys of the turned-on optional features, read by the interface's registry (OPT-04) | Core/Features |
| GET, POST `/api/me/tokens`, DELETE `/api/me/tokens/{id}`, GET `/api/me/tokens/current`; GET `/api/admin/tokens`, DELETE `/api/admin/tokens/{id}` | User; none for `current`; Admin — MCP server turned on (404 otherwise) | Personal access tokens of the MCP server: creation, list, revocation (MCP-03, MCP-04, MCP-09); the token presented, for the `mcp` container, 401 without a valid personal token (MCP-01) | Core/Auth |
| GET `/api/admin/features`, PUT `/api/admin/features/{key}` | Admin | Optional features: container checked, dependencies, activation and turning off traced (OPT-01 to OPT-07, [ADR-0023](../decisions/adr-0023-optional-features-and-language-model.md)) | Core/Features |
| GET, PUT `/api/admin/features/{key}/settings`; GET `/internal/features/{key}/settings` | Admin; container token, internal port, feature turned on | A feature's own settings, bounded and traced in the audit log; read by the container (OPT-02, OPT-07, TRI-13) | Core/Features |
| GET, PUT `/api/admin/settings/language-model`, POST `…/test`, GET `…/usage`; GET `/internal/language-model`, POST `/internal/language-model/calls` | Admin; container token, internal port, assisted CMDB turned on | Language model: settings, location checked by resolution, key in the vault never returned; test through the container, counters; reading by the container, call traces kept 90 days (OPT-20, OPT-22, OPT-23, OPT-26, OPT-27) | Core/Features |
| GET/PUT `/api/admin/settings/mail`, POST `…/mail/test`, GET/PUT `/api/admin/settings/storage`, POST `…/storage/test` | Admin | Mail (SMTP) and S3 storage of the attachments, set and tested from the console (ADM-60 to ADM-63, [ADR-0020](../decisions/adr-0020-configurable-s3-attachments-and-smtp.md)) | Core/Platform |
| GET `/api/organisation`, GET `/api/organisation/logo?theme=&v=`; GET `/api/organisation/calendar`; GET/PUT `/api/admin/settings/organisation`, PUT/DELETE `/api/admin/settings/organisation/logo?theme=` | — (anonymous); User; Admin | Organisation: public identity and time zone (read without a session by the sign-in page and the mobile app), logos, working calendar offered to a new service; the Admin's settings, an absent field unchanged, traced in the log ([ORG-01 to ORG-18](organisation.md), [ADR-0029](../decisions/adr-0029-organisation-identity-and-time.md)) | Core/Organisation |
| GET `/api/categories?practice=`, POST, PUT `/{id}`, DELETE `/{id}` | User (read), Manager (write) | Incident and problem categories (ADM-50 to ADM-52, SOC-27) | Core/Itil |
| GET `/health/live`, GET `/health/ready` | — (anonymous) | The orchestrator's probes (O1): process liveness; readiness, database included (503 otherwise). Response limited to the state (`Healthy`, `Unhealthy`) | Program.cs, Core/Observability |
| POST `/api/auth/login`, POST `/logout`, GET `/me` | — (`me`: User) | AD authentication → session cookie (token in the response on `returnToken`), sign-out, the session's user | Core/Auth |
| GET `/api/console?perimeter=&limit=` | User | Console per role, action-oriented (“to handle” / “to follow up” blocks); `limit` caps each list and returns the totals (`totals`) | Core/Pilotage |
| GET `/api/console/counters` | User | Counters of the navigation's queues: staging assets to handle, open assisted CMDB proposals, in the managed perimeters (NAV-04) | Core/Pilotage |
| GET/POST `/api/problems`, GET `/api/problems/{id}`, GET `/api/problems/transitions` | User | List (status, text, `owner`, `perimeter` filters), detail, reporting | Modules/ProblemManagement (core) |
| PUT `/api/problems/{id}` | Manager of the perimeter | Qualification, statuses, root cause, workaround, problem manager; forced transition (Admin) | Modules/ProblemManagement (core) |
| DELETE `/api/problems/{id}`, GET `/{id}/deletion` | Admin | Deletion; what it takes with it (SOC-14). Each register of the core serves the same `GET …/{id}/deletion` | Modules/ProblemManagement, Core/Records |
| GET/POST/PUT `/api/problems/{id}/analyses[...]` | User | RCA analyses (DELETE: Manager) | Modules/ProblemManagement |
| GET `/api/actions`, POST `/api/problems/{id}/actions`, PUT `/api/actions/{id}`, POST `/{id}/request-approval`, PUT `/{id}/change` | User | Actions + RACI, approval by the A (PRB-25), change of the fix (PRB-27) (DELETE: Manager) | Modules/ProblemManagement |
| GET/POST/PUT `/api/incidents[/{id}]` | User | Incidents (DELETE: Admin); register views: `major=1` (major ones), `sla=at-risk` (SLA at risk or breached, INC-24) | Modules/IncidentManagement |
| GET/POST/PUT `/api/requests[/{id}]` | User | Requests; Approved/Rejected: Manager (DELETE: Admin) | Modules/ServiceRequestManagement |
| GET/POST/PUT `/api/changes[/{id}]`, GET `/api/changes/schedule?from=&to=` (`to` excluded, optional), GET `/api/changes/{id}/conflicts` | User | Changes, schedule and conflicts; Authorised/Rejected: Manager (DELETE: Admin) | Modules/ChangeEnablement |
| GET/POST/PUT `/api/configuration-items[/{id}]`, GET `/{id}/impact`, GET `/impact-of?type=&id=`, GET `/inventory`, POST `/{id}/relations`, POST `/{id}/verify`, DELETE `/relations/{id}`, GET `/attribute-types`, POST `/import` (Admin), GET `/map`, `/{id}/map?depth=`, GET/PUT `/{id}/reconstruction`, POST `/{id}/restoration-tests`, GET `/critical`, `/restoration-due` | User | CIs, attributes per type (CFG-16), CSV import (CFG-30), relations, maps of the CMDB and of a CI in three tiers (CAR-06 to CAR-08), rebuild sheet and restore tests (CAR-15, CAR-17), critical components and tests to redo (CAR-14, CAR-17), transitive impact view, services affected, linked open incidents and changes (MCP-05), impact of a change (CFG-20), inventory report (CFG-39), verification by the owner or a manager (CFG-15) (DELETE of a CI: Admin) | Modules/ServiceConfigurationManagement |
| `/api/discovery/staging[/{id}]` (GET: `open=true` for the assets to handle, `page` and `size` with the total in `X-Total-Count`, `assisted` per asset with the assisted CMDB turned on; `summary`, POST `reconcile`, `ignore`, `restore`, DELETE), `/api/discovery/jobs[/{id}]` (GET, POST, PUT, POST `run`, DELETE: Admin; POST and PUT of a job with a vault credential: Admin for the type, the target, the port and the credential, CFG-46), `/api/discovery/credentials[/{id}]` (GET; write: Admin), `/api/discovery/end-of-life[/{id}]` (GET; write: Manager), `/api/discovery/mac-vendors` (GET; POST `import`: Admin), `/api/discovery/ssh-host-keys[/{id}]` (GET; POST `accept`, DELETE: Admin), `/api/discovery/relations[/{id}]` (GET, POST `accept`, `dismiss`), `/api/discovery/agent-tokens[/{id}]` (GET, POST, DELETE), `/api/discovery/agents[/{id}]` (GET, DELETE; PUT `settings`) | User, manager of the perimeter | Staging area, scan jobs, credentials vault, ends of support, vendors by MAC prefix, host keys and certificates, proposed relations (CFG-40 to CFG-55), enrolment tokens, inventory agents and their frequency (CFG-58 to CFG-62); run in the background (`DiscoveryWorker`, `DiscoveryQueue`) | Modules/ServiceConfigurationManagement |
| POST `/api/agent/enroll`; POST `/api/agent/report` | Without a session: enrolment token, then `Authorization: Agent <id>.<secret>` | Enrolment and reports of the inventory agents, into the staging area through `MatchingEngine` (CFG-59 to CFG-61); organisation's network only (ADR-0026) | Modules/ServiceConfigurationManagement |
| GET/POST `/api/changes/{id}/approvals`; `/api/change-freezes` (GET `?from=&to=`); `/api/standard-changes` | User; write Manager | CAB (CHG-20), freeze periods (CHG-25), standard templates (CHG-26), review of a suspended template (`/api/standard-changes/{id}/review`, CHG-27) | Modules/ChangeEnablement |
| GET `/api/request-catalog[/{id}]`; POST/PUT (Manager); DELETE (Admin) | User | Request catalogue (REQ-20) | Modules/ServiceRequestManagement |
| GET `/api/services`, `/api/services/{id}/map`, `/api/services/{id}/degradation`, `/api/services/{id}/reconstruction[?format=csv]`, `/api/services/continuity`, `/api/agreements`, `/api/agreements/{id}/compliance`; POST/PUT; POST `/api/agreements/{id}/reviews` | User; write Manager | Service catalogue (target RTO and RPO, CAR-04; map of a service and continuity gaps, CAR-05, CAR-13; step-by-step degradation, CAR-09; rebuild order and duration, CAR-16, CAR-18; continuity of the services), SLAs, measured compliance (SLM-20), measured availability (SLM-21) and reviews (SLM-22) (DELETE: Admin) | Modules/ServiceLevelManagement |
| GET/POST/PUT `/api/knowledge[/{id}]` | User | Articles; Published, Archived, reactivation: Manager (DELETE: Admin) | Modules/KnowledgeManagement |
| POST `/api/knowledge/{id}/submit`, `/review`, `/archive-request`; GET `/{id}/usage` | User; review and archiving: owner or Manager | Submission, review, archiving request, usage (KB-14, KB-17, KB-21) | Modules/KnowledgeManagement |
| GET/POST `/api/knowledge/{id}/feedback`, GET `/{id}/versions` | User | Readers' feedback (KB-13), published versions (KB-15) | Modules/KnowledgeManagement |
| GET/POST/PUT `/api/improvements[/{id}]`, POST `/{id}/follow-up` | User | Improvements, sustainability check (CSI-15); Validated/Abandoned: Manager (DELETE: Admin) | Modules/ContinualImprovement |
| GET `/api/assessments[/{id}]`, `/{id}/questionnaire`, `/{id}/score`, `/{id}/export`, `/{id}/compare/{otherId}`; PUT `/{id}/responses/{requirementId}`; POST `/{id}/responses/{requirementId}/evidence`, DELETE `/{id}/evidence/{evidenceId}` | User | NIS 2 assessments: viewing, answers and evidence (NIS-08), scores and treatment plan (NIS-14), comparison (NIS-09), export (NIS-17) | Modules/ComplianceAssessment |
| POST/PUT `/api/assessments[/{id}]`, POST `/{id}/improvements` | Manager | Creation, validation, reopening; improvement action from a gap (DELETE: Admin) | Modules/ComplianceAssessment |
| GET `/api/compliance/referential`; POST `/api/compliance/referential/import`, POST `…/structure`, GET `…/structure/export`, POST `…/structure/embedded`, PUT `…/requirements/{id}/level`: Admin | User | NIS 2 framework in force, import of the text, import (CSV or XLSX) and export of the structure, return to the shipped structure, levels (NIS-26, NIS-27) | Modules/ComplianceAssessment |
| GET `/api/regulatory-notifications[/{id}]` (`incident`, `regime` filters); PUT `/{id}` (content: User; submissions and transitions: Manager); POST: Manager; DELETE: Admin | User | Regulatory notifications of security incidents, sections per regime (DRG-01 to DRG-13) | Modules/RegulatoryNotifications |
| GET `/api/services/{id}/degradation` | User | Degraded service: out-of-service CIs that support it (CFG-18) | Modules/ServiceLevelManagement |
| GET/POST `/api/requests/{id}/tasks`, PUT/DELETE `/api/requests/{id}/tasks/{taskId}` | User (deletion: Manager) | Fulfilment tasks of a request (REQ-24, REQ-25) | Modules/ServiceRequestManagement |
| POST `/api/requests/{id}/satisfaction` | Requester, beneficiary | Satisfaction survey of a closed request (REQ-32) | Modules/ServiceRequestManagement |
| POST `/api/requests/{id}/requalify` | Requester, Manager | Requalification of a request into a change or an incident (REQ-12) | Modules/ServiceRequestManagement |
| GET `/api/incidents/{id}/family`, PUT `/api/incidents/{id}/parent` | User | Incidents of the same outage: parent and children, attachment (INC-16) | Modules/IncidentManagement |
| POST `/api/incidents/{id}/qualification` | Manager | Regulatory qualification of a cyber incident, creation of the notifications (INC-41, INC-42) | Modules/IncidentManagement |
| GET/POST/PUT `/api/projects[/{id}]`, GET `/{id}/summary` | User; modification: project manager or Manager; Scoping → In progress: Manager | Projects, summary (progress, tolerances, risks) (DELETE: Admin) | Modules/ProjectManagement |
| GET/POST/PUT/DELETE `/api/projects/{id}/{phases,milestones,deliverables,sprints,workitems,risks,issues}[/{id}]`, POST `phases/{id}/approve`, GET `sprints/{id}/burndown` | User; phases, milestones, sprints, deletions, validations: project manager or Manager | Components of the project; 400 if the component is not active | Modules/ProjectManagement |
| GET `/api/perimeters` | User | Perimeters in service (selectors) | Core/Perimeters |
| GET/POST/PUT `/api/admin/perimeters[/{id}]`, DELETE `/{id}` (soft), POST `/{id}/restore`, DELETE `/{id}/purge`; GET/POST `/{id}/assignments`, DELETE `/api/admin/assignments/{id}` | Admin | Perimeters and assignments, counters per practice ([PER-01, PER-02, PER-12](perimeters.md)) | Core/Perimeters |
| GET `/api/notifications`, POST `/api/notifications/{id}/read`, POST `/api/notifications/read-all` | User | My notifications (account, groups, managed perimeters; SOC-21, SOC-23) | Core/Notifications |
| GET/PUT `/api/me/mail-preferences` (`mode`, `address`) | User | My notification emails: none, immediate, daily digest (SOC-22) | Core/Notifications |
| POST `/api/notifications/run` | Admin | Immediate run of the dated notifications, then sending of the emails (`MailDispatch`, SOC-22) (otherwise every 15 minutes, `DatedEventsWorker`) | Core/Notifications |
| GET `/api/attachments?type=&id=`, POST `/api/attachments` (multipart: `type`, `id`, `file`), GET `/api/attachments/{id}/content`, DELETE `/api/attachments/{id}` | User | Attachments in the S3-compatible storage ([SOC-25](business-rules.md#8-notifications), ADR-0020); removal: author, manager of the perimeter or Admin | Core/Attachments |
| GET `/api/comments?type=&id=`, POST `/api/comments`, DELETE `/api/comments/{id}` | User | Public comments and work notes ([SOC-24](business-rules.md#9-traceability-comments-administration)); removal: author or Admin | Core/Comments |
| GET `/api/links?type=&id=`, POST `/api/links`, DELETE `/api/links/{id}` | User | Links between practices, read in both directions | Core/Links |
| GET `/api/links/resolve?reference=` | User | Record designated by its reference, for the “Go to” palette; 404 outside one's perimeters (NAV-03, PER-08) | Core/Links |
| GET `/api/audit?type=&id=` | User | History of a record (audit log, SOC-20); visibility of the record (PER-05), 404 out of perimeter; perimeters and settings: Admin | Core/Audit |
| PUT `…/{id}?force=true&reason=` | Admin | Forced transition outside the graph, mandatory and traced reason (SOC-05) | Core/Audit, practices' core and Problems module |
| GET `/api/directory/search?q=` | User | Search for AD users/groups (RACI selector) | Core/Directory |
| GET `/api/reports/dashboard/{overview,incidents,requests,problems,changes-projects,compliance,configuration,assisted}?from=&to=&service=` | User (`assisted`: manager of a perimeter, 403 otherwise) | Dashboard per tab ([reporting](reporting.md), REP-01 to REP-70) | Core/Pilotage |
| GET `/api/reports/summary` | User | Indicators: problems (statuses, priorities, categories, overdue items, MTTR, volumes), incident MTTR, change success rate, open major incidents, volumes per practice | Core/Pilotage |
| GET `/api/search?q=&types=&limit=`, `/api/search/similar?type=&id=` | User | Hybrid search, similar cases ([search](search.md)) | Core/Search |
| GET `/api/search/status`, POST `/api/search/reindex` | Admin | State and rebuild of the search index | Core/Search |

## 7. Frontend

```
src/
├── api.js                        # fetch client, HttpOnly session cookie (ADR-0018); 401 ⇒ back to /login
├── App.jsx                       # declaration of the routes
├── styles.css                    # design tokens, light/dark themes
├── core/                         # UI core, shared by the practices
│   ├── navigation.js, navMemory.js # workspaces, palette, pinned and recent items (NAV-01 to NAV-06)
│   ├── components/               # Layout (workspace rail and panel), CommandPalette, shared record
│   │                             # (RecordList, RecordDetail, RecordActions, RecordBlocks, RecordForm),
│   │                             # Notice, ConfirmDialog, Comments, LinkedItems, RaciEditor…
│   └── pages/                    # Login, Console, Reporting, Preferences, admin/, settings/
└── modules/
    ├── registry.js               # workspaces, modules, sections: single source of the navigation (ADR-0027)
    └── <practice>/               # config.jsx (fields, columns, transitions) and own pages;
                                  # problem-management: FiveWhys, Ishikawa, FtaTree analyses
```

Details (module registry, theme, design): [frontend.md](frontend.md).

## 8. Build and deployment

- `docker compose up -d --build`: multi-stage build (.NET SDK → ASP.NET runtime; node → nginx), compose project `s-aloha`.
  The base images are designated by their fully qualified name (`docker.io/library/…`), accepted by Docker and required by buildah.
- Frontend exposed on **:80**, API on **:8080** (Swagger: `/swagger`).
- Configuration, Active Directory, upgrading an existing installation: [`operations.md`](operations.md).
- Hardening points before production: [`security.md`](security.md#hardening-points-before-production).

## 9. Tests

| Suite | Command | Tooling |
|---|---|---|
| API (integration) | `TESTCONTAINERS_RYUK_DISABLED=true dotnet test tests/SAloha.Api.Tests` | xUnit + `WebApplicationFactory` on a disposable PostgreSQL (Testcontainers 4.17, image `pgvector/pgvector:0.8.7-pg18`); **Docker required** |
| `features` container | `dotnet test tests/SAloha.Features.Tests` | xUnit + `WebApplicationFactory` on the host (container token, health check), assisted triage rules as pure functions, and end-to-end triage against a fake internal port of the API (event feed, reads, proposals); language model connector against a fake inference server (pseudonymisation, schema, attempts, timeout, one request at a time); end-to-end assisted CMDB analysis against a fake API and model, without a database; MCP server (`Mcp/` folder) through the SDK's client against a fake public API (transport, origin, token, tools, marking, limits, log) |
| Inventory agent | `dotnet test tests/SAloha.Agent.Tests` | xUnit, without network or database: schedule, configuration, identity, cycle against a simulated API, certificate, reading of the inventory; its cycle against the real API is in the API tests (`AgentEndToEndTests`) — [detail](inventory-agent.md#8-build-and-tests) |
| Frontend | `cd frontend && npm test` | Vitest + Testing Library (jsdom) |

- The API, the `features` container, the inventory agent and their test projects target **net11.0**; a single SDK is enough, locally as
  in the CI.
- The tokens are signed by the fixture (`ApiFixture`) with the configuration key:
  Active Directory is not called upon.
- The API tests are split into **collections per domain**, each with its database and its API
  (its own `ApiFixture`), which xUnit runs at the same time: `api` (core, administration, rights,
  search; by default), `api-cmdb`, `api-fonctionnalites`, `api-pratiques`; the classes
  of one collection run one after the other. Two classes that touch the same static state
  of the API stay together; `api-seul` runs alone, after the others (fake directory or embeddings
  service turned off by a static flag); a test helper cache is kept
  per fixture. A new class goes into the collection of
  its domain.
- Coverage of the first fixes: blockers B1 to B3 and major findings M1, M2, M4, M5, M6 of the
  [functional review](../archives/revue-fonctionnelle-2026-10-06.md) — 6 API tests
  (`ProblemReferenceTests`, `ProblemLifecycleTests`) and 4 interface tests
  (`ProblemDetail.test.jsx`, `FtaTree.test.jsx`), which all fail on the code before the fix;
  ITIL modules — 23 API tests (`ItilModulesTests`: reference and unknown status per module,
  simultaneous creations, manager decisions, status conditions, links, console,
  code review findings: rejected change, type of an authorised change, abandoned
  improvement, conditions held outside a change of status, lengths, light register;
  F9 and F10: edited article, modified change); schema upgrade — 2 tests
  (`MigrationTests`: database created by `EnsureCreated` before and after the ITIL modules); and 2
  interface tests (`RecordForm.test.jsx`: form ↔ API conversions).
- **API coverage rate** (Q5): measured at each CI run by the
  **Couverture** job, which replays the tests of the **API** job instrumented by coverlet
  (`--collect:"XPlat Code Coverage"`), in parallel, without a blocking threshold: the instrumentation
  added about 50 s to the API job before the first test (2026-12-11). The line and
  branch rates can be read in the job's summary; the detailed report (HTML, per class) is published
  as the `couverture-api` artefact, kept 14 days. The migrations, generated, are excluded. Locally:
  the same `dotnet test` command with `--collect:"XPlat Code Coverage"`, then
  ReportGenerator on `coverage.cobertura.xml`.
- **C# code formatting** (Q5, since 2026-12-11): the **API** job starts with
  `dotnet format whitespace --folder --verify-no-changes`, over the whole repository, according to
  [`.editorconfig`](../../.editorconfig): 4-space indentation and compact code style
  (several members of an initialiser or of an anonymous type per line, short statements and blocks
  on one line, content of a `case { … }` at the level of the `case`). Only whitespace is checked,
  neither naming nor analysers. Locally, `dotnet format whitespace --folder` fixes it.

### Continuous integration

Each pull request replays these checks: API and interface tests, documentation,
image builds, security analysis of the code and of the dependencies.

<!-- site:hors -->
[`.github/workflows/ci.yml`](../../.github/workflows/ci.yml) replays these checks at each
push to `main` and on each pull request, in twelve jobs: **API** (C# code formatting, the tests above, inventory agent included, and
`dotnet list package --vulnerable`), **Couverture** (the same tests instrumented, in parallel,
rates published without a threshold), **Interface** (`npm ci`, tests, build,
high and critical `npm audit` through `scripts/check-audit-npm.py`: dated exception possible
for the build and test tooling, never for the shipped package), **Documentation** (`scripts/check-docs.py`) and
**Images Docker** (build of the images of the API, of the interface and of the `features` and `mcp` containers, without publication), **DCO** (each commit carries the
`Signed-off-by` of its author, bots excepted;
[ADR-0010](../decisions/adr-0010-developer-certificate-of-origin.md); on `main`, the commits
that arrived through the merge, to spot a squash whose message lost the sign-off) and, on
a pull request only, **Hygiène**
(`scripts/check-hygiene.py`: trailers other than `Signed-off-by`, except in a PR coming
from a fork, which keeps its own (decision of 2026-12-07), and reserved terms, read from
the `HYGIENE_TERMES` secret; blocking and required to merge since 2026-11-03); **Recette**: the demo stack built from the sources on a blank
database (Samba AD directory, API, interface, `features` container of the `fonctionnalites` profile,
`mcp` container of the `mcp` profile, without the embeddings service), the sample
data loaded through the API (`demo/donnees/charger.py`), then
[`scripts/recette.py`](../../scripts/recette.py) through the interface: sign-in of the three roles,
complete data set, health of the database, of the directory and of the `features` container (reachable,
token recognised), MCP server through nginx (`/mcp` 404 when turned off; turned on, the seven tools listed and
`search` called with a personal token; 404 again once turned off); this is the acceptance test before merging;
on a pull request only, **Preuve** ([`scripts/preuve.py`](../../scripts/preuve.py):
the tests added or modified by the PR, replayed on the base's code, must fail — otherwise
they do not prove the change; modified code without a modified test fails too; exception
through the maintainer's `preuve-non-requise` label, read when the job runs: setting it then rerunning
Preuve is enough) and **Dépendances ajoutées**
(`actions/dependency-review-action`: high or critical vulnerability, licence incompatible
with the AGPLv3); **Workflows**: actionlint and zizmor (expression injection, dangerous
triggers, permissions) on `.github/workflows/`, tools pinned by version and hash;
on a push to `main` or to `pub/en` (the English edition) only, once the first four and the Recette are green,
**Images edge** publishes the state of the branch on ghcr.io, under the `edge` tag for `main` and `edge-en`
for `pub/en` ([operations § Versions and images](operations.md#versions-and-images)), one publication at
a time per branch and only if the commit is still the head of its branch. On a pull request, a
new push cancels the current run; on `main`, each commit keeps its own
to the end, so that merges close together are all checked. Actions pinned
by SHA, read-only token (package write for the Images edge job only).
[`agent.yml`](../../.github/workflows/agent.yml) builds the inventory agent's archives
(`scripts/publier-agent.sh`) on a pull request that touches the agent, without publishing anything; when
the maintainer publishes a release, it attests them (`actions/attest-build-provenance`)
and attaches them to the release with `SHA256SUMS` (CFG-64), the only job that writes to the releases. CodeQL ([`codeql.yml`](../../.github/workflows/codeql.yml): workflows, compiled C# and JavaScript, on
each pull request to `main` or `pub/en`, forks included, each push to these branches and each week) and Dependabot
([`.github/dependabot.yml`](../../.github/dependabot.yml)) complete them; minor or patch
Dependabot updates merge by themselves once the CI is green
([`.github/workflows/dependabot.yml`](../../.github/workflows/dependabot.yml): Dependabot's PRs and commits
only, type of each dependency read from its commits, `semver-patch` or `semver-minor`). This merge is done
under the workflow's token, which triggers neither the CI of `main`, nor Images edge, nor the safety net, and
does not delete the branch: [`dependabot-suivi.yml`](../../.github/workflows/dependabot-suivi.yml),
every 6 h, deletes the branch of a merged PR whose head has not moved and starts the
CI of `main` (`workflow_dispatch`) when its head has none; Images edge, the safety net and DCO
treat this run as a push. [`garde-fous.yml`](../../.github/workflows/garde-fous.yml)
([`scripts/garde-fous.py`](../../scripts/garde-fous.py)), replayed when a label changes,
refuses a PR that deletes, reduces or disables tests (`Skip`, `.skip`, `.only`, fewer
assertions) or that modifies the verification tooling (workflows, check scripts,
test configuration) without the maintainer's `outillage` label; it also sets the PR's risk
class from its paths: `risque-doc`, `risque-code` or `risque-sensible`
(authentication, data and migrations, perimeters, vault, attachments, exposure,
dependencies, build chain, and since 2026-12-05 the verification tooling
itself). The script that judges is that of the PR's **base** (`git show "$BASE:scripts/garde-fous.py"`),
never that of its head: a PR that modifies `garde-fous.py` is judged by the version already
merged. [`filet.yml`](../../.github/workflows/filet.yml) opens
a `main-rouge` issue when the CI of `main` fails, with the commit, its PR and the revert
command. Two maintenance
workflows: [`commentaires.yml`](../../.github/workflows/commentaires.yml)
removes from the maintainer's account's texts (comments, PR descriptions and reviews) a
footer added automatically by a tool, whose pattern is read from the
`PIED_A_RETIRER` secret (the texts of another author, even modified by the maintainer, stay as
they are); [`fusion-office.yml`](../../.github/workflows/fusion-office.yml) sets again
the `fusion-office` label on a merged PR that does not carry it, when the maintainer's
account comments “Fusion d'office” on it. A PR coming from a fork has a read-only
token: [`contributions.yml`](../../.github/workflows/contributions.yml) sets on it, from the
default branch, `contribution-externe`, its risk class and `a-verifier` (set again at
each push), without running its code, and thanks the author at the merge. GitHub blocks by
default the `pull_request_target` trigger on a public repository: an Actions policy of the
repository (Settings › Actions › Policies) allows it for this workflow only; without it, each
run fails at startup (seen from 2026-12-05 to 2026-12-07). Such a PR is
merged by rebase: its commits arrive as they are, with their author and their
`Signed-off-by`, which the DCO job of `main` checks. See
[security § Repository controls](security.md#repository-controls).

The English edition (`pub/en`) runs the same jobs on its pull requests; its own images and site are not published yet.

<!-- /site:hors -->
