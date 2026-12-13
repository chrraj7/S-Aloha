# 2026-10-29 — Manager fields of a record according to the role on the perimeter (INC-13, PER-06)

<sub>[← Archives](../readme.md)</sub>

- **What**: `RecordForm` receives from the record (`RecordDetail`) the manager role on the
  record's perimeter, already computed for the status and the lock; the AD role
  remains only the fallback (creation forms, list of perimeters not loaded). The
  `managerOnly` fields of a record thus follow the same rule as the API: “Major
  incident” checkbox, comment on a change's schedule conflict, manager fields
  of a regulatory notification. An interface test covers three cases: AD User
  manager of the incident's perimeter (checkbox enabled), AD User on a perimeter where they are
  User (greyed out), AD Manager who is a mere User of the perimeter (greyed out).
- **Why**: the role per perimeter takes precedence over the AD role (PER-03, ADR-0014 D4); the screen
  greyed out a decision that the API allowed, and the reverse.
- **Files**: `frontend/src/core/components/RecordForm.jsx`,
  `frontend/src/core/components/RecordDetail.jsx`,
  `frontend/src/core/components/RecordDetail.perimeter.test.jsx`
- **Documentation**: CHANGELOG (§ Fixed)
- **Commit**: fix for #208
