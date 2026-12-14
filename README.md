<div align="center">

<img src="frontend/public/favicon.svg" width="72" alt="S-Aloha" />

# S-Aloha

The free ITIL platform that **helps triage tickets**, **keeps the CMDB up to date**<br/>
and **opens up to your assistants**, and shows everyone **what needs their attention, now**.

**Assisted ticket triage** · **Assisted CMDB** · **MCP server** · **Service mapping and resilience** · **10 linked ITIL practices** · **NIS 2** built in · **on-premises** and free

[![CI](https://github.com/chrraj7/S-Aloha/actions/workflows/ci.yml/badge.svg)](https://github.com/chrraj7/S-Aloha/actions/workflows/ci.yml)
![.NET 11](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&logoColor=white)
![React 19](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![Docker Compose](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)
[![Licence AGPLv3](https://img.shields.io/badge/Licence-AGPLv3-A42E2B)](LICENSE)
[![Stars](https://img.shields.io/github/stars/chrraj7/S-Aloha?style=flat&logo=github&label=stars)](https://github.com/chrraj7/S-Aloha/stargazers)

[Assisted features](#-assisted-features) · [Service mapping and resilience](#-service-mapping-and-resilience-the-nis-2-pillar) · [Features](#features) · [Mobile](#-mobile-app) · [Preview](#preview) · [Try it](#try-it-in-5-minutes) · [Roadmap](#roadmap) · [Contribute](#contribute-and-support)

<br/>

<img src="docs/screenshots/02-console-admin.png" alt="S-Aloha console" width="900" />

</div>

> [!NOTE]
> This is the **English edition** of S-Aloha, on the `pub/en` branch. The reference edition, in French, lives on
> [`main`](https://github.com/chrraj7/S-Aloha/tree/main). The English edition is being translated step by step:
> some screens, messages and pages are still in French.

---

## Why S-Aloha

**🔀 Tickets triaged as they are entered**
While an agent types an incident, S-Aloha suggests its category, service, group and
impact, based on the resolved incidents that look like it, and says why. Several open
incidents on the same service, or describing the same failure: the **probable outage** is
flagged, and linking to a parent incident is proposed. The agent decides; nothing is
applied on its own.

**🧹 A CMDB that keeps itself up to date with you**
A language model, on-premises or hosted as your organisation chooses, proposes renaming,
normalising, reclassifying, merging duplicates and linking CIs, and helps reconcile what
discovery finds. Each proposal is shown before and after; a manager decides. The data sent
is pseudonymised.

**🔌 S-Aloha in your assistants**
Through the MCP server, the assistant everyone already uses queries their tickets, the
knowledge base and the impact of a CI, without copy and paste: **read-only**, with the
user's own permissions, through revocable personal tokens.

**🎯 A console that says what to do**
Everyone lands on what is waiting for them, ranked by severity: major incidents, SLAs at
risk, changes to authorise, requests to approve, overdue actions, reviews due. A **bell**
announces assignments, decisions and deadlines. Navigation fits in five **workspaces**
(steering, practices, projects, compliance, assistance); the **"Go to"** palette (Ctrl K)
opens a page, or a record by its reference, and "+ New" starts the everyday creations.

**🔗 Practices that talk to each other**
An incident opens a problem, a problem calls for a change, a change touches CIs and
services, a known error becomes an article, an SLA below target proposes an improvement.
Everything links by reference, on a common core.

**🧾 A lifecycle that holds, a trace of everything**
Each practice follows its ITIL lifecycle, with its safeguards: a change is assessed before
it is authorised, a request is approved before it is fulfilled, an incident is resolved
with a code. Every record keeps its **comments** and its full **history**.

**🔎 The right solution before the ticket**
**Hybrid** search (keywords and meaning) across knowledge, problems and resolved
incidents: "Search first" before opening a ticket, "Similar cases" on every record. The
model runs on your premises; without it, search stays full-text.

**🏠 On your premises, in one command, and free**
On-premises, four containers (including semantic search, optional): your data stays in
your IT estate. The assisted features run in a separate container that the Admin switches
on or off. Free software under AGPLv3: no per-user licence, no vendor lock-in.

**🏢 Integrated with the enterprise**
Sign-in with the organisation's Active Directory, roles taken from its groups, no account
to create; decisions and visibility limited to each person's **perimeter**: department,
site or entity.

## Who it is for

- **IT departments** (small and mid-sized companies, local authorities, public bodies)
  that want ITIL practices without a proprietary tool, and concrete help to triage
  tickets and keep the CMDB up to date.
- **Entities subject to NIS 2**, which assess their compliance, map their IT estate and
  prepare the rebuild of their services in the same place as their incidents and changes.
- **Support and operations teams**, **process managers** and **project managers** of the
  IT department: one application role each, taken from AD groups.

## ✨ Assisted features

Switched on or off by the Admin, they run outside the API, in a separate container: a
failure of one of them never reaches the rest. They **propose**; a person decides, and the
audit log keeps the origin of every change. Each one is described rule by rule, with what
it needs to run ([optional features](docs/reference/optional-features.md)); the
**demo mode** switches on assisted triage by default.

- **[Assisted ticket triage](docs/reference/assisted-ticket-triage.md)**: category,
  service, group and impact suggested while typing, by a vote of the closest resolved
  incidents, with their reasons; open incidents grouped by service, CI or meaning;
  **probable outage** flagged to managers, linking to a parent and major incident
  proposed. No language model needed: it relies on hybrid search.
- **[Assisted CMDB](docs/reference/assisted-cmdb.md)**: a language model, on-premises or
  hosted as the organisation chooses, proposes renaming to your convention, normalising
  operating systems and vendors, reclassifying, merging duplicates, linking CIs and helping
  reconcile the discovery staging area; each proposal is decided by a manager, before and
  after side by side; pseudonymised data.
- **[MCP server](docs/reference/mcp-server.md)**: your users' assistants query S-Aloha
  **read-only** (search, records, similar cases, "My work", impact of a CI, triage
  suggestions), with each person's permissions, through revocable personal tokens; nothing
  is written through it.

## 🧭 Service mapping and resilience, the NIS 2 pillar

The CMDB is no longer read as an inventory only: it is **drawn**, from the business down to
the infrastructure, and prepares the **rebuild** of services after a major incident or a
cyberattack. Everything is computed from the CMDB, with no language model
([service mapping and resilience](docs/reference/mapping-and-resilience.md)).

- **Three-tier map**: Tier 2 Business (the services), Tier 1 Applications and data, Tier 0
  Infrastructure and technical components; the map of a service, a CI or the whole CMDB,
  within each person's perimeters; a simulated failure shows what it reaches, up to the
  services.
- **Continuity**: target RTO and RPO of services, gaps flagged (an application slower to
  restore than its service, data with too long an RPO), critical components ranked.
- **Rebuild**: one sheet per component (duration, recovery site, procedure, automation), a
  service's rebuild order in waves and its estimated duration along the critical path,
  compared with its RTO; restoration tests tracked and due again after 12 months.
- **NIS 2 evidence**: the state of resilience, computed and frozen at its date, is attached
  to the requirements on mapping, business continuity and recovery, exercises and tests;
  indicators in reporting, map readable from the MCP server.

## Features

### 🛟 User support

- **[Incidents](docs/reference/practices/incident-management.md)**: P1–P4 priority from
  impact × urgency, major incident led by a manager, response and resolution targets in
  service hours, SLA at risk flagged, on hold with a reason, controlled reopening, linked
  problem in one click.
- **[Requests](docs/reference/practices/service-request-management.md)**: request catalogue and
  pre-approved templates, beneficiary, approval, due date and fulfilment group, overdue
  requests followed up, cancellation by the requester.
- **[Knowledge](docs/reference/practices/knowledge-management.md)**: articles in
  Markdown, submission then approved publication, periodic review, known-error articles
  created from problems, usage counter.

### 🔧 Control of the IT estate

- **[Problems](docs/reference/practices/problem-management.md)**: three built-in
  root-cause analyses (**5 Whys**, **Ishikawa 6M**, **fault tree**), known errors and
  workarounds, corrective actions with due dates and a **RACI** matrix on people or AD
  groups, problem manager, recurring problems detected, fix change created in one click.
- **[Changes](docs/reference/practices/change-enablement.md)**: Standard,
  Normal, Emergency; pre-authorised standard models, risk-based authority and **CAB**,
  segregation of duties, **freeze** periods, implementation and backout plans, schedule
  and conflicts, post-implementation review.
- **[Configuration (CMDB)](docs/reference/practices/service-configuration-management.md)**:
  configuration items by type and environment, relationships and upstream and downstream
  **impact**, links to services, periodic verification, controlled retirement;
  **application portfolio** and **hardware assets** with inventory and end-of-support
  dates; **automatic discovery** (IP sweep and banners, SNMP v2c and v3, Active Directory,
  SSH inventory of Linux servers and WinRM inventory of Windows servers, Proxmox VE and
  vCenter hypervisors) through a staging area, CI reconciliation, Shadow IT detection, an
  encrypted credential vault, and "Hosts" and "Connects to" relationships proposed to the
  manager; an **[inventory agent](docs/reference/inventory-agent.md)** for Windows and
  Linux devices that agentless discovery cannot query (lightweight service, outbound
  HTTPS, no user data), published with each release with its SHA-256 checksums and a
  provenance attestation.

### 📈 Service quality and steering

- **[Service levels](docs/reference/practices/service-level-management.md)**:
  service catalogue, SLAs in service hours (P1–P4 response and resolution times),
  **measured compliance** and alert below target, expiry and reviews.
- **[Continual improvement](docs/reference/practices/continual-improvement.md)**:
  prioritised register, ITIL 7-step model, baseline and target measures, automatic
  proposals from recurring problems and SLAs below target.
- **[Reporting](docs/reference/reporting.md)**: service **health score**, MTTR, MTTD,
  first contact resolution, SLA compliance, problems, changes, projects, compliance;
  filters by period, service and perimeter, CSV and PDF exports.
- **[Projects](docs/reference/practices/project-management.md)**: Scrum, Kanban, V-model,
  PRINCE2 or hybrid: the method switches on backlog, sprints and burndown, board, phases,
  milestones, deliverables, risks, tolerances, forecast end date.

### 🛡️ Security and compliance

- **[NIS 2 compliance](docs/reference/practices/nis2-compliance.md)**: assessment against
  ANSSI's French Cyber Framework (ReCyF): scored questionnaire, scores and maturity, gaps
  linked to improvement actions, evidence linked to records, discovery and resilience
  snapshots attached as evidence, comparison between two assessments, CSV export for the
  auditor, annual review; configurable framework (structure imported from CSV or XLSX,
  levels per requirement, maturity by levels).
- **[Regulatory notifications](docs/reference/practices/regulatory-notifications.md)**:
  a security incident qualified by a manager opens its NIS 2 notifications (ANSSI: early
  warning within 24 h, notification within 72 h, final report) and GDPR notification
  (CNIL: 72 h); legal deadlines computed and reminded, content frozen at each submission,
  deadline compliance in reporting.
- **[Perimeters](docs/reference/perimeters.md)**: permissions and visibility by
  department, site or entity; AD users and groups assigned from the administration screen.
- **Traceability**: audit log on every record: who changed what, when, with the old and
  the new value; forced transitions with a reason.
- **[Administration](docs/reference/administration.md)**: users and roles read from the
  directory with their last sign-in, platform health, global audit log and export,
  duplicate clean-up; incident and problem categories maintained by managers.
- **[Organisation](docs/reference/organisation.md)**: name, logo, sign-in message and
  support contact set by the Admin, co-branded with S-Aloha; one **reference time zone**
  for every time displayed and entered, "today", overdue items, reporting, SLAs and the
  daily digest, for a team spread across several time zones.

## 📱 Mobile app

**[S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile)** takes S-Aloha to iOS and
Android: an Expo app (React Native, TypeScript), free under AGPLv3, in its own repository,
documented in English. It connects to your instance with the Active Directory account,
keeps the session in the phone's secure storage and handles incidents (register with
search, views, filters and order, details, comments, reporting, editing, assignment,
status changes, major incidents, links, history) and service requests (submitting from the
catalogue, for oneself or someone else, approval, fulfilment, tasks, requalification,
satisfaction); it moves problems and changes through their statuses, reads articles,
configuration items and services, and gives the notifications, the indicators, the lists of the
console, search and pinned records, in a light or dark theme, on phones and tablets alike.
The S-Aloha API stays the sole judge of sessions,
permissions and rules, and the mobile app keeps to the existing API. It targets the French
edition's API today. Offline mode and device tests are on
[its roadmap](https://github.com/chrraj7/S-Aloha-mobile/blob/main/docs/ROADMAP.md).

## Preview

The screenshots below still show the French edition.

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/26-tri-assiste-saisie.png" alt="Assisted triage suggestions while typing" /><br/><b>Assisted triage while typing</b>: category, service and impact suggested with their reasons, next to the fields; the cases already resolved alongside</td>
    <td width="50%"><img src="docs/screenshots/27-tri-assiste-panne-probable.png" alt="Probable outage" /><br/><b>Probable outage</b>: open incidents grouped by meaning; linking and major incident proposed</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/28-cmdb-assistee.png" alt="Assisted CMDB" /><br/><b>Assisted CMDB</b>: names brought back to the convention, types corrected: a manager decides each proposal</td>
    <td><img src="docs/screenshots/29-serveur-mcp-jetons.png" alt="MCP server access tokens" /><br/><b>MCP server</b>: a personal token and the address to give to one's assistant, read-only</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/31-cartographie-service.png" alt="Three-tier map of a service" /><br/><b>Service mapping</b>: a service in three tiers, the failure of its storage array simulated, the continuity gaps above</td>
    <td><img src="docs/screenshots/32-plan-de-reconstruction.png" alt="Rebuild plan of a service" /><br/><b>Rebuild plan</b>: the waves, the duration estimated along the critical path, compared with the target RTO</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/09-incidents.png" alt="Incident register" /><br/><b>Incident register</b>: priority, service, SLA status</td>
    <td><img src="docs/screenshots/12-configuration-relations.png" alt="CIs and relationships" /><br/><b>Configuration</b>: configuration items and their dependencies</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/20-configuration-application.png" alt="Application record" /><br/><b>Application portfolio</b>: code, department, owners, criticality, RTO / RPO, GDPR and NIS 2</td>
    <td><img src="docs/screenshots/21-configuration-equipement.png" alt="Device record" /><br/><b>Hardware asset</b>: technical identification, vendor, serial number, warranty and end of support</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/22-configuration-inventaire.png" alt="Inventory" /><br/><b>Inventory</b>: applications and hardware assets, ends of support, export</td>
    <td><img src="docs/screenshots/23-sas-de-staging.png" alt="Staging area" /><br/><b>Staging area</b>: discovered devices wait for a decision before entering the CMDB</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/24-sas-actif.png" alt="Discovered asset" /><br/><b>Reconciliation</b>: what discovery saw, compared with the proposed CI</td>
    <td><img src="docs/screenshots/25-decouverte-reseau.png" alt="Network discovery" /><br/><b>Network discovery</b>: scan jobs, credentials, ends of support</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/03-problemes.png" alt="Problem register" /><br/><b>Problem register</b>: status, computed P1–P4 priority</td>
    <td><img src="docs/screenshots/04-probleme-informations.png" alt="Problem record" /><br/><b>Problem record</b>: impact × urgency, workaround, root cause</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/05-analyse-5-pourquoi.png" alt="5 Whys analysis" /><br/><b>Root-cause analysis</b>: 5 Whys, Ishikawa, FTA</td>
    <td><img src="docs/screenshots/06-actions-raci.png" alt="RACI actions" /><br/><b>Corrective actions</b>: due date and RACI matrix</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/08-reporting.png" alt="Reporting" /><br/><b>Reporting</b>: tabbed dashboard: health, incidents, problems, changes and projects, compliance</td>
    <td><img src="docs/screenshots/10-incident-majeur.png" alt="Major incident" /><br/><b>Major incident</b>: P1–P4 priority, SLA status, resolution due date</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/11-calendrier-changements.png" alt="Change schedule" /><br/><b>Changes</b>: authorisation and schedule of releases</td>
    <td><img src="docs/screenshots/13-niveaux-de-service.png" alt="Service level agreements" /><br/><b>Service levels</b>: SLA per service, availability, reviews</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/14-connaissances.png" alt="Knowledge base" /><br/><b>Knowledge</b>: solutions, procedures, known errors</td>
    <td><img src="docs/screenshots/15-amelioration-continue.png" alt="Continual improvement" /><br/><b>Continual improvement</b>: register and ITIL 7-step model</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/17-projet-scrum.png" alt="Scrum project" /><br/><b>Projects</b>: Scrum, V-model, PRINCE2: backlog, sprints, board</td>
    <td><img src="docs/screenshots/18-conformite-nis2.png" alt="NIS 2 compliance" /><br/><b>NIS 2 compliance</b>: assessment, score, maturity and gaps by objective</td>
  </tr>
  <tr>
    <td><img src="docs/screenshots/19-notifications.png" alt="Notifications" /><br/><b>Notifications</b>: overdue requests, overdue actions, breached SLAs, P1 incidents</td>
    <td><img src="docs/screenshots/01-connexion.png" alt="Sign-in" /><br/><b>Sign-in</b>: the assisted features first, the company account (Active Directory)</td>
  </tr>
</table>

## Try it in 5 minutes

No Active Directory needed: the **demo mode** starts its own directory and loads fictitious
sample data, service mapping and resilience, NIS 2 self-assessment and regulatory
notification included. Only Docker is required. **Assisted ticket triage** is switched on,
with incidents that form a probable outage; the assisted CMDB, which needs a language
model, and the MCP server stay off, ready to be switched on by the Admin.

```bash
git clone -b pub/en https://github.com/chrraj7/S-Aloha.git && cd S-Aloha
S_ALOHA_VERSION=edge-en docker compose -f docker-compose.yml -f docker-compose.demo.yml up -d
```

`edge-en` is the English edition's development image, published at each merge into `pub/en`;
`latest` and the versions are those of the French edition. To build from the sources of this
branch instead: `S_ALOHA_VERSION=en … up -d --build`
([published images](docs/reference/operations.md)).

Open **http://localhost** and sign in with one of the demo accounts:

| Account | Password | Role |
|---|---|---|
| `demo.admin` | `Demo-Admin-2026` | Administrator |
| `demo.manager` | `Demo-Manager-2026` | Manager |
| `demo.user` | `Demo-User-2026` | User |

**Enterprise integration (Active Directory)**: set the directory in `docker-compose.yml`
(`Ldap__*` variables of the `api` service), provide the secrets outside the repository
(`POSTGRES_PASSWORD`, `JWT_KEY`, `DISCOVERY_VAULT_KEY`, `LDAP_BIND_PASSWORD`:
[operations § Secrets](docs/reference/operations.md#secrets)), then
`docker compose --env-file <file> up -d --build`. Users must belong to one of the groups
`GRP-SALOHA-ADMINS`, `GRP-SALOHA-MANAGERS` or `GRP-SALOHA-USERS` (configurable names).
Details: [operations guide](docs/reference/operations.md).

> [!IMPORTANT]
> The demo mode and the supplied configuration are meant for evaluation: public
> passwords, neither LDAPS nor HTTPS. Before going to production, follow
> [the hardening checklist](docs/reference/security.md#hardening-points-before-production).

## Roadmap

Every specified rule is implemented, each with its acceptance scenarios
([ITIL practices](docs/reference/practices/readme.md)), except the calibration of assisted
drafting, under way. The next projects:

- ✍️ **[Assisted drafting](docs/reference/assisted-drafting.md)**: on demand, the draft of
  a knowledge article taken from a resolved incident, or of the review of a major incident;
  its facts are checked by computation, and a person reviews it, decides and remains its
  author. The API, the container, the interface and the measurement are done; calibration
  on an on-premises model remains before switching it on.
- 🧭 **More service mapping and resilience**: tracking of recovery and crisis exercises,
  then steering of the organisation's rebuild capability.
- 📱 **[Mobile app](https://github.com/chrraj7/S-Aloha-mobile)**: incidents, requests, problems
  and changes already handled on the move; next, attachments, offline mode, tests on iOS and
  Android.
- 🌐 **English edition**: the translation of this branch, screen by screen.

Details and order: [action plan](docs/action-plan.md#7-functional-roadmap).
An organisation can **sponsor** a project to speed it up: the result is published for
everyone ([Support S-Aloha](docs/sponsoring.md)).

## Under the hood

| | |
|---|---|
| **Frontend** | React 19 + Vite, native CSS with tokens, served by nginx |
| **API** | ASP.NET Core 11 + Entity Framework Core, Swagger at `/swagger` |
| **Data** | PostgreSQL 16; EF migrations applied at startup |
| **Search** | PostgreSQL full-text + `bge-m3` embeddings in a separate, optional service |
| **Assisted features** | `features` container outside the API (assisted triage, assisted CMDB), `mcp` container; language model in the `/v1/chat/completions` format, on-premises or hosted |
| **Identity** | Active Directory (LDAP) → JWT, Admin / Manager / User roles |
| **Tests** | xUnit + Testcontainers (API), Vitest + Testing Library (frontend) |
| **Mobile** | [S-Aloha Mobile](https://github.com/chrraj7/S-Aloha-mobile): Expo SDK 58, React Native, TypeScript; session token in SecureStore |

Common core in `backend/Core` and `frontend/src/core`, one module per process in
`Modules/` and `modules/`. Details: [architecture](docs/reference/architecture.md).

```bash
TESTCONTAINERS_RYUK_DISABLED=true dotnet test tests/SAloha.Api.Tests   # API, Docker required
cd frontend && npm test                                                # interface
```

## Contribute and support

S-Aloha is an open project: code, documentation, feedback from real use, everything counts.

- 📐 **A specification ready to code.** Each practice has its document: roles, data,
  lifecycle, numbered rules, acceptance scenarios. The remaining 🔜 rules (counted in the
  [summary table](docs/reference/practices/readme.md#the-practices)) are waiting for their
  implementation; each is a well-scoped pull request, cited by its identifier (`INC-15`,
  `REQ-24`…). Start with the
  [how-to](docs/reference/practices/readme.md#how-to-implement-a-rule).
- 🧩 **First contribution?** The
  [`good first issue`](https://github.com/chrraj7/S-Aloha/issues?q=is%3Aissue+is%3Aopen+label%3A%22good+first+issue%22)
  issues are ready to take: context, files involved, definition of done. Broader:
  [`help wanted`](https://github.com/chrraj7/S-Aloha/issues?q=is%3Aissue+is%3Aopen+label%3A%22help+wanted%22).
- 🌐 **Translation.** The English edition is translated on the `pub/en` branch: pull
  requests to this branch are welcome, in English.
- 🧪 **Safe ground.** The demo mode starts without Active Directory; API tests on a real
  PostgreSQL database (Testcontainers), interface tests, CI on every pull request.
- 📱 **More into mobile?** The iOS and Android client has its own repository,
  [S-Aloha-mobile](https://github.com/chrraj7/S-Aloha-mobile), in English, with its roadmap
  and the same contribution rules.
- 📝 The [contribution guide](CONTRIBUTING.md) explains how to propose a change. Every
  commit is signed off (`git commit -s`, *Developer Certificate of Origin*).
- ⭐ **Does the project speak to you?** A [star on GitHub](https://github.com/chrraj7/S-Aloha/stargazers)
  helps other teams discover it: it is the simplest support, and it counts.
- 💛 **Does your organisation use S-Aloha?** Financial support moves the roadmap forward
  faster: see [Support S-Aloha](docs/sponsoring.md).

## 💛 Sponsors

S-Aloha is free software under **AGPLv3**, with no proprietary edition and no reserved feature. The organisations and developers who support the project on [GitHub Sponsors](https://github.com/sponsors/chrraj7) speed up the roadmap for the benefit of all (see [Support S-Aloha](docs/sponsoring.md)).

### Gold sponsors
<!-- Reserved for Gold tier sponsors ($500/month): logo at the top -->
*Your logo here — [Become a Gold sponsor](https://github.com/sponsors/chrraj7)*

### Silver & Bronze sponsors
<!-- Reserved for Silver ($100/month) and Bronze ($25/month) tier sponsors -->
*Your organisation here — [Support S-Aloha on GitHub Sponsors](https://github.com/sponsors/chrraj7)*

## Documentation

The documentation is being translated: the pages below are still in French.

| | |
|---|---|
| 🧭 [Product](docs/reference/product.md) | Vision, audiences, practices covered |
| 📐 [Business rules](docs/reference/business-rules.md) | Roles, console, lifecycle and transitions, priority, history |
| 🗂️ [ITIL practices](docs/reference/practices/readme.md) | One specification per practice: numbered rules ✅ / 🔜, acceptance scenarios |
| 🏗️ [Architecture](docs/reference/architecture.md) | Containers, core and modules, API, tests |
| ⚙️ [Operations](docs/reference/operations.md) | Installation, Active Directory, upgrades |
| 🛡️ [Security](docs/reference/security.md) | Authorisation model, hardening |
| 🔎 [Search](docs/reference/search.md) | Hybrid search, similar cases, embeddings service |
| 📊 [Reporting](docs/reference/reporting.md) | Dashboard: health score, indicators by tab, filters, exports |
| 🧭 [Perimeters](docs/reference/perimeters.md) | Permissions scoped by department, site or entity (permissions, visibility, administration screen) |
| 📱 [Mobile app](https://github.com/chrraj7/S-Aloha-mobile) | iOS and Android client: installation, architecture, roadmap |
| 📦 [Changelog](CHANGELOG.md) | What is new in each release, and upgrade instructions |
| 🤝 [Contribute](CONTRIBUTING.md) | Issues, pull requests, checks before sending |
| 🚨 [Report a vulnerability](SECURITY.md) | Privately, never in a public issue |
| 📚 [Everything else](docs/readme.md) | Database, frontend, decisions, action plan |
| 🌐 [S-Aloha website](https://chrraj7.github.io/S-Aloha/en/) | The product in pictures and its user documentation, to browse and search online (English edition; French at the root of the site) |

## Licence

S-Aloha is free software, distributed under the
[GNU Affero General Public License v3](LICENSE) or any later version.

You may use, modify and redistribute it freely. If you make a **modified version**
available to users over a network, you must give them access to its source code: the
interface shows a "Source code" link for that purpose, which is configurable
([details](docs/reference/operations.md#licence-and-source-code)).

Copyright © 2026 Leipa.

<div align="center">
<br/>
<sub><i>Service alohan'ny zavatra rehetra</i>: service before all else.</sub>
</div>
