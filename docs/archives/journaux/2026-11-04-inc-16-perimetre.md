# 2026-11-04 — INC-16: resolving the parent resolves only the children of its perimeter

<sub>[← Archives](../readme.md)</sub>

- **What**: when a parent incident is resolved, only its open children of the same
  perimeter as itself move to Resolved; a child moved to another perimeter (PER-07) keeps its link
  to the parent but stays as it is.
- **Why**: attaching requires the same perimeter (INC-16); the cascade now
  respects it too, like the rights per perimeter (PER-05, PER-06).
- **Files**: `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `tests/SAloha.Api.Tests/PerimeterRightsTests.cs`
- **Documentation**: incident specification (INC-16)
- **Commit**: INC-16, perimeter of the cascade
