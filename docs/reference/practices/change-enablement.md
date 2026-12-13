# 🔁 Change enablement

> ITIL practice *Change enablement*. Code: `backend/Modules/ChangeEnablement`,
> `frontend/src/modules/change-enablement`. Rule prefix: **CHG**. Common core and
> conventions (✅ / 🔜, batches): [business rules](../business-rules.md).

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md)</sub>

## 1. Purpose and scope

*ITIL purpose: maximise the number of successful service and product changes by
ensuring that risks have been properly assessed, authorising changes to proceed,
and managing the change schedule.*

A **change** is the addition, modification or removal of anything that could
have an effect on services. ITIL distinguishes three types: **standard** (low
risk, pre-authorised, follows a model), **normal** (assessed and authorised case by case),
**emergency** (to be implemented as soon as possible, expedited authorisation). Out of scope:
carrying out the change technically (deployment tools).

## 2. Roles and rights

| ITIL role | Application role | Responsibilities |
|---|---|---|
| Change requester | Everyone | Describes, assesses, schedules |
| Change owner | User (owner) | Prepares the plans, implements, records the outcome |
| Change authority | Manager | Authorises or rejects; depending on the risk, alone or in a board (CHG-20) |
| Change advisory board (CAB) | 2 distinct Managers | Authorises normal changes with High risk (CHG-20) |
| Administrator | Admin | Manager rights, deletion |

| Action | User | Manager | Admin | Status |
|---|---|---|---|---|
| Create, assess, schedule | ✔ | ✔ | ✔ | ✅ |
| Implement, close | Owner | ✔ | ✔ | ✅ CHG-14 (§ 4) |
| Change the owner of an Authorised, Scheduled or Implemented change | Owner | ✔ | ✔ | ✅ CHG-07 |
| Authorise / reject | ✘ | ✔ | ✔ | ✅ |
| Define freeze periods | ✘ | ✔ | ✔ | ✅ CHG-25, PER-13 |
| Maintain the standard change models | ✘ | ✔ | ✔ | ✅ CHG-26, PER-13 |
| Delete | ✘ | ✘ | ✔ | ✅ |

## 3. Data

