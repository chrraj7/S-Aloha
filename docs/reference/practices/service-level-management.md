# 📏 Service level management

> ITIL practice *Service level management*. Code:
> `backend/Modules/ServiceLevelManagement`, `frontend/src/modules/service-level-management`.
> Rule prefix: **SLM**. Common core and conventions (✅ / 🔜, batches):
> [business rules](../business-rules.md).

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md)</sub>

## 1. Purpose and scope

*ITIL purpose: set clear business-based targets for service levels, and ensure
that delivery of services is properly assessed, monitored and managed against
these targets.*

The practice maintains the **service catalogue** (what the IT department provides) and the **service
level agreements** (SLAs: what it commits to provide, and to whom), then **measures** the
actual delivery. Out of scope: supplier contracts (supplier management),
charging for services.

## 2. Roles and rights

| ITIL role | Application role | Responsibilities |
|---|---|---|
| Service level manager | Manager | Negotiates and maintains the SLAs, leads the reviews |
| Service owner | AD owner of the service | Accountable for the service and its results |
| Customer | Text (department, entity) | Party to the agreement |
| Reader | User | Reads the catalogue and the SLAs |

| Action | User | Manager | Admin | Status |
|---|---|---|---|---|
| View the catalogue and the SLAs | ✔ | ✔ | ✔ | ✅ |
| Create, change a service or an SLA | ✘ | ✔ | ✔ | ✅ |
| Record an SLA review | ✘ | ✔ | ✔ | ✅ SLM-22 |
| Delete | ✘ | ✘ | ✔ | ✅ |

## 3. Data

