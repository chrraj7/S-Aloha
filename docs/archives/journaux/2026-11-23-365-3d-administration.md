# 2026-11-23 — Administration page of triage and applied suggestions sent (F14 step 3d, TRI-09, TRI-10, TRI-13)

<sub>[← Archives](../readme.md)</sub>

- **What**:
  - **Administration page**: in Administration › Optional features, triage when
    enabled shows its settings (TRI-13). Each number has its bounds, each suggestion can be
    enabled; they are saved through `PUT /api/admin/features/{clé}/settings` (#386), the
    API's refusal shown. The page also shows the measurement (TRI-10, #388): per field, over 30
    or 90 days, the number of decisions and the shares accepted, corrected, rejected and
    left, and the suggestions pending. A field mostly corrected, still enabled, is
    flagged: switching it off is decided next to it. A missing or failing API call does not take down the
    page.
  - **Entry** (TRI-09): the creation form retains the applied suggestions and
    sends them with the creation, in the `X-S-Aloha-Suggestions` header (`createOptions` of the
    practice). The API counts and records them (#388).
- **Why**: last sub-part of 3d, workstream F14 (#365). With it, TRI-09, TRI-10 and
  TRI-13 are done; all that remains for triage is TRI-12, the calibration, and the state of the index of
  open incidents on the page (3e).
- **Proof**: `TriageSettings.test.jsx` (3 tests: reading, bounds, modification and
  saving, suggestion switched off; API refusal shown; measurement over 30 and 90 days, field
  mostly corrected flagged). In `TriageSuggestions.test.jsx`, the applied suggestions are
  retained and the header is built. They fail on the base (Preuve, interface). Interface
  suite: 213 ✔; build ✔.
- **Files**: `frontend/src/core/pages/admin/TriageSettings.jsx`, `OptionalFeatures.jsx`,
  `frontend/src/modules/incident-management/` (`TriageSuggestions.jsx`, `config.jsx`),
  `frontend/src/core/components/RecordList.jsx`, `frontend/src/api.js`
- **Documentation**: assisted triage (TRI-09, TRI-10, TRI-13 ✅, status notes up to date, § 4),
  optional features (§ 5), interface reference, summary of the practices
  (381 ✅), note `changelog.d/365-3d.md`
- **Commit**: #365
