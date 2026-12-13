# 2026-12-12 — Configuration: two F19 🔜 marks that had become wrong

<sub>[← Archives](../readme.md)</sub>

- **What**: in the configuration management reference, service mapping is no longer marked 🔜 (F19 is ✅
  in the action plan, all the CAR rules are ✅), and the CI rebuild record no longer has "tab: 🔜":
  the "Rebuild" tab exists (`frontend/src/modules/service-configuration-management/pages/ConfigurationItemDetail.jsx`,
  `Reconstruction.jsx` component, CAR-15 and CAR-17 ✅ since 2026-12-09).
- **Why**: a wrong 🔜 mark suggests that a function is missing.
- **Test**: none, only the documentation changes; evidence cited above.
- **Documentation**: `docs/reference/practices/service-configuration-management.md`.
- **Commit**: F19, configuration marks
