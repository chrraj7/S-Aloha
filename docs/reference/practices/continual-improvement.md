# 📈 Continual improvement

> ITIL practice *Continual improvement*. Code: `backend/Modules/ContinualImprovement`,
> `frontend/src/modules/continual-improvement`. Rule prefix: **CSI**. Common core
> and conventions (✅ / 🔜, batches): [business rules](../business-rules.md).

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md)</sub>

## 1. Purpose and scope

*ITIL purpose: align the organisation's practices and services with changing
business needs through the ongoing improvement of products, services, practices,
or any element involved in their management.*

The **continual improvement register** lists the improvement opportunities, from the
proposal to the measurement of the result, following the seven-step **ITIL continual
improvement model**. Any practice can feed it: a missed SLA, an incident trend,
a systemic problem, a suggestion. Out of scope: project portfolio
management.

## 2. Roles and rights

| ITIL role | Application role | Responsibilities |
|---|---|---|
| Contributor | Everyone | Proposes an improvement |
| Sponsor | AD owner | Leads the improvement, measures the result |
| Continual improvement manager | Manager | Validates, prioritises, abandons, reviews the register |

| Action | User | Manager | Admin | Status |
|---|---|---|---|---|
| Propose, change | ✔ | ✔ | ✔ | ✅ |
| Start a validated improvement, declare it completed | Sponsor | ✔ | ✔ | ✅ CSI-11 (§ 4) |
| Change the sponsor of a Validated or In progress improvement | Sponsor | ✔ | ✔ | ✅ CSI-11 |
| Validate / abandon | ✘ | ✔ | ✔ | ✅ |
| Change the value, effort or priority of a Validated or In progress improvement | ✘ | ✔ | ✔ | ✅ CSI-12 |
| Delete | ✘ | ✘ | ✔ | ✅ |

## 3. Data

