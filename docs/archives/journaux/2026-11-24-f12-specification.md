# 2026-11-24 — F12 specified: assessments against imported frameworks (REF-01 to REF-15, ADR-0025)

<sub>[← Archives](../readme.md)</sub>

- **What**: specification of the practice “Assessments against imported frameworks”, on
  the practices' template, 15 rules in batch 3: CSV import by the Admin with mapping of the
  columns and preview (REF-01), all-or-nothing checks (REF-02), record and attestation of the right
  of use (REF-03), weighted scale of 2 to 6 values (REF-04), statuses Draft, Published,
  Withdrawn (REF-05), versions matched by identifier (REF-06), assessments in the register
  and the life cycle of NIS 2, frozen version (REF-07, REF-08), score (REF-09), level reached
  by the cumulative rule of maturity models and progress towards the next level (REF-10),
  gaps and improvement actions (REF-11), comparison (REF-12), export (REF-13),
  consultation (REF-14), reporting (REF-15). ADR-0025, **proposed**: nothing of the framework
  in the repository, format, scale and levels set at import.
- **Why**: F12 was “to be specified first (import format, scale, computation of the
  levels)”; specification requested by the maintainer on 2026-11-24.
- **Proof**: figures of the scenarios recomputed (REF-09: 50.0 %; REF-10:
  level 1, progress 50 %, score 87.5 %); `scripts/check-docs.py` without problems.
- **Files**: —
- **Documentation**: `docs/reference/practices/imported-framework-assessments.md` (new),
  `docs/decisions/adr-0025-imported-compliance-frameworks.md` (new),
  `docs/decisions/readme.md`, `docs/reference/business-rules.md` (REF prefix),
  `docs/reference/practices/readme.md` (summary: 15 🔜 in batch 3), `docs/action-plan.md`
  (F12 specified, next session)
- **Settled from the action plan**: the specification of F12; the confirmation of the points of
  ADR-0025 by the maintainer remains, then the implementation.
- **Commit**: F12
