# 🗄️ Database

> PostgreSQL 16 through Entity Framework Core (Npgsql). Database and user `saloha` by default, single context `backend/Core/Data/AppDbContext.cs`.

<sub>[← Documentation](../readme.md) · [Product](product.md) · [Business rules](business-rules.md) · [Architecture](architecture.md) · [Database](database.md) · [Frontend](frontend.md) · [Operations](operations.md) · [Security](security.md) · [Glossary](glossary.md)</sub>

## Schema management

The schema is kept by the **EF migrations** (`backend/Core/Data/Migrations`), applied
when the API starts by `DatabaseSchema.Migrate` (`backend/Core/Data/DatabaseSchema.cs`);
the history is in the `__EFMigrationsHistory` table
([ADR-0008](../decisions/adr-0008-ef-migrations.md)).

| Migration | Content |
|---|---|
| `Initial` | Schema of the Problems module: `Problems`, `Analyses`, `Actions`, `RaciAssignments` — identical to what `EnsureCreated` created before the ITIL modules |
| `Lot1Validations` | Columns of the batch 1 validations: `Incidents.ResolutionCode`, `Incidents.FirstResponseAt`, `ServiceRequests.RejectionReason`, `Changes.RejectionReason`, `Improvements.AbandonReason`, `Problems.ClosureCode`, `Problems.ResolvedAt` |
| `IncidentSlaMetrics` | Columns of the incident indicators: `Incidents.ResolutionDueAt` (INC-21), `Incidents.OccurredAt` (INC-27), `Incidents.FirstContactResolution`, `Incidents.OwnerChanged` (INC-23) |
| `KnowledgeLifecycle` | Columns of the article lifecycle: `KnowledgeArticles.SubmittedAt`, `SubmittedBy` (KB-21), `LastReviewedAt`, `LastReviewedBy`, `ArchiveRequestedAt`, `ArchiveRequestedBy`, `ArchiveRequestReason` (KB-17) |
| `ProjectManagement` | The project and its components: `Projects`, `ProjectPhases`, `Milestones`, `Deliverables`, `Sprints`, `WorkItems`, `ProjectRisks`, `ProjectIssues` ([project management](practices/project-management.md)) |
| `Lot1RightsAndStatuses` | Columns of batch 1's step 4 (rights and statuses): `Incidents.ReopenCount`, `Incidents.ReopenReason` (INC-11), `ServiceRequests.CancelledAt` (REQ-09) |
| `DuplicateDismissals` | `DuplicateDismissals` table: dismissed pairs (“not a duplicate”, ADM-42) — type, identifiers in increasing order (unique), author, date |
| `Attachments` | `Attachments` table (targeted record, name, type, size, SHA-256 hash, key in the storage, author, date), index (type, id) (SOC-25) |
| `MailNotifications` | `MailPreferences` table (an account's email choice, address, role and groups read, sent until); `MailSettings.PublicUrl` column (SOC-22) |
| `Lot3Fin` | Columns `Improvements.FollowUpDate`, `FollowUpDoneAt`, `FollowUpDoneBy`, `FollowUpHolds`, `FollowUpNote` (CSI-15); `RegulatoryNotifications.Severity`, `CompromiseIndicators`, `BreachNature`, `LikelyConsequences` (DRG-08) |
| `ConfigurationLot3` | `ConfigurationItems.Attributes` column (jsonb, `{}` for the existing CIs, CFG-16) |
| `KnowledgeLot3` | `KnowledgeArticleVersions` (published versions, KB-15) and `KnowledgeFeedbacks` (one vote per reader, KB-13) tables, in cascade; columns `KnowledgeArticles.Version`, `HelpfulCount`, `NotHelpfulCount` |
| `ProblemChangeLot3` | Columns `StandardChangeModels.SuspendedAt`, `SuspendedByChangeId`, `SuspendedByChange`, `ReviewedAt`, `ReviewedBy`, `ReviewNote` (CHG-27) |
| `IncidentParent` | `Incidents.ParentId` column (INC-16), foreign key to the parent incident, set to null when it is deleted |
| `PlatformSettings` | `MailSettings` (SMTP) and `StorageSettings` (S3 storage of the attachments) tables, one row each, secrets encrypted by the vault (ADM-60, ADM-61) |
| `RequestTasksSatisfaction` | `RequestCatalogTasks` (a template's predefined tasks) and `RequestTasks` (a request's tasks) tables, in cascade (REQ-24); columns `ServiceRequests.SatisfactionScore`, `SatisfactionComment`, `SatisfactionAt` (REQ-32), `AutoClosed` (REQ-11) |
| `IncidentProblemLot2` | Columns `Incidents.Channel`, `CallerId`, `CallerDisplayName` (INC-04, INC-05), `EscalationReason` (INC-17); `Problems.Source` (PRB-20, “Proactive” for the existing problems); `Analyses.ValidatedAt`, `ValidatedBy` (PRB-07) |
| `RequestContestRequalify` | Columns `ServiceRequests.ContestReason` (REQ-10) and `ServiceRequests.CancelReason` (REQ-12) |
| `ChangeFollowUps` | Columns `Changes.ConflictComment` (CHG-22) and `Changes.ImplementedAt` (CHG-31) |
| `RegulatoryNotifications` | Columns of the security incident: `Incidents.IsSecurity`, `QualifiedAt`, `QualifiedBy`, `Nis2Important`, `Nis2Reason`, `PersonalDataBreach`, `PersonalDataBreachReason` (INC-40, INC-41); `RegulatoryNotifications` table (`DRG-YYYY-NNNN`): incident (foreign key, cascade deletion), regime, authority, awareness, deadlines and submissions, content, submitted versions; unique per incident and regime (DRG-03) |
| `Hypervisors` | `SshHostKeys.Protocol` column (ssh for the existing keys, tls for the hypervisors' certificates); `RelationProposals` table (relation proposed between two staging assets, unique per source, target and type, cascade deletion) (CFG-54, CFG-55) |
| `SshInventory` | Columns `DiscoveredAssets.Services`, `ListeningPorts`; tables `DiscoveredSoftware` (software of a staging asset, cascade deletion) and `SshHostKeys` (host key per perimeter, address and port, unique; pending fingerprint) (CFG-52, CFG-53) |
| `SnmpV3Interfaces` | Columns `DiscoveryCredentials.AuthProtocol`, `PrivProtocol` (SNMP v3) and `DiscoveredAssets.Interfaces` (interface table read through SNMP) (CFG-51) |
| `PassiveFingerprint` | `DiscoveredAssets.Banners` column (SSH and HTTP banners, CFG-49); `MacVendors` table: OUI prefix (key), vendor, import date — empty until the Admin has imported the IEEE registry (CFG-50) |
| `Categories` | `Categories` table: incident and problem categories (ADM-50) — practice, name (unique per practice), active, author, date; the categories already entered are taken up (ADM-52) |
| `LastLogins` | `LastLogins` table: account (key, lower case) and date of last sign-in, nothing else; daily purge after 13 months without a sign-in (ADM-12) |
| `CmdbDiscovery` | `ConfigurationItems`: technical identification (`IpAddress`, `MacAddress`, `OperatingSystem`), application portfolio (`AppCode`, `BusinessUnit`, `BusinessOwner…`, `TechnicalOwner…`, `Criticality`, `RtoHours`, `RpoHours`, `GdprSensitive`, `Nis2Scope`, `AppLifecycle`), hardware assets (`Vendor`, `Model`, `SerialNumber`, `PurchaseDate`, `WarrantyExpiry`, `EndOfSupport`), null (booleans false) for the existing rows; indexes on `SerialNumber`, `MacAddress`, `AppCode`. Tables `DiscoveredAssets`, `DiscoveryJobs`, `DiscoveryCredentials` (with `PerimeterId`) and `EndOfLifeRules` (CFG-39 to CFG-48) |
| `Notifications` | `Notifications` (recipient: `RecipientType` User, Group or Managers and `RecipientId`; `PerimeterId`, target, reference, title, event, author, date; index on recipient and date) and `NotificationReads` (key: notification and account) tables — SOC-21 |
| `ChangeCabFreezeModels` | Tables `ChangeApprovals` (CHG-20: change — cascade FK —, approver, decision, comment, date; unique per change and approver), `ChangeFreezes` (CHG-25: start, end, reason, author), `StandardChangeModels` (CHG-26: name, description, plans, risk, active, author, dates); `Changes.StandardModelId` (FK, deleting the template refused as long as a change comes from it) |
| `ChangeActualDatesReview` | `Changes.ActualStart`, `ActualEnd` (CHG-14), `PirNotes` (CHG-15), null for the existing rows |
| `RequestCatalog` | `RequestCatalogItems` table (name, description, service — set to null when it is deleted —, approval required, target time, fulfilment group, active, author, dates); `ServiceRequests.CatalogItemId` (FK, deleting the template refused as long as a request comes from it) — REQ-20 to REQ-23 |
| `AgreementComplianceTarget` | `Agreements.ComplianceTarget` (numeric(5,2), null for the existing rows: no alert) — SLM-20, SLM-23 |
| `ServiceHoursOnHold` | `Services.WorkingDays`, `OpeningTime`, `ClosingTime`, `Holidays`, `TimeZone` (SLM-14); `Incidents.OnHoldReason` (INC-07), `OnHoldSince`, `HeldMinutes` (INC-22, 0 for the existing rows) |
| `ServiceCatalogLinks` | `ServiceId` (FK → `Services`, set to null when the service is deleted, index) on `Incidents`, `Problems`, `ServiceRequests`; `ServiceRequests.AffectedService`; migration: an `AffectedService` equal (case ignored) to a service's name attaches the incident or the problem to that service (SLM-10, INC-20) |
| `AgreementReviewResponse` | `Agreements.ResponseHoursP1` to `P4` (SLM-13), `Incidents.ResponseDueAt`; `AgreementReviews` table (SLM-22: SLA, date, author, findings, decisions, next review; cascade FK) |
| `AssessmentEvidence` | `AssessmentEvidences` table (NIS-08): assessment (FK, cascade), requirement, `TargetType`, `TargetId`, `Reference`, `Title` copied, `Content` (NIS-25: frozen discovery state, type `discovery`, without a target; empty for a link), `CreatedBy`, `CreatedAt`; unique per (assessment, requirement, type, target) |
| `AssessmentNextDate` | `Assessments.NextAssessmentDate` (NIS-16), null for the existing rows: set at the next validation |
| `ProblemReopenActionApproval` | `Problems.ReopenReason` (PRB-10); `Actions.ApprovalRequestedAt`, `ApprovalRequestedBy` (PRB-25), `ChangeId`, `ChangeReference` (PRB-27); null columns |
| `CiVerification` | `ConfigurationItems.LastVerifiedAt`, `ConfigurationItems.LastVerifiedBy` (CFG-15), null for the existing rows |
| `ImprovementSourcePriority` | `Improvements.Source` (“Suggestion” for the existing rows, CSI-10), `Improvements.Value`, `Improvements.Effort` (CSI-12) |
| `Comments` | `Comments` table (SOC-24): `TargetType`, `TargetId` (like a link), `Visibility` (`Public` or `Note`), `Body` (4,000), `Author`, `AuthorDisplayName`, `CreatedAt`; index on (`TargetType`, `TargetId`) |
| `AssessmentReferentialVersion` | `Assessments.ReferentialVersion` (the existing assessments receive the shipped version, ReCyF v2.5) and `Assessments.FrozenRequirementsJson` (NIS-18) |
| `ProblemOwner` | `Problems` moves onto the `Record` core: columns `OwnerType`, `OwnerId`, `OwnerDisplayName` (problem manager, PRB-21) |
| `Perimeters` | `Perimeters` (unique name, description, soft deletion) and `PerimeterAssignments` (AD principal, user or group, Manager or User role; unique per perimeter, principal and role) tables; “Organisation” perimeter (Id 1) created; `PerimeterId` column (FK, index, default 1) on `Problems` and each practice table: the existing rows are attached to “Organisation” ([perimeters](perimeters.md), PER-10) |
| `AuditJournal` | `AuditEntries` table of the audit log (SOC-20): type and identifier of the record, copied reference, action, field, old and new value, reason, author, date; indexes on (type, identifier) and on the date |
| `OptionalFeatures` | `OptionalFeatures` table (feature key, turned on or not, date and author of the last change, OPT-01); `AuditEntries.Origin` column (30 characters, “Manual” for the existing lines, OPT-08) |
| `FeatureEvents` | `FeatureEvents` table of the optional features' feed (increasing number, type, type and identifier of the record, perimeter, date), index on the date for the purge (OPT-12) |
| `FeatureSettings` | `OptionalFeatures.SettingsJson` column: a feature's own settings as JSON, null as long as the Admin has set nothing (OPT-02, TRI-13) |
| `LanguageModelSettings` | `LanguageModelSettings` table: settings of the language model, a single row (turned on, location, address, model, key encrypted by the vault, timeout, maximum size of a response, confirmation of a hosted model) (OPT-20, OPT-22, OPT-23) |
| `LanguageModelCall` | `LanguageModelCalls` table: trace of each call to the language model (feature, task, model, location, prompt version, SHA-256 hash of the pseudonymised input, duration, outcome, attempts, discarded responses, reason), without the prompt or the response; indexes on the date and on (feature, date); purged after 90 days (OPT-27) |
| `AssistedCmdbAnalysis` | `AssistedCmdbAnalyses` table: assisted CMDB analysis (perimeter, tasks, chosen CIs or the whole perimeter, status Queued, In progress, Done or Failed, reason, CIs analysed, proposals made and discarded, author, dates, last report); filtered unique index: only one active analysis per perimeter (CMA-01) |
| `NamingConvention` | `NamingConventions` table: naming convention of a CI type (unique type, description, examples one per line, author and date of the last change), sent to the model by the Rename task (CMA-04) |
| `DiscoveryJobAssistedCmdb` | `DiscoveryJobs.AssistedCmdb` column (boolean, false by default): “Analyse with the assisted CMDB” option of a discovery job, which triggers the staging area help at its end (CMA-08) |
| `Proposals` | `Proposals` (feature, target, perimeter, field, before and proposed values, reasons, cited records as JSON, confidence, status, value kept, decision; index on the target and the status) and `ProposalCounts` (monthly counts per feature and per field, composite key) tables (OPT-14, OPT-15, OPT-17) |
| `ProbableOutages` | `ProbableOutages` (probable outage reported by assisted triage: feature, perimeter, link, service, reason, dates of formation, update and closure; index on the closure) and `ProbableOutageMembers` (incidents of the group, composite key, deleted with their incident or their group) tables (TRI-07) |
| `PersonalTokens` | `PersonalTokens` table: personal access tokens of the MCP server (name, `Hash` fingerprint of the token, never the token; account and display name, role and groups read at the last check, `CheckedAt`; creation, expiry, last use, revocation and its author; unique index on the fingerprint, index on the account) (MCP-03, MCP-04) |
| `NisConfigurableReferential` | Columns `SecurityRequirements.Level` (level, null for existing requirements) and `Retired` (requirement withdrawn from the framework, false by default); `ReferentialStates` table, one row: imported or built-in framework, `Version`, `EmbeddedVersion`, author and date of the import (NIS-26, NIS-27) |
| `InventoryAgents` | Column `Perimeters.AgentIntervalHours` (frequency of the agents' reports, 24 hours for existing perimeters, CFG-61); tables `AgentEnrollmentTokens` (enrolment token of a perimeter: name, unique fingerprint, expiry, uses allowed and made, revocation, author) and `DiscoveryAgents` (enrolled agent: perimeter, host name, system, version, fingerprint of the secret, originating token, enrolment, last report, linked asset, revocation; index on the perimeter and the host name) (CFG-58 to CFG-62) |
| `AssessmentEvidenceContent` | Column `AssessmentEvidences.Content` (text, nullable): frozen content of a computed piece of evidence, the state of the discovery, empty for a link (NIS-25) |
| `OrganisationSettings` | `OrganisationSettings` table, one row (ORG-01): identity (`Name`, `ShortName`, `LoginMessage`, `SupportEmail`, `SupportPhone`, `SupportUrl`, ORG-03, ORG-06); organisation's time zone (`TimeZone`, IANA name), default working calendar (`DefaultWorkingDays`, `DefaultOpeningTime`, `DefaultClosingTime`, `DefaultHolidays`), daily digest time (`DigestTime`); the row is created at startup with `Discovery:TimeZone`, otherwise `Europe/Paris` ([ORG-10](organisation.md)) |
| `OrganisationLogo` | `OrganisationLogos` table, one row per theme (`Theme`: `light` or `dark`, key): content (`Content`, bytea, 512 KB at most), type read from the signature (`ContentType`: `image/png` or `image/webp`), dimensions, hash (`Hash`, the version served to the browser), author and date; kept in the database, S3 storage being optional ([ORG-05](organisation.md)) |
| `AssistedDraftingRequests` | `AssistedDraftingRequests` table (RED-04): assisted drafting request (task, type and identifier of the record, perimeter, status Requested, In progress, Done or Failed, reason, draft submitted, drafts discarded by schema and by missing fact, requester and their rights at the request — global scope, roles per perimeter and groups as JSON, RED-03 —, dates, last report); filtered unique index: only one open request per task and per record; index on the requester and the date (limit per hour). `Proposals.After` becomes `text` (article or review draft, OPT-14); columns `Proposals.RequestedBy` and `Proposals.RequestId` (draft seen and decided by its requester only, RED-09) |
| `CartographyResilience` | Mapping and resilience (F19, step 1): `Services.RtoHours` and `RpoHours` (target RTO and RPO, CAR-04); rebuild sheet of a CI (`ConfigurationItems.RebuildHours` as `numeric(7,1)`, `RecoverySite`, `ProcedureArticleId`, `RebuildAutomation`, `AutomationTool`, `RebuildConfidence`, CAR-15); `RestorationTests` table (CAR-17: CI, test day, Successful or Failed result, comment, author and date; cascade deletion with the CI, index CI and day). The “Data” CI type and the *Owns*, *Reads*, *Writes* relations are values, without a column (CAR-02, CAR-03) |
| `EnglishValues` | English edition: the stored values (statuses, types, codes, levels, audit actions and origins, logo themes, outage basis…) move from French to English, by exact match over the listed columns; free text (titles, categories, locations) is untouched, and the audit log is translated only for these fields. The two filtered unique indexes of `AssistedCmdbAnalyses` and `AssistedDraftingRequests` are rebuilt on the English statuses; the default perimeter's seed is translated. One way only: `Down()` restores the schema, not the French values. |
| `EnglishEssayTask` | English edition, assisted features: the language model test (OPT-26) is traced under the task name `test` instead of `essai`; the existing traces are renamed. No schema change; `Down()` restores `essai`. |
| `EnglishNotificationSteps` | English edition, regulatory notifications (DRG-07): the versions frozen at each sending take the English name of their legal step, “Early warning” and “Final report”, like the steps the API computes; “Notification” is unchanged. No schema change; `Down()` restores the earlier names. |
| `ItilModules` | The ten tables of the other practices and of the links (`ItemLinks`, `Incidents`, `ServiceRequests`, `Changes`, `ConfigurationItems`, `CiRelationships`, `Services`, `Agreements`, `KnowledgeArticles`, `Improvements`); no change to the existing tables |

**Taking up a database created by `EnsureCreated`** (older installations, without
history): at startup, if `__EFMigrationsHistory` does not exist but `Problems`
does, the API records `Initial` as applied — and `ItilModules` if `Incidents` exists
too —, then applies the remaining migrations. The data is kept.

Changing the model: [operations § Schema changes](operations.md#schema-changes).

## Entities — Problem management module

Source: `backend/Modules/ProblemManagement/Models/Entities.cs`.

```mermaid
erDiagram
    Problem ||--o{ RcaAnalysis : "is analysed by"
    Problem ||--o{ CorrectiveAction : "is handled by"
    CorrectiveAction ||--|{ RaciAssignment : "is assigned through"
```

| `DbSet` | Entity | Table |
|---|---|---|
| `Problems` | `Problem` | `Problems` |
| `Analyses` | `RcaAnalysis` | `Analyses` |
| `Actions` | `CorrectiveAction` | `Actions` |
| `RaciAssignments` | `RaciAssignment` | `RaciAssignments` |

### Problem

| Field | Type | Rule |
|---|---|---|
| `Reference` | text (20) | **unique** (index) — `PRB-YYYY-NNNN` |
| *Core columns* | | `Problem` derives from `Record` since the `ProblemOwner` migration: perimeter, AD owner (`OwnerType`, `OwnerId`, `OwnerDisplayName` = problem manager, PRB-21), traceability ([core](#entities--shared-core-of-the-practices)) |
| `Title` | text (200) | |
| `Description` | text | |
| `Status` | text (30) | `New`, `Under analysis`, `Known error`, `Resolved`, `Closed` |
| `Impact` | text (10) | `Low`, `Medium`, `High` |
| `Urgency` | text (10) | `Low`, `Medium`, `High` |
| `Priority` | text (10) | `P1`…`P4`, **derived** impact × urgency |
| `Category`, `AffectedService` | text (100 / 150) | |
| `CreatedBy`, `CreatedByDisplayName` | text (100 / 200) | `sAMAccountName` and AD name of the reporter |
| `KnownErrorWorkaround` | text, nullable | workaround (known error) |
| `RootCause` | text, nullable | **validated** root cause |
| `CreatedAt`, `UpdatedAt` | UTC timestamp | |
| `ClosedAt` | UTC timestamp, nullable | set on moving to `Closed` — basis of the MTTR |
| `ClosureCode` | text (30), nullable | `Fixed`, `Known error accepted`, `Duplicate`, `Not pursued` — required at closure, cleared on reopening (PRB-13) |
| `ResolvedAt` | UTC timestamp, nullable | set on entering `Resolved`, cleared on going back to analysis (PRB-14) |

### RcaAnalysis

| Field | Type | Rule |
|---|---|---|
| `ProblemId` | FK → `Problem` | cascade |
| `Method` | text (20) | `FIVE_WHYS`, `ISHIKAWA`, `FTA` |
| `DataJson` | text (JSON) | structure specific to the method, see below |
| `Conclusion` | text, nullable | root cause identified by the analysis |
| `CreatedBy`, `CreatedAt`, `UpdatedAt` | | |

### CorrectiveAction

| Field | Type | Rule |
|---|---|---|
| `ProblemId` | FK → `Problem` | cascade |
| `Title` (200), `Description` | text | |
| `Status` | text (20) | `To do`, `In progress`, `Done`, `Cancelled` |
| `DueDate` | timestamp, nullable | deadline — basis of the overdue computation |
| `CompletedAt` | timestamp, nullable | set on moving to `Done` |
| `CreatedBy`, `CreatedAt` | | |

### RaciAssignment

| Field | Type | Rule |
|---|---|---|
| `CorrectiveActionId` | FK → `CorrectiveAction` | cascade |
| `Role` | text (1) | `R`, `A`, `C`, `I` |
| `AssigneeType` | text (10) | `User` or `Group` |
| `AssigneeId` | text (200) | `sAMAccountName` (user) or `cn` (AD group) |
| `AssigneeDisplayName` | text (250) | display name at the time of the assignment |

Identities are **AD strings**, without a users table: a rename in AD
is not carried over to the existing records.

### Deletions

In cascade: `Problem` → `RcaAnalysis` and `CorrectiveAction` → `RaciAssignment`.

## JSON formats of the analyses (`DataJson`)

JSON makes it possible to add a methodology without a schema change.

- **5 Whys**: `{ "problem": "...", "whys": ["...", ...], "rootCause": "..." }`
- **Ishikawa (6M)**: `{ "categories": { "Method": ["..."], ... }, "rootCause": "..." }`
- **FTA**: recursive tree `{ "root": { "label": "...", "gate": "OR|AND", "children": [...] }, "rootCause": "..." }`

## Entities — shared core of the practices

The entities of the other practices derive from `Record` (`backend/Core/Records/Record.cs`,
an unmapped class): each practice has its table, with these shared columns.

| Field | Type | Rule |
|---|---|---|
| `Reference` | text (20) | **unique** (index per table) — `XXX-YYYY-NNNN` |
| `Title` | text (200) | mandatory; carries the *name* for a CI or a service |
| `Description` | text | |
| `Status` | text (30) | closed list specific to the practice ([business rules](business-rules.md#5-rules-shared-by-the-practices)) |
| `OwnerType`, `OwnerId`, `OwnerDisplayName` | text (10 / 200 / 250), nullable | AD owner: `User` or `Group` |
| `CreatedBy`, `CreatedByDisplayName` | text (100 / 200) | |
| `CreatedAt`, `UpdatedAt` | UTC timestamp | |
| `PerimeterId` | integer, FK → `Perimeters` (deletion refused), index | the record's perimeter, “Organisation” (1) by default ([PER-04, PER-10](perimeters.md)); also on `Problems` |

### Practice tables

| Table (entity) | Prefix | Own columns |
|---|---|---|
| `Incidents` (`Incident`) | INC | `ResolutionCode`, `FirstResponseAt`, `ReopenCount`, `ReopenReason`, `ResolutionDueAt`, `OccurredAt`, `FirstContactResolution`, `OwnerChanged`, `Impact`, `Urgency`, `Priority` (derived), `Category`, `AffectedService`, `IsMajor`, `Resolution`, `ResolvedAt`, `ClosedAt` |
| `ServiceRequests` (`ServiceRequest`) | REQ | `RejectionReason`, `RequestedItem`, `RequestedFor`, `RequestedForDisplayName`, `DueDate`, `ApprovedBy`, `ApprovedAt`, `FulfilledAt`, `ClosedAt`, `CancelledAt` |
| `Changes` (`Change`) | CHG | `RejectionReason`, `ChangeType`, `Risk`, `PlannedStart`, `PlannedEnd`, `ImplementationPlan`, `BackoutPlan`, `Outcome`, `AuthorizedBy`, `AuthorizedAt`, `ClosedAt` |
| `ConfigurationItems` (`ConfigurationItem`) | CI | `CiType`, `Environment`, `Location`, `LastVerifiedAt`, `LastVerifiedBy`, `IpAddress`, `MacAddress`, `OperatingSystem`; application portfolio (`AppCode`…`AppLifecycle`) and hardware assets (`Vendor`…`EndOfSupport`): [§ 3 of the practice](practices/service-configuration-management.md#3-data); rebuild sheet (`RebuildHours`…`RebuildConfidence`, [CAR-15](mapping-and-resilience.md#33-rebuild)); restore tests in `RestorationTests` (CAR-17) |
| `Services` (`ItService`) | SVC | `Criticality`, `ServiceHours`; `RtoHours`, `RpoHours` (continuity targets, [CAR-04](mapping-and-resilience.md#31-model-and-map)) |
| `Agreements` (`ServiceLevelAgreement`) | SLA | `ServiceId` (FK → `Services`, cascade), `Customer`, `AvailabilityTarget` (decimal 5,2), `ResolutionHoursP1`…`P4`, `ValidFrom`, `ValidTo`, `ReviewDate` |
| `KnowledgeArticles` (`KnowledgeArticle`) | KB | `ArticleType`, `Content` (Markdown), `Keywords`, `ReviewDate`, `PublishedBy`, `PublishedAt`, `SubmittedAt`, `SubmittedBy`, `LastReviewedAt`, `LastReviewedBy`, `ArchiveRequestedAt`, `ArchiveRequestedBy`, `ArchiveRequestReason` |
| `Improvements` (`Improvement`) | AMI | `Source`, `Value`, `Effort`, `AbandonReason`, `Step` (1–7), `Priority`, `Benefit`, `Baseline`, `Target`, `Outcome`, `DueDate`, `ValidatedBy`, `ValidatedAt`, `CompletedAt` |
| `Assessments` (`Assessment`) | EVA | `EntityCategory` (Important entity, Essential entity), `ValidatedBy`, `ValidatedAt`, `ReferentialVersion` (text 100), `FrozenRequirementsJson` (requirements frozen at validation, NIS-18) |
| `Projects` (`Project`) | PRJ | `Method`, `Components` (comma-separated list), `StartDate`, `TargetEndDate`, `Budget`, `ActualCost` (decimal 14,2), business case (`Justification`, `ExpectedBenefits`, `ExpectedCosts`, `MajorRisks`), tolerances (`ToleranceDays`, `ToleranceCostPercent` decimal 6,2, `ToleranceScope`, `ToleranceQuality`), `ValidatedBy`, `ValidatedAt`, `AbandonReason`, `ClosedAt` |

```mermaid
erDiagram
    ConfigurationItem ||--o{ CiRelationship : "source"
    ConfigurationItem ||--o{ CiRelationship : "target"
    ItService ||--o{ ServiceLevelAgreement : "is covered by"
    SecurityObjective ||--o{ SecurityRequirement : "breaks down into"
    Assessment ||--o{ AssessmentResponse : "contains"
    SecurityRequirement ||--o{ AssessmentResponse : "is assessed by"
```

- **NIS 2 framework** (`ComplianceAssessment` migration): `SecurityObjectives` (`Id` =
  number 1 to 20, `Title`, `Pillar`) and `SecurityRequirements` (unique `Code`, `ObjectiveId`,
  `Theme`, `ForImportant`, `ForEssential`, `IsoControls`, `Order`, `Text`, `TextImportedAt`),
  aligned at startup on the shipped CSVs without overwriting `Text`
  ([ADR-0012](../decisions/adr-0012-nis2-framework-versioned-structure-imported-text.md)).
  `AssessmentResponses`: `AssessmentId` (cascade), `RequirementId`, `Score` (0–3, null if
  not applicable), `NotApplicable`, `Justification`, `UpdatedBy`, `UpdatedAt`; one answer
  per requirement and per assessment.

- **Components of a project** (`ProjectManagement` migration): each table carries `ProjectId`
  (FK → `Projects`, cascade), `CreatedAt`, `CreatedBy`. `ProjectPhases` (`Kind` Phase or
  Step, `Name`, `Order`, `PlannedStart`, `PlannedEnd`, `Status`, `ApprovedBy`, `ApprovedAt`),
  `Milestones` (`Name`, `PhaseId`, `DueDate`, `AchievedAt`), `Deliverables` (`Name`,
  `Description`, `PhaseId`, `DueDate`, `Status`, `ValidatedBy`, `ValidatedAt`), `Sprints`
  (`Name`, `Goal`, `StartDate`, `EndDate`, `Status`), `WorkItems` (`Type`, `Title`,
  `Description`, `AcceptanceCriteria`, `Points`, `Rank`, indexed `SprintId`, `Status`,
  `AssigneeId`, `AssigneeDisplayName`, `CompletedAt`), `ProjectRisks` (`Title`,
  `Description`, `Probability`, `Impact`, `Response`, `OwnerDisplayName`, `Status`; the
  criticality is computed, not stored), `ProjectIssues` (`Type`, `Title`, `Description`,
  `Severity`, `Status`, `Resolution`, `ClosedAt`).
- **`CiRelationships`**: `SourceId`, `TargetId` (FK → `ConfigurationItems`, cascade on both
  sides), `Type` (`Depends on`, `Hosts`, `Part of`, `Connects to`; `Owns`, `Reads`, `Writes` towards a Data CI).
- **Discovery** (`CmdbDiscovery` migration, [§ 3.5 of the practice](practices/service-configuration-management.md#35-discovery-and-staging-area)):
  `DiscoveredAssets` (`MatchedCiId` FK → `ConfigurationItems` set to null when it is deleted,
  `JobId` FK → `DiscoveryJobs` set to null; index on perimeter and status),
  `DiscoveryJobs` (`CredentialId` FK → `DiscoveryCredentials`, deletion refused as long
  as a job uses it), `DiscoveryCredentials` (`EncryptedSecret`: `v1:` then nonce,
  tag and AES-256-GCM ciphertext in base64, never exposed), `EndOfLifeRules` (unique `Product`,
  `EndOfSupport`, `Notes`).
- **`SearchPassages`** (core, `backend/Core/Search/SearchPassage.cs`, `SearchIndex` migration):
  **derived** index of hybrid search, rebuildable, never entered. `SourceType`,
  `SourceId`, `Reference`, `Title`, `Status`, `Ordinal`, `Text` (passage of 800 characters
  at most), `Embedding` (`real[]`, normalised vector of 1024 dimensions, null without the embeddings
  service), `EmbeddingModel`, `SearchVector` (column **generated** by PostgreSQL:
  `to_tsvector('english', …)` on title and text, GIN index), `IndexedAt`; outside the EF model,
  `EmbeddingVector` (`vector(1024)`, column **generated** from `Embedding`, `NULL` for another
  dimension, HNSW index `vector_cosine_ops`; `vector` extension, `Pgvector` migration)
  ([search](search.md), [ADR-0013](../decisions/adr-0013-hybrid-search-separate-embeddings-service.md),
  [ADR-0022](../decisions/adr-0022-pgvector-similarity-in-postgresql.md)).
- **`ItemLinks`** (core, `backend/Core/Links/ItemLink.cs`): `FromType`, `FromId`, `ToType`,
  `ToId`, `CreatedBy`, `CreatedAt`. Types: `problem`, `incident`, `request`, `change`, `ci`,
  `service`, `agreement`, `article`, `improvement`, `assessment`, `project`. No foreign key (an end
  can belong to any table): a record's links are deleted
  with it by the API, and an orphan link is ignored at reading. Indexes on
  (`FromType`, `FromId`) and (`ToType`, `ToId`).
- Dates entered without a time zone are read as UTC (`Dates.Utc`): the columns are `timestamptz`.

## Adding the entities of a module

1. Declare the entities in `backend/Modules/<Practice>/Models/` (derived from `Record` for a practice).
2. Add the `DbSet`, the unique index of the reference and the configuration (`OnModelCreating`) in `AppDbContext`.
3. Declare the **response DTOs** in `Models/Views.cs` (`XxxView.From(entity)`): the API never returns an entity
   ([ADR-0016](../decisions/adr-0016-api-responses-as-dtos.md); `EntityGuard` refuses it at run time). A new
   field is only exposed by adding it to the view; the `openapi-reponses.json` snapshot is updated with
   `UPDATE_OPENAPI_SNAPSHOT=1 dotnet test`.
4. Document the tables here.