Common fields (reference `AMI-YYYY-NNNN`, title = opportunity, description, status,
AD sponsor, creator, dates): [common core](../business-rules.md#5-rules-shared-by-the-practices).

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `Step` | integer | ✔ | 1 to 7 (ITIL model, below) | ✅ |
| `Priority` | text 10 | ✔ | Low, Medium, High; calculated as soon as value and effort are scored | ✅ CSI-12 |
| `Benefit` | text | | Expected value | ✅ |
| `Baseline`, `Target` | text 300 | | Baseline measurement, target measurement | ✅ |
| `Outcome` | text | on completion | Observed result | ✅ |
| `DueDate` | date | | Due date | ✅ |
| `ValidatedBy`, `ValidatedAt`, `CompletedAt` | text, date | auto | SOC-08 | ✅ |
| `Source` | text 20 | ✔ | Suggestion (default), Incident, Problem, SLA, Audit, Customer feedback; the originating record, if given in the proposal, is linked | ✅ CSI-10 |
| `Value`, `Effort` | integer 1–3 | on validation | Business value, estimated effort; the priority follows from them. Required on entering Validated (an improvement validated before the rule stays editable); on a Validated or In progress improvement, changed by a manager only | ✅ CSI-12 |
| `AbandonReason` | text | on abandonment | Reason | ✅ |
| `FollowUpDate` | date | | Date of the sustainability check (step 7); no longer changes once the check is concluded | ✅ CSI-15 |
| `FollowUpDoneAt`, `FollowUpDoneBy`, `FollowUpHolds`, `FollowUpNote` | date, text, boolean, text | auto | Conclusion of the check: the result holds or not, finding | ✅ CSI-15 |

**ITIL continual improvement model**: 1. *What is the vision?* — 2. *Where are
we now?* — 3. *Where do we want to be?* — 4. *How do we get there?* — 5. *Take
action* — 6. *Did we get there?* — 7. *How do we keep the momentum going?*

## 4. Life cycle

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Proposed
    Proposed --> Validated : Manager
    Proposed --> Abandoned : Manager + reason
    Validated --> InProgress
    Validated --> Abandoned : Manager + reason
    InProgress --> Completed : observed result
    InProgress --> Abandoned : Manager + reason
    Abandoned --> Proposed : revival
    InProgress : In progress
```

**Transitions (✅ CSI-11)**: only the transitions below are allowed (SOC-05), with the status conditions.

| From → To | Who | Conditions (400 otherwise) | Effects | Status |
|---|---|---|---|---|
| — → Proposed | Everyone | Title, step | Reference | ✅ |
| Proposed → Validated | Manager | Expected value, baseline and target measurements filled in | `ValidatedAt`, `ValidatedBy` | ✅ |
| Validated → In progress | Sponsor, Manager | Validated; sponsor filled in | | ✅ (sponsor before the change, member of the sponsoring group or manager; sponsor required, #264) |
| In progress → Completed | Sponsor, Manager | Observed result; step ≥ 6 | `CompletedAt` | ✅ (result; step: CSI-16; who: as for starting, #264) |
| Proposed, Validated, In progress → Abandoned | Manager | Reason | Validation withdrawn | ✅ |
| Abandoned → Proposed | Everyone | | New validation needed | ✅ |
| Completed → … | — | Final status | | ✅ CSI-11 |

## 5. Business rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| CSI-01 | Register: opportunity, expected value, baseline and target measurements, priority, sponsor, due date, observed result | ✅ | |
| CSI-02 | Progress following the **ITIL model**, step 1 to 7; outside 1 to 7 ⇒ 400 | ✅ | |
| CSI-03 | **Validated** and **Abandoned**: manager only | ✅ | |
| CSI-04 | **In progress** and **Completed** require a validated improvement; **Completed** requires the observed result | ✅ | |
| CSI-05 | **Abandoning**, like going back to Proposed, **withdraws the validation**: reviving requires a new validation | ✅ | |
| CSI-10 | **Source** of the improvement and link to the originating record (incident, problem, SLA) when there is one | ✅ |  |
| CSI-11 | **Constrained transitions** per § 4 (SOC-05); Completed is final. The **sponsor** of a Validated or In progress improvement is changed only by the current sponsor (or a member of the sponsoring group) or by a manager of the perimeter (400 otherwise): a third party cannot appoint themselves to start it on the next submission. A validated improvement **without a sponsor** is assigned by a manager (400 for a User who appoints themselves); while proposed, its sponsor can be appointed freely | ✅ | 1 |
| CSI-12 | **Prioritisation**: on validation, the manager scores the value and the effort (1 to 3); the priority is calculated: value 3 and effort 1–2 → High; value 1 and effort 2–3 → Low; otherwise Medium. On a **Validated or In progress** improvement, value, effort and priority are changed only by a manager of the perimeter (400 "Prioritisation is a manager's decision" for a User; the record freezes them); before validation, they stay free | ✅ |  |
| CSI-13 | Reasoned **abandonment**: the reason is mandatory and visible on the record | ✅ | 1 |
| CSI-14 | **Validation** requires the expected value, the baseline and the target measurements (an improvement is measured) | ✅ | 1 |
| CSI-15 | **Sustainability** (step 7): a Completed improvement can carry a check date; at that date, the sponsor confirms that the result holds, or opens a new linked improvement | ✅ (sponsor or manager, from the date; "does not hold" requires a finding and opens a Proposed improvement "Rework: …", same sponsor, linked; notification to the sponsor and console, My work, at the date; "Sustainability" box on the record) | 3 |
| CSI-16 | **Completed** requires step 6 at least ("Did we get there?"): the result is compared with the target | ✅ | 1 |

## 6. Deadlines, calculations and alerts

| ID | Rule | Status | Batch |
|---|---|---|---|
| CSI-20 | **Improvement proposed by the system** from an SLA below its target (SLM-23) or a recurring problem (PRB-23): Proposed draft, source and link filled in, to be validated by a manager | ✅ (recurring problem, with PRB-23; SLA below target, with SLM-20 and SLM-23) | |
| CSI-21 | An **In progress** improvement whose due date has passed comes up as a follow-up to its sponsor (same date rule as PRB-19) | ✅ (notification to the sponsor, periodic sweep) |  |
| CSI-22 | **Register review**: improvements Proposed for more than 30 days come up in the managers' "Decisions", with the number of days ("register review") | ✅ | 2 |
| CSI-23 | Notifications (SOC-21): proposal → managers; validation or abandonment → proposer and sponsor | ✅ | |

## 7. Links with other practices

| Link | Direction | Rule | Status |
|---|---|---|---|
| SLA → Improvement | Target missed | CSI-20, SLM-23 | ✅ |
| Problem → Improvement | Systemic cause, recurrence (improvement proposed by the system) | CSI-20, PRB-23 | ✅ |
| Incident → Improvement | Trend (source "Incident", origin linked) | CSI-10 | ✅ |
| Improvement → Change | Implementation | Manual link | ✅ |

## 8. Console and indicators

Console ✅: Proposed improvements in "Decisions" (managers); my open
improvements and sustainability checks that have reached their date (My work, CSI-15). To come:
overdue improvements (Follow-ups, CSI-21).

| Indicator | Calculation | Status |
|---|---|---|
| Volume by status | | ✅ |
| Improvements completed over the period, by source | | ✅ CSI-30 ([REP-45](../reporting.md#7-compliance-and-metrics)) |
| Average completion time | `CompletedAt − ValidatedAt` | ✅ CSI-31 (REP-45) |
| Abandonment rate | Abandoned / (Completed + Abandoned) | ✅ CSI-32 (REP-45) |

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/improvements` (filters `status`, `q`, `owner`), `GET /api/improvements/{id}` | User | Register, record |
| `POST /api/improvements`, `PUT /api/improvements/{id}` | User (Validated/Abandoned: Manager; In progress/Completed: sponsor or Manager) | Proposal, progress, transitions |
| `DELETE /api/improvements/{id}` | Admin | Deletion |
| `POST /api/improvements/{id}/follow-up` (`holds`, `note`) | Sponsor, Manager | Sustainability check (CSI-15) |

## 10. Acceptance scenarios

- **CSI-02** — *When* a step 8 is saved, *then* 400 "The step of the improvement model goes from 1 to 7."
- **CSI-04** — *Given* a Proposed improvement, *when* it is moved to In progress, *then* 400 "must first be validated".
- **CSI-05** — *Given* a Validated improvement, *when* a Manager abandons it and it is then moved back to Proposed, *then* `ValidatedAt` is empty.
- **CSI-12** — *When* a Manager validates with value 3 and effort 1, *then* the priority becomes High. *When* a User then sends value 1 and effort 3, or a priority chosen without scores, *then* 400; the Manager, for their part, can revise their score.
- **CSI-16** — *Given* an In progress improvement at step 5 with a result, *when* it is moved to Completed, *then* 400 "… at step 6 (“Did we get there?”) at the earliest".
