# 2026-12-12 — Common table, last batch

<sub>[← Archives](../readme.md)</sub>

- **What**: twenty more tables go through `DataTable`: corrective actions, staging area
  (assets, proposed relationships), assisted CMDB (analyses, proposals), network discovery
  (six tables), NIS 2 settings (two), language model calls, requirements of a comparison,
  staging asset record (software, comparison with the CMDB), burndown, chart data, counts of
  a perimeter, relationships of a CI. The component gains `head` (header content, for the
  "select all" checkbox) and `headless` (headers reserved for screen readers, for a list that
  reads on its own).
- **Why**: end of the migration requested by the maintainer (design audit of 2026-12-11,
  A22). Of 61 hand-written tables, 58 go through the component.
- **Still hand-written**: an assessment's questionnaire, the scores of a comparison and the
  categories — each row there is a component that carries its own input state.
- **Verified**: interface test suite; on the laboratory, twenty-eight views at 1,440 and
  390 px without a page error or a table wider than the screen. The staging area, the end of
  support dates and the retained keys had no data there: not seen filled in.
