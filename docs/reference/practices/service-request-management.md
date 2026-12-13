# 🧾 Service request management

> ITIL practice *Service request management*. Code:
> `backend/Modules/ServiceRequestManagement`, `frontend/src/modules/service-request-management`.
> Rule prefix: **REQ**. Common core and conventions (✅ / 🔜, batches):
> [business rules](../business-rules.md).

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md)</sub>

## 1. Purpose and scope

*ITIL purpose: support the agreed quality of a service by handling all
pre-defined, user-initiated service requests in an effective and
user-friendly manner.*

A **service request** is a **planned** solicitation: access, hardware, software,
information. It follows a **template** known in advance (request catalogue), with or without
approval. Out of scope: a malfunction (→ [incident](incident-management.md)),
a non-standard modification of the IT estate (→ [change](change-enablement.md)).

## 2. Roles and rights

| ITIL role | Application role | Responsibilities |
|---|---|---|
| Requester | Everyone (creator) | Submits, follows, cancels, confirms fulfilment |
| Beneficiary | AD user | Receives the requested service (may differ from the requester) |
| Approver | Manager | Approves or rejects |
| Fulfilment agent | User (owner) | Fulfils the request and its tasks |
| Catalogue manager | Manager | Maintains the request templates |

| Action | User | Manager | Admin | Status |
|---|---|---|---|---|
| Submit, change, take ownership of an approved request | ✔ | ✔ | ✔ | ✅ |
| Declare an In progress request fulfilled | Owner | ✔ | ✔ | ✅ REQ-25 |
| Change the owner of an In progress request | Owner | ✔ | ✔ | ✅ REQ-25 |
| Approve / reject | ✘ | ✔ | ✔ | ✅ |
| Cancel one's own request before handling | Requester | ✔ | ✔ | ✅ REQ-09 |
| Maintain the request catalogue | ✘ | ✔ | ✔ | ✅ REQ-20, PER-13 |
| Change the due date of a request from a template with a target time | ✘ | ✔ | ✔ | ✅ REQ-22 |
| Change the beneficiary | Requester | ✔ | ✔ | ✅ REQ-07 |
| Change the requested item, the service or the beneficiary of a Fulfilled or Closed request | ✘ | ✘ | ✘ | ✅ REQ-04 |
| Delete | ✘ | ✘ | ✔ | ✅ |

## 3. Data

Common fields (reference `REQ-YYYY-NNNN`, title, description, status, AD owner,
creator = requester, dates): [common core](../business-rules.md#5-rules-shared-by-the-practices).

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `RequestedItem` | text 200 | ✔ | Requested item; taken from the template if empty | ✅ |
| `ServiceId`, `AffectedService` | link, text 150 | | Catalogue service concerned and its copied name ([SLM-10](service-level-management.md)) | ✅ |
| `RequestedFor`, `RequestedForDisplayName` | AD | | Beneficiary; by default the requester (REQ-07) | ✅ |
| `SatisfactionScore`, `SatisfactionComment`, `SatisfactionAt` | integer 1 to 5, text, date | optional | Satisfaction survey of the requester or the beneficiary, once the request is closed (REQ-32) | ✅ |
| `AutoClosed` | boolean | auto | Closed automatically 5 working days after fulfilment (REQ-11) | ✅ |
| `ContestReason` | text | on contesting | Reason for contesting a fulfilled request, cleared at the next fulfilment (REQ-10) | ✅ |
| `CancelReason` | text | on requalification | Reason for the cancellation, with the reference of the change or incident created (REQ-12) | ✅ |
| `DueDate` | date | | Due date: calculated from the template on approval (REQ-22); wished, without a template with a target time | ✅ |
| `ApprovedBy`, `ApprovedAt` | text, date | auto | Approval (SOC-08) | ✅ |
| `FulfilledAt`, `ClosedAt` | UTC date | auto | Fulfilment, closure | ✅ |
| `CatalogItemId` | link | | Template from the request catalogue, chosen at creation; without a template, a free request (requested item mandatory) | ✅ REQ-20 |
| `RejectionReason` | text | on rejection | Reason given to the requester | ✅ |
| `CancelledAt` | UTC date | auto | Cancellation | ✅ REQ-09 |

**Request template** (`RequestCatalogItems`, ✅ REQ-20): name (requested item), description,
catalogue service, approval required (yes/no), target time (service hours), fulfilment
group (AD), active/inactive; predefined tasks (title, optional owner, order) ✅ REQ-24. A template is deactivated rather
than deleted (deletion refused while a request comes from it).

**Fulfilment task** (`RequestTasks`, ✅ REQ-24): title, AD owner (failing that, the request's
owner), status (To do, In progress, Done, Cancelled), order, from the template or added.
The template's tasks are copied once, on approval (or at the creation of a
pre-approved request); more can be added to an approved or in-progress request; they no longer change
once the request is fulfilled. An added task can be deleted (manager); a template
task is cancelled.

