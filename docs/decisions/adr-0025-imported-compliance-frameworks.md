# ADR-0025 — Compliance frameworks imported by the organisation: nothing in the repository, columns, scale and levels set at import

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-11-24
- **Status**: rejected on 2026-12-05 — compliance stays centred on NIS 2, made configurable ([ADR-0028](adr-0028-configurable-nis2-framework.md))
- **Decision-maker**: Leipa

## Context

The [NIS 2 compliance](../reference/practices/nis2-compliance.md) practice assesses a
perimeter against a single framework, ANSSI's ReCyF, whose structure is embedded
in the API and whose text is imported by the administrator
([ADR-0012](adr-0012-nis2-framework-versioned-structure-imported-text.md)).
Organisations have other frameworks to follow: the ISO/IEC 27002 controls, a maturity
model such as CR-CMM, an internal policy, a sector-specific framework. Workstream F12
of the [action plan](../action-plan.md) plans to assess them with the same tooling:
questionnaire, evidence, scores, gaps, improvement actions, comparison, export.

Three facts weigh on the design:

- **The contents are not free.** The titles of ISO/IEC 27002 are protected by
  ISO's copyright; CR-CMM is under the CC BY-NC 4.0 licence (free internal use,
  derivative work or resale subject to the written agreement of its authors, checked on
  2026-10-12). None can enter a repository under the AGPLv3
  ([ADR-0006](adr-0006-agplv3-licence.md)), not even their structure.
- **The formats differ.** Each framework arrives as a spreadsheet with its own
  columns: domain or practice, identifier, question, level, expected evidence, in a
  variable order and under variable names.
- **The scales and levels differ.** Some frameworks are scored as
  "implemented, partial, no", others on more values; maturity models
  arrange their controls by level, a level being reached only if all its
  controls and those of the lower levels are held. The NIS 2 threshold score
  ([NIS-12](../reference/practices/nis2-compliance.md#6-deadlines-calculations-and-alerts)) does not
  render this rule.

## Decision

1. **Nothing of the framework enters the repository**, neither text nor structure: the administrator
   imports the whole framework, under the organisation's responsibility, and attests at
   import that it may use it. The repository delivers only the tooling.
2. **The format is set at import, not in the code**: any CSV, whose
   columns the administrator maps to the expected roles (domain, identifier,
   question, and if there are any, level and expected evidence), with a preview before
   saving. An import is **all or nothing**: a faulty row refuses the whole file
   and the report points to it.
3. **The answer scale belongs to the framework**: 2 to 6 values, each with a
   weight from 0 to 1; "not applicable", justified, is always added. The score is the
   average of the weights, as that of NIS 2 is the average of the scores.
4. **The level reached follows the cumulative rule of maturity models**: the highest
   level all of whose applicable controls, and those of the lower levels, are scored at
   a value of weight 1. A framework without levels only has a score.
5. **The assessments share the register and life cycle of NIS 2** (`EVA-YYYY-NNNN`,
   draft, in progress, validated, reopening, evidence, periodic review, perimeters): a
   single register of compliance assessments, with the framework in addition. An assessment
   keeps the imported version it assesses; a new version is handled through a new
   assessment, compared with the previous one by the controls' identifiers.

The specification is [Assessments against imported frameworks](../reference/practices/imported-framework-assessments.md)
(REF rules).

## Consequences

- The repository stays entirely under the AGPLv3; an organisation finds no ready-to-use framework
  there: it imports its own, like the text of the ReCyF.
- The column mapping makes the import accessible without reprocessing the spreadsheet, at the cost
  of a three-step wizard and a row-by-row report.
- The NIS 2 framework keeps its way of working (embedded structure, entity category,
  score out of 3, threshold maturity): the two families coexist in the same register.
- The answers carry the label and the weight of the chosen value: the scale no longer
  changes once an assessment targets the version.

## Alternatives considered

- **Embed frameworks** like the ReCyF structure — set aside: none of the
  targeted frameworks can be reused under the AGPLv3.
- **Impose a CSV format** (fixed column names) — set aside: each organisation
  would have to reprocess its spreadsheet; the column mapping costs one screen.
- **Also import XLSX workbooks** — postponed: a spreadsheet exports to CSV, and reading
  XLSX adds a dependency; to be revisited if feedback asks for it.
- **Level by score threshold**, like the NIS 2 maturity — set aside: a maturity
  model requires all the practices of a level, a high average does not prove it.
- **A separate register** for these assessments — set aside: it would duplicate the life cycle,
  evidence, periodic review, perimeters and console, already kept for NIS 2.

## Points submitted to the maintainer

Proposed here, to be confirmed with the specification: all-or-nothing import (point 2);
strict level rule, weight 1 required (point 4); register shared with NIS 2 and version frozen at
reopening, unlike NIS-18 (point 5); CSV only; caps of the specification
(5 MiB, 2,000 controls, 6 scale values, levels 1 to 9).

## Maintainer's decision — 2026-12-05

**Rejected**: workstream F12 is abandoned. Compliance stays centred on NIS 2, made
configurable: structure importable as CSV or XLSX, levels per requirement set by the Admin,
maturity by levels ([ADR-0028](adr-0028-configurable-nis2-framework.md)). Two ideas
from here carry over: the strict level rule (maximum weight required) and the reading of
XLSX workbooks. Rules REF-01 to REF-15 are withdrawn.
