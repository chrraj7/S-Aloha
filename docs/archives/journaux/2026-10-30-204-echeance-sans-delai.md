# 2026-10-30 — Deadline of a request from a model without a target lead time (REQ-22)

<sub>[← Archives](../readme.md)</sub>

- **What**: the guard on the deadline moves from the model (`CatalogItemId`) to the model's target lead time
  (`TargetHours`): a User freely changes the desired deadline of a request from a
  model without a target lead time; that of a model with a target lead time remains reserved for managers
  (400 otherwise). The refusal happens at validation, which reads the model. An API test, which fails
  without the fix.
- **Why**: the maintainer's decision of 2026-10-29 on #204 (scenario 3): § 3 of the
  specification is authoritative; the rights table (§ 2) and REQ-22 become “… of a model with a
  target lead time”.
- **Files**: `backend/Modules/ServiceRequestManagement/Controllers/ServiceRequestsController.cs`,
  `tests/SAloha.Api.Tests/RequestCatalogTests.cs`
- **Documentation**: request management (§ 2, REQ-22), CHANGELOG (§ Fixed)
- **Commit**: fix for #204 (scenario 3)
