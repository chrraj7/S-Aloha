# 2026-12-01 — F15: two fixes seen in the screenshots (record tabs, help while typing)

<sub>[← Archives](../readme.md)</sub>

- **What** (1): base rule `[hidden] { display: none !important; }` in `styles.css`. On a
  record that has a context column (similar cases of a problem, triage suggestions of an
  incident…), the blocks of the Information tab are hidden again when another tab
  is open.
- **What** (2): in the report form of an incident in two columns (step 3c), the triage
  suggestions (category, service, impact) move to the top of the “Help while typing” column, before
  the similar cases.
- **Why** (1): seen on the trial environment while redoing the screenshots (#455). Since the
  target record (step 6), the Information tab stays mounted and is hidden by the
  `hidden` attribute, but the grid `.record-layout.has-aside { display: grid }` prevailed over it:
  “Root cause analysis” or “Corrective actions” of a problem first showed
  the description, the classification and the similar cases, and the requested tab below.
- **Why** (2): seen on the same screenshot of assisted triage while typing: three similar cases
  and their resolution pushed the suggestions 1,400 px from the top of the page, far from the
  fields they fill, against the intention of finding 51.
- **Proof**: `RecordDetail.cible.test.jsx` (finding 50: information hidden on another
  tab, and rule present in the sheet), red without the rule. jsdom hides any element
  `hidden` whatever the CSS (`grid` then `none` in a disposable trial): the defect is
  checked in Chromium, where the same `hidden` block rendered `grid` with the sheet of `main` and
  `none` with the rule. `RecordList.f15.test.jsx` (findings 16, 51): order of the help
  column, red before the change. Complete Vitest suite (367) and build green.
- **Files**: `frontend/src/styles.css`, `frontend/src/core/components/RecordList.jsx`,
  `RecordDetail.cible.test.jsx`, `RecordList.f15.test.jsx`
- **Documentation**: `docs/reference/frontend.md` (§ Routes, common register; § Target navigation, protected input)
- **Commit**: fixes to steps 3c and 6 of F15
