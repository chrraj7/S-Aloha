# 📣 Regulatory notifications

> Obligations to notify **security (cyber) incidents** to the authorities. Part of
> the ITIL practice *Information security management*, alongside
> [NIS 2 compliance](nis2-compliance.md). Rule prefix: **DRG**. Common core and
> conventions (✅ / 🔜, batches): [business rules](../business-rules.md). <!-- site:hors -->Batch 2 implemented on
> 2026-10-21, content model per regime (DRG-08) on 2026-10-23; two indicators remain (batch 3).<!-- /site:hors -->

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md)</sub>

## 1. Purpose and scope

A cyber incident may require **notifications with legal deadlines**. S-Aloha attaches to
the incident one **regulatory notification** per applicable regime, calculates its
deadlines, reminds them, and keeps a record of each submission.

| Regime | When | Authority (France) | Deadlines, from awareness |
|---|---|---|---|
| **NIS 2** (Directive (EU) 2022/2555, Art. 23) | **Significant** incident affecting an important or essential entity | ANSSI | **Early warning within 24 h**; **incident notification within 72 h**; intermediate report at the authority's request; **final report no later than one month** after the notification |
| **GDPR** (Regulation (EU) 2016/679, Art. 33) | **Personal data breach** presenting a risk to individuals | CNIL | **Notification within 72 h**, where feasible; beyond that, reasons for the delay; further information in phases |

