# 🧭 Product

> Why S-Aloha exists, who it is for, and which ITIL practices it covers.
>
> “Ny fahaiza-manao ho amin'ny tolotra tsara kokoa.” (Skills for a better service.)

<sub>[← Documentation](../readme.md) · [Product](product.md) · [Business rules](business-rules.md) · [Architecture](architecture.md) · [Database](database.md) · [Frontend](frontend.md) · [Operations](operations.md) · [Security](security.md) · [Glossary](glossary.md)</sub>

## Why S-Aloha exists

S-Aloha is an **ITIL practice integration** platform for a corporate IT department,
that **helps triage tickets**, **keeps the CMDB up to date** and **opens up to the assistants**
of its users: **assisted ticket triage** suggests how to qualify an incident as soon as it is
entered and reports probable outages; the **assisted CMDB** proposes to normalise,
deduplicate and relate the CIs; the **MCP server** lets everyone's assistant query
S-Aloha read-only, with their own rights. These three features are turned on or
off by the Admin ([optional features](optional-features.md)); the
demo mode turns on assisted triage. Around them,
a single tool for the practices of the IT service lifecycle — incidents, requests,
problems, changes, configuration, service levels, knowledge, continual
improvement — with **NIS 2 compliance** and the IT department's **project management** on the same
core. A pillar of NIS 2, **[mapping and resilience](mapping-and-resilience.md)**
draws the CMDB in three tiers, from the business to the infrastructure, and prepares the rebuild of the
services: critical components, rebuild order and duration compared with the RTOs, restore
tests, computed evidence for the NIS 2 assessment.

