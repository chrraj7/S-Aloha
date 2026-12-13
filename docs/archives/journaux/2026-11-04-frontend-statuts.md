# 2026-11-04 — Interface reference: six screens marked 🔜 already delivered

<sub>[← Archives](../readme.md)</sub>

- **What**: in `docs/reference/frontend.md`, six entries move from 🔜 to ✅, with
  the location of the screen: SLA compliance (SLM-20, SLM-21), request catalogue
  (REQ-20), standard change models (CHG-26), freeze periods (CHG-25), CI import
  (CFG-30), service hours (SLM-14).
- **Why**: the rules are ✅ in the reference of the practices and the screens exist —
  `frontend/src/core/pages/reporting/ComplianceTab.jsx:69`,
  `frontend/src/modules/registry.js:45` and `:63`,
  `frontend/src/modules/change-enablement/pages/ChangeSchedule.jsx:21`,
  `frontend/src/modules/service-configuration-management/pages/ConfigurationItems.jsx:24`,
  `frontend/src/modules/service-level-management/config.jsx:17`.
- **Not modified**: the predefined filters of the incident register and the named transition
  buttons stay “✅ / 🔜”, for lack of proof that they are complete.
- **Files**: `docs/reference/frontend.md`
- **Commit**: six screens of the interface marked delivered
