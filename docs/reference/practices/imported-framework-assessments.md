# 📋 Assessments against imported frameworks

> Assess a perimeter against a framework that the organisation imports itself: ISO/IEC 27002
> controls, maturity model (CR-CMM…), internal policy, sector-specific framework.
> Same tooling as [NIS 2 compliance](nis2-compliance.md): questionnaire, evidence,
> scores, gaps, improvement actions, comparison, export. Planned code:
> `backend/Modules/ComplianceAssessment`, `frontend/src/modules/compliance-assessment`.
> Rule prefix: **REF**. Common core and conventions (✅ / 🔜, batches):
> [business rules](../business-rules.md). Decision:
> [ADR-0025](../../decisions/adr-0025-imported-compliance-frameworks.md) (rejected).
> Workstream F12 of the [action plan](../../action-plan.md#7-feuille-de-route-fonctionnelle),
> specified on 2026-11-24.

> **Abandoned on 2026-12-05** (maintainer's decision): compliance stays centred on
> NIS 2, made configurable — structure importable as CSV or XLSX, levels per requirement,
> maturity by levels ([ADR-0028](../../decisions/adr-0028-configurable-nis2-framework.md),
> [NIS-26 to NIS-28](nis2-compliance.md#5-business-rules)). Rules REF-01 to REF-15
> are **withdrawn**; this document remains for the record, their identifiers are not
> reassigned.

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md) · [NIS 2 compliance](nis2-compliance.md)</sub>

## 1. Purpose and scope

*ITIL purpose (information security management): protect the information needed by
the organisation to conduct its business, by understanding and managing risks
to its confidentiality, integrity and availability.*

An **imported framework** is a list of **controls**, arranged by **domain**
(or practice), each with an identifier, a question, and where relevant a **level** and the
**expected evidence**. The administrator imports it from a CSV, mapping the file's
columns to these roles, and sets its **answer scale**. An **assessment** scores each
control, calculates the score, the **level reached** when the framework defines levels, lists the
gaps and feeds the **continual improvement** register.

**Content**: nothing of the framework enters the repository, neither text nor structure. The
titles of ISO/IEC 27002 are protected by ISO's copyright; CR-CMM is under the
CC BY-NC 4.0 licence (free internal use, derivative work or resale subject to the written
agreement of its authors, checked on 2026-10-12). The organisation imports the framework under its
own responsibility and the administrator attests that it may use it (REF-03).

Out of scope: the NIS 2 framework, which keeps its embedded structure
([ADR-0012](../../decisions/adr-0012-nis2-framework-versioned-structure-imported-text.md));
entering a framework control by control in the interface; certification.

## 2. Roles and rights

| ITIL role | Application role | Responsibilities |
|---|---|---|
| Security / compliance officer | Manager | Creates and drives the assessments, validates them, reopens them |
| Contributor | User | Answers the controls of their area |
| Administrator | Admin | Imports, publishes, retires and deletes the frameworks; deletes an assessment |

| Action | User | Manager | Admin | Status |
|---|---|---|---|---|
| View the published frameworks and the assessments | ✔ | ✔ | ✔ | *withdrawn* REF-14 |
| Answer a control | ✔ | ✔ | ✔ | *withdrawn* REF-08 |
| Create, change, validate, reopen an assessment | ✘ | ✔ | ✔ | *withdrawn* REF-07 |
| Create an improvement action from a gap | ✘ | ✔ | ✔ | *withdrawn* REF-11 |
| Import, publish, retire, delete a framework; set its scale | ✘ | ✘ | ✔ | *withdrawn* REF-01 to REF-06 |
| Delete an assessment | ✘ | ✘ | ✔ | *withdrawn* REF-07 |

## 3. Data

### Framework (`Frameworks`)

One row per imported **version** of a framework.

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `Name` | text 150 | ✔ | Name of the framework ("ISO/IEC 27002:2022", "CR-CMM") | *withdrawn* REF-03 |
| `Version` | text 50 | ✔ | Version label, unique for a name | *withdrawn* REF-03, REF-06 |
| `Publisher` | text 150 | | Publisher | *withdrawn* REF-03 |
| `Terms` | text 2,000 | | Terms of use, shown on the framework and its assessments | *withdrawn* REF-03 |
| `Status` | text 20 | auto | Draft, Published, Retired | *withdrawn* REF-05 |
| `ScaleJson` | text (JSON) | ✔ | Values of the scale: label (50) and weight (0 to 1, to the hundredth), in display order | *withdrawn* REF-04 |
| `HasLevels` | boolean | auto | True as soon as a control carries a level | *withdrawn* REF-10 |
| `AttestedBy`, `AttestedAt` | text, date | ✔ | Administrator who attests the right of use, and when | *withdrawn* REF-03 |
| `ImportedBy`, `ImportedAt`, `PublishedAt`, `RetiredAt` | text, dates | auto | | *withdrawn* REF-01, REF-05 |

### Control (`FrameworkControls`)

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `Domain` | text 200 | ✔ | Domain or practice; the domains are shown in the order of their first row | *withdrawn* REF-01 |
| `Identifier` | text 50 | ✔ | Unique in the version; matches the controls from one version to another | *withdrawn* REF-02, REF-12 |
| `Question` | text 4,000 | ✔ | Text of the control, multi-line | *withdrawn* REF-01 |
| `Level` | integer | | 1 to 9 | *withdrawn* REF-02, REF-10 |
| `ExpectedEvidence` | text 2,000 | | Expected evidence, shown to the respondent | *withdrawn* REF-01 |
| `Order` | integer | auto | Order of the row in the file | *withdrawn* REF-01 |

### Assessment and answer

Assessments against an imported framework are assessments of the shared register
(`Assessments`, `EVA-YYYY-NNNN`, [NIS 2 compliance § 3](nis2-compliance.md#3-data)),
with these differences:

| Field | Rule | Status |
|---|---|---|
| `FrameworkId` (assessment) | Version assessed, chosen at creation among the published versions; empty for a NIS 2 assessment; no longer changes | *withdrawn* REF-07 |
| `EntityCategory` (assessment) | Not applicable: all controls of the version are applicable | *withdrawn* REF-07 |
| `ControlId` (answer) | Control of the assessed version | *withdrawn* REF-08 |
| `ScaleLabel`, `Weight` (answer) | Label and weight of the chosen value, copied; empty if not applicable | *withdrawn* REF-08 |
| `NotApplicable`, `Justification`, evidence | As for NIS 2 ([NIS-04, NIS-05, NIS-08](nis2-compliance.md#5-business-rules)) | *withdrawn* REF-08 |

## 4. Life cycle

### Version of a framework

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Draft : import (Admin)
    Draft --> Published : publication (Admin)
    Published --> Retired : retirement (Admin)
    Draft --> [*] : deletion
    Retired --> [*] : deletion, without assessment
```

| From → To | Who | Conditions (400 or 409 otherwise) | Effects | Status |
|---|---|---|---|---|
| — → Draft | Admin | Valid import (REF-02), attestation (REF-03) | Controls, scale | *withdrawn* REF-01 |
| Draft → Published | Admin | | Open to new assessments | *withdrawn* REF-05 |
| Published → Retired | Admin | | No new assessment; existing ones stay viewable and can still be validated | *withdrawn* REF-05 |
| Draft or Retired → deleted | Admin | No assessment targets the version (409) | Controls deleted | *withdrawn* REF-05 |

### Assessment

NIS 2 life cycle: Draft → In progress (first answer) → Validated (all
answers, non-applicability justified) → In progress (reopening)
([NIS 2 compliance § 4](nis2-compliance.md#4-life-cycle)). Reopening does not change
the version assessed (REF-07).

## 5. Business rules

### Frameworks

| ID | Rule | Status | Batch |
|---|---|---|---|
| REF-01 | **Import** reserved for the Admin (Settings › Imported frameworks), in three steps: upload of a CSV (separator `;` or `,`, UTF-8 with or without BOM, multi-line fields, 5 MiB and 2,000 data rows at most); **column mapping**: the file's headers, each mapped to a role (domain, identifier and question mandatory; level and expected evidence optional; the other columns ignored), suggested from their name and changeable, with a preview of the first 20 rows; saving, which creates the version as a Draft | *withdrawn* | 3 |
| REF-02 | **Checks, all or nothing**: an empty domain, identifier or question, a duplicate identifier, a level that is not an integer from 1 to 9 refuse the whole import (400); the report cites each faulty row (file row number, reason; 50 at most, then their number); nothing is saved. An accepted import returns the number of controls, domains and levels | *withdrawn* | 3 |
| REF-03 | **Version record**: name, version (unique for a name, 409 otherwise), publisher, terms of use; the Admin **attests** that the organisation may use this content (mandatory box, 400 otherwise; name and date kept). The terms of use are shown on the framework and on each assessment that targets it | *withdrawn* | 3 |
| REF-04 | **Answer scale** set by the Admin: 2 to 6 values, each a label (unique) and a weight from 0 to 1 to the hundredth, including at least one of weight 1 and one of weight 0 (400 otherwise); by default "Implemented" 1, "Partial" 0.5, "Not implemented" 0. "Not applicable" is always added, outside the scale. The scale can be changed as long as no assessment targets the version (409 afterwards) | *withdrawn* | 3 |
| REF-05 | **Status** of a version: Draft at import, invisible to the other roles; **Published** by the Admin, the only status that accepts a new assessment; **Retired** by the Admin: no new assessment, existing ones stay viewable, can be validated and reopened. Deletion by the Admin of a Draft or Retired version, without assessment (409 otherwise) | *withdrawn* | 3 |
| REF-06 | **New version**: an import under an existing name, with another version label, creates a distinct version; its controls are matched with those of the previous versions by their identifier (REF-12). Publishing a version does not retire the others | *withdrawn* | 3 |
| REF-14 | Any role **views** the published and retired versions: domains, controls (question, level, expected evidence), scale, terms of use; the Admin also sees the drafts | *withdrawn* | 3 |

### Assessments

| ID | Rule | Status | Batch |
|---|---|---|---|
| REF-07 | An assessment targets **a published version**, chosen at creation (400 otherwise), and no longer changes version, reopening included. It follows the rules of the NIS 2 assessments: rights, reference and statuses (NIS-02), moving to in progress (NIS-03), validation and justified non-applicability (NIS-05), validated assessment frozen (NIS-06), reopening (NIS-07), periodic review (NIS-16), notifications (NIS-24), perimeters ([PER](../perimeters.md)). All controls of the version are applicable: no entity category | *withdrawn* | 3 |
| REF-08 | Any role **answers** a control of the assessed version: a value of the scale (its label and weight are copied into the answer) or "not applicable" with a justification; a control of another version ⇒ 400. Evidence as for NIS 2 ([NIS-08](nis2-compliance.md#5-business-rules)); the control's expected evidence is shown next to the answer | *withdrawn* | 3 |
| REF-12 | **Comparison** of two assessments of the same framework (same name, possibly different versions) and of the same perimeter: score and level reached, overall and per domain; answers that differ, controls matched by their identifier; controls present in only one of the two versions listed separately. Between two frameworks or two perimeters: 400 | *withdrawn* | 3 |
| REF-13 | **Export** of the summary for auditors (CSV `;`, UTF-8 BOM): one row per assessed control — domain, identifier, level, question, answer (label and weight), non-applicability, justification, evidence, gap, linked action and its status; at the top, the framework, its version and its terms of use | *withdrawn* | 3 |

## 6. Deadlines, calculations and alerts

| ID | Rule | Status | Batch |
|---|---|---|---|
| REF-09 | **Score** (%) = Σ weights of the scored answers / number of scored answers × 100, rounded to one decimal; "not applicable" and unanswered controls excluded; per domain and overall, each control weighing the same; empty if there is no scored answer | *withdrawn* | 3 |
| REF-10 | **Level reached**, if the version has levels: the highest level N such that every applicable control of a level lower than or equal to N is scored with a value of **weight 1**; 0 if level 1 is not reached; a level without an applicable control is passed. Calculated overall and per domain, with the **progress** of the next level: share of its applicable controls scored at weight 1 ("level 2 reached; level 3: 60 %"). Controls without a level count in the score, not in the levels. A version without levels only has a score | *withdrawn* | 3 |
| REF-11 | **Gap** of a control = 1 − weight; list of gaps sorted by increasing level (the gaps that block the next level first), then by decreasing gap. **Improvement action** from a gap, as in [NIS-15](nis2-compliance.md#6-deadlines-calculations-and-alerts): AMI record at step 2, priority High if the weight is below 0.5, otherwise Medium, baseline = label of the answer, target = the value of weight 1; linked to the assessment; only one per control (409 with the existing reference); refused without a gap (400) | *withdrawn* | 3 |
| REF-15 | **Reporting**, Compliance tab: for each imported framework, the last validated assessment of each visible perimeter, its score, its level reached and the change since the previous one ([REP](../reporting.md)) | *withdrawn* | 3 |

## 7. Links with other practices

| Link | Direction | Rule | Status |
|---|---|---|---|
| Assessment → Improvement | Treatment of a gap | REF-11, [CSI-10](continual-improvement.md) | *withdrawn* |
| Assessment → Change, Article, CI | Evidence of implementation | REF-08 | *withdrawn* |
| Assessment → Assessment | Previous assessment of the same framework and the same perimeter | REF-12 | *withdrawn* |

## 8. Console and indicators

Console: the assessments against imported frameworks appear with those of NIS 2 in My
work (open, which I own) and in Overdue reviews (to renew, NIS-16) *withdrawn*.

| Indicator | Calculation | Status |
|---|---|---|
| Overall score and per domain | REF-09 | *withdrawn* |
| Level reached and progress of the next level | REF-10 | *withdrawn* |
| Gaps | REF-11 | *withdrawn* |
| Change between two assessments | REF-12, REF-15 | *withdrawn* |

### Interface

- **Settings › Configuration › Frameworks**, "Imported" tab (Admin; the "NIS 2
  framework" entry becomes "Frameworks", tabs NIS 2 and Imported, [ADR-0027](../../decisions/adr-0027-navigation-in-workspaces.md)): versions per framework with their
  status and the number of assessments; import wizard (file, columns and preview,
  record, scale and attestation, report); publish, retire, delete; scale
  changeable as long as no assessment targets the version.
- **Compliance › Assessments**: the shared register of assessments (ADR-0025, point 5),
  filterable by framework; creation (title, perimeter, published
  version); viewing of the published frameworks.
- **Record** of an assessment: Information · **Questionnaire** · **Summary** ·
  Comparison · Links · Attachments.
  - *Questionnaire*: controls grouped by domain (collapsible blocks), level and expected
    evidence shown, filter by level; answer through the values of the scale or "not
    applicable"; read-only if the assessment is validated.
  - *Summary*: overall score, level reached and progress, coverage, scores and
    levels per domain, sorted gaps with "Create an improvement action";
    terms of use of the framework at the bottom.

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/frameworks`, `GET /api/frameworks/{id}` | User | Published and retired versions (drafts for the Admin), with controls and scale (REF-14) |
| `POST /api/frameworks/import/preview` (file) | Admin | Headers, first 20 rows, suggested mapping (REF-01); nothing is saved |
| `POST /api/frameworks/import` (file, mapping, record, scale, attestation) | Admin | Creates the version as a Draft (201); 400 with the report (REF-02); 409 if the version exists (REF-03) |
| `PUT /api/frameworks/{id}` | Admin | Record, scale (409 if an assessment targets the version), publication, retirement (REF-03 to REF-05) |
| `DELETE /api/frameworks/{id}` | Admin | Deletion of a draft or of a retired version without assessment (409 otherwise) |
| `POST /api/assessments` (`frameworkId`) and routes of the record | Manager, User | As for NIS 2 ([§ 9](nis2-compliance.md#9-api)): questionnaire, answers (`controlId`, `scaleLabel`), score and level, comparison, export, improvement actions (`identifier`) |

## 10. Acceptance scenarios

- **REF-02** — *Given* a CSV two rows of which carry the identifier "GV.1" and a
  third the level "2.5", *when* the Admin imports it, *then* 400, the report cites
  the three rows with their reason and no control is saved.
- **REF-04** — *Given* a scale "Yes" 1, "Partly" 0.4, *when* the Admin
  saves it, *then* 400 (no value of weight 0); *given* an assessment that
  targets the version, *when* they change the scale, *then* 409.
- **REF-05** — *Given* a Draft version, *when* a Manager creates an
  assessment that targets it, *then* 400; published, the assessment is created; retired, 400
  again, and the existing assessments stay viewable.
- **REF-09** — *Given* the default scale and four answers "Implemented",
  "Partial", "Not implemented" and "not applicable", *then* the score is 50.0 %
  (1.5 / 3).
- **REF-10** — *Given* controls A and B of level 1, C and D of level 2, E of
  level 3, *when* A is "Implemented", B justified "not applicable", C "Implemented",
  D "Partial" and E "Implemented", *then* the level reached is 1, the progress of
  level 2 is 50 % and the score 87.5 %.
- **REF-11** — *Given* control D scored "Partial", *when* a Manager creates the improvement
  action, *then* an AMI at step 2, priority Medium, is created and linked; a
  second request returns 409 with the existing reference.
- **REF-12** — *Given* two validated assessments of the same perimeter on the 2025 and
  2026 versions of a framework, the second of which adds the control "GV.9", *then* the
  comparison matches the common controls by identifier and lists "GV.9" separately.
