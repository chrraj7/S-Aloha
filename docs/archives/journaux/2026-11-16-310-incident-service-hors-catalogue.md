# 2026-11-16 — SLM-10: an incident's record saved as it is keeps a service outside the catalogue (#310)

<sub>[← Archives](../readme.md)</sub>

- **What**: `PUT /api/incidents/{id}` keeps the saved service label when the body
  carries neither `serviceId` nor `affectedService` and the incident has no catalogue service.
  A label sent (even empty) always replaces it; a catalogue service removed
  (`serviceId` absent) still takes its copied name with it.
- **Why**: an incident's record sends only `serviceId`. On an incident whose service is
  outside the catalogue (SLM-10: “a mere label” — API client, earlier data, request
  requalified through REQ-12), the API erased the label at each save: it disappeared
  from the record, the list and reporting (review of 2026-11-14). Same defect as #307 for
  requests, same guard.
- **Checked**: `ServiceLevelExitMvpTests.SLM_10_INC_20_la_fiche_d_un_incident_enregistree_telle_quelle_garde_un_service_hors_catalogue`
  (record body: label kept; catalogue service chosen then removed: the old
  label does not come back; label emptied on purpose: removed), red without the fix.
- **Left**: the record does not show the label of a service outside the catalogue; it is read only
  in the list and removed only through the API.
- **Files**: `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `tests/SAloha.Api.Tests/ServiceLevelExitMvpTests.cs`
- **Documentation**: no rule changes (SLM-10, INC-20 enforced as written)
- **Commit**: fix for #310