What it brings, in short: tickets triaged and a CMDB kept up to date with the help of
proposals that the team decides on, S-Aloha queried from everyone's assistants,
a mapped IT estate whose rebuild is prepared before the incident,
a console that tells everyone what to do, practices
linked to one another, an ITIL lifecycle kept with a trace of everything, a search that
finds the solution before the ticket, and an on-premises deployment as free software. Integration
in the company goes through the organisation's **Active Directory**: sign-in without an account to
create, roles taken from its groups. The public presentation is in the
[README](../../README.md#features).

The name comes from the Malagasy *aloha*, “first, above all”: service comes first
(*Service alohan'ny zavatra rehetra*). See the [glossary](glossary.md#malagasy-vocabulary).

## Who it is for

**Intended organisations**: IT departments — SMEs, mid-sized companies, local authorities, public bodies —
that want ITIL practices without a proprietary tool or a per-user licence, and
concrete help to triage tickets and keep the CMDB; the entities subject to **NIS 2** that
want to follow their compliance in the same place as their incidents and their changes.
The organisation's Active Directory is the prerequisite for the integration.

**Users**:

| Profile | Application role | What they do in S-Aloha |
|---|---|---|
| IT staff (support, operations, development) | **User** | Report, analyse, carry out the actions assigned to them |
| Process manager, project manager | **Manager** | Qualify, authorise, approve, steer statuses and projects, chase |
| Platform administrator | **Admin** | All rights, deletion included |

Roles are derived from the AD groups; the detail of the rights is in
[`business-rules.md`](business-rules.md#1-roles-and-rights).

## Map of the ITIL practices and status

In the order of the service lifecycle. Single source: `MODULES` in
`frontend/src/modules/registry.js` — a practice moves from **Soon** to **Active** the day
its interface exists ([ADR-0003](../decisions/adr-0003-modular-platform-by-itil-practice.md)).

| Practice | Purpose | Status | Module (API, interface) |
|---|---|---|---|
| **Incidents** | Restore the service as quickly as possible | Active | `Modules/IncidentManagement`, `modules/incident-management` |
| **Requests** | Users' service requests | Active | `Modules/ServiceRequestManagement`, `modules/service-request-management` |
| **Problems** | Root causes and known errors | Active | `Modules/ProblemManagement`, `modules/problem-management` |
| **Changes** | Changes and releases into production | Active | `Modules/ChangeEnablement`, `modules/change-enablement` |
| **Configuration** | Assets and dependencies (CMDB) | Active | `Modules/ServiceConfigurationManagement`, `modules/service-configuration-management` |
| **Service levels** | Catalogue, SLAs and commitments | Active | `Modules/ServiceLevelManagement`, `modules/service-level-management` |
| **Knowledge** | Capitalisation and training | Active | `Modules/KnowledgeManagement`, `modules/knowledge-management` |
| **Continual improvement** | Continual improvement of the services | Active | `Modules/ContinualImprovement`, `modules/continual-improvement` |
| **NIS 2 compliance** | Assess compliance with the French Cyber Framework (ANSSI) | Active | `Modules/ComplianceAssessment`, `modules/compliance-assessment` |
| **Regulatory notifications** | Notify security incidents within the legal deadlines (NIS 2: ANSSI; GDPR: CNIL) | Active | `Modules/RegulatoryNotifications`, `modules/regulatory-notifications` |
| **Projects** | Run the IT department's projects: Scrum, Kanban, V-model, PRINCE2, hybrid | Active | `Modules/ProjectManagement`, `modules/project-management` |

Framework: the **ITIL practices** published by PeopleCert/Axelos
([ADR-0007](../decisions/adr-0007-itil-practices-and-common-core.md)). Each
practice covers its full lifecycle; all left the MVP stage on 2026-10-16,
according to verifiable criteria, rule by rule ([action plan § MVP exit](../action-plan.md#leaving-the-mvp)).
<!-- site:hors -->The remaining changes are specified in [`practices/`](practices/readme.md) and
ordered in the [action plan](../action-plan.md#7-functional-roadmap).<!-- /site:hors -->

## Cross-cutting core (Steering)

Independent of the practices, open to every role:

- **On every record** — public comments or work notes, full history
  (audit log), links to the other records, similar cases;
- **Notifications** — a bell with a counter: assignments, decisions awaited and made,
  deadlines (SLA at risk or breached, reviews, overdue actions);
- **My console** — an action-oriented home page, built on the server according to the role
  (rules: [`business-rules.md`](business-rules.md#2-consoles-per-role));
- **Search** — hybrid search (words and meaning) over validated content, similar
  cases on the records ([search](search.md));
- **Perimeters** — rights and visibility limited to a department, a site or an entity,
  assignments of users and AD groups, the Administration › Perimeters screen
  ([perimeters](perimeters.md));
- **Administration and Settings** — for the Admin: users and roles read from
  the directory, platform health, global audit log and export, duplicate
  clean-up; for managers and the Admin: incident and problem categories,
  network discovery ([administration](administration.md));
- **Optional features** — turned on or off by
  the Admin, run outside the API, in a container separate from the core functions:
  **assisted ticket triage** (suggestions and
  probable outage on incidents), **assisted CMDB** (proposals from a language model,
  on-premises or hosted, as the organisation chooses), **MCP server** (S-Aloha read-only
  for the users' assistants) ([optional features](optional-features.md));
- **Reporting** — a tabbed dashboard: service health score, incidents
  (MTTR, MTTD, first contact resolution, SLA), problems, changes and projects,
  compliance; period and service filters, CSV and PDF exports ([reporting](reporting.md)).

## Access: browser and mobile

S-Aloha is used in the **browser** (React interface served by nginx) and on
**iOS and Android** with [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile), an Expo app (React Native,
TypeScript) published under the AGPLv3 in its own repository, documented in English. The mobile app is
a client of the API like any other: sign-in with the Active Directory account, session
token kept in the phone's secure storage, same roles, same perimeters and same
rules, enforced by the server. Since 2026-12-12, it gives the incident register (search,
combinable views, status filter, by person or by team, sorting), their record, their comments, their links and
their history, and lets you report, edit, assign, take, put on hold, resolve, reopen and close them, declare
them major (manager), link them and attach them to a parent incident; it submits service requests from the
catalogue, for yourself or for someone else, and handles them (approval, taking, fulfilment, tasks, dispute, requalification,
satisfaction); a manager moves a problem forward there, and a change is assessed, authorised, scheduled,
implemented and closed there; it reads knowledge articles, configuration items and services, searches by
reference or by words, shows the notifications that S-Aloha keeps for the user and the indicators of the last
30 days, and connects to the chosen server. Times are read and entered in the organisation's time zone; its
filters, its pinned records and the last ones viewed are found again from one session to the next; its data is
reread on returning to the foreground; it takes up the lists of the web console and leads from a name in the
directory to their incidents; it adapts to tablets and follows the system's light or dark appearance, or the
one chosen on its account screen. The
mobile app sticks to the existing API (decision of 2026-12-12): push notifications, which would require
registering the device with the server, are not planned; offline mode and on-device testing are on
[its roadmap](https://github.com/chrraj7/S-Aloha-mobile/blob/main/docs/ROADMAP.md).
Its README names the S-Aloha versions tested with it: v1.1.1 since 2026-12-11. It shows
the organisation's identity ([organisation](organisation.md)) on its sign-in screen and in its header, since
2026-12-11, with an S-Aloha version that exposes it (`main` and `edge` images until the next version).

## The practices

Each practice takes up the purpose of the corresponding ITIL practice. Detailed
rules, practice by practice: [`practices/`](practices/readme.md).

| Practice | ITIL purpose | What the module does |
|---|---|---|
| Incidents | Minimise the negative impact of incidents by restoring normal service as quickly as possible | Reporting, P1–P4 priority, AD assignment; major incident led by a manager; response and resolution deadlines in service hours, SLA at risk; justified on-hold, controlled reopening; resolution with a code; linked problem |
| Requests | Deliver the agreed quality of service by handling the users' predefined requests in an effective and user-friendly way | Request catalogue and pre-approved templates, beneficiary; approval by a manager; deadline and fulfilment group; delays chased; cancellation by the requester |
| Changes | Maximise the number of successful changes: assess the risks, authorise, manage the schedule | Standard (from a pre-authorised template), Normal and Emergency types; authority according to the risk, CAB, segregation of duties; freeze periods; implementation and back-out plans; schedule and conflicts; actual dates, post-implementation review |
| Configuration | Accurate and reliable information about the services and the CIs, when and where it is needed | CIs typed by environment, owner; relations and upstream and downstream impact; links to the services; verification; controlled retirement; application portfolio and hardware assets, inventory and end of support; automatic discovery (IP sweep and banners, SNMP v2c and v3, directory, SSH and WinRM inventory, Proxmox VE and vCenter hypervisors) with a staging area, a credentials vault, and “Hosts” and “Connects to” relations proposed to the manager |
| Service levels | Clear, business-oriented targets, and the monitoring of the service against these targets | Service catalogue; SLAs in service hours (P1–P4 response and resolution times); measured compliance, alert below the target; expiry and reviews |
| Knowledge | An effective, efficient and convenient use of information and knowledge | Articles (solution, procedure, known error, FAQ) in Markdown; submission then validated publication; periodic review and archiving request; known error articles created from problems; usage counter |
| Continual improvement | Align the services with changing needs through continual improvement | Prioritised register (source, priority), baseline and target measures, the ITIL model in 7 steps, validation; proposals on recurring problems and SLAs below target; delays chased |
| NIS 2 compliance | Protect information by managing the risks to its confidentiality, integrity and availability | Assessment against the French Cyber Framework (ANSSI): scored questionnaire, scores and maturity, gaps and improvement actions, linked evidence, comparison of two assessments, CSV export, annual review, framework version frozen ([NIS 2 compliance](practices/nis2-compliance.md)) |
| Regulatory notifications | Protect information: notify security incidents to the authorities within the legal deadlines | Incident marked “security” by any role, qualified by a manager (significant incident under NIS 2, personal data breach); one notification per regime retained, deadlines in calendar hours (early warning 24 h, notification 72 h, final report), content completed by everyone and frozen at each submission, reasons for a GDPR delay; upcoming deadlines in the console, reminders, deadline compliance in reporting ([regulatory notifications](practices/regulatory-notifications.md)) |
| Project management | Deliver projects by planning, delegating, monitoring and controlling all their aspects | The method (Scrum, Kanban, V-model, PRINCE2, hybrid) turns on the components: backlog, sprints and burndown, board, phases or stages, milestones, deliverables, risks, business case, tolerances, forecast end date; validation by a manager; project console ([ADR-0015](../decisions/adr-0015-project-management-active-method-components.md)) |

All records **link** to one another by their reference (incident → problem,
problem → change, change → CI, problem → known error article…).

### Problem management

1. **Detection and logging**: reporting with impact × urgency → computed P1–P4
   priority, reference `PRB-YYYY-NNNN`.
2. **Investigation and diagnosis**: root cause analyses — **5 Whys**,
   **Ishikawa (6M)**, **fault tree analysis (FTA)** with AND/OR gates.
3. **Known error**: a dedicated status and a documented workaround.
4. **Resolution**: corrective actions with a due date and a **RACI** matrix, each role
   assigned to a user or an AD group; a **problem manager** leads the case.
5. **Follow-up and closure**: cross-cutting follow-up of the actions, overdue ones reported, MTTR.

Detailed rules: [problem management](practices/problem-management.md).

## What S-Aloha refuses to become

- **A multi-tenant SaaS tool**: S-Aloha is deployed on-premises, at one organisation,
  against its Active Directory.
- **An account manager**: no password or user is stored;
  identity and roles come from AD.
- **A collection of applications**: the practices share a single core (identity,
  directory, console, reporting) and a single navigation.
- **A tool that decides instead of the teams**: the optional features
  suggest and propose; a person decides, and the audit log keeps the origin of
  every change.
