# 2026-11-09 — PER-07: a parent incident does not leave the perimeter of its children

<sub>[← Archives](../readme.md)</sub>

- **What**: `PUT /api/incidents/{id}` refuses (400) to change the perimeter of an incident that
  has attached children remaining in a perimeter other than the destination; the message
  gives their number (not their references, which are not necessarily visible) and invites to
  detach them first. Same extension point `CheckMoveAsync` as for the child
  (2026-11-05).
- **Why**: the maintainer's decision of 2026-11-09, symmetrical with the one of 2026-11-04:
  no parent / child link between two perimeters is created through the API.
- **Files**: `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `tests/SAloha.Api.Tests/PerimeterRightsTests.cs`
- **Documentation**: perimeter reference (PER-07), incident specification (INC-16)
- **Commit**: PER-07, moving a parent incident