## 4. Life cycle

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Submitted
    [*] --> Approved : template without approval
    Submitted --> Approved : Manager
    Submitted --> Rejected : Manager + reason
    Submitted --> Cancelled : requester
    Approved --> InProgress : taking ownership
    Approved --> Cancelled : requester
    Approved --> Submitted : item, service or beneficiary changed
    InProgress --> Submitted : item, service or beneficiary changed
    InProgress --> Fulfilled : tasks done
    Fulfilled --> InProgress : non-conforming
    Fulfilled --> Closed : confirmation or 5 working days
    InProgress : In progress
```

**Transitions (✅ REQ-08)**: statuses Submitted, Approved, Rejected, Cancelled, In progress,
Fulfilled, Closed; approval reserved for managers; handling only after
approval; only the transitions below are allowed (SOC-05).

| From → To | Who | Conditions (400 otherwise) | Effects | Status |
|---|---|---|---|---|
| — → Submitted | Everyone | Title, requested item | Reference | ✅ |
| — → Approved | Auto | Template without approval | `ApprovedBy` = "Pre-approved template" | ✅ REQ-21 |
| Submitted → Approved | Manager | | `ApprovedAt`, `ApprovedBy` | ✅ |
| Approved, In progress → Submitted | Auto | Requested item, service or beneficiary changed (by any role) | Approval cleared; approvers notified | ✅ REQ-04 |
| Submitted → Rejected | Manager | Rejection reason | | ✅ (reason) |
| Submitted, Approved → Cancelled | Requester, Manager | Not yet In progress | `CancelledAt` | ✅ REQ-09 |
| Approved → In progress | Everyone | Owner filled in | | ✅ REQ-03 (approval required), REQ-13 (owner) |
| In progress → Fulfilled | Owner, Manager | All tasks Done or Cancelled | `FulfilledAt` | ✅ REQ-25 (owner before the change, or member of the owning group; otherwise 400) |
| Fulfilled → In progress | Requester, beneficiary, Manager | Reason (`ContestReason`); within 5 working days | `FulfilledAt` cleared; owner notified | ✅ REQ-10 |
| Fulfilled → Closed | Requester, Manager, or auto after 5 working days | | `ClosedAt`; `AutoClosed` if automatic, requester notified | ✅ REQ-11 |
| Rejected, Cancelled, Closed → … | — | Final statuses | | ✅ REQ-08 |

## 5. Business rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| REQ-01 | Request created with status **Submitted**, reference `REQ-YYYY-NNNN`; the requested item is mandatory | ✅ | |
| REQ-02 | **Approved** and **Rejected**: manager only; approval timestamps `ApprovedAt` / `ApprovedBy` | ✅ | |
| REQ-03 | **In progress**, **Fulfilled** and **Closed** require an approved request: a **rejected request is finished** | ✅ | |
| REQ-04 | Going back to Submitted or moving to Rejected **clears the approval**; changing the requested item, the service or the beneficiary of an Approved or In progress request **sends it back to Submitted** (to be approved again); on a Fulfilled or Closed request, they can no longer be changed (400) | ✅ (decision of 2026-11-09; the title and description stay free; a request from a template without approval also goes back through a manager) | |
| REQ-05 | `FulfilledAt` set on Fulfilled, `ClosedAt` on Closed, cleared on leaving (SOC-08) | ✅ | |
| REQ-06 | A **rejection** requires a reason, given to the requester | ✅ | 1 |
| REQ-07 | The **beneficiary** defaults to the requester; a request on behalf of someone else keeps both; only the requester and a manager change the beneficiary (400 otherwise: they receive the rights of REQ-10 and REQ-32) | ✅ | 2 |
| REQ-08 | **Constrained transitions** per § 4 (SOC-05); Rejected, Cancelled and Closed are final | ✅ | 1 |
| REQ-09 | **Cancelled** status: the requester (or a Manager) cancels a Submitted or Approved request, as long as it is not In progress | ✅ | 1 |
| REQ-10 | **Contesting**: within 5 working days, the requester or the beneficiary sends a Fulfilled request back to In progress, with a reason | ✅ | 2 |
| REQ-11 | **Closure** on the requester's confirmation, or automatic 5 working days after Fulfilled | ✅ | 3 |
| REQ-12 | A request that reveals a **non-standard need** is requalified: create a linked change (or incident), then cancel the request with that reason (`CancelReason`, which cites the reference created); requester or manager, Submitted or Approved request (same rights as REQ-09) | ✅ (the incident created takes the request's service and receives its resolution and response deadlines as soon as it is created, INC-21, SLM-13) | 2 |
| REQ-13 | **In progress** requires an **owner**: an approved request without an owner does not move to In progress (400 "Appoint the request owner…"); a catalogue request receives its template's fulfilment group on approval (REQ-23), so the step only applies to a free request or a template without a group. The rule holds on the target status: a contest (REQ-10) sent without an owner is refused likewise, and the owner of an In progress request can be replaced but not removed (400 "A request In progress keeps an owner…"); an In progress request left without an owner before the rule can still be changed | ✅ | 1 |

### Request catalogue

| ID | Rule | Status | Batch |
|---|---|---|---|
| REQ-20 | **Request catalogue** maintained by the managers: each request is created from an **active template**; the requested item and the service are taken from it | ✅ ("Request catalogue" page; template chosen at creation, item and service taken from it; without a template, a free request) | |
| REQ-21 | A template **without approval** creates the request directly **Approved** ("Pre-approved template"), like a standard change | ✅ | |
| REQ-22 | **Due date** = submission (or approval if required) + the template's target time, in service hours (SLM-14); that of a request from a template with a target time can be changed only by a Manager; without a target time, the wished due date stays free (§ 3) | ✅ (calculated on approval, or at the pre-approved creation, in the calendar of the template's service; the record sends back only the day: the same day keeps the calculated time and is not a change) | |
| REQ-23 | The template's **fulfilment group** becomes the owner of the approved request | ✅ (if the request does not yet have an owner) | |
| REQ-24 | **Fulfilment tasks**: the template's predefined tasks are created on approval, each with its owner; more can be added | ✅ | 3 |
| REQ-25 | **Fulfilled** requires all tasks to be Done or Cancelled; it is declared by the owner (or a member of the owning group) or by a manager (§ 4). The **owner** of an In progress request is changed only by the current owner (or a member of the owning group) or by a manager of the perimeter (400 otherwise): a third party cannot appoint themselves to fulfil on the next submission | ✅ | 3 |

## 6. Deadlines, calculations and alerts

| ID | Rule | Status | Batch |
|---|---|---|---|
| REQ-30 | A request is **overdue** if its due date has passed and it is neither Fulfilled, Closed, Rejected nor Cancelled; same date rule as PRB-19 (overdue the next day) | ✅ (`overdue` on the record and the register; console, managers' Follow-ups; notification to the owner and the managers, once; a due date entered as a day runs until midnight, organisation time, a due date calculated by the template's time is compared with midnight of the day, [ORG-11, ORG-12](../organisation.md)) | |
| REQ-31 | Notifications (SOC-21): submission → approvers; approval or rejection → requester; assignment → owner; fulfilment → requester and beneficiary | ✅ | |
| REQ-32 | **Satisfaction survey** at closure (score 1 to 5, comment), optional | ✅ | 3 |

## 7. Links with other practices

| Link | Direction | Rule | Status |
|---|---|---|---|
| Request → Service | Catalogue service concerned | REQ-20, SLM-10 | ✅ |
| Request → Change | Non-standard need | REQ-12 | ✅ (requalification or manual link) |
| Request → CI | Hardware or software supplied | Manual link | ✅ |
| Request → Article | Fulfilment procedure | Manual link | ✅ |

## 8. Console and indicators

Console ✅: Submitted requests in "Decisions" (managers); overdue requests
(Follow-ups, managers, REQ-30); my open requests (My work). To come: approved requests not
taken over for more than one working day (Follow-ups, batch 2).

| Indicator | Calculation | Status |
|---|---|---|
| Volume by status | | ✅ |
| Average fulfilment time | `FulfilledAt − CreatedAt`, per template | ✅ REQ-40 ([REP-60](../reporting.md#9-requests)) |
| Time compliance | Share of requests fulfilled no later than the due date; an entered due date is a day, held until its end for the organisation (ORG-11), a calculated due date an instant | ✅ REQ-41 |
| Approval rate | Approved / (approved + rejected), per template | ✅ REQ-42 |
| Average satisfaction | REQ-32, with the distribution of scores | ✅ REQ-43 |

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/requests` (filters `status`, `q`, `owner`), `GET /api/requests/{id}` | User | Register, record |
| `POST /api/requests`, `PUT /api/requests/{id}` | User (Approved/Rejected: Manager) | Creation, change, transitions |
| `DELETE /api/requests/{id}` | Admin | Deletion |
| `GET/POST /api/requests/{id}/tasks`, `PUT …/tasks/{taskId}`, `DELETE …/tasks/{taskId}` (Manager) | User | Fulfilment tasks (REQ-24, REQ-25) |
| `POST /api/requests/{id}/satisfaction` (`score`, `comment`) | Requester, beneficiary | Satisfaction survey of a closed request (REQ-32) |
| `POST /api/requests/{id}/requalify` (`target`: `change` or `incident`, `reason`) | Requester, Manager | Requalification of a non-standard need: change or incident created and linked, request cancelled (REQ-12) |
| `GET /api/request-catalog` (`?all=true`: deactivated included), `GET /api/request-catalog/{id}` | User | Request catalogue (REQ-20) |
| `POST/PUT /api/request-catalog[/{id}]` | manager of a perimeter ([PER-13](../perimeters.md)) | Maintaining the catalogue |
| `DELETE /api/request-catalog/{id}` | Admin | Deletion of a template from which no request comes |

## 10. Acceptance scenarios

- **REQ-02** — *Given* a Submitted request, *when* a User moves it to Approved, *then* 403.
- **REQ-03** — *Given* a Rejected request, *when* it is moved to In progress, *then* 400 "must first be approved".
- **REQ-06** — *Given* a Submitted request, *when* a Manager rejects it without a reason, *then* 400.
- **REQ-09** — *Given* an Approved request created by Ursula, *when* Ursula cancels it, *then* it is Cancelled; In progress, the cancellation is refused (400).
- **REQ-21** — *Given* a "VPN account" template without approval, *when* a request is created from this template, *then* it is Approved, `ApprovedBy` = "Pre-approved template".
- **REQ-30** — *Given* an In progress request due yesterday, *then* it appears among the overdue requests; due today, it does not.
