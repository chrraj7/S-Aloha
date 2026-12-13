# 2026-11-11 — SOC-23: the alerts of a notification follow the moved incident

<sub>[← Archives](../readme.md)</sub>

- **What**: when an incident changes perimeter, its regulatory notifications follow it
  (DRG-01) and now the alerts of those notifications too (“Regulatory
  notification created”, DRG-13 reminders), in the same save. The managers of the
  new perimeter read them in the bell and the emails; those of the old one no longer do.
- **Why**: SOC-23 wants a record's alerts to follow it when it
  changes perimeter; `RecordController.Update` only moved those of the incident.
- **Checked**: the test `SOC_23_DRG_13_les_notifications_d_une_declaration_suivent_l_incident_deplace`
  fails without the fix (the old manager still reads the alert) and passes with it;
  tests `SOC_23`, `PER_07` and `DRG` green.
- **Files**: `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `tests/SAloha.Api.Tests/NotificationsTests.cs`
- **Documentation**: regulatory notifications specification (DRG-01)
- **Commit**: SOC-23, alerts of the notifications
