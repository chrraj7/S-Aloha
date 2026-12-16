# 🚨 Incident management

> ITIL practice *Incident management*. Code: `backend/Modules/IncidentManagement`,
> `frontend/src/modules/incident-management`. Rule prefix: **INC**. Common core and
> conventions (✅ / 🔜, batches): [business rules](../business-rules.md).
> Optional feature that plugs into it: [assisted ticket triage](../assisted-ticket-triage.md)
> (suggestions of category, service, group and impact, probable outage; TRI rules).

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md)</sub>

## 1. Purpose and scope

*ITIL purpose: minimise the negative impact of incidents by restoring normal
service operation as quickly as possible.*

An **incident** is an unplanned interruption of a service, or a reduction in its
quality. The practice covers recording, prioritisation, taking ownership,
escalation, resolution and closure, as well as the particular handling of the
**major incident**. Out of scope: looking for the cause (→ [problems](problem-management.md)),
handling a predefined request (→ [requests](service-request-management.md)).

## 2. Roles and rights

| ITIL role | Application role | Responsibilities |
|---|---|---|
| Incident manager | Manager | Supervises the queue, declares and drives the major incident, closes |
| Support agent (levels 1 to 3) | User | Records, takes ownership, diagnoses, resolves |
| Support group | AD group | Owner of an incident waiting for an agent |
| Administrator | Admin | Manager rights, deletion |

| Action | User | Manager | Admin | Status |
|---|---|---|---|---|
| Create, change, take ownership, resolve | ✔ | ✔ | ✔ | ✅ |
| Declare / withdraw **major** status | ✘ | ✔ | ✔ | ✅ INC-13 |
| Close | ✘ | ✔ | ✔ | ✅ INC-10 (manual; automatic at the end of the reopening window) |
| Reopen a resolved incident | ✔ | ✔ | ✔ | ✅ (reason and time limits INC-11) |
| Delete | ✘ | ✘ | ✔ | ✅ |

## 3. Data

