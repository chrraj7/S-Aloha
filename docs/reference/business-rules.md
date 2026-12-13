# 📐 Business rules

> S-Aloha's functional reference: what the platform does, and what it must
> do. This document covers the **shared core**; each ITIL practice has its document in
> [`practices/`](practices/readme.md), on the same template. <!-- site:hors -->To read before any
> change of logic; to update **in the same commit** as the code
> ([ADR-0002](../decisions/adr-0002-documentation-in-the-repository.md)).<!-- /site:hors -->

<sub>[← Documentation](../readme.md) · [Product](product.md) · [Business rules](business-rules.md) · [Architecture](architecture.md) · [Database](database.md) · [Frontend](frontend.md) · [Operations](operations.md) · [Security](security.md) · [Glossary](glossary.md)</sub>

<!-- site:hors -->**To implement a rule** (contributor or coding agent): read § 3 (conventions) first, then the document of the
practice concerned. A **🔜 to implement** rule is implemented with its test, and moves to
**✅** in the same pull request; a **✅** rule describes the current behaviour: do not
“correct” it without first changing the rule.<!-- /site:hors -->

## 1. Roles and rights

The application roles are derived from membership of the **Active Directory groups** defined in `backend/appsettings.json` (`Ldap:Groups` section). A user outside these groups cannot sign in.

| Capability | User | Manager | Admin |
|---|---|---|---|
| Sign in, view all the records and reporting | ✔ | ✔ | ✔ |
| Create and modify problems (reporting), analyses, actions, incidents, requests, changes, CIs, articles, improvements | ✔ | ✔ | ✔ |
| Qualify a problem (status, root cause, workaround) | ✘ | ✔ | ✔ |
| Manager decisions: authorise/reject a change, approve/reject a request, publish an article, validate/abandon an improvement | ✘ | ✔ | ✔ |
| Keep the service catalogue and the SLAs | ✘ | ✔ | ✔ |
| Link two records (and remove a link), relate two CIs | ✔ | ✔ | ✔ |
| Delete an analysis or a corrective action | ✘ | ✔ | ✔ |
| Delete any other record | ✘ | ✘ | ✔ |

The detail per practice (and the rights to come) is in § 2 of each document of
[`practices/`](practices/readme.md).

If a user belongs to several groups, the highest role is kept (order of evaluation: Admin > Manager > User).

**Perimeters** ([perimeters](perimeters.md), ADR-0014): the AD role gives **access** and the
Admin status; Manager and User apply **per perimeter**, according to the assignments
(direct or through an AD group). “View all the records” reads “those of one's
perimeters”, plus the service catalogue and the published articles; a manager
decision requires being Manager of the record's perimeter. An account without any
assignment keeps its AD role on the “Organisation” perimeter.

The rights are scoped by **perimeter** (department, site, entity) as specified in
[perimeters](perimeters.md) (PER-01 to PER-13).