These deadlines follow the European texts; the national arrangements (thresholds
of a "significant incident", the authority's portal and forms) come from the
transposition texts and must be **checked** with the competent authorities (ANSSI and CNIL in France). The **regime** is an
extensible closed list: other sector-specific obligations will be added through the same
mechanism.

**Out of scope**: the submission itself. The notification is made on the **authority's
portal**; S-Aloha prepares the content, reminds the deadlines and records what was
sent, when and under which case reference.

## 2. Roles and rights

| Role | Application role | Responsibilities |
|---|---|---|
| Notification owner (CISO, compliance officer) | Manager | Qualifies the incident, decides whether to notify, records the submissions |
| Data protection officer | Manager | Same rights for the GDPR regime |
| Contributor | User | Completes the content (impact, measures taken) |

| Action | User | Manager | Admin | Status |
|---|---|---|---|---|
| View a notification | ✔ | ✔ | ✔ | ✅ |
| Complete the content | ✔ | ✔ | ✔ | ✅ DRG-07 |
| Qualify the incident, create, decide "not required", record a submission, close | ✘ | ✔ | ✔ | ✅ DRG-02 |
| Delete | ✘ | ✘ | ✔ | ✅ |

## 3. Data

Regulatory notification (`RegulatoryNotifications`, `DRG-YYYY-NNNN`); common fields:
[common core](../business-rules.md#5-rules-shared-by-the-practices).

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `IncidentId` | link | ✔ | Originating cyber incident | ✅ |
| `Regime` | text 20 | ✔ | NIS 2, GDPR | ✅ |
| `Authority` | text 100 | ✔ | By default: ANSSI (NIS 2), CNIL (GDPR) | ✅ |
| `AwareAt` | UTC date | ✔ | **Awareness** of the incident, starting point of the deadlines; by default the incident's creation; changeable by a Manager, with a recorded reason (SOC-20) | ✅ |
| `EarlyWarningDueAt`, `NotificationDueAt`, `FinalReportDueAt` | UTC date | calculated | DRG-10 | ✅ |
| `EarlyWarningSentAt`, `NotificationSentAt`, `FinalReportSentAt` | UTC date | on submission | Actual date of each submission | ✅ |
| `AuthorityCaseRef` | text 100 | | Case reference at the authority | ✅ |
| `Summary`, `Impact`, `MeasuresTaken` | text | on notification | Summary, impact (services, people, duration), measures taken | ✅ |
| `LateReason` | text | GDPR late | Reasons for the delay of a notification sent after 72 h (DRG-12) | ✅ |
| `SentVersions` | JSON | at each submission | Content as sent, one version per submission (step — Early warning, Notification, Final report —, date, summary, impact, measures) (DRG-07) | ✅ |
| `SuspectedMalicious`, `CrossBorderImpact` | boolean | NIS 2 | Suspected malicious cause; cross-border effects (content of the early warning) | ✅ |
| `PersonalDataCategories`, `DataSubjectsCount` | text, integer | GDPR | Categories of data, approximate number of people | ✅ |
| `Severity`, `CompromiseIndicators` | text (Low, Moderate, Significant, Critical), text | NIS 2 | Severity, indicators of compromise | ✅ DRG-08 |
| `BreachNature`, `LikelyConsequences` | text (Confidentiality, Integrity, Availability), text | GDPR | Nature of the breach, likely consequences for the people | ✅ DRG-08 |
| `NotRequiredReason` | text | if not required | Reason for not notifying | ✅ |

## 4. Life cycle

```mermaid
stateDiagram-v2
    direction LR
    [*] --> ToQualify : cyber incident qualified
    ToQualify --> NotRequired : reason (Manager)
    ToQualify --> ToDeclare : Manager
    ToDeclare --> EarlyWarningSent : NIS 2, early warning
    EarlyWarningSent --> NotificationSent
    ToDeclare --> NotificationSent : GDPR
    NotificationSent --> FinalReportSent : NIS 2
    NotificationSent --> Closed : GDPR
    FinalReportSent --> Closed
    ToQualify : To qualify
    NotRequired : Not required
    ToDeclare : To declare
    EarlyWarningSent : Early warning sent
    NotificationSent : Notification sent
    FinalReportSent : Final report sent
```

| From → To | Who | Conditions (400 otherwise) | Effects |
|---|---|---|---|
| — → To qualify | Auto (INC-41) or Manager | Cyber incident | Deadlines calculated from `AwareAt` |
| To qualify → Not required | Manager | Reason | Final status |
| To qualify → To declare | Manager | | |
| To declare → Early warning sent | Manager | NIS 2; submission date; suspected malicious cause and cross-border effects filled in | `EarlyWarningSentAt` |
| Early warning sent → Notification sent | Manager | Submission date; summary, impact and measures taken | `NotificationSentAt`; `FinalReportDueAt` recalculated |
| To declare → Notification sent | Manager | GDPR; submission date; summary, impact, categories of data, number of people | `NotificationSentAt` |
| Notification sent → Final report sent | Manager | NIS 2; submission date | `FinalReportSentAt` |
| Final report sent (NIS 2), Notification sent (GDPR) → Closed | Manager | | Final status |

## 5. Business rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| DRG-01 | A notification is always **attached to an incident** of a cyber nature (INC-40), and visible on its record | ✅ (in the incident's perimeter: it follows it, with its notifications (SOC-23), when the incident changes perimeter, PER-07, and does not leave it on its own, 400) | 2 |
| DRG-02 | Qualify, decide, record a submission and close: **Manager**; transitions per § 4 (SOC-05) | ✅ | 2 |
| DRG-03 | **One notification per regime** and per incident (409 otherwise): the same incident may call for a NIS 2 notification and a GDPR notification | ✅ | 2 |
| DRG-04 | **Not required** requires a reason (e.g. an incident that is not significant within the meaning of NIS 2, no risk to individuals); the decision and its author are recorded | ✅ | 2 |
| DRG-05 | Each **submission** records its actual date; it cannot precede `AwareAt` nor be in the future | ✅ | 2 |
| DRG-06 | A NIS 2 notification moves to **Notification sent** only after the early warning | ✅ | 2 |
| DRG-07 | Any role completes the **content** (summary, impact, measures) as long as the notification is not closed; the content sent is frozen at each submission (version kept) | ✅ | 2 |
| DRG-08 | **Content model** per regime: the record offers the expected rubrics (NIS 2: suspected malicious cause, cross-border effects, severity, impact, indicators of compromise; GDPR: nature of the breach, categories and number of people, likely consequences, measures) | ✅ (the record shows only the rubrics of its regime and flags those still empty, `missingRubrics`; severity and nature as closed values; frozen at each submission with the rest of the content) | 3 |

## 6. Deadlines, calculations and alerts

Legal deadlines are counted in **calendar hours**, nights and public holidays included:
not in service hours (unlike SLAs, SLM-14).

| ID | Rule | Status | Batch |
|---|---|---|---|
| DRG-10 | **Deadlines**: NIS 2 — `EarlyWarningDueAt` = `AwareAt` + 24 h, `NotificationDueAt` = `AwareAt` + 72 h, `FinalReportDueAt` = `NotificationSentAt` + 1 month (failing that, `NotificationDueAt` + 1 month); GDPR — `NotificationDueAt` = `AwareAt` + 72 h. Recalculated if `AwareAt` changes | ✅ | 2 |
| DRG-11 | **Deadline near** (less than 6 h) or **passed** ⇒ "Urgent" block of the managers' console, with the time remaining; a passed deadline stays flagged on the record, even after the submission | ✅ (record: time remaining in the header, amber under 6 h, red when passed; timeline of the legal steps under the header, each with its state; "Mark as sent…" proposes the date, shows the content that will be frozen, and blocks as long as a required rubric is missing; the missing rubrics lead to their field; F15, 2026-12-01) | 2 |
| DRG-12 | **GDPR late**: a notification sent after 72 h requires the **reasons for the delay** | ✅ | 2 |
| DRG-13 | Notifications (SOC-21): notification created → all managers; deadline at 6 h → owner and managers; deadline passed → the same, every hour until the submission | ✅ | 2 |

## 7. Links with other practices

| Link | Direction | Rule |
|---|---|---|
| Incident → Notification | Cyber incident to notify | INC-40 to INC-44, DRG-01 |
| Notification → Problem | Root cause to establish for the final report | Manual link |
| Notification → Change | Corrective measures | Manual link |
| Notification → NIS 2 assessment | ReCyF incident management requirements concerned | Manual link ([NIS 2 compliance](nis2-compliance.md)) |

## 8. Console and indicators

Menu: the register of notifications is an entry of the **Compliance**
workspace, next to NIS 2 (module `group: 'compliance'`,
[frontend § Target navigation](../frontend.md#target-navigation)). ✅

Console: cyber incidents to qualify and notifications with a near or passed deadline
(Urgent, managers, with the time remaining or the delay) ✅; ongoing notifications (My
work of the owner) ✅.

| Indicator | Calculation | Status |
|---|---|---|
| Deadline compliance | Submissions made before their deadline / submissions, per regime and per step, over the notifications whose awareness falls within the period ([REP-44](../reporting.md)) | ✅ DRG-20 (batch 2) |
| Average qualification time | Qualification − `AwareAt` | ✅ DRG-21 ([REP-45](../reporting.md#7-compliance-and-metrics)) |
| Notifications per regime and per outcome | Notified, not required | ✅ DRG-22 (REP-45) |

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/regulatory-notifications` (filters `status`, `regime`), `GET /api/regulatory-notifications/{id}` | User | Register (filter `incident` too), record ✅ |
| `POST /api/regulatory-notifications`, `PUT /api/regulatory-notifications/{id}` | Manager (content: User) | Creation, content, transitions ✅ |
| `DELETE /api/regulatory-notifications/{id}` | Admin | Deletion ✅ |

Inter-practice link type: `notification` (prefix `DRG`). The qualification of an incident
(`POST /api/incidents/{id}/qualification`, [INC-41](incident-management.md)) creates the
notifications and links them to the incident.

## 10. Acceptance scenarios

- **DRG-10** — *Given* a cyber incident whose awareness dates from Monday 10:00, *when* a NIS 2 notification is created, *then* the early warning is due on Tuesday 10:00 and the notification on Thursday 10:00, weekend or not.
- **DRG-03** — *Given* a NIS 2 notification on an incident, *when* a second NIS 2 one is created, *then* 409; a GDPR notification is accepted.
- **DRG-06** — *Given* a NIS 2 notification To declare, *when* the notification is recorded without an early warning, *then* 400.
- **DRG-11** — *Given* an early warning due in 5 h, *then* the notification appears in the managers' Urgent block.
- **DRG-12** — *Given* a GDPR notification whose awareness dates from 80 h ago, *when* the notification is recorded without a reason for the delay, *then* 400.
- **INC-43** — *Given* a cyber incident with a notification To declare, *when* a Manager closes the incident, *then* 400 citing the notification.
