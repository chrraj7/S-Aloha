# 2026-11-13 — Reassigning a committed record: the current owner or a manager (#269)

<sub>[← Archives](../readme.md)</sub>

- **What**: `PUT /api/changes/{id}`, `/api/requests/{id}` and `/api/improvements/{id}` refuse
  (400) that a third party changes the owner of an Authorised, Scheduled or Implemented change,
  of an In progress request, or the sponsor of a Validated or In progress improvement. The owner
  from before the submission, a member of the owning group and a manager of the perimeter reassign.
  Without an owner, the first appointment falls to a manager; the rest of the record is
  modified as before.
- **Why**: the maintainer's decision of 2026-11-09 (option A of the file of #269). The
  transitions reserved for the owner (CHG-14, REQ-25, CSI-11) looked at the owner
  from before the submission, but a third party appointed themselves in a first submission then transitioned in the second.
  The § 2 of the three practices still said these actions were open to any User, and CHG-07 that the
  owner “is changed freely”.
- **Checked**: `OwnerReassignmentTests`, one test per practice (third party refused, including towards a
  group or by removing the owner; owner, group member and manager
  accepted; before the commitment, the owner is changed freely), red without the guard.
- **Without an owner**: the case was not in the file of #269. Tacit decision of
  2026-11-17 (file published on the pull request on 2026-11-13): only a manager makes the
  first appointment of a committed record, otherwise the two-submission detour remained
  open on any record without a holder. The owner of a standard change, born
  authorised, is therefore appointed at creation; `ItilModulesTests` now does so, and appoints the
  owner of a normal change before its authorisation.
- **Files**: `backend/Core/Records/RecordController.cs` (`ReassignedByThirdParty`),
  `ChangesController.cs`, `ServiceRequestsController.cs`, `ImprovementsController.cs`,
  `tests/SAloha.Api.Tests/OwnerReassignmentTests.cs`, `ItilModulesTests.cs`
- **Documentation**: specifications of changes (§ 2, CHG-07), requests (§ 2, REQ-25)
  and continual improvement (§ 2, CSI-11)
- **Commit**: fix for #269
