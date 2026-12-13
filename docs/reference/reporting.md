# 📊 Reporting

> Dashboard of the practices (**Reporting** page, `/reports`): service health,
> incidents, problems, changes and projects, compliance. A cross-cutting capability of the core
> (`backend/Core/Pilotage/DashboardController.cs`, `frontend/src/core/pages/Reporting.jsx` and
> `reporting/`), not an ITIL practice. Rule prefix: **REP**. Conventions (✅ / 🔜,
> batches): [business rules](business-rules.md#3-conventions-of-this-reference). Indicators
> specific to each practice: § 8 of its document.

<sub>[← Documentation](../readme.md) · [Product](product.md) · [Business rules](business-rules.md) · [Architecture](architecture.md) · [Database](database.md) · [Frontend](frontend.md) · [Operations](operations.md) · [Security](security.md) · [Glossary](glossary.md)</sub>

## 1. Purpose

Give on one screen the state of the service delivered and what calls for action: an
explained health score, the incidents to follow, the pending root causes, the changes and
projects at risk, compliance, the state of the CMDB. Each tab reads on its own and can be exported.

## 2. Filters and tabs

Shared filters, kept in the URL (`?tab=&period=&from=&to=&service=&perimeter=`):

- **Period**: 7, 30 (default), 90 days, 12 months or custom; bounds **included**,
  today included ([SOC-18](business-rules.md#7-reporting)).
- **Service**: name of a catalogue service. It filters the **incidents**, the
  **requests** and the **problems** (affected service), not the changes or the projects, which have no
  service; the Changes & projects and Configuration & inventory tabs ignore it.
- **Perimeter** ([PER-09](perimeters.md)): the indicators cover the user's
  perimeters (all for the Admin); the filter, shown as soon as there are several, keeps
  one. A perimeter that is not one's own returns nothing.

The tab bar never scrolls: four tabs carry a short label (“Summary”,
“Compliance”, “Configuration”, “Assisted”; the full name stays that of the panel, of
printing and of screen readers), so the eight fit on one line on a large screen,
and the bar wraps on a narrower screen. The filters and the exports are on the
title line.

| Tab | API | Rules |
|---|---|---|
| Overall summary | `GET /api/reports/dashboard/overview` | REP-01 to REP-07 |
| Incidents | `GET /api/reports/dashboard/incidents` | REP-10 to REP-16 |
| Requests | `GET /api/reports/dashboard/requests` | REP-60 to REP-63 |
| Problems | `GET /api/reports/dashboard/problems` | REP-20 to REP-26 |
| Changes & projects | `GET /api/reports/dashboard/changes-projects` | REP-30 to REP-35 |
| Compliance & metrics | `GET /api/reports/dashboard/compliance` | REP-40 to REP-45 |
| Configuration & inventory | `GET /api/reports/dashboard/configuration` | REP-50 to REP-54 |
| Assisted features (managers) | `GET /api/reports/dashboard/assisted` | REP-70 |

Parameters: `from`, `to` (dates, included), `service` (optional, case-insensitive).
Policy: User. The old entry point `GET /api/reports/summary` is still served.

### Presentation

A dashboard made of **widgets** (`reporting/charts.jsx`):

- Indicator **tiles**: label in small capitals above the figure, unit smaller,
  detail below; a tile in alert carries a red border **and** the written mention
  of the alert. The rows fill up without gaps (5 or 6 tiles: 3 per line;
  7 or 8: 4).
- **Headings** with a diamond per theme in the dense tabs: *Regulatory compliance*,
  *Service levels*, *Continual improvement*, *Knowledge*; *CMDB*, *Discovery and
  lifecycle*.
- **Health score** as a circular gauge, in the colour of its level.
- **Horizontal bars**: a zero value has no bar, and its figure is set back.
- **Charts** drawn at the real width of their card (fixed height, ticks at
  11 px): **stacked columns** for the counts per day (volumes, discovery) —
  per **week** beyond 45 days —, with the total of each series in the legend; a
  **line** for the cumulative values (burn-up). Any chart switches to a table (“See the
  data”); an entirely zero series shows “No data over the period”.

## 3. Overall summary

| ID | Rule | Status | Batch |
|---|---|---|---|
| REP-01 | **Health score** = 100 − penalties, floor 0, formula shown under the score: open major incidents −25 each (50 at most), open non-major P1s −10 (30 at most), open incidents outside SLA −5 (25 at most), failed changes closed over the period −5 (20 at most), projects outside schedule or cost tolerance −10 (20 at most). **Good** ≥ 80, **Degraded** 50 to 79, **Critical** < 50 | ✅ | |
| REP-02 | Indicators: open major incidents (in alert), **resolution rate within SLA** over the period (resolved incidents that have a deadline, [INC-21](practices/incident-management.md)), changes scheduled **this week** (Monday to Sunday, rejected ones excluded), **projects at risk** (tolerance To watch or Out of tolerance, [PRJ-31, PRJ-32](practices/project-management.md)); an indicator of the moment (open major incidents, changes of the current week) says so under its value, “outside the period” | ✅ | |
| REP-03 | **Volumes** per day of the period (columns grouped by week beyond 45 days): incidents and requests created, changes implemented (planned start of the Scheduled, Implemented or Closed changes) | ✅ | |
| REP-04 | **Open incidents and problems by priority** (one count per priority, not an impact × urgency matrix): P1 Critical, P2 High, P3 Medium, P4 Low, at the moment | ✅ | |
| REP-05 | **Tolerance state** of a project (schedule, cost): the same computation as the project's summary ([PRJ-31, PRJ-32](practices/project-management.md)) | ✅ | |
| REP-06 | **Projects at risk or late**: a list with their tolerance state and the link to the record | ✅ | |
| REP-07 | Tab **badges**: Incidents = open major + open outside SLA (red if there is a major one); Requests = overdue requests (REQ-30); Problems = pending RCAs (REP-22); Changes & projects = projects out of tolerance + failed changes (red if there is a project out of tolerance); Compliance = SLAs to review; Configuration = hardware assets past their end of support + staging area assets to reconcile or in conflict, for the managers (red if there is an end of support passed) | ✅ | |
| REP-08 | **Exports**: CSV of the active tab (“;” separator, UTF-8 BOM, British decimal point; a text cell that starts with `=`, `+`, `-`, `@`, a tab or a carriage return is preceded by an apostrophe and stays text, a number stays a number; a cell that contains “;”, a quotation mark, a line feed or a carriage return is put between quotation marks; times are in the organisation's time zone, named in the header of their column, [ORG-13](organisation.md)); **PDF** through the browser's printing, under a header that gives the period, the service and the perimeter (like the CSV export), all the tabs loaded then printed one after the other, each on a new page, always in the light theme, bars and legends included even without the browser's “backgrounds” option | ✅ | |

## 4. Incidents

| ID | Rule | Status | Batch |
|---|---|---|---|
| REP-10 | **MTTR**: average in hours of `ResolvedAt − CreatedAt` of the incidents resolved over the period | ✅ | |
| REP-11 | **MTTD**: average in hours of `CreatedAt − OccurredAt` of the incidents reported over the period that have an observed start ([INC-27](practices/incident-management.md)), with the number of incidents measured | ✅ | |
| REP-12 | **FCR**: share of incidents resolved at first contact ([INC-23](practices/incident-management.md)) among those resolved over the period | ✅ | |
| REP-13 | **Backlog by age** of the open incidents: < 24 h, 1 to 7 days, > 7 days | ✅ | |
| REP-14 | **Burn-up**: day-by-day cumulative count of the incidents created and resolved since the start of the period; breakdown of those created by category and by service | ✅ | |
| REP-15 | **Incidents to follow**: open major ones, **SLA at risk** (less than 25% of the time left, [INC-24](practices/incident-management.md)) or **SLA breached**; major ones first, then by deadline | ✅ | |
| REP-16 | **Response and reopenings**: average time in hours of `FirstResponseAt − CreatedAt` of the incidents taken on over the period ([INC-31](practices/incident-management.md)); share of the incidents resolved over the period that were reopened at least once (INC-33) | ✅ | 2 |

## 5. Problems

| ID | Rule | Status | Batch |
|---|---|---|---|
| REP-20 | Open problems and **known errors** | ✅ | |
| REP-21 | **Incidents per problem**: average number of linked incidents | ✅ | |
| REP-22 | **Pending RCA**: problem Under analysis one of whose analyses has concluded, without a root cause validated on the problem | ✅ | |
| REP-23 | **Top 5 services** that generate the most problems, with their linked incidents | ✅ | |
| REP-24 | **Funnel**: Identified (New), RCA in progress (Under analysis), Workaround found (Known error without a planned fix), Fix planned (open, with an open action or a linked change), Closed (Resolved or Closed) | ✅ | |
| REP-25 | **Corrective actions**: open, overdue (with their R owners), completed over the period | ✅ | |
| REP-26 | **Quality of the resolution**: share of the Resolved or Closed problems whose root cause is filled in ([PRB-33](practices/problem-management.md)); **recurrences** — resolved or closed problems that received an incident over the period, according to the PRB-23 alert, in alert if there are any (PRB-35); **5 problems** with the most linked incidents (PRB-34) | ✅ | 2, 3 |

## 6. Changes and projects

| ID | Rule | Status | Batch |
|---|---|---|---|
| REP-30 | **Success rate** of the changes whose outcome is filled in, closed over the period | ✅ | |
| REP-31 | Changes **by type** (Standard, Normal, Emergency) created over the period | ✅ | |
| REP-32 | **Progress** of the projects In progress or Suspended: points completed, otherwise phases or stages completed, otherwise deliverables validated; average of the measurable projects | ✅ | |
| REP-33 | **Schedule** of the changes of the next 30 days (rejected and closed ones excluded), as a Gantt chart | ✅ | |
| REP-34 | **5 × 5 matrix** of the open risks of the active projects (probability × impact); progress, tolerances and this matrix can also be read in the Projects workspace ([PRJ-35](practices/project-management.md#6-summary-calculations-and-alerts)) | ✅ | |
| REP-35 | **Effects of the changes**: share of the changes implemented over the period that are linked to an incident created within the following 7 days ([CHG-33](practices/change-enablement.md)); average authorisation time of the Normal and Emergency changes authorised over the period (CHG-34); **slot compliance** — actual dates within the planned dates, among the changes implemented with their actual dates entered (CHG-35) | ✅ | 2, 3 |

## 7. Compliance and metrics

| ID | Rule | Status | Batch |
|---|---|---|---|
| REP-40 | Latest **validated NIS 2 assessment**: score, maturity (by levels or by thresholds, the rule stated, [NIS-28](practices/nis2-compliance.md#6-deadlines-calculations-and-alerts)), score per pillar, gaps, linked improvement actions ([NIS-10 to NIS-12](practices/nis2-compliance.md)), computed on its frozen requirements ([NIS-18](practices/nis2-compliance.md)). Only a Validated assessment gives a score; the non-validated assessments are listed separately (reference, status, link to the record), without a score | ✅ | |
| REP-41 | **SLA compliance per service** (incidents resolved over the period that have a deadline) and **SLAs to review** (Active, review date passed) | ✅ | |
| REP-42 | **Continual improvement**: register by status, improvements completed over the period | ✅ | |
| REP-43 | **Knowledge**: published articles, drafts, overdue reviews, publications of the period | ✅ | |
| REP-44 | **Regulatory notifications**: per regime, notifications of the period (awareness), in progress, not required, and deadline compliance per step — submissions made before their deadline / submissions (DRG-20, [DRG](practices/regulatory-notifications.md)); CSV export | ✅ | 2 |
| REP-45 | **Practice indicators**: NIS 2 — gaps with a linked improvement (NIS-31) and change in the score since the previous validated assessment of the same perimeter (NIS-30); **availability** over the period of the Active SLAs that have a target (SLM-21, SLM-31); improvement — completed over the period by source, average time from validation to completion in days, abandonment rate (CSI-30 to CSI-32); knowledge — articles up to date, incidents resolved over the period linked to an article, the 10 articles most linked to incidents or requests (KB-30 to KB-32); notifications — average time from awareness to the incident's qualification, notified and not required per regime (DRG-21, DRG-22) | ✅ | 2, 3 |

## 8. Configuration and inventory

State of the CMDB **as of today** (non-retired CIs of my perimeters): the period only sets
the discovery chart. The staging area is only shown to the managers, on the
perimeters they manage ([CFG-40](practices/service-configuration-management.md)). The “Resilience” section,
also for the managers and their perimeters, follows mapping: services mapped, with target RTO and
RPO, whose estimated rebuild duration exceeds the target RTO; critical components with a complete rebuild
sheet; restore tests up to date ([CAR-20](mapping-and-resilience.md#34-nis-2-and-steering)) ✅.

| ID | Rule | Status | Batch |
|---|---|---|---|
| REP-50 | **CMDB breakdowns**: CIs by type, by environment, by status; applications by criticality (“Not filled in” included) ([CFG-31](practices/service-configuration-management.md)) | ✅ | |
| REP-51 | **Application portfolio coverage**: share of the applications with a code, department, business owner, IT owner and criticality ([CFG-35, CFG-43](practices/service-configuration-management.md)) | ✅ | |
| REP-52 | **Obsolescence**: hardware assets by support state, assets past their end of support or within 6 months (25 at most, from the oldest to the most recent), with the source of the date ([CFG-38, CFG-47](practices/service-configuration-management.md)); in alert if one is past | ✅ | |
| REP-53 | **Discovery** (managers): assets to reconcile, in conflict, unknown (Shadow IT, the last 25 listed), reconciled; assets by source; new assets and reconciliations per day of the period ([CFG-36, CFG-37, CFG-42](practices/service-configuration-management.md)) | ✅ | |
| REP-54 | **CMDB quality**: accuracy — share of the In service CIs verified less than 12 months ago, with the number of In service CIs measured ([CFG-32](practices/service-configuration-management.md)); the 10 CIs linked to the most incidents created over the period (CFG-33); CIs without an owner or a relation, number and first 25 (CFG-34) | ✅ | 2 |

## 9. Requests

Requests of my perimeters, filtered by service; “Outside the catalogue” groups the requests
without a template ([service request management](practices/service-request-management.md), § 8).

| ID | Rule | Status | Batch |
|---|---|---|---|
| REP-60 | **Indicators**: average fulfilment time in hours (`FulfilledAt − CreatedAt`, requests fulfilled over the period, REQ-40); **deadline compliance** (fulfilled by the deadline at the latest, or within the day of an entered deadline / fulfilled with a deadline, REQ-41); **approval rate** (approved / approved + rejected, decisions of the period; a pre-approved template does not count; a rejected request is rejected at its last modification, REQ-42); **average satisfaction** out of 5 (ratings of the period, REQ-43); open and overdue requests | ✅ | 2 |
| REP-61 | **Per catalogue template**: requests created, average time, deadline compliance, approval, satisfaction | ✅ | 2 |
| REP-62 | **Satisfaction ratings** per score (1 to 5) | ✅ | 3 |
| REP-63 | **Overdue requests** ([REQ-30](practices/service-request-management.md)): 25 at most, from the oldest deadline to the most recent, with the link to the record; CSV export of the tab | ✅ | 2 |

## 10. Assisted features

For the managers, when an assisted feature is turned on: the quality of what
it proposes, over the period and in the managed perimeters (all for the Admin). Decided on
2026-12-05 (finding 10 of the [audit of 2026-11-30](../archives/audit-contenus-2026-11-30.md)):
the managers who decide the suggestions see their quality, restricted to their
perimeters; the measure of the whole installation stays in Administration.

| ID | Rule | Status | Batch |
|---|---|---|---|
| REP-70 | **Assisted features tab** (managers of at least one perimeter, an assisted feature turned on; 403 for whoever manages nothing): the assisted triage suggestions per field ([TRI-15](assisted-ticket-triage.md#3-rules)) and the assisted CMDB proposals per task ([CMA-13](assisted-cmdb.md#3-rules)) created over the period, in the managed perimeters (the filter keeps one; a perimeter one does not manage: 403): decided, shares accepted, corrected, rejected, left or expired, pending; without a decision, “—”; a turned-off feature does not have its part; CSV export of the tab | ✅ (assisted drafting included: decisions on the drafts per task, [RED-11](assisted-drafting.md)) | 3 |

## 11. Known limits

- The **hours** of the SLA deadlines are calendar hours; service hours and the On hold
  suspension will come with [INC-22](practices/incident-management.md).
- An incident's service is found **by its name** in the catalogue until
  INC-20.
- The indicators are computed in memory over all the filtered incidents and problems:
  suited to an IT department's volumes, to be reviewed beyond a few tens of
  thousands of records.
