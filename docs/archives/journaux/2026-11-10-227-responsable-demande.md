# 2026-11-10 — REQ-13: a request moves to In progress only with an owner (#227)

<sub>[← Archives](../readme.md)</sub>

- **What**: `PUT /api/requests/{id}` refuses (400 “Appoint the owner…”) to move an approved request
  to In progress without an owner. New rule REQ-13, counted in the
  summary of the practices. The documentation remainder of the issue is settled: the row
  “Completed → …” of the continual improvement transitions moves to ✅ CSI-11 (final
  status enforced by the transition graph); the row “In progress → Completed” already was.
- **Why**: tacit decision of 2026-11-09 (tier 6, option A of the file of
  2026-11-04): a request in progress has someone to fulfil it. A catalogue request
  already receives the fulfilment group of its model at approval (REQ-23): the
  extra step only matters for a free request or a model without a group. The demo
  loader moves no request to In progress.
- **Files**: `backend/Modules/ServiceRequestManagement/Controllers/ServiceRequestsController.cs`,
  `tests/SAloha.Api.Tests/ItilModulesTests.cs`; `RequestTasksTests.cs` and `DashboardTests.cs`
  now send back the owner (fulfilment group) with the record, which a submission without an
  owner used to clear before moving to In progress
- **Documentation**: request specification (§ 4, REQ-13), continual improvement
  specification (§ 4), summary of the practices
- **Commit**: fix for #227
