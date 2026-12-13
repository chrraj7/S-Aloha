# 2026-12-01 — Optional features: status table and setting checkboxes (F15)

<sub>[← Archives](../readme.md)</sub>

- **What**: on Administration › Optional features, the status table is no longer
  wrapped in a card and leaves 16 px before the language model card; the checkboxes
  of the settings of assisted triage (“Suggestions offered”) and of the Assisted CMDB (“Tasks
  offered to managers”) are on one line, each next to its label, without the
  browser's frame around the group.
- **Why**: reported by the maintainer on the trial environment. The table of step 5c
  (finding 79) carried its frame inside a card with a 20 px margin: a frame within a frame,
  stuck to the next card. The labels of the checkboxes, without the `check` class, took the style
  of a field label (block) and the checkbox that of a field (full width): each checkbox
  was shown in the middle of the card, above its text.
- **Proof**: `OptionalFeatures.f15.test.jsx` (table outside a card),
  `AssistedCmdbSettings.test.jsx` and `TriageSettings.test.jsx` (checkboxes in a `.check` label),
  red without the fix. Rendering checked in Chromium on the trial environment's page,
  with the fixed sheet and markup. Complete Vitest suite (366) and build green.
- **Files**: `frontend/src/core/pages/admin/OptionalFeatures.jsx`, `AssistedCmdbSettings.jsx`,
  `TriageSettings.jsx` and their tests, `frontend/src/styles.css`
- **Documentation**: `docs/reference/frontend.md` (§ Target navigation, Administration)
- **Commit**: fix to step 5c of F15
