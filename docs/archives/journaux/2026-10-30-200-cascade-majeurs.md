# 2026-10-30 — Cascading resolution: major children without a problem stay open (INC-15, INC-16)

<sub>[← Archives](../readme.md)</sub>

- **What**: when a parent is resolved, a major child without a linked problem is no longer
  resolved with it; the response of the resolution carries a field added to the incident's view,
  `unresolvedChildren: [{ reference, reason }]`, absent otherwise. The other open children
  move to Resolved as before; attaching a major one as a child remains allowed. An API test
  (three children: major without a problem, major linked, ordinary), which fails without the
  fix; OpenAPI snapshot updated (`unresolvedChildren`, `UnresolvedChildView`).
- **Why**: #200, part (b); the maintainer's decisions of 2026-10-26 (INC-15 without
  exception, a cascade that skips the major ones without a problem) and of 2026-10-29 (split into three
  PRs, form of the list).
- **Files**: `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `backend/Modules/IncidentManagement/Models/Views.cs`,
  `tests/SAloha.Api.Tests/IncidentLot3Tests.cs`, `tests/SAloha.Api.Tests/openapi-reponses.json`
- **Documentation**: incident management (INC-16, § 9, § 10), CHANGELOG (§ Fixed)
- **Commit**: fix for #200, part (b)