Common fields (reference `INC-YYYY-NNNN`, title, description, status, AD owner,
creator, dates): [common core](../business-rules.md#5-rules-shared-by-the-practices).

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `Impact` / `Urgency` | text 10 | ✔ | Low, Medium, High | ✅ |
| `Priority` | text 10 | calculated | P1–P4 ([matrix](../business-rules.md#6-priority)) | ✅ |
| `Category` | text 100 | | Active category of the practice, taken from the reference data ([SOC-27](../business-rules.md), [ADM-50 to ADM-52](../administration.md)); free entry while the practice has no active category | ✅ |
| `AffectedService` | text 150 | | Name of the service, copied from the catalogue; a label unknown to the catalogue stays plain text, without an SLA | ✅ |
| `IsMajor` | boolean | | Major incident | ✅ |
| `Resolution` | text | on resolution | Description of the resolution | ✅ |
| `ResolvedAt`, `ClosedAt` | UTC date | auto | SOC-08 | ✅ |
| `ServiceId` | link | | Catalogue service ([SLM-10](service-level-management.md)); a retired service can no longer be chosen (SLM-15) | ✅ INC-20 |
| `Channel` | text 20 | | Portal, Phone, Email, Monitoring, On site | ✅ INC-04 |
| `CallerId`, `CallerDisplayName` | AD | | Affected user (business declarer), notified like the declarer | ✅ INC-05 |
| `EscalationReason` | text | on escalation | Reason for the last escalation to another group; the history keeps each one | ✅ INC-17 |
| `OnHoldReason` | text 30 | if On hold | Awaiting user, Awaiting supplier, Awaiting change; cleared on leaving the hold | ✅ INC-07 |
| `OnHoldSince`, `HeldMinutes` | UTC date, integer | auto | Start of the current hold; cumulative hold in service minutes (INC-22) | ✅ |
| `ResolutionCode` | text 30 | on resolution | Fix applied, Workaround, Resolved without action, Not reproducible, Duplicate | ✅ |
| `FirstResponseAt` | UTC date | auto | First taking of ownership (move to In progress) | ✅ |
| `ResolutionDueAt` | UTC date | calculated | Resolution deadline taken from the SLA (§ 6) | ✅ INC-21 (partial) |
| `ResponseDueAt` | UTC date | calculated | Response deadline (SLM-13) | ✅ INC-21 (partial, like `ResolutionDueAt`) |
| `OccurredAt` | UTC date | | Observed start of the interruption, never later than the declaration (MTTD); entered through the API, not yet in the form, which sends it back unchanged when the record is saved | ✅ INC-27 |
| `FirstContactResolution` | boolean | auto | Resolved at first contact; empty while unresolved | ✅ INC-23 |
| `OwnerChanged` | boolean | auto | The owner has changed since creation (INC-23) | ✅ |
| `ReopenCount` | integer | auto | Number of reopenings | ✅ INC-11 |
| `ReopenReason` | text | on reopening | Reason for the last reopening; cleared at the next resolution (the history keeps it) | ✅ INC-11 |
| `ParentId` | link | | Parent incident (same outage), a single level, same perimeter; deleting the parent detaches its children | ✅ INC-16 |
| `IsSecurity` | boolean | | Security (cyber) incident; can no longer be withdrawn after qualification | ✅ INC-40 |
| `Nis2Important`, `PersonalDataBreach` | boolean + reason (`Nis2Reason`, `PersonalDataBreachReason`) | if cyber | Regulatory qualification, with `QualifiedAt`, `QualifiedBy` | ✅ INC-41 |

## 4. Life cycle

```mermaid
stateDiagram-v2
    direction LR
    [*] --> New
    New --> InProgress : taking ownership
    New --> Resolved : immediate resolution
    InProgress --> OnHold : reason
    OnHold --> InProgress : resumption
    InProgress --> Resolved : resolution + code
    Resolved --> InProgress : reopening
    Resolved --> Closed : manager or 10 working days
    InProgress : In progress
    OnHold : On hold
```

Only the transitions below are allowed (✅ INC-09, SOC-05); Resolved and Closed require
a resolution.

| From → To | Who | Conditions (400 otherwise) | Effects | Status |
|---|---|---|---|---|
| — → New | Everyone | Title, impact, urgency | Reference, priority | ✅ |
| New → In progress | Everyone | Owner filled in (user or group); major incident: a manager as owner (INC-13) | `FirstResponseAt` | ✅ |
| New → Resolved | Everyone | Resolution and code; major incident: a manager as owner (INC-13) | `ResolvedAt`; resolved at first contact (INC-23) | ✅ INC-23 |
| In progress → On hold | Everyone | `OnHoldReason` | SLA clock paused (INC-22); neither risk nor breach recorded during the hold | ✅ INC-07 |
| On hold → In progress | Everyone | | `OnHoldReason` cleared, clock resumed: the hold, in service hours, extends the deadlines | ✅ INC-07, INC-22 |
| In progress → Resolved | Everyone | Resolution and `ResolutionCode` | `ResolvedAt` | ✅ |
| Resolved → In progress | Everyone | Reason; within the 10 working days following the resolution | `ResolvedAt` cleared, `ReopenCount` + 1 | ✅ INC-11 |
| Resolved → Closed | Manager, or automatic after 10 working days | | `ClosedAt` | ✅ INC-10 (Manager of the perimeter; automatic) |
| Closed → … | — | None: a new incident is created and linked | | ✅ INC-11 |

## 5. Business rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| INC-01 | Incident created with status **New**, reference `INC-YYYY-NNNN` | ✅ | |
| INC-02 | Priority **P1–P4** calculated by the impact × urgency matrix ([common core § 6](../business-rules.md#6-priority)) | ✅ | |
| INC-03 | **Resolved** or **Closed** requires a described resolution, including on later changes (SOC-06) | ✅ | |
| INC-04 | Reporting **channel** recorded (Portal, Phone, Email, Monitoring, On site) | ✅ | 2 |
| INC-05 | **Affected user** (AD) distinct from the creator: an agent records on behalf of a user; the affected user receives the public notifications (resolution) | ✅ | 2 |
| INC-06 | **Taking ownership**: moving to In progress requires an owner; timestamps `FirstResponseAt` (response time, INC-21) | ✅ | 1 |
| INC-07 | **On hold** requires a closed reason; the time spent On hold does not count in the SLA times | ✅ (reason checked on entering On hold: an incident already on hold before the rule stays editable) | |
| INC-08 | Resolution requires a closed **resolution code**; *Duplicate* requires a link to the incident kept | ✅ | 1 |
| INC-09 | **Constrained transitions** per § 4 (SOC-05) | ✅ | 1 |
| INC-10 | **Closure** by a Manager, or **automatic** 10 working days after the resolution without reopening, at the end of INC-11's reopening window (decision of 2026-11-24, #335); the automatic closure follows the conditions of the manual closure (resolution described and coded, INC-08; regulatory notifications closed or not required, INC-43) and informs the declarer and the affected user ("Incident closed automatically") | ✅ (manual: Manager of the perimeter, a User is refused with 403; automatic: sweep of dated events, `IncidentAutoClose`) | 3 (auto) |
| INC-11 | **Reopening** of a Resolved incident within 10 working days, with a reason, `ReopenCount` + 1; beyond that, or once Closed, a **new** incident is created and linked | ✅ | 1 |
| INC-12 | **Major incident**: comes up in the managers' console as long as it is neither Resolved nor Closed | ✅ | |
| INC-13 | Only a **Manager** declares or withdraws major status; a major incident always has priority P1; it can be declared without an owner, but leaves "New" only with a Manager as owner | ✅ (leaving "New" without an owner: 400, and the resolution of a parent leaves it open, listed in `unresolvedChildren` (INC-16); the managers' console flags it "Owner to appoint"; named owner, appointed by a Manager; they are a manager of the incident's perimeter — role per perimeter, PER-03, read from the directory — checked when they are appointed or when the incident becomes major; directory unreachable: appointment accepted and recorded in the API log) | 1 |
| INC-14 | **Open a linked problem** from the incident: creates the problem with the same title, description, impact, urgency, category and service, in the incident's perimeter (PER-04), then links the two | ✅ | |
| INC-15 | A **major** incident moves to Resolved only when linked to a **problem** (existing or created, INC-14): the major incident review is carried out there | ✅ | 2 |
| INC-16 | **Child incidents**: an incident can be attached to a parent incident (same outage); resolving the parent resolves its children with the same resolution, except a **major child without a linked problem** (INC-15, without exception) or a **New major child without an owner** (INC-13), which stays open; a parent resolved as **Duplicate** leaves all its children open (a duplicate is linked to the incident kept, INC-08): the resolution's response lists the children left open and the reason (`unresolvedChildren`); a major incident can be attached as a child | ✅ (attached through the parent's reference, by any role that sees the incident; a single level: the parent has no parent, the child has no children; same perimeter; neither itself nor a closed parent; frozen once the incident is resolved. An attached child does not change perimeter, nor does a parent that has **open** attached children (PER-07): detach first (400 otherwise); a resolved or closed child, which can no longer be detached, **follows the moved parent** in the same save, with its notifications and its regulatory notifications, and its history shows it (decision of 2026-11-10); a finished child from a third perimeter (inherited link) still holds the parent back (400, decision of 2026-11-18). On the parent's resolution, its open children in the same perimeter as itself (an inherited link between two perimeters, from before this rule, is kept but the child does not follow), except major children without a linked problem or New without an owner, and unless the parent is resolved as *Duplicate*, move to Resolved with its resolution and code, their hold ends; declarer and affected user notified; "Same outage" box on the record; attaching and detaching are recorded in the child's history, field "parent incident", references of the former and new parent, [SOC-20](../business-rules.md), #539) | 3 |
| INC-17 | **Functional escalation**: changing the owner to another group is recorded (SOC-20) with a reason (`EscalationReason`, new at each escalation) | ✅ | 2 |
| INC-18 | **Hierarchical escalation**: a P1, or an incident whose resolution deadline has passed, notifies the managers (SOC-21) | ✅ (notification of the managers, periodic sweep) | |
| INC-19 | **Knowledge suggestion**: the record's Information tab shows the "**Similar cases**" (published articles, established problems, resolved incidents) through hybrid search ([RAG-06](../search.md)); link the chosen item to the incident in one click: [RAG-09](../search.md) | ✅ (link: ✅ RAG-09); article draft on request, on a resolved incident without an article: ✅ [RED-01, RED-02](../assisted-drafting.md) (F17, optional feature) | 2 |

### Security (cyber) incidents and regulatory notifications

A cyber incident may require notifications with legal deadlines (NIS 2:
early warning within 24 h; GDPR: notification within 72 h):
[regulatory notifications](regulatory-notifications.md).

| ID | Rule | Status | Batch |
|---|---|---|---|
| INC-40 | **Security (cyber) nature**: an incident is marked "security" (`IsSecurity`) at creation or during handling, by any role; the record shows it at the top | ✅ | 2 |
| INC-41 | **Regulatory qualification**: a cyber incident is qualified by a Manager of the incident's perimeter (PER-06) — *significant incident* within the meaning of NIS 2 (yes / no, reason) and *personal data breach* (yes / no, reason). Until it is, it appears in the managers' "Urgent" block; the qualification is expected within 24 h of awareness | ✅ | 2 |
| INC-42 | **Associated notifications**: the qualification creates, for each regime retained (NIS 2 if *significant*, GDPR if *data breach*), a **regulatory notification** linked to the incident, with status To declare; a "no" qualification on both regimes is recorded and creates nothing | ✅ | 2 |
| INC-43 | A cyber incident does not move to **Closed** while one of its notifications is neither Closed nor Not required (400, with the references at fault) | ✅ | 2 |
| INC-44 | A cyber incident qualified as *significant* within the meaning of NIS 2 is suggested as a **major incident** (INC-13: a Manager's decision) | ✅ | 2 |

## 6. Deadlines, calculations and alerts

The targets come from the **Active SLA** of the affected service
([service levels](service-level-management.md)): response and resolution
times per priority, measured as deadlines and as an SLA state (INC-21, INC-22, INC-24).

| ID | Rule | Status | Batch |
|---|---|---|---|
| INC-20 | The affected service is chosen from the **catalogue** (`ServiceId`); the former free text is carried over at migration | ✅ (catalogue list in the form; a name given through the API is found in the catalogue, case ignored; migration `ServiceCatalogLinks`: known names attach the incident to the service) | |
| INC-21 | **Deadlines** calculated at creation and on a change of priority: `ResolutionDueAt` = creation + resolution time of the priority (the service's SLA); `ResponseDueAt` = creation + response time (SLM-13). Without an SLA: no deadline | ✅ (Active SLA of the catalogue service, INC-20; recalculated when the priority or the service changes and on leaving a hold, recomputed when the API starts; `ResponseDueAt` if the SLA has response times) | |
| INC-22 | Times are counted in the service's **service hours** (SLM-14) and exclude the time On hold | ✅ (deadline = creation + time + cumulative hold, counted in the service's calendar; 24/7 without a calendar) | |
| INC-23 | **Resolved at first contact**: resolved without going through In progress, without a change of owner or a reopening; set at the first resolution, a reopening sets it to false | ✅ | |
| INC-24 | **SLA at risk**: less than 25 % of the resolution time remaining ⇒ "Urgent" block of the owner's and the managers' console; **SLA breached** ⇒ marked on the record and the register | ✅ (calculated SLA state `slaState`: Within SLA, SLA at risk, SLA breached, SLA suspended On hold, SLA met or missed once resolved, No SLA; badge on the record and register column; console: Urgent of the owner and the managers) | |
| INC-25 | Notifications (SOC-21): assignment → owner (or members of the group); resolution → affected user; major incident declared → all managers; SLA at risk → owner | ✅ | |
| INC-26 | An incident **On hold** for more than 5 working days comes up as a follow-up to the owner | ✅ (calculation `holdFollowUp`: console of the owner, My work, and of the managers, Follow-ups; notification to the owner, once per hold, by the periodic sweep) | 3 |
| INC-27 | **Observed start** (`OccurredAt`), optional, never later than the declaration (5 minutes of tolerance, 400 otherwise); the MTTD follows from it ([REP-11](../reporting.md)) | ✅ | |

## 7. Links with other practices

| Link | Direction | Rule | Status |
|---|---|---|---|
| Incident → Problem | Cause to look for | INC-14, INC-15 | ✅ |
| Incident → CI | Affected CI | Manual link; Retired CI refused (CFG-14) | ✅ |
| Incident → Service / SLA | Affected service, targets | INC-20, INC-21 | ✅ |
| Incident → Article | Solution used, similar cases | INC-19, RAG-06, RAG-09 | ✅ (suggestion, link in one click) |
| Incident → Change | Change that caused the incident | Manual link; indicator CHG-33 | ✅ |
| Incident → Regulatory notification | Cyber incident to notify (NIS 2, GDPR) | INC-40 to INC-44, [DRG-01](regulatory-notifications.md) | ✅ |

## 8. Console and indicators

Console ✅: ongoing major incidents (Urgent, managers; "Owner to appoint"
as long as no owner is appointed, INC-13); SLA at risk or breached
(Urgent: mine, and those of the managed perimeters, INC-24); my open incidents (My
work); On hold for more than 5 working days (My work of the owner, Follow-ups of the
managers, INC-26). To come: incidents not taken over for more than an hour
(Decisions, managers, batch 2).

| Indicator | Calculation | Status |
|---|---|---|
| Incident MTTR | Average in hours (`ResolvedAt − CreatedAt`), resolved or closed incidents | ✅ |
| Open major incidents | Major, neither Resolved nor Closed | ✅ |
| Volume by status | | ✅ |
| SLA compliance | Share of incidents resolved before `ResolutionDueAt`, by service and priority | ✅ overall and by service ([REP-02, REP-41](../reporting.md)) / 🔜 INC-30 (by priority) |
| MTTD | `CreatedAt − OccurredAt` (INC-27) | ✅ [REP-11](../reporting.md) |
| Average response time | `FirstResponseAt − CreatedAt` | ✅ INC-31 ([REP-16](../reporting.md#4-incidents)) |
| First contact resolution | Share INC-23 | ✅ [REP-12](../reporting.md) |
| Reopening rate | Incidents with `ReopenCount` > 0 / resolved | ✅ INC-33 (REP-16) |
| Backlog by age | Open incidents by age band (< 1 d, 1–3 d, 3–7 d, > 7 d) and priority | ✅ three bands (< 24 h, 1 to 7 d, > 7 d, [REP-13](../reporting.md)) / 🔜 INC-34 (target bands, priority) |

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/incidents` (filters `status`, `q`, `owner`), `GET /api/incidents/{id}` | User | Register, record |
| `POST /api/incidents`, `PUT /api/incidents/{id}` | User | Creation, change, transitions; the resolution of a parent returns `unresolvedChildren: [{ reference, reason }]` when children stay open (INC-16) |
| `DELETE /api/incidents/{id}` | Admin | Deletion (links and regulatory notifications included) |
| `GET /api/incidents/{id}/family`, `PUT /api/incidents/{id}/parent` (`parentReference`, empty: detached) | User | Parent and children of an incident, attachment (INC-16) |
| `POST /api/incidents/{id}/qualification` (`nis2Important`, `nis2Reason`, `personalDataBreach`, `personalDataBreachReason`, `awareAt`) | Manager | Regulatory qualification of a cyber incident: creates the notifications of the regimes retained, suggests the major incident (INC-41, INC-42, INC-44) |
| `GET/POST /api/links`, `DELETE /api/links/{id}` | User | Links (problem, CI, article…) |

## 10. Acceptance scenarios

- **INC-03** — *Given* an In progress incident without a resolution, *when* it is moved to Resolved, *then* 400 "Describe the resolution…".
- **INC-06** — *Given* a New incident without an owner, *when* it is moved to In progress, *then* 400; with an owner, `FirstResponseAt` is set.
- **INC-07** — *Given* an In progress incident, *when* it is moved to On hold without a reason, *then* 400.
- **INC-10** — *Given* an incident resolved more than 10 working days ago, *when* the sweep of dated events runs, *then* it is Closed and the affected user is informed; resolved 8 days ago, it stays Resolved; a cyber incident with an ongoing notification stays Resolved.
- **INC-11** — *Given* a Closed incident, *when* it is moved to In progress, *then* 400: a new incident must be created; Resolved 2 days ago, the reopening goes through and `ReopenCount` is 1.
- **INC-13** — *Given* a User, *when* they tick "major incident", *then* 403. *Given* a New major incident without an owner, *when* it is moved to In progress or Resolved, *then* 400, and the managers' console shows it as "Owner to appoint"; with a manager as owner, taking ownership goes through.
- **INC-15** — *Given* a major incident without a linked problem, *when* it is moved to Resolved, *then* 400 asking to link or open a problem.
- **INC-16** — *Given* a parent with three open children, one major without a linked problem and one major linked to a problem, *when* the parent is resolved, *then* the major child without a problem stays open and appears in `unresolvedChildren` with the reason; the other two move to Resolved. *Given* a parent linked to the incident kept and an unlinked child, *when* the parent is resolved as *Duplicate*, *then* the child stays open, without a code, and appears in `unresolvedChildren`. *Given* an attached child, *when* its perimeter is changed to one other than the parent's, *then* 400 and nothing changes; once detached, it moves. *Given* a parent with an attached open child, *when* the parent's perimeter is changed, *then* 400 and nothing changes; with the child detached, the parent moves. *Given* a parent with a resolved child and an open child, *when* the parent's perimeter is changed, *then* 400 as long as the open child is attached; once it is detached, the parent moves and the resolved child follows it, still attached, its change of perimeter recorded in its history.
- **INC-21** — *Given* a service with an Active SLA (P2 = 8 h) and 24/7 service hours, *when* a P2 incident is created at 10:00, *then* `ResolutionDueAt` = 18:00 the same day.
