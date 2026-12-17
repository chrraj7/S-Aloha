# 🔍 Problem management

> ITIL practice *Problem management*. Code: `backend/Modules/ProblemManagement`,
> `frontend/src/modules/problem-management`. Rule prefix: **PRB**. Common core and
> conventions (✅ / 🔜, batches): [business rules](../business-rules.md).

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md)</sub>

## 1. Purpose and scope

*ITIL purpose: reduce the likelihood and impact of incidents by identifying their
actual and potential causes, and by managing workarounds and known errors.*

A **problem** is the cause, unknown at first, of one or more incidents. The practice
covers three ITIL phases: **identification** (reactive, from incidents, or
proactive, from a trend), **control** (analysis, workaround, known error) and
**resolution** (fix, often through a change). Out of scope: restoring the service
(→ [incidents](incident-management.md)), implementing the fix (→
[changes](change-enablement.md)).

## 2. Roles and rights

| ITIL role | Application role | Responsibilities |
|---|---|---|
| Problem manager | Manager | Qualifies, drives the statuses, validates the root cause, closes |
| Analyst / contributor | User | Declares, analyses (RCA), carries out the RACI actions |
| Administrator | Admin | Manager rights, deletion of the problem |

| Action | User | Manager | Admin | Status |
|---|---|---|---|---|
| Declare a problem | ✔ | ✔ | ✔ | ✅ |
| Create / change an RCA analysis | ✔ | ✔ | ✔ | ✅ |
| Create / update the status of a corrective action | ✔ | ✔ | ✔ | ✅ |
| Declare an action **Done** | The action's A | ✔ | ✔ | ✅ PRB-25 |
| Request approval of an In progress action | The action's R | ✔ | ✔ | ✅ PRB-25 |
| Create a change from an action | The action's R or A | ✔ | ✔ | ✅ PRB-27 |
| Create a change from the problem (linked, in its perimeter) | ✔ | ✔ | ✔ | ✅ CHG-23 |
| Change an action (title, due date, RACI) | The action's R or A | ✔ | ✔ | ✅ PRB-24 |
| Qualify: status, impact, urgency, category, root cause, workaround | ✘ | ✔ | ✔ | ✅ |
| Delete an analysis or an action | ✘ | ✔ | ✔ | ✅ |
| Delete a problem | ✘ | ✘ | ✔ | ✅ |

## 3. Data

