# 2026-11-13 — REQ-04: the record saved as it is keeps a service outside the catalogue (#307)

<sub>[← Archives](../readme.md)</sub>

- **What**: `PUT /api/requests/{id}` keeps the saved service label when the body
  carries neither `serviceId` nor `affectedService` and the request has no catalogue service.
  A label sent (even empty) remains a modification; a catalogue service removed
  (`serviceId` absent) still takes its label with it.
- **Why**: a request's record sends only `serviceId`. On a request whose service is
  outside the catalogue (SLM-10: “a mere label”), the API erased the label at each
  save; since the REQ-04 guard on the service, the Approved request went back to
  Submitted without anything having been touched, and disputing a Fulfilled request (REQ-10)
  was refused (review of 2026-11-13).
- **Checked**: `RequestReworkTests.REQ_04_la_fiche_enregistree_sans_rien_toucher_garde_un_service_hors_catalogue`
  (record body: approval kept, dispute accepted, label emptied on purpose → Submitted),
  red without the fix; `REQ_04_la_fiche_retire_encore_un_service_du_catalogue` for the
  neighbouring case.
- **Left**: the record does not show the label of a service outside the catalogue; it is read and
  removed only through the API.
- **Files**: `backend/Modules/ServiceRequestManagement/Controllers/ServiceRequestsController.cs`,
  `tests/SAloha.Api.Tests/RequestReworkTests.cs`
- **Documentation**: no rule changes (REQ-04, REQ-10, SLM-10 enforced as written)
- **Commit**: fix for #307
