# 🛡️ NIS 2 compliance

> ITIL practice *Information security management*, applied to assessing
> compliance with the NIS 2 directive. Code: `backend/Modules/ComplianceAssessment`,
> `frontend/src/modules/compliance-assessment`. Rule prefix: **NIS**. Common core and
> conventions (✅ / 🔜, batches): [business rules](../business-rules.md).

<sub>[← Business rules](../business-rules.md) · [All practices](readme.md)</sub>

## 1. Purpose and scope

*ITIL purpose (information security management): protect the information needed by
the organisation to conduct its business, by understanding and managing risks
to its confidentiality, integrity and availability.*

The practice measures the **compliance of a perimeter** (an organisation, an entity, a
system) with the requirements of the **NIS 2** directive, as set out by ANSSI in the
**French Cyber Framework (ReCyF)**: 20 security objectives spread over four pillars
(Governance, Protection, Defence, Resilience), 152 requirements. An **assessment** scores
each applicable requirement, calculates the scores and the maturity, lists the gaps and
feeds the **continual improvement** register.

**Framework**: ReCyF v2.5 of 17/03/2026, marked "working version" by ANSSI, labelled “ReCyF v2.5
of 17/03/2026 (working version)” in this edition, whose built-in structure is in English (objective titles,
pillars and themes translated; requirement codes unchanged). The
repository contains only its **structure** (numbers, objective titles, pillars, requirement
codes, themes, targets, ISO 27002 control numbers); the **text** of the
requirements is **imported by the administrator** from ANSSI's document: its
commercial reuse requires authorisation, which is incompatible with the AGPLv3
([ADR-0012](../../decisions/adr-0012-nis2-framework-versioned-structure-imported-text.md)).
The mappings to the **ISO/IEC 27002:2022** controls are those of the **mapping
table published by ANSSI** (ReCyF ↔ ISO/IEC 27001, 27002 and 27005, portal
[MesServicesCyber](https://messervices.cyber.gouv.fr)); only the control **numbers**
appear, without their titles, which are protected by ISO's copyright.

**Configurable framework** (decision of 2026-12-05,
[ADR-0028](../../decisions/adr-0028-configurable-nis2-framework.md)): the embedded structure
remains the default framework; the Admin can import a **complete structure**
(CSV or XLSX), which replaces it as the version in force, and give each requirement a
**level**: the maturity is then calculated by levels, no longer by score thresholds
(NIS-26 to NIS-28).

Out of scope: notifying incidents to the authorities, detailed risk
analysis, certification.

## 2. Roles and rights

| ITIL role | Application role | Responsibilities |
|---|---|---|
| Security / compliance officer | Manager | Creates and drives the assessments, validates them, reopens them |
| Contributor | User | Answers the requirements of their area |
| Administrator | Admin | Imports the text or the structure of the framework, sets the requirements' levels, deletes |

| Action | User | Manager | Admin | Status |
|---|---|---|---|---|
| View the framework and the assessments | ✔ | ✔ | ✔ | ✅ NIS-20 |
| Answer a requirement (score or not applicable) | ✔ | ✔ | ✔ | ✅ NIS-04 |
| Create, change, validate, reopen an assessment | ✘ | ✔ | ✔ | ✅ NIS-02 |
| Create an improvement action from a gap | ✘ | ✔ | ✔ | ✅ NIS-15 |
| Import the text of the requirements | ✘ | ✘ | ✔ | ✅ NIS-21 |
| Import or export the structure, go back to the embedded structure | ✘ | ✘ | ✔ | ✅ NIS-26 |
| Set the level of a requirement | ✘ | ✘ | ✔ | ✅ NIS-27 |
| Delete an assessment | ✘ | ✘ | ✔ | ✅ NIS-02 |

## 3. Data

### Framework (embedded structure)

Files `backend/Modules/ComplianceAssessment/Referential/objectives.csv` and
`requirements.csv`, resources embedded in the API, in English; the database is **aligned with them at each
start-up**. An assessment recorded under the French label of the same version takes the English one
(`EnglishReferentialVersion` migration).

| Object | Fields | Status |
|---|---|---|
| Objective (`SecurityObjectives`) | Number (1 to 20), title, pillar: Governance (6), Protection (9), Defence (2), Resilience (3) | ✅ |
| Requirement (`SecurityRequirements`) | Code (e.g. `5.B.4-EI/EE`), objective, theme, targets (`ForImportant`, `ForEssential`), numbers of the corresponding ISO 27002 controls according to ANSSI's table (separated by spaces), order, **imported text** and import date | ✅ |
| Requirement: `Level` | Level of the requirement, 2 to 5, empty by default (NIS-27) | ✅ |
| Requirement: `Retired` | Absent from the structure in force: kept in the database (answers may refer to it), no longer offered to non-validated assessments, no longer answered (400) (NIS-22, NIS-26) | ✅ |
| Version in force (`ReferentialStates`, one row) | Structure imported or not, label of the version in force, author and date of the import, embedded version known at the import (NIS-22, NIS-26) | ✅ |

Targets: 76 "EI/EE" requirements (important and essential entities) and 76
"EE" requirements (essential entities only); 130 requirements carry at least one ISO control.
The objective titles and themes are those of the ReCyF, in French.

### Assessment (`Assessments`, `EVA-YYYY-NNNN`)

Common fields (reference, title, description = assessed perimeter, status, AD owner,
creator, dates): [common core](../business-rules.md#5-rules-shared-by-the-practices).

| Field | Type | Mand. | Values / rule | Status |
|---|---|---|---|---|
| `EntityCategory` | text 30 | ✔ | Important entity, Essential entity | ✅ |
| `Status` | text 30 | auto | Draft, In progress, Validated | ✅ |
| `ValidatedBy`, `ValidatedAt` | text, date | auto | Validation (SOC-08) | ✅ |
| `ReferentialVersion` | text 100 | auto | Version of the framework assessed (the one in force at creation, then at each reopening) | ✅ NIS-18 |
| `FrozenRequirementsJson` | text (JSON) | auto | Applicable requirements frozen at validation (code, objective, pillar, theme, level NIS-27); cleared on reopening; not exposed by the API | ✅ NIS-18 |
| `NextAssessmentDate` | date | | Next assessment: 12 months after validation if empty; stays changeable on a validated assessment | ✅ NIS-16 |

### Answer (`AssessmentResponses`)

| Field | Type | Rule | Status |
|---|---|---|---|
| `RequirementId` | link | Requirement applicable to the category | ✅ |
| `Score` | integer | 0 (absent) to 3 (mastered); empty if not applicable | ✅ |
| `NotApplicable` | boolean | Requires a justification at validation | ✅ |
| `Justification` | text | | ✅ |
| `UpdatedBy`, `UpdatedAt` | | Last respondent | ✅ |
| Evidence (`AssessmentEvidences`) | links | Records designated by their reference (change, article, CI…): type, identifier, copied reference and title, author, date; the same evidence once per requirement; deleted with the assessment; calculated evidence of the discovery (NIS-25): type `discovery`, without a target, frozen content (`Content`), one per answer; calculated evidence of resilience ([CAR-19](../mapping-and-resilience.md#34-nis-2-and-steering)): type `resilience`, likewise | ✅ NIS-08, NIS-25 (attachments: on the assessment, SOC-25; per answer 🔜) |

## 4. Life cycle

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Draft : Manager
    Draft --> InProgress : 1st answer (auto)
    InProgress --> Validated : all answers, N/A justified
    Validated --> InProgress : reopening (Manager)
    InProgress : In progress
```

| From → To | Who | Conditions (400 otherwise) | Effects | Status |
|---|---|---|---|---|
| — → Draft | Manager | Title, entity category | Reference | ✅ |
| Draft → In progress | Auto | First answer recorded | | ✅ NIS-03 |
| In progress → Validated | Manager | All applicable requirements have an answer; every "not applicable" is justified | `ValidatedAt`, `ValidatedBy`; answers and fields frozen | ✅ NIS-05, NIS-06 |
| Validated → In progress | Manager | | Validation cleared | ✅ NIS-07 |

## 5. Business rules

| ID | Rule | Status | Batch |
|---|---|---|---|
| NIS-01 | The **entity category** filters the applicable requirements: *Important entity* → "EI/EE" requirements; *Essential entity* → all | ✅ | |
| NIS-02 | Create, change, validate, reopen: Manager or Admin; delete: Admin. Reference `EVA-YYYY-NNNN`, statuses Draft → In progress → Validated | ✅ | |
| NIS-03 | The **first answer** moves the assessment from Draft to In progress | ✅ | |
| NIS-04 | Any role answers an **applicable** requirement: score 0 to 3, or "not applicable" with a justification; a requirement not applicable to the category ⇒ 400 | ✅ | |
| NIS-05 | **Validation** only if all applicable requirements have an answer and every "not applicable" is justified (400 with the number missing) | ✅ | |
| NIS-06 | A **validated assessment is frozen**: its answers and fields can no longer be changed (400) | ✅ | |
| NIS-07 | Only a manager **reopens** it (status In progress), which clears the validation | ✅ | |
| NIS-08 | **Evidence**: each answer can carry links to records (change, article, CI) and attachments (SOC-25) | ✅ (links: any role, as long as the assessment is not validated; in the questionnaire and the export; an evidence whose target is in a perimeter the reader does not see counts, but it is served masked, "Record in another perimeter", without reference or link, and cannot be removed, PER-08) / ✅ (attachments of the assessment, "Attachments" tab, SOC-25) / 🔜 (attachment specific to an answer) | |
| NIS-09 | **Comparison** of two assessments of the same perimeter: change in the scores per requirement, theme, objective and pillar | ✅ ("Comparison" tab, by default with the perimeter's last validated assessment; 400 between two perimeters) | |
| NIS-16 | **Periodic review**: a validated assessment carries the date of the next assessment (12 months by default); when it falls due, a follow-up to the owner (console, Follow-ups) | ✅ (notification to the owner, periodic sweep; managers' console, Overdue reviews "To renew") | |
| NIS-17 | **Export** of the summary (CSV: requirement, score, justification, gap, linked action) for auditors | ✅ ("Export the summary (CSV)" button; one row per assessed requirement, objective, pillar, theme, non-applicability and action status included; ";" and UTF-8 BOM) | |
| NIS-18 | An assessment records the **version of the framework** assessed; a new embedded version does not change a validated assessment: at validation, its applicable requirements (code, objective, pillar, theme) are frozen, and its questionnaire, its score and the reporting summary (REP-40) use them; reopening it realigns it with the version in force. Assessments validated before the rule are frozen at start-up, before the alignment of the embedded structure | ✅ | |
| NIS-25 | **Calculated evidence of the discovery**: on a requirement of the themes “IS inventory”, “Information systems mapping” or “Operational and security maintenance” (objectives 1 and 5; their French names, « Recensement des SI », « Cartographie des systèmes d'information » and « Maintien en condition opérationnelle et de sécurité », in an imported structure), "Attach the state of discovery" adds to the answer an evidence **frozen at its date**, calculated within the assessment's perimeter: CIs by type, staging assets reconciled, to reconcile and in conflict, unknown assets ([CFG-42](service-configuration-management.md#5-business-rules)), assets past or near end of support (CFG-47), last successful scan per scan type, active and silent nomadic agents (CFG-62). Only one per answer: attaching it again replaces it. Like the other evidence (NIS-08), as long as the assessment is not validated; in the questionnaire and the export (NIS-17). Requirement of another theme: 400 | ✅ (2026-12-07: content frozen in `AssessmentEvidences.Content`, dated summary as title, expandable detail in the questionnaire, dated title in the export; themes recognised by their name, accents, case and apostrophes ignored) | 3 |

### Framework

| ID | Rule | Status | Batch |
|---|---|---|---|
| NIS-20 | Any role views the framework (objectives, requirements, structure and imported text) | ✅ | |
| NIS-21 | **Import of the text** reserved for the Admin (Settings section): CSV separated by `;` or `,`, with an identifier column ("Reference", "Référence" or "Code") and a text column ("Content", "Contenu", "Text" or "Texte"); BOM and multi-line fields accepted; report: requirements updated, unchanged, unknown codes, requirements still without text | ✅ | |
| NIS-22 | The **alignment at start-up** adds what is missing, updates theme, targets and ISO controls, **never overwrites the imported text**, and keeps in the database a requirement removed from the structure (answers may refer to it), marked retired: it is no longer offered to non-validated assessments. It does not touch the levels (NIS-27). Once an imported structure is in force (NIS-26), it no longer changes it: an embedded version more recent than the one known at the import is only flagged to the Admin (Settings), who can go back to it | ✅ | |
| NIS-26 | **Import of the structure** reserved for the Admin (Settings › NIS 2 framework): CSV (separator `;` or `,`, UTF-8 with or without BOM, multi-line fields) or **XLSX** workbook (first sheet), 5 MiB and 2,000 requirements at most. One row per requirement, columns recognised by their name — those of the export, or their French names (ANSSI structure, French edition): code ("Code" or "Reference", mandatory, unique), number and title of the objective ("Objective", "Objective title"; "Objectif", "Titre de l'objectif"), pillar ("Pillar" or "Pilier": Governance, Protection, Defence, Resilience; "Gouvernance", "Défense" and "Résilience" are read as these), theme ("Theme" or "Thématique"), targets ("Targets" or "Cibles": "EI/EE" or "EE"), ISO controls ("ISO controls" or "Mesures ISO", numbers separated by spaces), text ("Text", "Content", "Texte" or "Contenu", optional), level ("Level" or "Niveau", optional, NIS-27). The Admin names the version (new label, e.g. "ReCyF 2.6": already in force, embedded or assessed by an assessment ⇒ 409) and sees a preview before saving (report and first 20 requirements). **All or nothing**: a faulty row (empty or duplicate code, objective without a title or with a title that differs from one row to another, unknown pillar or target, level out of bounds) refuses the file, and the report points to each row. Saving aligns the database as in NIS-22 (adds, updates, keeps in the database the requirement absent from the file, retired from the structure in force; the text is replaced only if the file carries one) and makes the imported version the **version in force**; the assessments follow NIS-18. The Admin **exports** the structure in force (CSV, same columns, text and levels included) to change and re-import it, and can **go back to the embedded structure**, realigned at once. Without a Level column, the levels in place are kept; a retired requirement can no longer be answered (400). The workbook is read without a library (first sheet, shared or inline strings, numbers; XML without DTD or external entity); an exported cell that starts with = + - @ carries an apostrophe, removed on re-reading | ✅ | 3 |
| NIS-27 | **Level of a requirement**: 2 *Managed*, 3 *Defined*, 4 *Controlled and measured* or 5 *Optimised* (scale of NIS-12; 1 *Initial* is the floor, without a requirement), or empty. The Admin sets it requirement by requirement in Settings, or through the import (NIS-26); the embedded structure gives none, as the ReCyF does not define any. A changed level applies to non-validated assessments; a validated assessment keeps the levels frozen with its requirements (NIS-18) | ✅ | 3 |
| NIS-23 | The requirements **still without text** are flagged to the Admin (console, Follow-ups: number of requirements without text, link to the import) as long as the import is not complete | ✅ | 2 |

## 6. Deadlines, calculations and alerts

| ID | Rule | Status | Batch |
|---|---|---|---|
| NIS-10 | **Score** (%) = Σ scores / (3 × number of scored answers) × 100, rounded to one decimal; "not applicable" and unanswered requirements excluded. Same formula per theme, objective, pillar and overall: each requirement weighs the same | ✅ | |
| NIS-11 | **Empty** score (null) if there is no scored answer | ✅ | |
| NIS-12 | **Maturity** (scale inspired by CMMI): 1 *Initial* < 25 %; 2 *Managed* ≥ 25 %; 3 *Defined* ≥ 50 %; 4 *Controlled and measured* ≥ 75 %; 5 *Optimised* ≥ 90 %; by levels when all applicable requirements have one (NIS-28) | ✅ | |
| NIS-28 | **Maturity by levels**: when all applicable requirements of an assessment have a level (NIS-27), the maturity is the highest level N for which all applicable requirements of a level lower than or equal to N are scored **3** (justified "not applicable" excluded); no level 2 held: 1 *Initial*. A single assessed requirement without a level: the maturity follows the thresholds (NIS-12); if part of the requirements have a level, the summary gives the number of requirements without a level. The summary, the export (NIS-17) and the reporting (REP-40) state the rule applied | ✅ | 3 |
| NIS-13 | **Gap** of a requirement = 3 − score; the list of gaps is sorted by decreasing gap | ✅ | |
| NIS-14 | The summary shows, for each gap, the linked **improvement action** and its status (treatment plan) | ✅ | |
| NIS-15 | **Create an improvement action** from a gap: AMI record (step 2, priority High if score ≤ 1, otherwise Medium; baseline = score, target 3/3) linked to the assessment; only one per requirement (409 otherwise, with the existing reference, withheld if the action is in a perimeter the caller does not see: [PER-08](../perimeters.md)); refused without a scored gap (400) | ✅ | |
| NIS-24 | Notifications (SOC-21): assessment created → owner; validation or reopening → owner and contributors | ✅ | |

## 7. Links with other practices

| Link | Direction | Rule | Status |
|---|---|---|---|
| Assessment → Improvement | Treatment of a gap | NIS-15, [CSI-10](continual-improvement.md) | ✅ |
| Assessment → Change, Article, CI | Evidence of implementation | NIS-08 | ✅ (evidence of an answer, or manual link of the assessment) |
| Discovery → Assessment | State of discovery attached as evidence (inventory, mapping, operational maintenance) | NIS-25, [CFG-42, CFG-47, CFG-62](service-configuration-management.md#5-business-rules) | ✅ |
| Mapping → Assessment | State of resilience attached as evidence (mapping, business continuity and recovery, exercises and tests): mapped services, continuity targets, critical components, restoration tests | [CAR-19](../mapping-and-resilience.md#34-nis-2-and-steering) | ✅ |
| Assessment → Assessment | Previous assessment of the same perimeter | NIS-09 | ✅ (comparison, no link to create) |
| Cyber incident → Regulatory notification | NIS 2 notification obligation (Art. 23) | [DRG-01](regulatory-notifications.md), [INC-41](incident-management.md) | ✅ (the qualification opens a notification linked to the incident) |

## 8. Console and indicators

Console: assessments to renew (Overdue reviews, managers, NIS-16) ✅. My open
assessments (My work: those I own, directly or through a group, in
Draft or In progress) ✅. Framework text incomplete (Follow-ups, Admin, NIS-23) ✅.

| Indicator | Calculation | Status |
|---|---|---|
| Overall score, per pillar, objective, theme | NIS-10 | ✅ (assessment summary) |
| Maturity level | NIS-12; by levels, NIS-28 | ✅ |
| Gaps | NIS-13 | ✅ |
| Change between two assessments | NIS-09 | ✅ NIS-30 ([REP-45](../reporting.md#7-compliance-and-metrics)) |
| Gaps treated | Gaps with an improvement action / gaps | ✅ NIS-31 (REP-45) |

### Interface

- **Register** of assessments: **Compliance › Assessments** workspace (outside the
  ITIL practices, [frontend § Target navigation](../frontend.md#target-navigation)); the page
  carries the menu's title, "Assessments".
- **Record**: Information · **Questionnaire** · **Summary** · Links.
  - *Questionnaire*: applicable requirements grouped by objective (collapsible blocks, several
    open at once, "Expand all"); progress; "Unanswered only" and "Next unanswered
    requirement", which opens its objective and places the cursor there;
    score or "not applicable" saved on entry, justification saved on
    leaving the field; read-only if the assessment is validated. As long as the text of a
    requirement is not imported, it is shown by its identifier and its ISO controls, with
    a message that points to the import (Settings).
  - *Summary*: overall score, maturity (and its rule, levels or thresholds, NIS-28; number of requirements without a level when part of them have one), coverage (answers / applicable requirements),
    scores per pillar and per objective (one block per objective; without an answer, "Not assessed
    yet", without a bar), sorted gaps with the button
    "Create an improvement action", replaced by the link to the AMI once created.
- **Settings › NIS 2 framework** (Admin): embedded structure and import of the text;
  version in force, import (check, then save) and export of the structure, return to
  the embedded structure, level of each requirement (NIS-26, NIS-27).

## 9. API

| Route | Policy | Role |
|---|---|---|
| `GET /api/assessments` (filters `status`, `q`, `owner`), `GET /api/assessments/{id}` | User | Register, record |
| `POST /api/assessments`, `PUT /api/assessments/{id}` | Manager | Creation, change, validation, reopening |
| `DELETE /api/assessments/{id}` | Admin | Deletion |
| `GET /api/assessments/{id}/questionnaire` | User | Assessed requirements (frozen if validated) and answers; `referentialVersion`, `currentReferentialVersion`, `frozen` (NIS-18) |
| `PUT /api/assessments/{id}/responses/{requirementId}` | User | Answer to a requirement |
| `GET /api/assessments/{id}/score` | User | Scores, maturity and its rule (`maturityRule`: Levels or Thresholds, `withoutLevel`, NIS-28), gaps and their improvement action (`action`: id, reference, status — NIS-14; `hidden` without a reference for an action in another perimeter, PER-08) |
| `POST /api/assessments/{id}/responses/{requirementId}/evidence` (`{ reference }`), `DELETE /api/assessments/{id}/evidence/{evidenceId}` | User | Evidence of an answer (NIS-08); 400 if the assessment is validated; 404 to remove a masked evidence (PER-08) |
| `POST /api/assessments/{id}/responses/{requirementId}/discovery-evidence` | User | Calculated evidence of the discovery, frozen at its date (NIS-25); 400 outside the targeted themes or if the assessment is validated |
| `POST /api/assessments/{id}/responses/{requirementId}/resilience-evidence` | User | Calculated evidence of resilience, frozen at its date ([CAR-19](../mapping-and-resilience.md#34-nis-2-and-steering)); 400 outside the themes “Information systems mapping”, “Business continuity and recovery” and “Exercises, tests and drills” (or their French names in an imported structure), or if the assessment is validated |
| `GET /api/assessments/{id}/compare/{otherId}` | User | Comparison with an assessment of the same perimeter (NIS-09): overall, pillars, objectives, themes (current, other, change) and requirements whose answer differs |
| `GET /api/assessments/{id}/export` | User | Rows of the export for auditors: one per assessed requirement (NIS-17); the interface turns them into the CSV |
| `POST /api/assessments/{id}/improvements` (`{ code }`) | Manager | Improvement action from a gap |
| `GET /api/compliance/referential` | User | Framework in force (version, source, more recent embedded structure, objectives and non-retired requirements, levels) |
| `POST /api/compliance/referential/import` | Admin | Import of the text of the requirements |
| `POST /api/compliance/referential/structure` (`{ fileName, content }` in base64, `version`, `preview`), `GET …/structure/export`, `POST …/structure/embedded` | Admin | Import of the structure (CSV or XLSX; 400 with the refused rows, 409 label already used), export of the structure in force (`{ version, csv }`), return to the embedded structure (NIS-26) |
| `PUT /api/compliance/referential/requirements/{id}/level` (`{ level }`, 2 to 5 or `null`) | Admin | Level of a requirement in force (NIS-27) |

Inter-practice link type: `assessment` (prefix `EVA`).

## 10. Acceptance scenarios

- **NIS-01** — *Given* an assessment of an important entity, *then* the questionnaire contains the 76 "EI/EE" requirements; of an essential entity, all 152.
- **NIS-03** — *Given* a Draft assessment, *when* a User scores a requirement, *then* it moves to In progress.
- **NIS-04** — *Given* an assessment of an important entity, *when* an "EE" requirement is answered, *then* 400.
- **NIS-05** — *Given* an assessment with one unanswered requirement, *when* a Manager validates it, *then* 400 "Validation impossible: 1 applicable requirement(s) without an answer."; with a "not applicable" without a justification, 400.
- **NIS-06 / NIS-07** — *Given* a Validated assessment, *when* an answer is changed, *then* 400; a Manager reopens it, it goes back to In progress and `ValidatedAt` is empty.
- **NIS-10** — *Given* three answers scored 3, 2 and 0 and one "not applicable", *then* the score is 55.6 % (5 / 9) and the maturity 3 *Defined*.
- **NIS-15** — *Given* a requirement scored 1, *when* a Manager creates the improvement action, *then* an AMI at step 2, priority High, is created and linked; a second request for the same requirement returns 409 with the existing reference.
- **NIS-21** — *Given* a CSV with the columns "Code" and "Texte", one row with an unknown code and a text over two lines, *when* the Admin imports it, *then* the report cites the unknown code and the multi-line text is kept.
- **NIS-26** — *Given* an XLSX workbook one row of which carries the pillar "Detection", *when* the Admin imports it, *then* nothing is saved and the report points to the row; corrected and imported as "ReCyF 2.6", it becomes the version in force, a validated assessment keeps its frozen requirements, and a restart does not change it.
- **NIS-28** — *Given* an assessment all of whose applicable requirements have a level, those of level 2 scored 3 and one of level 3 scored 2, *then* the maturity is 2 *Managed*; one applicable requirement without a level, and the maturity follows the thresholds (NIS-12), the summary flagging it.
- **NIS-25** — *Given* an In progress assessment of the "Head office" perimeter and the requirement `5.B.2-EI/EE`, *when* a User attaches the state of discovery, *then* an evidence dated today gives the number of unknown assets and of assets at end of support of the "Head office" perimeter only; attached again the next day, it replaces the first; on the requirement `10.A.1-EI/EE`, 400.