### Problem (`Problems`)

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `Reference` | text 20 | auto | `PRB-YYYY-NNNN` (SOC-01) | ✅ |
| `Title` | text 200 | ✔ | | ✅ |
| `Description` | text | | | ✅ |
| `Status` | text 30 | auto | New, Under analysis, Known error, Resolved, Closed | ✅ |
| `Impact` / `Urgency` | text 10 | ✔ | Low, Medium, High | ✅ (controlled values ✅) |
| `Priority` | text 10 | calculated | P1–P4 ([matrix](../business-rules.md#6-priority)) | ✅ |
| `Category` | text 100 | | Active category of the practice, taken from the reference data ([SOC-27](../business-rules.md), [ADM-50 to ADM-52](../administration.md)); free entry while the practice has no active category | ✅ |
| `ServiceId`, `AffectedService` | link, text 150 | | Catalogue service and its copied name ([SLM-10](service-level-management.md)); an earlier label unknown to the catalogue stays displayed | ✅ |
| `KnownErrorWorkaround` | text | | Workaround | ✅ |
| `RootCause` | text | | **Validated** root cause | ✅ |
| `CreatedBy`, `CreatedByDisplayName` | text | auto | AD declarer | ✅ |
| `CreatedAt`, `UpdatedAt`, `ClosedAt` | UTC date | auto | `ClosedAt`: SOC-08 | ✅ |
| `Source` | text 10 | ✔ | Reactive (default), Proactive; problems older than the rule: Proactive | ✅ PRB-20 |
| `OwnerType/Id/DisplayName` | AD | | Problem manager (the common core's owner); by default the manager who qualifies | ✅ PRB-21 |
| `ClosureCode` | text 30 | on closure | Fixed, Known error accepted, Duplicate, Not pursued | ✅ |
| `ReopenReason` | text | on reopening | Reason for the current reopening; cleared at the next resolution or closure (the history keeps it) | ✅ PRB-10 |
| `ResolvedAt` | UTC date | auto | Set on entering Resolved (SOC-08) | ✅ |

### RCA analysis (`Analyses`)

`Method` (FIVE_WHYS, ISHIKAWA, FTA), `DataJson` (format per method:
[database](../database.md)), `Conclusion`, `CreatedBy`, dates. ✅

### Corrective action (`Actions`) and RACI (`RaciAssignments`)

Action: `Title`, `Description`, `Status` (To do, In progress, Done, Cancelled), `DueDate`
(date), `CompletedAt`. RACI: `Role` (R, A, C, I), `AssigneeType` (User, Group),
`AssigneeId`, `AssigneeDisplayName`. ✅

Action, continued: `ApprovalRequestedAt`, `ApprovalRequestedBy` (approval requested from the A,
cleared on any status change, PRB-25); `ChangeId`, `ChangeReference` (change
that implements the fix, PRB-27). ✅

## 4. Life cycle

```mermaid
stateDiagram-v2
    direction LR
    [*] --> New : declaration
    New --> UnderAnalysis : 1st analysis (auto) or Manager
    New --> Closed : duplicate / not pursued
    UnderAnalysis --> KnownError : workaround documented
    UnderAnalysis --> Resolved : root cause + fix
    KnownError --> Resolved : actions done
    KnownError --> Closed : known error accepted
    Resolved --> Closed : checked, no recurrence
    Resolved --> UnderAnalysis : ineffective fix
    Closed --> UnderAnalysis : reopening
    UnderAnalysis : Under analysis
    KnownError : Known error
```

**Transitions (✅ PRB-10)**: only the transitions below are allowed (SOC-05).

| From → To | Who | Conditions (400 otherwise) | Effects | Status |
|---|---|---|---|---|
| — → New | Everyone | Title, impact, urgency | Reference, calculated priority | ✅ |
| New → Under analysis | Auto on the 1st analysis, or Manager | | | ✅ |
| New → Closed | Manager | `ClosureCode` = Duplicate or Not pursued; a duplicate is linked to the problem kept | `ClosedAt` | ✅ |
| Under analysis → Known error | Manager | Workaround filled in | Knowledge article suggested (PRB-30) | ✅ |
| Under analysis → Resolved | Manager | Root cause filled in; no open action | `ResolvedAt` | ✅ |
| Known error → Resolved | Manager | Root cause filled in; no open action (all Done or Cancelled), at least one Done | `ResolvedAt` | ✅ |
| Known error → Closed | Manager | `ClosureCode` = Known error accepted (no fix, risk accepted) | `ClosedAt` | ✅ |
| Resolved → Closed | Manager | `ClosureCode` = Fixed | `ClosedAt` | ✅ |
| Resolved → Under analysis | Manager | Reason (`ReopenReason`) | `ResolvedAt` cleared | ✅ |
| Closed → Under analysis | Manager | Reason (`ReopenReason`) | `ClosedAt` and `ClosureCode` cleared | ✅ |

## 5. Business rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| PRB-01 | A problem is created with status **New** and a reference `PRB-YYYY-NNNN` (SOC-01) | ✅ | |
| PRB-02 | Impact, urgency, status, analysis method, action status and RACI role are **closed values** (SOC-02) | ✅ | 1 |
| PRB-03 | The **priority** is calculated by the impact × urgency matrix, never entered | ✅ | |
| PRB-04 | Creating a **first analysis** moves a New problem to **Under analysis** | ✅ | |
| PRB-05 | Several analyses, with different methods, can coexist on a problem. Methods: **5 Whys**, **Ishikawa (6M)**, **fault tree analysis (FTA)** with AND/OR gates | ✅ | |
| PRB-06 | An analysis's "identified root cause" feeds its **conclusion**; the problem's **validated** root cause is entered by a Manager | ✅ | |
| PRB-07 | A Manager can **validate the conclusion** of an analysis as the problem's root cause in one click (copied into `RootCause`; the chosen analysis is marked, only one at a time; not on a resolved or closed problem) | ✅ | 2 |
| PRB-08 | Moving to **Closed** timestamps `ClosedAt`; leaving Closed clears it (SOC-08); only a problem currently closed counts in the MTTR | ✅ | |
| PRB-09 | Search (title, reference) is case-insensitive | ✅ | |
| PRB-10 | **Constrained transitions** per the table in § 4 (SOC-05); a reopening requires a reason — resolves R4 | ✅ | 1 |
| PRB-11 | **Known error** requires a workaround filled in (until then: a non-blocking good practice) | ✅ | 1 |
| PRB-12 | **Resolved** requires a validated root cause and no open corrective action | ✅ | 1 |
| PRB-13 | **Closed** requires a closure code: *Fixed* (from Resolved), *Known error accepted* (from Known error), *Duplicate* or *Not pursued* (from New) | ✅ | 1 |
| PRB-14 | `ResolvedAt` set on entering Resolved, cleared on leaving it for Under analysis | ✅ | 1 |
| PRB-15 | Each action carries a title, description, due date (date) and status (To do, In progress, Done, Cancelled) | ✅ | |
| PRB-16 | **RACI** on creation: at least **one R** and exactly **one A**; C and I optional; each role is a user or an AD group (directory search) | ✅ | |
| PRB-17 | The RACI rules also apply **when changing** an action | ✅ | 1 |
| PRB-18 | `CompletedAt` set **only** on moving to Done, cleared if the action leaves it; renaming a done action does not change it | ✅ | 1 |
| PRB-19 | An action is **overdue** if its due date has passed and its status is neither Done nor Cancelled; the due date is a date: overdue from the **next day**, never on the day itself | ✅ | |
| PRB-20 | **Source** of the problem: *Reactive* (from incidents) or *Proactive* (trend, risk analysis); a reactive problem must be linked to at least one incident before leaving New (except to Closed); a first analysis moves it to Under analysis only on that condition | ✅ | 2 |
| PRB-21 | **Problem manager** (AD owner, user or group): by default the Manager who qualifies; in "My work" of that manager (or of the group's members) | ✅ | |
| PRB-22 | A **major incident** resolved without a linked problem raises a "problem to open" alert (Decisions; see INC-15, which now prevents it at resolution) | ✅; review of the major incident prepared on request in the problem's description: ✅ [RED-01](../assisted-drafting.md) (F17, optional feature) | 2 |
| PRB-23 | **Recurrence**: a Resolved or Closed problem that receives a new linked incident is flagged to the managers ("recurrence after fix") | ✅ ("Recurrence after fix" alert to the perimeter's managers, improvement suggested, CSI-20) | |
| PRB-24 | **Changing an action** (title, description, due date, RACI): its R, its A (in person or through an AD group, PRB-26) or a Manager — resolves M7 | ✅ | 1 |
| PRB-25 | An action moves to **Done** only if its A approves it (or a Manager): an R moves it to *In progress*, then requests approval | ✅ (403 otherwise; the request notifies the A) | |
| PRB-26 | Actions assigned to an **AD group** appear for each member of the group (SOC-10) — resolves M3; a member of the group appointed R or A has its rights (PRB-24) | ✅ | |
| PRB-27 | From an action, **create a linked change** (fix to implement): title and description carried over | ✅ (the change is attached to the action and linked to the problem) | |

## 6. Deadlines, calculations and alerts

| ID | Rule | Status | Batch |
|---|---|---|---|
| PRB-30 | On moving to **Known error**, the interface offers to create a knowledge article of type *Known error* (symptoms, workaround) linked to the problem; if it exists, the record points to it | ✅ | |
| PRB-31 | Notifications (SOC-21): action assigned → R and A; overdue action → R, A, manager; problem qualified or closed → declarer | ✅ | |
| PRB-32 | A problem **with no activity for 30 days** (no analysis, action or change) comes up as a reminder to the managers | ✅ (problem neither Resolved nor Closed; activity: change to the problem, analysis, action created or done, comment, audit log line; managers' console, Follow-ups; notification to the managers once per period of inactivity) | 3 |

## 7. Links with other practices

| Link | Direction | Rule | Status |
|---|---|---|---|
| Incident → Problem | One or more incidents caused by the problem | Opened from the incident (INC-14); PRB-20 | ✅ |
| Problem → Article | Known error published as an article | PRB-30, KB-12 | ✅ |
| Problem → Change | Fix implemented | PRB-27, CHG-23 | ✅ (manual link, or created from the problem or an action) |
| Problem → CI | CI at fault | Manual link | ✅ |
| Problem → similar cases | Nearby articles, problems and incidents, in the Information tab | [RAG-06](../search.md) | ✅ |
| Problem → Improvement | Trend, systemic cause | Manual link | ✅ |

## 8. Console and indicators

Console: problems to qualify, known errors without action, analyses without a root cause,
my declared problems, my actions (overdue, in progress), overdue actions across all
teams, problems with no activity for 30 days (Follow-ups, PRB-32)
([common core § 2](../business-rules.md#2-consoles-per-role)). ✅

| Indicator | Calculation | Status |
|---|---|---|
| Problem MTTR | Average in days (`ClosedAt − CreatedAt`), closed problems | ✅ |
| Open problems, known errors | Counts by status, priority, category | ✅ |
| Overdue actions | PRB-19, with their Rs | ✅ |
| Share of problems with a root cause | Resolved or Closed problems with `RootCause` / total Resolved or Closed | ✅ PRB-33 ([REP-26](../reporting.md#5-problems)) |
| Incidents per problem | Number of linked incidents, average and top 5 | ✅ PRB-34 (REP-21, REP-26) |
| Recurrences | Problems that received an incident after Resolved (PRB-23) | ✅ PRB-35 (REP-26) |

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET/POST /api/problems`, `GET /api/problems/{id}` | User | List (filters `status`, `q`, `owner=me`, `perimeter`; `page` and `size` with the total in `X-Total-Count`), detail, declaration — common core (`RecordController`); a list row carries `actionsCount` and `overdueActionsCount` (actions neither done nor cancelled, due before today) |
| `PUT /api/problems/{id}` | Manager of the perimeter | Qualification, status, problem manager; `?force=true&reason=` (Admin, SOC-05) |
| `DELETE /api/problems/{id}` | Admin | Deletion (links included) |
| `GET/POST/PUT /api/problems/{id}/analyses[/{id}]`, `DELETE`: Manager | User | RCA analyses |
| `POST /api/problems/{id}/analyses/{analysisId}/validate` | Manager | Conclusion of the chosen analysis kept as the root cause (PRB-07) |
| `GET /api/actions`, `POST /api/problems/{id}/actions`, `PUT /api/actions/{id}`, `DELETE`: Manager | User | Actions and RACI; Done: A or Manager (PRB-25) |
| `POST /api/actions/{id}/request-approval` | The action's R or Manager | Approval request to the A (PRB-25) |
| `PUT /api/actions/{id}/change` (`{ reference }`) | The action's R or A, or Manager | Attaches the change carrying the fix, linked to the problem (PRB-27) |

## 10. Acceptance scenarios

- **PRB-04** — *Given* a New problem, *when* a User creates a 5 Whys analysis, *then* the problem moves to Under analysis.
- **PRB-10** — *Given* a Closed problem, *when* a Manager moves it to New, *then* 400 "Transition from “Closed” to “New” not allowed."
- **PRB-10** — *Given* a Resolved problem, *when* a Manager moves it back to Under analysis without a reason, *then* 400 "Give a reason for reopening the problem."; with a reason, it is reopened.
- **PRB-25** — *Given* an In progress action, *when* its R moves it to Done, *then* 403; they request approval, the A is notified and moves it to Done.
- **PRB-27** — *Given* an open action, *when* its R clicks "Create a change", *then* a change carrying over the title and description is created, attached to the action and linked to the problem.
- **PRB-12** — *Given* an Under analysis problem with a To do action, *when* a Manager moves it to Resolved, *then* 400 citing the open action.
- **PRB-13** — *Given* a New problem, *when* a Manager closes it with the code *Duplicate*, *then* it is Closed, `ClosedAt` set; without a code, 400.
- **PRB-17** — *Given* an action with one R and one A, *when* it is changed with two As, *then* 400 and the creation message.
- **PRB-18** — *Given* an action Done yesterday, *when* it is renamed, *then* `CompletedAt` stays at yesterday.
- **PRB-19** — *Given* an action due today, *then* it is not overdue; tomorrow, it is.
