# 2026-11-10 — REQ-04: a request modified after approval goes back to approval (#257)

<sub>[← Archives](../readme.md)</sub>

- **What**: changing the requested item, the service or the beneficiary of an Approved
  or In progress request brings it back to Submitted: the approval is cleared and the approvers are
  notified. On a Fulfilled or Closed request, these fields can no longer be changed (400). The
  beneficiary changes only by the requester or a manager (400 otherwise). The title and the
  description stay free. New extension point `StatusAfterValidation` of the
  common controller: it decides the status after copying and validation, on the
  normalised values (item taken from the model, service resolved), and it changes nothing for the other
  practices.
- **Why**: tacit decision of 2026-11-09 (tier 6, option D of the file of
  2026-11-04). An approval must cover what was approved, and a third party must not
  be able to make themselves beneficiary to dispute (REQ-10) or rate (REQ-32). The change
  already follows the same rule (#209, #214).
- **Files**: `backend/Core/Records/RecordController.cs`,
  `backend/Modules/ServiceRequestManagement/Controllers/ServiceRequestsController.cs`,
  `tests/SAloha.Api.Tests/RequestReworkTests.cs`
- **Documentation**: request specification (§ 2, § 4, REQ-04, REQ-07)
- **Commit**: fix for #257