The identity kept is the `sAMAccountName` returned by the directory, whatever the case typed at sign-in; comparisons of identifiers (the console's “My …”, assigned actions) ignore case.

**Application roles and ITIL roles.** ITIL defines roles per practice (incident
manager, change authority, service owner…). S-Aloha carries them through the
three application roles: **Manager** = practice manager and decision authority,
**User** = technician (support, operations, development), **Admin** = platform
administrator. Each practice document gives the correspondence.

## 2. Consoles per role

Each role has its own console (“My console” home page), **action-oriented**: the content is organised in groups, in the order in which they must be handled; a block only appears if it contains items.

| Group | Block | Visible to |
|---|---|---|
| **Urgent** | My overdue actions (deadline passed) | Everyone |
| | Major incidents in progress (neither Resolved nor Closed) | Manager, Admin |
| | Incidents whose SLA is at risk or breached (INC-24): mine; those of the managed perimeters, other than mine (an incident is only counted once) | Everyone; Manager, Admin |
| | Assisted triage's probable outages ([TRI-07](assisted-ticket-triage.md)), open, of the managed perimeters: one line per outage (“4 open incidents on Email”, since when), which leads to the proposed parent; with assisted triage turned on | Manager, Admin |
| | Changed SSH host keys and certificates ([CFG-53](practices/service-configuration-management.md)) of the managed perimeters: discovery refuses the connection until the Admin has checked the fingerprint; one line per host, since when; it leads to discovery's keys tab | Manager, Admin |
| **Decisions** | Pending decisions: changes Requested/Assessed, requests Submitted, improvements Proposed | Manager, Admin |
| | Problems to qualify (New status) | Manager, Admin |
| | Assisted CMDB proposals to decide ([CMA-03](assisted-cmdb.md#3-rules)), per task (rename, normalise, relate…), of the managed perimeters; with the feature turned on | Manager, Admin |
| **Follow-ups** | Overdue actions of all teams, changes to chase (CHG-30, CHG-31), overdue requests and projects (to chase) | Manager, Admin |
| | Known errors without a corrective action | Manager, Admin |
| | Overdue requests (REQ-30) | Manager, Admin |
| | Projects out of tolerance (schedule, cost, forecast end) or with overdue milestones (PRJ-34) | Manager, Admin; the project manager for their own |
| | Reviews due: Published articles and In effect SLAs whose review date has passed, validated NIS 2 assessments to renew (NIS-16) | Manager, Admin |
| **My work** | My actions in progress (not overdue) | Everyone |
| | My open incidents, requests, changes and improvements (of which I am the owner) | Everyone |
| **To follow up** | My reported problems still open | Everyone |
| | Analyses in progress without a root cause | Manager, Admin |

At the top of the console, **summary tiles** count the items of each group to
handle (Urgent, Decisions, Follow-ups, My work; the two in the middle for Manager and
Admin) and lead to the group, whose address keeps the anchor; a tile at zero fades and is no longer
a link (its group is not shown), its figure staying readable. Urgent's caption says what the
role finds there: delays, outages and major incidents for Manager and Admin, their delays and their SLAs
at risk for the User. The staging
area counts there for its assets to handle (one decision per asset). With nothing to handle:
“All up to date”.

An **Admin**'s console is that of a Manager, with the same content: a dedicated
administration console remains to be defined (A1, § 9).

The **volume indicators** (totals of problems/actions/analyses, distinct reporters, last activity) are not about action: they are on the **Reporting** page, open to every role.

The composition of the blocks is decided **on the server side** (`GET /api/console`) from the role carried by the token: a client cannot obtain a block that does not match its role.

The console page asks for **capped lists** (`limit`, 1 to 50): each list only keeps its first lines and its total is returned separately (`totals`, under the list's name; “my actions” overdue and in progress separately); the tiles count the totals. Without `limit`, the response is whole: the MCP server and the mobile app read it that way (work stream F15, finding 2).

The **upcoming** blocks specific to each practice (SLA at risk, overdue requests,
changes without a post-implementation review…) are described in § 8 of each practice
document; they join the group indicated.

## 3. Conventions of this reference

### Status of the rules

| Mark | Meaning | What the contributor does |
|---|---|---|
| ✅ | **Implemented**: the platform's current behaviour | Respect it; change it only if the rule itself changes |
| 🔜 | **To implement**: target behaviour | Implement it with an API test (and an interface test if visible), then move the mark to ✅ in the same PR |

### Identifiers

Each rule carries a **stable** identifier: `<PREFIX>-<NN>` (`INC-07`, `CHG-12`). An
identifier is never reassigned: an abandoned rule stays listed with the mention
*withdrawn*. Tests, commits and pull requests cite the identifier
(“Implements INC-12”).

| Prefix | Document |
|---|---|
| `SOC` | Shared core (this document, § 5 to 9) |
| `PRB` | [Problem management](practices/problem-management.md) |
| `INC` | [Incident management](practices/incident-management.md) |
| `REQ` | [Service request management](practices/service-request-management.md) |
| `CHG` | [Change enablement](practices/change-enablement.md) |
| `CFG` | [Service configuration management](practices/service-configuration-management.md) |
| `SLM` | [Service level management](practices/service-level-management.md) |
| `KB` | [Knowledge management](practices/knowledge-management.md) |
| `CSI` | [Continual improvement](practices/continual-improvement.md) |
| `NIS` | [NIS 2 compliance](practices/nis2-compliance.md) |
| `DRG` | [Regulatory notifications](practices/regulatory-notifications.md) |
| `REF` | [Assessments on imported frameworks](practices/imported-framework-assessments.md): work stream abandoned on 2026-12-05, rules *withdrawn* |
| `RAG` | [Search](search.md) (cross-cutting capability) |
| `OPT` | [Optional features](optional-features.md): activation, contract with the features container, language model |
| `TRI` | [Assisted ticket triage](assisted-ticket-triage.md) (optional feature) |
| `CMA` | [Assisted CMDB](assisted-cmdb.md) (optional feature) |
| `MCP` | [MCP server](mcp-server.md) (optional feature) |

### Batches

The 🔜 rules are sorted by **batch**, which gives the order of implementation:

| Batch | Content | Why first |
|---|---|---|
| **1** | Robustness and consistency: validations, constrained transitions, known gaps | What the platform shows must be right before doing more |
| **2** | Complete ITIL practice: measured times and SLAs, escalation, reviews, catalogue | What gives each practice its ITIL depth; its core is done (2026-10-16) |
| **3** | Comfort and industrialisation: automation, import, surveys, advanced tables | Useful, not blocking |

<!-- site:hors -->The [action plan](../action-plan.md) remains the list of work streams; it refers to the
rule identifiers.<!-- /site:hors -->

### Template of a practice document

All the documents of [`practices/`](practices/readme.md) follow the same outline: 1. Purpose
and scope · 2. Roles and rights · 3. Data · 4. Lifecycle · 5. Management rules ·
6. Times, computations and alerts · 7. Links with the other practices · 8. Console and
indicators · 9. API · 10. Acceptance scenarios.

## 4. The practices

Framework: the **ITIL practices** ([ADR-0007](../decisions/adr-0007-itil-practices-and-common-core.md)).

| Practice | Document | Purpose | Maturity |
|---|---|---|---|
| Incident management | [incident-management](practices/incident-management.md) | Restore the service as quickly as possible | Complete |
| Service request management | [service-request-management](practices/service-request-management.md) | Handle the users' predefined requests | Complete |
| Problem management | [problem-management](practices/problem-management.md) | Remove the causes of incidents | Complete |
| Change enablement | [change-enablement](practices/change-enablement.md) | Make changes succeed | Complete |
| Service configuration management | [service-configuration-management](practices/service-configuration-management.md) | Know the CIs and their dependencies | Complete |
| Service level management | [service-level-management](practices/service-level-management.md) | Set and measure the commitments | Complete |
| Knowledge management | [knowledge-management](practices/knowledge-management.md) | Capitalise and reuse | Complete |
| Continual improvement | [continual-improvement](practices/continual-improvement.md) | Improve continually | Complete |
| NIS 2 compliance (information security) | [nis2-compliance](practices/nis2-compliance.md) | Assess compliance with the French Cyber Framework | Complete |
| Project management | [project-management](practices/project-management.md) | Deliver the IT department's projects | Complete |
| Regulatory notifications (information security) | [regulatory-notifications](practices/regulatory-notifications.md) | Notify cyber incidents to the authorities on time (NIS 2, GDPR) | Specified |

```mermaid
flowchart LR
    INC[Incident] -- "unknown cause, recurrence" --> PRB[Problem]
    PRB -- "known error" --> KB[Article]
    PRB -- "fix" --> CHG[Change]
    INC -- "solution" --> KB
    REQ[Request] -- "if modification" --> CHG
    CHG -- "touches" --> CI[CI]
    INC -- "affects" --> CI
    CI -- "supports" --> SVC[Service]
    SVC -- "commitments" --> SLA[SLA]
    INC -- "measured against" --> SLA
    SLA -- "gap" --> CSI[Improvement]
    PRB -- "trend" --> CSI
    EVA[NIS 2 assessment] -- "gap" --> CSI
    PRJ[Project] -- "release" --> CHG
    INC -- "cyber, to notify" --> DRG[Regulatory notification]
```

## 5. Rules shared by the practices

Apply to every practice: all of them rest on the API's `Core/Records` core
(`Record`, `RecordController`), problems included since 2026-10-12.

| ID | Rule | Status | Batch |
|---|---|---|---|
| SOC-01 | **Reference** `XXX-YYYY-NNNN` per practice (PRB, INC, REQ, CHG, CI, SVC, SLA, KB, AMI): highest number of the year + 1; a deleted number is not reassigned, unless it was the last one of the year; on simultaneous creation, new attempt (up to 10) | ✅ | |
| SOC-02 | **Closed values**: status, type, risk, impact… outside the list ⇒ 400 with the list of the admitted values. The title is mandatory | ✅ | 1 |
| SOC-03 | **Creation status** imposed by the practice (a change is not created “Authorised”); exceptions: CIs and services, inventories whose status is chosen at entry | ✅ | |
| SOC-04 | **Transitions**: statuses reserved for managers ⇒ 403 for a User; conditions specific to each practice ⇒ 400 with the reason. A practice without a § 4 table keeps free transitions | ✅ | |
| SOC-05 | **Constrained transitions**: only the transitions of each practice's § 4 table are allowed; any other ⇒ 400 “Transition from “*A*” to “*B*” not allowed”, with the statuses reachable from *A* (or “final status”), a manager included. The returns decided by the API (article edited, change modified, first analysis of a problem) do not go through this check. The interface only offers the current status and its successors (`GET …/transitions`). An Admin can force a transition with a mandatory reason, traced in the audit log (SOC-20). API side: `PUT …?force=true&reason=…`; a non-Admin who forces ⇒ 403, an empty reason ⇒ 400; the conditions of the target status are still required | ✅ | 1 |
| SOC-06 | The **conditions of a status** are checked on entering the status **and at each later modification** (emptying the resolution of a resolved incident ⇒ 400) | ✅ | |
| SOC-07 | **Lengths**: a text that exceeds the size of its column ⇒ 400, field and limit given | ✅ | |
| SOC-08 | **Transition dates** (`ResolvedAt`, `ClosedAt`, `AuthorizedAt`…) set on entering the status and **cleared on leaving it** (reopening) | ✅ | |
| SOC-09 | **Owner**: an AD user or group (assignee, owner, sponsor according to the practice); “My …” compares the identifiers ignoring case | ✅ | |
| SOC-10 | **Group owner**: a record whose owner is an **AD group** appears in “My work” of each member of the group (the user's groups carried by the token at sign-in) — resolves M3. The user's **direct** groups (`memberOf`), not nested groups; an owner of type Group never designates an account of the same name | ✅ | |
| SOC-11 | **Search** (title, reference) case-insensitive; `status`, `q`, `owner` filters on each register | ✅ | |
| SOC-12 | **Links between practices**: any record can be linked to another by its reference; the link reads from both sides; a duplicate (in either direction) ⇒ 409; deleting a record deletes its links | ✅ | |
| SOC-13 | The change and knowledge **registers** do not return the long fields (plans, content): they stay in the record | ✅ | |
| SOC-14 | **Deletion** reserved for the Admin (except analyses and actions: Manager), with a **confirmation** in the interface that recalls the reference and counts what goes with it: links, comments, notifications and dependants deleted in cascade (analyses, actions, relations, agreements…), read from the data model (`GET …/{id}/deletion`, Admin) — resolves M8 | ✅ | 2 |
| SOC-15 | **Finished record** (final status of the practice): modifiable only by a Manager; a User who must take it up again reopens it (allowed transition). Final statuses: without an outgoing transition, or of closure (Closed, Rejected, Cancelled, Completed, Abandoned, Retired); a User gets 403, the record is read-only for them except the status | ✅ | 2 |

## 6. Priority

Shared by incidents and problems: the priority is **computed** (impact
× urgency matrix, `Core/Itil/Priority.cs`), never entered.

| | Urgency Low | Urgency Medium | Urgency High |
|---|---|---|---|
| **Impact Low** | P4 | P4 | P3 |
| **Impact Medium** | P4 | P3 | P2 |
| **Impact High** | P3 | P2 | P1 |

| ID | Rule | Status | Batch |
|---|---|---|---|
| SOC-16 | Priority recomputed at each modification of the impact or the urgency | ✅ | |
| SOC-17 | Any priority modification is traced (old and new value, author) in the audit log (SOC-20) | ✅ | 2 |

## 7. Reporting

The Reporting page is a **tabbed dashboard** (summary, incidents, problems,
changes and projects, compliance), filterable by period and by service:
[reporting](reporting.md) (REP rules). The indicators specific to each practice, current
and to come, are in § 8 of its document. Historical indicators, still served by
`GET /api/reports/summary`:

- **Problem MTTR**: average in days of (`ClosedAt − CreatedAt`) over the currently closed problems. ✅
- **Incident MTTR**: average in hours of (`ResolvedAt − CreatedAt`) over the currently resolved or closed incidents. ✅
- **Change success rate**: share of *Successful* changes among those whose outcome is filled in. ✅
- Breakdowns of problems by status, priority, category; overdue actions and their owners (R); open major incidents; volumes by status of each practice. ✅

| ID | Rule | Status | Batch |
|---|---|---|---|
| SOC-18 | **Period**: each indicator is computed over a chosen period (30 days by default, month, quarter, custom) | ✅ (dashboard: 7, 30, 90 days, 12 months, custom) | |
| SOC-19 | **CSV export** of each reporting table | ✅ (CSV of the active tab, [REP-08](reporting.md)) | |

## 8. Notifications

Notifications **in the application** (bell in the side bar or the mobile bar,
counter of the unread ones, opening of the record), and by email as each user chooses (SOC-22). The
recipient is an account, an AD group or “the perimeter's managers”, resolved at
reading; the author of an event is never notified; the last 30 days, 50 at most; deleting a
record removes its notifications; the same event received in several capacities (A of an
action and manager) is only shown and counted once.

| ID | Rule | Status | Batch |
|---|---|---|---|
| SOC-21 | Each event listed in § 6 of the practice documents notifies its recipients (owner, group, requester, managers) in the application; any assignment notifies the new owner | ✅ (events triggered by an action; dated events picked up by a periodic job: SLA at risk or breached, open P1, D-1 of a change, overdue action, reviews due, SLA expiring; the date of an instant there is that of the organisation, ORG-13) | |
| SOC-22 | Sending of the same notifications by **email**, configurable per user (none, immediate, daily digest) | ✅ (“My preferences” page: choice and receiving address; sending at the periodic run, through the console's SMTP (ADM-60): “immediate” at each run (15 minutes by default), “daily digest” once a day at the time set by the Admin ([ORG-18](organisation.md)); subject “<organisation's short name>: …” (“S-Aloha: …” without settings), times in the organisation's time zone, footer naming S-Aloha and the support ([ORG-03, ORG-06, ORG-13](organisation.md)); the same notifications as the bell, one per event, 24 h back at most, 50 per email, link to the record if the interface address is set; role and groups of the account read at the choice then at each sign-in; SMTP not turned on: nothing is sent; a failed sending is tried again at the next run) | 3 |
| SOC-23 | A notification carries the reference, the title, the event and a link to the record; never any data beyond what the recipient can view (filtered by their perimeters at reading); when the record changes perimeter ([PER-07](perimeters.md)), its notifications follow it | ✅ | |

## 9. Traceability, comments, administration

| ID | Rule | Status | Batch |
|---|---|---|---|
| SOC-20 | **Audit log**: every creation, modification (field, old and new value), transition, deletion and link is traced (author, date); viewable on the record (“History” tab); kept 3 years — resolves R5. The actions and analyses of a problem are traced on the problem, a relation between CIs on the source CI; the automatic effects (timestamps, authors of a decision) are not modifications | ✅ (RACI assignments of an action: one line on the problem, RACI before and after, `AuditTests.SOC_20_reaffectation_RACI_d_une_action_tracee_sur_le_probleme`) | 1 |
| SOC-24 | **Comments**: a comment thread on each record (“Comments” tab, 4,000 characters at most); a comment is either **public** (read by whoever sees the record, the requester included), or a **work note**: read and written by whoever sees the record within their perimeters, except the requester's side (reporter, beneficiary of a request) when they are neither owner (in person or through their group) nor manager of the perimeter. A comment is removed by its author or an Admin; it goes with its record | ✅ | |
| SOC-25 | **Attachments** on each record (10 MB per file, office document and image types), stored outside the database | ✅ (“Attachments” tab of each record; S3-compatible storage set by the Admin, ADM-61; maximum size settable, 10 MB by default; admitted types: pdf, docx, xlsx, pptx, odt, ods, odp, doc, xls, ppt, msg, zip, png, jpg, gif, webp, txt, log, csv, json, eml — content signature checked, HTML, SVG, scripts and executables refused; upload and download by whoever sees the record, upload within their perimeter; removal by the author, a manager of the perimeter or an Admin; uploads and removals in the audit log; go with the record, follow the merge of a duplicate) | 3 |
| SOC-26 | **Administration** (Admin only, dedicated menu section): users and roles (directory and last sign-in), health (database, directory, version), global audit log, duplicate clean-up (detection and merge) — resolves A1; rules [ADM-10 to ADM-43](administration.md) | ✅ | 2 |
| SOC-27 | **Catalogues** (Settings section, Manager and Admin): incident and problem categories taken from a list kept by the managers, and affected service taken from the catalogue (SLM-10), instead of free text; rules [ADM-50 to ADM-53](administration.md) | ✅ | 2 |
