# 🗂️ ITIL practices — functional reference

> One document per ITIL practice, all on the same template. Shared foundation (roles, console,
> conventions, `SOC` rules): [business rules](../business-rules.md). This reference serves as
> the **specification** for whoever implements, contributor or coding agent: each rule has an
> identifier, a status (✅ implemented / 🔜 to implement), a batch and its acceptance
> scenarios.

<sub>[← Business rules](../business-rules.md) · [← Documentation](../../readme.md)</sub>

## The practices

| Practice | Prefix | ✅ | 🔜 batch 1 | 🔜 batch 2 | 🔜 batch 3 |
|---|---|---|---|---|---|
| [Shared foundation](../business-rules.md) | SOC | 27 | 0 | 0 | 0 |
| [Administration](../administration.md) | ADM | 20 | 0 | 0 | 0 |
| [Navigation](../frontend.md#navigation-rules) | NAV | 9 | 0 | 0 | 0 |
| [Problem management](problem-management.md) | PRB | 30 | 0 | 0 | 0 |
| [Incident management](incident-management.md) | INC | 32 | 0 | 0 | 0 |
| [Service request management](service-request-management.md) | REQ | 22 | 0 | 0 | 0 |
| [Change enablement](change-enablement.md) | CHG | 27 | 0 | 0 | 0 |
| [Service configuration management](service-configuration-management.md) | CFG | 46 | 0 | 0 | 0 |
| [Service level management](service-level-management.md) | SLM | 17 | 0 | 0 | 0 |
| [Knowledge management](knowledge-management.md) | KB | 16 | 0 | 0 | 0 |
| [Continual improvement](continual-improvement.md) | CSI | 16 | 0 | 0 | 0 |
| [NIS 2 compliance](nis2-compliance.md) | NIS | 27 | 0 | 0 | 0 |
| [Assessments against imported frameworks](imported-framework-assessments.md) (abandoned, 15 rules withdrawn) | REF | 0 | 0 | 0 | 0 |
| [Regulatory notifications](regulatory-notifications.md) | DRG | 12 | 0 | 0 | 0 |
| [Project management](project-management.md) | PRJ | 24 | 0 | 0 | 0 |
| [Perimeters](../perimeters.md) | PER | 13 | 0 | 0 | 0 |
| [Search](../search.md) | RAG | 13 | 0 | 0 | 0 |
| [Reporting](../reporting.md) | REP | 44 | 0 | 0 | 0 |
| [Optional features](../optional-features.md) | OPT | 25 | 0 | 0 | 0 |
| [Assisted ticket triage](../assisted-ticket-triage.md) | TRI | 15 | 0 | 0 | 0 |
| [Assisted CMDB](../assisted-cmdb.md) | CMA | 13 | 0 | 0 | 0 |
| [MCP server](../mcp-server.md) | MCP | 9 | 0 | 0 | 0 |
| [Organisation](../organisation.md) | ORG | 16 | 0 | 0 | 0 |
| [Assisted drafting](../assisted-drafting.md) | RED | 13 | 0 | 0 | 1 |
| [Mapping and resilience](../mapping-and-resilience.md) | CAR | 21 | 0 | 0 | 0 |
| **Total** | | **507** | **0** | **0** | **1** |

<!-- site:hors -->
*Counts as of 2026-12-14 (main `02f0d93`), from the rule tables (excluding the indicators in § 8
of the practices; the REP rules of [reporting](../reporting.md) that display them are counted).
The rules of the administration console (ADM, 20) and of navigation in workspaces (NAV, 9,
[ADR-0027](../../decisions/adr-0027-navigation-in-workspaces.md)) have been counted since 2026-12-05; they
were all already done. REP-70, TRI-15 and CMA-13 (the quality of the assisted features
in the managers' reporting) were written and done the same day.
A partly done rule counts as ✅ (7 rules; the remaining part is described in its status).
The last batch 1 rule, RAG-10 (search calibration), was done on 2026-11-09; RAG-12
(attachments, batch 3) on 2026-11-24. The 60 rules of the optional features (OPT, TRI, CMA,
MCP, workstream F14) were specified on 2026-11-23, all in batch 3, to be delivered before the
stable version; OPT-01 to OPT-08 (step 1, #363), OPT-10 to OPT-17 (#364, parts 2a to 2c; OPT-13 with the triage reads, #365) and TRI-01 to TRI-14 (#365, parts 3a to 3e, calibration included) were done the same day;
OPT-20 to OPT-28 (step 4, #366), CMA-01 to CMA-12 (step 5, #367), MCP-03 and MCP-04
(#368, part 6a), then MCP-01, MCP-02 and MCP-05 to MCP-09 (#368, part 6b) on 2026-11-24:
all 60 rules are done. The 15 rules of the assessments against imported frameworks (REF,
workstream F12) were specified on 2026-11-24, all in batch 3, as were the 8 of the inventory agent and of
the NIS 2 evidence from discovery (CFG-58 to CFG-64, NIS-25; F13 phase 4). On 2026-12-05, F12 was
abandoned (its 15 rules withdrawn, [ADR-0025](../../decisions/adr-0025-imported-compliance-frameworks.md)
rejected) in favour of the configurable NIS 2 framework, NIS-26 to NIS-28 in batch 3
([ADR-0028](../../decisions/adr-0028-configurable-nis2-framework.md)), done the same day (#507); the agent was confirmed, on the
organisation's network only ([ADR-0026](../../decisions/adr-0026-nomadic-inventory-agent.md)), and its API (CFG-58 to CFG-62) done the
same day (#509); NIS-25, the agent executable (CFG-63) and its distribution (CFG-64) were done on 2026-12-07: all the specified rules are done. The same day, the 16 rules of
the [organisation](../organisation.md) (ORG, identity and time set by the Admin,
[ADR-0029](../../decisions/adr-0029-organisation-identity-and-time.md), proposed) were specified, all in batch 3; ORG-10, ORG-12,
ORG-15, ORG-17 and ORG-18 (the organisation's time on the API side, step 1a-1) were done the same day, then ORG-11, ORG-13,
ORG-14 and ORG-16 (interface side, step 1a-2), and the seven identity rules (ORG-01 to ORG-07, step 1b): all the
specified rules are done. The same evening, the 14 rules of [assisted drafting](../assisted-drafting.md) (RED,
[ADR-0030](../../decisions/adr-0030-assisted-drafting.md), proposed, workstream F17) were specified, all in batch 3; their
code began on 2026-12-08 without waiting for the launch (maintainer's decision of 2026-12-07): RED-10 was done with the API
(step 1), then RED-01, RED-03 to RED-07 and RED-14 with the container (step 2); then RED-02, RED-08, RED-09 and RED-13
with the interface (step 3), and RED-11 with the measurement (step 4); RED-12 remains, the calibration on a model of the information system. On
2026-12-09, the 21 rules of [CMDB mapping and resilience](../mapping-and-resilience.md) (CAR,
[ADR-0031](../../decisions/adr-0031-mapping-and-resilience.md), proposed, workstream F19) were specified, all in batch 3; the same
day, the map kept the three tiers of the proposal, and step 1 (model and API) did CAR-01 to CAR-09, then step 2 (the map with React Flow, the table
view, the "Rebuild" tab) CAR-10, CAR-11 and CAR-15, and step 3 (resilience) CAR-12 to CAR-14
and CAR-16 to CAR-18, then step 4 (the NIS 2 evidence, the indicators, the MCP tool) CAR-19 to CAR-21: all 21 rules
are done. On 2026-12-11, PRJ-35 (the project portfolio, `/projects/portfolio`) was added and done
(#577), counted since 2026-12-14.*
<!-- /site:hors -->

## Interface and navigation

The application's navigation (menus, sub-entries, pages reserved for managers,
record tabs, transition buttons) derives from this reference:
[frontend § Target navigation](../frontend.md#target-navigation), including the NAV rules
([§ Navigation rules](../frontend.md#navigation-rules)). An implemented rule that
adds a page or a tab updates that section in the same PR.

<!-- site:hors -->

## How to implement a rule

1. **Read** the [foundation](../business-rules.md) (§ 3: conventions) then the document of the
   target practice.
2. **Choose** 🔜 rules from the lowest batch, preferably a whole step of the plan
   below.
3. **Implement** each rule with its **tests**: one API test per rule (nominal case and
   refusal), following the scenarios in § 10 of the document; an interface test if the rule
   is visible. The error message of a refusal (400) says why, in English.
4. **Update the documentation in the same PR**: mark 🔜 → ✅, "Batch" column
   emptied, transition table (§ 4) and data (§ 3) aligned with the code;
   [database](../database.md) if the schema changes (EF migration);
   [architecture](../architecture.md) if a route is added.
5. **Cite the identifiers** in the PR title and the commit messages
   ("Implements INC-06 and INC-08").
6. **Never** change a ✅ behaviour without first changing its rule; a
   rule that turns out to be wrong is amended in the PR, with its justification.

## Recommended implementation plan — batch 1

An order designed so that each mechanism is built only once.

### Step 1 — Transition mechanism (foundation)

One transition table per practice in the code (`RecordController` and the Problems
module), explicit 400 refusal, transition forced by an Admin with a reason.
**Done on 2026-10-10**, except the forced transition, postponed to step 2 (it relies on
the audit log to record the reason).

| Rule | Subject |
|---|---|
| [SOC-05](../business-rules.md#5-rules-shared-by-the-practices) | Shared mechanism of constrained transitions |
| [PRB-10](problem-management.md), [INC-09](incident-management.md), [REQ-08](service-request-management.md), [CHG-11](change-enablement.md), [CFG-10](service-configuration-management.md), [SLM-12](service-level-management.md), [KB-18](knowledge-management.md), [CSI-11](continual-improvement.md) | Transition table of each practice (§ 4) |

### Step 2 — Audit log

| Rule | Subject |
|---|---|
| [SOC-20](../business-rules.md#9-traceability-comments-administration) | Log of creations, changes, transitions, deletions and links; "History" tab |

Prerequisite for the reasons (reopening, rejection, abandonment) and for forced transitions.
**Done on 2026-10-10**, with the transition forced by an Admin (SOC-05).

### Step 3 — Validations and mandatory fields

**Done on 2026-10-10.**

| Rule | Subject |
|---|---|
| [SOC-02](../business-rules.md#5-rules-shared-by-the-practices), [PRB-02](problem-management.md) | Closed values in the Problems module ([#28](https://github.com/chrraj7/S-Aloha/issues/28)) |
| [PRB-17](problem-management.md), [PRB-18](problem-management.md) | RACI on update ([#23](https://github.com/chrraj7/S-Aloha/issues/23)), completion date ([#24](https://github.com/chrraj7/S-Aloha/issues/24)) |
| [PRB-11](problem-management.md), [PRB-12](problem-management.md), [PRB-13](problem-management.md), [PRB-14](problem-management.md) | Known error, resolution, closure code, `ResolvedAt` |
| [INC-06](incident-management.md), [INC-08](incident-management.md) | Taking ownership, resolution code |
| [CHG-12](change-enablement.md), [CHG-13](change-enablement.md) | Plans required at assessment, planned end |
| [CFG-11](service-configuration-management.md), [CFG-17](service-configuration-management.md) | Mandatory owner, unique name |
| [SLM-03](service-level-management.md), [SLM-11](service-level-management.md) | Consistent SLA in force, service owner |
| [CSI-14](continual-improvement.md), [CSI-16](continual-improvement.md) | Measurable validation, step 6 before delivery |
| [REQ-06](service-request-management.md), [CHG-17](change-enablement.md), [CSI-13](continual-improvement.md) | Reason required on rejection and abandonment |

### Step 4 — Rights and statuses

**Done on 2026-10-11.**

| Rule | Subject |
|---|---|
| [INC-11](incident-management.md) | Controlled reopening, counter |
| [INC-13](incident-management.md) | Major incident declared by a Manager |
| [REQ-09](service-request-management.md) | Cancelled status, cancellation by the requester |
| [CFG-12](service-configuration-management.md), [CFG-13](service-configuration-management.md), [CFG-14](service-configuration-management.md) | Retiring a CI: Manager, no open record; retired CI cannot be linked |
| [PRB-24](problem-management.md) | Changing an action: R, A or Manager — resolves M7 |

### Step 5 — AD groups

**Done on 2026-10-12.**

| Rule | Subject |
|---|---|
| [SOC-10](../business-rules.md#5-rules-shared-by-the-practices), [PRB-26](problem-management.md) | The user's groups in the token; "My work" and the groups' actions |

### Step 6 — Perimeters

Rights scoped by perimeter (division, site, entity): assignments of users and
AD groups, a perimeter carried by each record, manager decisions limited to the
perimeter, Administration › Perimeters entry. Assumes step 5 (groups in the token).

| Rule | Subject |
|---|---|
| [PER-01 to PER-12](../perimeters.md) | Model, administration, rights and visibility by perimeter, data migration |

Decisions D1 to D4 accepted on 2026-10-10: [ADR-0014](../../decisions/adr-0014-perimeters-rights-scopes.md).
Delivered in several PRs: **model, migration and administration API** (done on 2026-10-12:
PER-01, PER-02, PER-10 to PER-12), **rights and visibility of records** (PER-03 to
PER-07, 2026-10-12), **links, console, reporting and search** (PER-08, PER-09,
2026-10-13) and **administration screen** (2026-10-13). **Step 6 finished on 2026-10-13.**

### After batch 1

Steps 4 to 6 finished (2026-10-11 to 2026-10-13), NIS-18 too (2026-10-13); batch 1 is
finished; [RAG-10](../search.md) (search calibration) was finished on 2026-11-09, floor
0.47. The core of batch 2 followed:
every practice left the MVP stage on 2026-10-16
([action plan](../../action-plan.md#leaving-the-mvp)). **Batch 2 was finished** on 2026-10-21,
[regulatory notifications](regulatory-notifications.md) included; the 🔜 rules
of batch 3 in the table above remain.

### Outside the steps

| Rule | Subject |
|---|---|
| [KB-10](knowledge-management.md) | Markdown rendering of articles ([#25](https://github.com/chrraj7/S-Aloha/issues/25)) |

## Template of a practice document

A new document (new practice) follows this outline, in this order:

```markdown
# <icon> <Practice name>

> ITIL practice *<name>*. Code: `backend/Modules/<Module>`,
> `frontend/src/modules/<module>`. Rule prefix: **XXX**. Foundation and conventions:
> [business rules](../business-rules.md).

## 1. Purpose and scope           ITIL purpose, definition, out of scope
## 2. Roles and rights            ITIL roles ↔ application roles; action × role matrix, with status
## 3. Data                        field | type | mandatory | values / rule | status
## 4. Life cycle                  Mermaid diagram; table From → To | Who | Conditions | Effects | Status
## 5. Business rules              ID | Rule | Status | Batch
## 6. Deadlines, calculations and alerts  ID | Rule | Status | Batch (notifications included)
## 7. Links with other practices
## 8. Console and indicators      console blocks; indicator | calculation | status
## 9. API                         route | policy | role
## 10. Acceptance scenarios       Given / when / then, one per key rule, cites the ID
```

<!-- /site:hors -->
