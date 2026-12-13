# 2026-12-12 — Filters: a visible label per field

<sub>[← Archives](../readme.md)</sub>

- **What**: `core/components/FilterField.jsx` places a filter field under its label; the bars of
  the Users, Audit log, Inventory and Service mapping pages and of a record's history use it, in
  the register bar (`.registry-toolbar`). The audit log's "Type" filter is called "Practice",
  like its values; the inventory's one says what it filters depending on the tab ("Governance
  and criticality", "Support and warranty").
- **Why**: design audit of 2026-12-11, batch 6 (A21). These bars had only placeholder texts: a
  list set to "Production" no longer said that it filtered the environment, and service mapping
  stacked five untitled lists on a phone.
- **Rest of batch 6**: the order of a register to write and sorting by header (A25).