Common fields (reference, title, description, status, AD owner, creator, dates):
[common core](../business-rules.md#5-rules-shared-by-the-practices).

### Service (`Services`, `SVC-YYYY-NNNN`)

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `Status` | text 30 | ✔ | In design, In service, Retired; chosen at creation | ✅ |
| `Criticality` | text 10 | ✔ | Low, Medium, High | ✅ |
| `ServiceHours` | text 150 | | Label of the service hours ("Mon–Fri 08:00–18:00") | ✅ |
| `Owner…` | AD | ✔ (🔜) | Service owner | ✅ |
| `RtoHours`, `RpoHours` | integer | | Target RTO and RPO of the service, in hours, positive; compared with those of the applications and data on its map ([CAR-04, CAR-13](../mapping-and-resilience.md)) | ✅ |
| `WorkingDays`, `OpeningTime`, `ClosingTime`, `Holidays`, `TimeZone` | texts | | Structured service hours (SLM-14): days "1,2,3,4,5" (1 = Monday), range "HH:mm" (opening before closing, both or neither), public holidays "YYYY-MM-DD", IANA time zone (the organisation's by default, [ORG-15](../organisation.md)); all empty: 24/7; a new service is prefilled with the organisation's working calendar ([ORG-16](../organisation.md)) | ✅ |

### Service level agreement (`Agreements`, `SLA-YYYY-NNNN`)

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `ServiceId` | link | ✔ | Service covered | ✅ |
| `Customer` | text 200 | | Customer of the agreement | ✅ |
| `Status` | text 30 | auto | Draft, Active, Expired | ✅ |
| `AvailabilityTarget` | decimal | | Target availability in % (e.g. 99.5) | ✅ |
| `ComplianceTarget` | decimal | | Compliance target: share of incidents resolved on time, in % (e.g. 95); without a target, compliance is measured without an alert (SLM-20, SLM-23) | ✅ |
| `ResolutionHoursP1` … `P4` | integer | | Resolution time per priority, in service hours | ✅ |
| `ResponseHoursP1` … `P4` | integer | | Response time per priority; optional, complete and increasing if given, each at most equal to the resolution time of its priority | ✅ SLM-13 |
| Reviews (`AgreementReviews`) | list | | Date, author, findings, decisions, next review (SLM-22) | ✅ |
| `ValidFrom`, `ValidTo`, `ReviewDate` | date | | Validity, next review | ✅ |

## 4. Life cycle

```mermaid
stateDiagram-v2
    direction LR
    state "Service" as S {
        [*] --> InDesign
        InDesign --> InService
        InService --> Retired
        InDesign : In design
        InService : In service
    }
    state "SLA" as A {
        [*] --> Draft
        Draft --> Active : complete targets
        Active --> Expired : end of validity
        Active --> Draft : renegotiation
    }
```

**Transitions (✅ SLM-12)**: reserved for managers; only the transitions
below are allowed (SOC-05).

| Object | From → To | Who | Conditions (400 otherwise) | Status |
|---|---|---|---|---|
| Service | In design → In service | Manager | Owner filled in, service hours | ✅ |
| Service | In service → Retired | Manager | No Active SLA; no open incident or request on the service | ✅ SLM-16 |
| SLA | Draft → Active | Manager | Service In service; P1–P4 times filled in and increasing (P1 ≤ P2 ≤ P3 ≤ P4); `ValidFrom`; no other Active SLA for the same service and the same customer | ✅ |
| SLA | Active → Expired | Auto, or Manager | `ValidTo` passed (auto, periodic sweep; managers notified) | ✅ SLM-04 |
| SLA | Active → Draft | Manager | Renegotiation; ongoing measurements stay on the previous version | ✅ SLM-12 |
| SLA | Expired → … | — | Final status; a new agreement is created | ✅ SLM-12 |

## 5. Business rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| SLM-01 | **Service catalogue**: name, criticality, service hours, owner; maintained by the managers | ✅; target RTO and RPO and service map: ✅ ([CAR-04, CAR-05](../mapping-and-resilience.md), 2026-12-09); rebuild order and duration: ✅ (CAR-16, CAR-18, 2026-12-09) | |
| SLM-02 | **SLA** attached to a service: customer, target availability, resolution times P1 to P4, validity, review date; maintained by the managers; deleting a service deletes its SLAs | ✅ | |
| SLM-03 | Making an SLA **Active** requires complete and increasing targets, and uniqueness (service, customer) among the Active SLAs | ✅ | 1 |
| SLM-04 | An SLA becomes **Expired** automatically the day after `ValidTo` | ✅ (periodic sweep of dated events; "SLA expired" notification to the managers; the audit log records the change) | |
| SLM-05 | **Review due**: an Active SLA whose review date has passed comes up in the managers' "Follow-ups" | ✅ | |
| SLM-10 | Incidents (INC-20), problems and requests designate their **service** in the catalogue (`ServiceId`) instead of free text | ✅ (name copied into `AffectedService` for display and reporting; the incident's SLA deadline follows the catalogue service) | |
| SLM-11 | A service **In service** must have an owner | ✅ | 1 |
| SLM-12 | **Constrained transitions** per § 4 (SOC-05) | ✅ | 1 |
| SLM-13 | **Response times** P1 to P4 in the SLA (`ResponseHoursP1…P4`), measured on the incidents' `FirstResponseAt` (INC-06) | ✅ (times in the SLA; the incident's `ResponseDueAt` deadline, compared with `FirstResponseAt`) / 🔜 (compliance rate, with SLM-20) | |
| SLM-14 | **Structured service hours**: working days, time ranges, public holidays, time zone (default: 24/7); all SLA times are counted within these hours | ✅ (`Core/Itil/ServiceCalendar.cs`; incident deadlines, INC-22; one range per day, not crossing midnight) | |
| SLM-15 | A **Retired** service can no longer be chosen for a new incident, request or SLA | ✅ (400; the records that carried it keep it and stay editable) | |
| SLM-16 | A service **cannot be retired** while it carries an Active SLA, an open incident (neither Resolved nor Closed) or an open request (neither Fulfilled, Closed, Rejected nor Cancelled) | ✅ (400 citing the references at fault; checked on retirement only) | |

## 6. Deadlines, calculations and alerts

| ID | Rule | Status | Batch |
|---|---|---|---|
| SLM-20 | **Compliance measurement** (F1): for each Active SLA, each month, the share of the service's incidents (and of its priority) resolved on time — deadlines calculated by INC-21, excluding the time On hold (INC-22) | ✅ (`Core/Itil/SlaCompliance.cs`; UTC months; incidents of the service created during the SLA's validity and having a deadline: counted in the month of their resolution, or, still open, in the month the deadline passed; as incidents do not carry a customer, an SLA measures its whole service; "SLA compliance" box on the record) | |
| SLM-21 | **Measured availability**: 100 % minus the cumulative duration of the service's **major** incidents (creation → resolution, within service hours), relative to the month's service hours; compared with `AvailabilityTarget` | ✅ (SLA record, "Availability" column of the monthly compliance: service hours from the service's calendar, up to now for the current month; simultaneous major incidents counted once; hours of unavailability and number of major incidents) | 3 |
| SLM-22 | **SLA review**: the manager records the review (date, findings, decisions); the next review date is moved 12 months forward by default | ✅ ("SLA reviews" box on the record; refused on an expired SLA) | |
| SLM-23 | A month below the target (SLM-20 or SLM-21) creates an **alert** for the manager and suggests a linked **improvement** (CSI-20) | ✅ (for SLM-20: at the periodic sweep, previous month of an Active SLA that has a `ComplianceTarget`; "SLA below target" alert to the managers and a Proposed improvement, source "SLA", linked to the SLA, once per month; for SLM-21: SLA that has an `AvailabilityTarget`, "Availability below target" alert and a linked improvement) | |
| SLM-24 | Notifications (SOC-21): SLA expiring within 30 days → managers; review due → service owner | ✅ | |

## 7. Links with other practices

| Link | Direction | Rule | Status |
|---|---|---|---|
| Service → SLA | Commitments | SLM-02 | ✅ |
| Incident → Service | Compliance measurement | SLM-10, SLM-20 | ✅ |
| CI → Service | Services supported | CFG-21 | ✅ |
| Service → [Mapping](../mapping-and-resilience.md) | Service map, consistency of its RTO and RPO, rebuild order and duration | CAR-04, CAR-05, CAR-13, CAR-16, CAR-18 | ✅ |
| Request → Service | Request templates per service | REQ-20 | ✅ |
| SLA → Improvement | Gap to the target | SLM-23, CSI-20 | ✅ |

## 8. Console and indicators

Console ✅: SLAs to review (Follow-ups, managers); Active SLAs expiring within the
30 days (Follow-ups, managers of the perimeters, "Expires on …", SLM-24, which also notifies
it). A month below the target is notified to the managers (SLM-23). To come: SLAs below the
target this month (Urgent, managers).

| Indicator | Calculation | Status |
|---|---|---|
| Volume (services, SLAs by status) | | ✅ |
| SLA compliance | SLM-20, per SLA and per month | ✅ (SLA record) / 🔜 SLM-30 (reporting, batch 2) |
| Measured availability | SLM-21 | ✅ (SLA record; dashboard, SLM-31, [REP-45](../reporting.md#7-compliance-and-metrics)) |
| SLAs to review, expiring | SLM-05, SLM-24 | ✅ (console, Follow-ups) |

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/services`, `GET /api/services/{id}` (with SLAs) | User | Catalogue |
| `POST/PUT /api/services[/{id}]` | Manager | Maintaining the catalogue |
| `GET /api/agreements`, `GET /api/agreements/{id}` | User | SLAs |
| `POST/PUT /api/agreements[/{id}]` | Manager | Maintaining the SLAs |
| `DELETE /api/services/{id}`, `/api/agreements/{id}` | Admin | Deletion |
| `POST /api/agreements/{id}/reviews` (`{ findings, decisions, nextReviewDate }`) | Manager of the perimeter | SLA review (SLM-22); the record (`GET /api/agreements/{id}`) lists the reviews, most recent first |
| `GET /api/agreements/{id}/compliance?from=&to=` (months YYYY-MM; last six months by default, 24 at most) | User | Compliance measured per month: total, on time, %, target, met, detail per priority (SLM-20) |

## 10. Acceptance scenarios

- **SLM-02** — *When* a User creates a service, *then* 403.
- **SLM-03** — *Given* a Draft SLA with P1 = 8 h and P2 = 4 h, *when* a Manager makes it Active, *then* 400 "Resolution times must increase from P1 to P4…"; a second Active SLA for the same service and the same customer, 409.
- **SLM-04** — *Given* an Active SLA whose `ValidTo` was yesterday, *then* it is Expired.
- **SLM-14** — *Given* service hours Mon–Fri 08:00–18:00, *when* a P3 incident (24 h) is created on Friday at 17:00, *then* its deadline is Wednesday at 11:00 (1 h Friday + 10 h Monday + 10 h Tuesday + 3 h Wednesday = 24 service hours).
- **SLM-16** — *Given* a service In service carrying an Active SLA and an In progress incident, *when* a Manager moves it to Retired, *then* 400 citing the SLA; once the SLA is Expired, 400 citing the incident; once the incident is resolved (and no request open), the retirement is accepted.
- **SLM-20** — *Given* 10 P2 incidents of the service in October, 9 of them resolved on time, *then* October's compliance is 90 %.
