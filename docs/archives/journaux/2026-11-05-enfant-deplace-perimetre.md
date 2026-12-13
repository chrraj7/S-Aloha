# 2026-11-05 — PER-07: a child incident does not leave its parent's perimeter

<sub>[← Archives](../readme.md)</sub>

- **What**: `PUT /api/incidents/{id}` refuses (400) to change the perimeter of an incident
  attached to a parent of another perimeter; the message invites to detach it first
  (`PUT /api/incidents/{id}/parent`, empty reference). The check goes through a new
  extension point `CheckMoveAsync` of `RecordController`, called after the check of the
  PER-07 rights and before any modification.
- **Why**: the maintainer's decision of 2026-11-04 (option “refuse the move”):
  no parent / child link between two perimeters, and nothing changes silently.
- **Files**: `backend/Core/Records/RecordController.cs`,
  `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `tests/SAloha.Api.Tests/PerimeterRightsTests.cs`
- **Documentation**: perimeter reference (PER-07), incident specification (INC-16)
- **Commit**: PER-07, moving a child incident
