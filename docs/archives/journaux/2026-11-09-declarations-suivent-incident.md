# 2026-11-09 — DRG-01: regulatory notifications follow their moved incident

<sub>[← Archives](../readme.md)</sub>

- **What**: when an incident changes perimeter (`PUT /api/incidents/{id}`, PER-07),
  its regulatory notifications take the new perimeter in the same save;
  `PUT /api/regulatory-notifications/{id}` refuses (400) to move a notification outside the
  perimeter of its incident (the DRG-01 validation read the perimeter from before the
  move).
- **Why**: reading notifications filters on the perimeter copied into each one; it
  remained the one from before the incident's move, as for alerts before
  SOC-23 (PER-05).
- **Files**: `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `backend/Modules/RegulatoryNotifications/Controllers/RegulatoryNotificationsController.cs`,
  `tests/SAloha.Api.Tests/PerimeterRightsTests.cs`
- **Documentation**: regulatory notifications specification (DRG-01)
- **Commit**: DRG-01, notifications of a moved incident
