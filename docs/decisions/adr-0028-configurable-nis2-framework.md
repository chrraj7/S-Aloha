# ADR-0028 — Configurable NIS 2 framework: structure importable as CSV or XLSX, levels per requirement, maturity by levels

<sub>[← Documentation](../readme.md) · [All decisions](readme.md)</sub>

- **Date**: 2026-12-05
- **Status**: accepted
- **Decision-maker**: Leipa

## Context

The [NIS 2 compliance](../reference/practices/nis2-compliance.md) practice assesses a
perimeter against ANSSI's ReCyF. Its **structure** (objectives, pillars, requirements,
themes, targets, ISO control numbers) is embedded in the API and aligned at each
start-up; only its **text** is imported
([ADR-0012](adr-0012-nis2-framework-versioned-structure-imported-text.md)). Two limits
follow from this:

- **The framework follows the pace of S-Aloha's versions.** The ReCyF is a "working
  version": a new version from ANSSI, or an adaptation specific to the organisation
  (requirements added, reworded, targets revised), waits for a version of the software.
- **The maturity is deduced from an average score** (thresholds from 25 to 90 %,
  [NIS-12](../reference/practices/nis2-compliance.md#6-deadlines-calculations-and-alerts)). A
  high average does not prove that a level is held: maturity models require
  all the practices of a level, and those of the lower levels.

Workstream F12 proposed assessing other imported frameworks alongside NIS 2
([ADR-0025](adr-0025-imported-compliance-frameworks.md)). The maintainer set it aside on
2026-12-05: compliance stays centred on NIS 2, made configurable.

## Decision

1. **The embedded structure remains the default framework**: a new installation
   assesses against the ReCyF without importing anything, as today.
2. **The Admin imports a complete structure** (objectives, pillars, requirements, themes,
   targets, ISO controls, text and levels if there are any), as **CSV or XLSX**. The imported
   structure becomes the **version in force**; the alignment at start-up no longer changes it,
   and only flags a more recent embedded version. The Admin exports the structure in
   force to change and re-import it, and can go back to the embedded structure.
3. **Each requirement can carry a level** (2 to 5, the existing maturity scale),
   set by the Admin in the application, requirement by requirement, or through the import.
4. **The maturity is calculated by levels** when all the applicable requirements have one:
   the highest level all of whose applicable requirements, and those of the lower
   levels, are scored at the maximum (3). Otherwise, the thresholds of NIS-12 remain the rule.
5. **The assessments keep their rules**: a validated assessment stays frozen on its
   requirements, levels included; reopening it realigns it with the version in force
   ([NIS-18](../reference/practices/nis2-compliance.md#5-business-rules)).

The specification is in [NIS 2 compliance](../reference/practices/nis2-compliance.md#5-business-rules)
(NIS-22 completed, NIS-26 to NIS-28).

## Consequences

- Nothing new enters the repository: the embedded structure remains that of ADR-0012, and an
  imported structure, text included, is imported under the organisation's responsibility, like the
  text today.
- The XLSX workbook is read without a new library, as the indexing of attachments
  already reads Office Open XML ([RAG-12](../reference/search.md)): first sheet,
  shared strings, text and number cells.
- The ReCyF defines no level: the embedded structure carries none, and its maturity
  stays calculated by thresholds as long as the Admin has not set any.
- The pillars (four) and the targets ("EI/EE", "EE") remain fixed: the filter by
  entity category (NIS-01), the scores per pillar and the reporting depend on them.
- The issue of the NIS 2 labels ([#478](https://github.com/chrraj7/S-Aloha/issues/478)) no longer
  depends on a renaming to "Frameworks": the page keeps its title.

## Alternatives considered

- **Imported frameworks alongside NIS 2** (F12, [ADR-0025](adr-0025-imported-compliance-frameworks.md))
  — set aside by the maintainer on 2026-12-05 in favour of a configurable NIS 2: a single
  assessment model, without a free scale or column mapping at import.
- **Import only, without an embedded structure** — set aside: a new installation would have no
  framework before the import.
- **Levels through the import column only** — set aside: the Admin must be able to set and
  correct them in the application, without going back through a spreadsheet.
- **CSV only** — set aside: organisations keep their frameworks in workbooks, and
  reading XLSX already exists in the code.
