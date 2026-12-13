# 2026-11-13 — REQ-13: no submission leaves a request In progress without an owner (#301)

<sub>[← Archives](../readme.md)</sub>

- **What**: `PUT /api/requests/{id}` refuses (400) to remove the owner of an In
  progress request without appointing another, and to dispute a Fulfilled request (back to In progress,
  REQ-10) without an owner. The REQ-13 guard covers the target status, no longer only the
  transition Approved → In progress.
- **Why**: the guard set with #227 only applied on entry from Approved; a
  save of the In progress record, owner emptied, answered 200 and left the state that
  REQ-13 forbids (review of the commits of 2026-11-11).
- **Checked**: `RequestContestTests.REQ_13_aucun_envoi_ne_laisse_une_demande_en_cours_sans_responsable`
  (removal by the owner and by a manager, replacement allowed, dispute without an
  owner, request left without an owner from before the rule still editable), red without the
  fix.
- **Files**: `backend/Modules/ServiceRequestManagement/Controllers/ServiceRequestsController.cs`,
  `tests/SAloha.Api.Tests/RequestContestTests.cs`
- **Documentation**: request specification (REQ-13)
- **Commit**: fix for #301
