# 2026-12-11 — Common table, first batch

<sub>[← Archives](../readme.md)</sub>

- **What**: a `DataTable` component (`core/components/DataTable.jsx`) describes a table by its
  columns and rows. Twenty-six hand-written tables move to it: reporting (incidents, requests,
  problems, compliance, configuration, assisted features, summary), the Links and History tabs of
  records, inventory, resilience, standard change models, perimeters, users, health, audit log,
  search index, access tokens.
- **Why**: the day's design audit (A22). 61 tables written over the passes: 45 files without
  `scope` on their headers, action columns without a name, the empty cell written "—" here and
  nothing there, tables without a frame. The maintainer asked for the common table before the
  rest of batch 2.
- **Visible effect**: above 640 px, nothing changes. On a phone, these tables take the card per
  row introduced the same day for the registers.
- **Verified** on the laboratory, on seventeen views at 1,440 and 390 px: no page error, no table
  or page wider than the screen, every header with `scope`.
- **Remaining**: about forty tables (network discovery, staging area, CI, service, agreement and
  request records, settings, console, projects, assessments), including those with their own
  structure.
- **Second batch, the same day**: eleven more tables (measurements of assisted triage, assisted
  CMDB and assisted drafting, state of the optional features, change calendar, gaps of an
  assessment, components of a project, rebuild plan of a service, monthly compliance of an
  agreement, notifications of an incident, project progress). In a phone card, the title comes
  under the reference and the status whatever the position of its column. Verified on the
  laboratory on nine views at both widths; the tracking tab of an agreement and the rebuild plan,
  with no data in the laboratory, were not seen filled in.
