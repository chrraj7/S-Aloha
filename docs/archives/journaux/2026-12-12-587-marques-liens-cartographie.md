# 2026-12-12 — Service mapping: two link tables still said 🔜

<sub>[← Archives](../readme.md)</sub>

- **What**: the "CI → Service mapping" (configuration management) and "Service → Service mapping" (service level
  management) links move to ✅. The 21 CAR rules have been done since 2026-12-09, and these links exist: map
  and rebuild of a service (`GET /api/services/{id}/map`, `GET /api/services/{id}/reconstruction`,
  `backend/Modules/ServiceLevelManagement/Controllers/ServicesController.cs`), map of a CI, "Service mapping" and
  "Rebuild" tabs. The "Discovery → Continual improvement" link stays 🔜: it is not done.
- **Why**: a wrong 🔜 mark suggests that a function is missing. The summary of the rules does not count these
  link tables: it was right and does not change.
- **Test**: none, only the documentation changes; evidence cited above.
- **Documentation**: `docs/reference/practices/service-configuration-management.md`,
  `docs/reference/practices/service-level-management.md`.
- **Commit**: #587, marks of the service mapping links