Common fields (reference `CHG-YYYY-NNNN`, title, description, status, AD owner,
creator, dates): [common core](../business-rules.md#5-rules-shared-by-the-practices).

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `ChangeType` | text 10 | ✔ | Standard, Normal, Emergency | ✅ |
| `Risk` | text 10 | ✔ | Low, Medium, High | ✅ |
| `PlannedStart`, `PlannedEnd` | UTC date | on scheduling | End ≥ start | ✅ |
| `ImplementationPlan` | text | | Implementation plan | ✅ (required ✅) |
| `BackoutPlan` | text | | Backout plan | ✅ (required ✅) |
| `Outcome` | text 10 | on closure | Successful, Failed | ✅ |
| `AuthorizedBy`, `AuthorizedAt` | text, date | auto | Authorisation (SOC-08) | ✅ |
| `ClosedAt` | UTC date | auto | | ✅ |
| `ActualStart`, `ActualEnd` | UTC date | on implementation | Actual dates; `overrun` (calculated) flags an overrun of the planned end | ✅ CHG-14 |
| `PirNotes` | text | per CHG-15 | Post-implementation review (its date is the history's) | ✅ CHG-15 |
| `ConflictComment` | text | per CHG-22 | Comment of the authority that authorises a change in a schedule conflict | ✅ CHG-22 |
| `ImplementedAt` | UTC date | auto | Entry into Implemented (follow-up CHG-31; failing that, the actual start) | ✅ CHG-31 |
| `StandardModelId` | link | if Standard | Standard change model, chosen at creation; plans and risk are taken from it | ✅ CHG-26 |
| Model: `SuspendedAt`, `SuspendedByChange`, `ReviewedAt`, `ReviewedBy`, `ReviewNote` | date, reference, text | auto | Suspension after a failure and its review | ✅ CHG-27 |
| CAB decisions (`ChangeApprovals`) | list | if CAB | Approver, decision, date, comment; one per manager; cleared on a new assessment, and when the type, risk, plans or slot of an Assessed change change | ✅ CHG-20 |

## 4. Life cycle

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Requested : Normal, Emergency
    [*] --> Authorised : Standard (pre-authorised)
    Requested --> Assessed
    Assessed --> Authorised : change authority
    Assessed --> Rejected
    Authorised --> Scheduled : slot
    Authorised --> Assessed : change
    Scheduled --> Assessed : change
    Scheduled --> Implemented
    Implemented --> Closed : outcome (+ review if required)
```

**Transitions (✅ CHG-11)**: only the transitions below are allowed (SOC-05), with
the status conditions.

| From → To | Who | Conditions (400 otherwise) | Effects | Status |
|---|---|---|---|---|
| — → Requested | Everyone | Type Normal or Emergency | | ✅ |
| — → Authorised | Auto | Type Standard | `AuthorizedBy` = "Standard model (pre-authorised)" | ✅ |
| Requested → Assessed | Everyone | Risk, implementation plan, backout plan; at least one linked CI (Normal, Emergency) | | ✅ (CI: CHG-16) |
| Assessed → Authorised | Manager (CAB if Normal with High risk); not the requester (CHG-21) | | `AuthorizedAt`, `AuthorizedBy` ("CAB: …") | ✅ |
| Assessed → Rejected | Manager | Reason | | ✅ |
| Authorised → Scheduled | Everyone | Planned start and end; outside a freeze period (except Emergency) | Entered in the schedule | ✅ |
| Authorised, Scheduled → Assessed | Auto | Change to an assessment field by a User, or by a manager in the cases of CHG-07 (requester, CAB, conflict) | Authorisation cleared | ✅ |
| Scheduled → Implemented | Owner, Manager | Actual start | `ActualStart` | ✅ CHG-14 (who: owner before the change, member of the owning group or manager, #259) |
| Implemented → Closed | Owner, Manager | Outcome; actual end; review if required (CHG-15) | `ClosedAt` | ✅ (who: as for implementation, #259) |
| Rejected, Closed → … | — | Final statuses | | ✅ CHG-11 |

## 5. Business rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| CHG-01 | Types **Standard**, **Normal**, **Emergency**; risk **Low**, **Medium**, **High** | ✅ | |
| CHG-02 | A **standard** change (model already assessed) is created directly **Authorised**, authorisation "Standard model (pre-authorised)" | ✅ | |
| CHG-03 | **Authorised** and **Rejected**: manager only; authorisation timestamps `AuthorizedAt` / `AuthorizedBy` | ✅ | |
| CHG-04 | **Scheduled**, **Implemented** and **Closed** require an authorised change; **Scheduled** requires a planned start; **Closed** requires the outcome (*Successful* or *Failed*) | ✅ | |
| CHG-05 | A **rejected change is finished**: neither scheduled, implemented nor closed | ✅ | |
| CHG-06 | Going back to Requested or Assessed **clears the authorisation**; the planned end cannot precede the start | ✅ | |
| CHG-07 | **Changing an authorised change** (Authorised or Scheduled) — type, risk, plans or slot — **sends it back to Assessed** and clears the authorisation. Exceptions: a change by a manager counts as an authorisation, in their name (`AuthorizedBy`, `AuthorizedAt`), **unless** they are the requester (CHG-21, except Admin), the change falls to the CAB after the change (Normal with High risk, CHG-20) or the new slot creates a conflict without a new comment from the authority (CHG-22): back to Assessed; rescheduling a **standard** change does not withdraw its authorisation; title and description can be changed freely. The **owner** of an Authorised, Scheduled or Implemented change is changed only by the current owner (or a member of the owning group) or by a manager of the perimeter (400 otherwise): a third party cannot appoint themselves to implement on the next submission. An authorised change **without an owner** is assigned by a manager (400 for a User who appoints themselves); before authorisation, and at the creation of a standard change, the owner can be appointed freely | ✅ | |
| CHG-08 | **Change schedule**: non-rejected changes that have a planned start, from one week ago, grouped by week | ✅ | |
| CHG-09 | **Schedule conflict**: two non-rejected changes linked to the **same CI** (link in either direction) whose slots **overlap** (end to end: no overlap; without an end, a change occupies one hour). Flagged on the schedule and the record, with the change and the CI at fault; non-blocking | ✅ | |
| CHG-10 | Search (title, reference) is case-insensitive; the register does not return the plans (SOC-13) | ✅ | |
| CHG-11 | **Constrained transitions** per § 4 (SOC-05); Rejected and Closed are final | ✅ | 1 |
| CHG-12 | Moving to **Assessed** requires an implementation plan and a backout plan filled in (Normal and Emergency) | ✅ | 1 |
| CHG-13 | **Scheduled** also requires a planned end | ✅ | 1 |
| CHG-14 | **Actual dates**: `ActualStart` required on Implemented, `ActualEnd` on Closed; an overrun of the planned end is flagged | ✅ (checked on entering the status; overrun shown on the record) | |
| CHG-15 | **Post-implementation review** required before Closed for any **Emergency** change or one with a **Failed** outcome (`PirNotes`: what happened, causes, lessons) | ✅ (an Emergency change no longer leaves that type once Implemented or Closed, nor in the submission that implements or closes it, 400: sending it back to Normal, in one submission or two, would avoid the review, and the freeze from Scheduled) | |
| CHG-16 | A **Normal** or **Emergency** change must be linked to at least one **CI** before being Assessed (impact analysis, CFG-20) | ✅ (on assessment, Requested → Assessed; the automatic return to Assessed of an authorised then changed change is not blocked) | |
| CHG-17 | A **rejection** requires a reason, given to the requester | ✅ | 1 |

### Change authority

| ID | Rule | Status | Batch |
|---|---|---|---|
| CHG-20 | **Authority according to risk**: Normal with Low or Medium risk → one Manager; Normal with **High** risk → **CAB**: two distinct Managers approve (`Approvals`), a single rejection is enough to reject; a decision covers the content the manager saw: changing the type, risk, plans or slot of an Assessed change **clears the decisions already given** (title and description can be changed freely); Emergency → one Manager (expedited authorisation), mandatory review (CHG-15) | ✅ (`POST /api/changes/{id}/approvals`; direct authorisation refused with High risk; Emergency: one Manager, review CHG-15; "CAB" box on the record) | |
| CHG-21 | The requester of a change cannot authorise it themselves (segregation of duties), except Admin | ✅ (the requester is the change's creator) | |
| CHG-22 | **Unresolved conflict**: authorising a change in a schedule conflict (CHG-09) requires a comment from the authority (`ConflictComment`; at the CAB, the approval's comment); the refusal cites the conflicting changes | ✅ | 2 |
| CHG-23 | A change can be **created from a problem or a corrective action** (PRB-27): title, description and link carried over | ✅ (from an action; from the problem's record, "Create a change": in the problem's perimeter) | 2 |
| CHG-24 | Notifications (SOC-21): Assessed change → authority (or CAB); authorisation or rejection → requester and owner; D-1 before implementation → owner | ✅ | |

### Schedule, freeze and models

| ID | Rule | Status | Batch |
|---|---|---|---|
| CHG-25 | **Freeze periods** (start, end, reason) defined by the managers: scheduling a slot that overlaps them is refused, except an **Emergency** change; they appear on the schedule | ✅ (periods shared across the organisation; checked on scheduling, on any move of a scheduled change and when a scheduled change leaves the Emergency type; shown on the schedule) | |
| CHG-26 | **Standard change models** (F4): name, typical implementation and backout plans, risk, CIs concerned; a Standard change is created from an active model whose plans it takes | ✅ (model mandatory for a Standard — decision of 2026-10-16; "Standard models" page; deactivated rather than deleted) / 🔜 (the model's CIs concerned) | |
| CHG-27 | A standard model one of whose changes has failed is **suspended** until reviewed by a Manager | ✅ (Failed outcome of a Standard change: model suspended, managers notified; a new Standard change from that model is refused; reasoned review by a manager — back into service or deactivation, conclusion kept on the model; "Decisions" console; "Suspended" badge and "Review" button on the models page) | 3 |

## 6. Deadlines, calculations and alerts

| ID | Rule | Status | Batch |
|---|---|---|---|
| CHG-30 | A **Scheduled** change whose planned end has passed without being Implemented is flagged as a follow-up to the owner | ✅ | 2 |
| CHG-31 | A change **Implemented** for more than 2 working days without being Closed (outcome not recorded) comes up as a follow-up | ✅ | 2 |

## 7. Links with other practices

| Link | Direction | Rule | Status |
|---|---|---|---|
| Change → CI | CIs changed | CHG-09, CHG-16; "Impact" tab of the record: linked CIs, CIs affected downstream, services affected (CFG-20) | ✅ |
| Problem → Change | Fix | CHG-23 | ✅ (manual link, or created from the problem or its action) |
| Request → Change | Non-standard need | REQ-12 | ✅ (requalification of the request: change created and linked, or manual link) |
| Change → Incident | Incident caused by the change | CHG-33 | ✅ (link, indicator) |
| Change → Article | Procedure | Manual link | ✅ |

## 8. Console and indicators

Console ✅: Requested and Assessed changes, suspended standard models to review (CHG-27) in
"Decisions" (managers); my
open changes (My work); follow-ups CHG-30 and CHG-31 of the owner (My work),
and of the team (Follow-ups, managers), with one notification to the owner per reason.
To come: today's implementations (My work), Emergency changes without a review (Follow-ups).

| Indicator | Calculation | Status |
|---|---|---|
| Change success rate | Successful / outcomes recorded | ✅ |
| Volume by status | | ✅ |
| Share of emergency changes | Emergency / changes created, over the period and per month (reporting, Changes & projects tab) | ✅ CHG-32 (batch 2) |
| Changes that caused an incident | Changes linked to an incident created within 7 days of their implementation | ✅ CHG-33 ([REP-35](../reporting.md#6-changes-and-projects)) |
| Average authorisation time | `AuthorizedAt − CreatedAt`, Normal and Emergency | ✅ CHG-34 (REP-35) |
| Slot compliance | Changes implemented within their planned slot | ✅ CHG-35 (REP-35) |

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/changes` (filters `status`, `q`, `owner`), `GET /api/changes/{id}` | User | Register, record (with conflicts) |
| `GET /api/changes/schedule` | User | Schedule (with conflicts) |
| `POST /api/changes`, `PUT /api/changes/{id}` | User (Authorised/Rejected: Manager) | Creation, change, transitions |
| `DELETE /api/changes/{id}` | Admin | Deletion |
| `GET /api/changes/{id}/approvals`, `POST /api/changes/{id}/approvals` (`{ approve, comment }`) | User; decision: Manager of the perimeter, not the requester | CAB decisions (CHG-20) |
| `GET /api/change-freezes`, `POST`, `DELETE /api/change-freezes/{id}` | User (read), manager of a perimeter ([PER-13](../perimeters.md)) (write) | Freeze periods (CHG-25), shared across the organisation |
| `GET /api/standard-changes` (`?all=true`), `POST/PUT /api/standard-changes[/{id}]`, `DELETE` | User (read), manager of a perimeter ([PER-13](../perimeters.md)) (write), Admin (deletion of an unused model) | Standard change models (CHG-26) |
| `POST /api/standard-changes/{id}/review` (`note`, `keep`) | manager of a perimeter ([PER-13](../perimeters.md)) | Review of a suspended model: back into service or deactivation (CHG-27) |

## 10. Acceptance scenarios

- **CHG-02** — *When* a Standard change is created, *then* it is Authorised, `AuthorizedBy` = "Standard model (pre-authorised)".
- **CHG-05** — *Given* a Rejected change, *when* it is moved to Scheduled, *then* 400.
- **CHG-07** — *Given* a Scheduled Normal change, *when* a User changes its risk, *then* it goes back to Assessed and `AuthorizedAt` is empty; if it is a Manager other than the requester, it stays Scheduled, authorised in their name. *When* that Manager sets the risk to High, or *when* the requester, even a Manager, rewrites its plans, *then* it goes back to Assessed (CHG-20, CHG-21).
- **CHG-09** — *Given* two changes linked to the CI `VPN-GW-01`, from 10:00 to 12:00 and from 11:00 to 13:00 on the same day, *then* each flags a conflict with the other; from 10:00 to 11:00 and from 11:00 to 12:00, none.
- **CHG-15** — *Given* an Implemented Emergency change with a Successful outcome and no review, *when* it is closed, *then* 400 "post-implementation review … required". *When* it is sent back to Normal, with or without the closure in the same submission, *then* 400 and it stays Emergency.
- **CHG-20** — *Given* a Normal change with High risk, *when* a first Manager approves it, *then* it stays Assessed (1 approval out of 2); with the second distinct Manager, it moves to Authorised. *When* the requester rewrites the plans between the two approvals, *then* the first is cleared and two approvals are needed again.
- **CHG-25** — *Given* a freeze period from 20 to 31 December, *when* a Normal change is scheduled on the 22nd, *then* 400; Emergency, accepted; that Emergency change scheduled on the 22nd, sent back to Normal by a manager without touching the slot, *then* 400 and it stays Emergency.
