# 2026-11-10 — INC-16: the cascade does not copy the Duplicate code (#245)

<sub>[← Archives](../readme.md)</sub>

- **What**: resolving a parent incident with the *Duplicate* code no longer resolves its
  open children: they stay open, without a code, and the response lists them in
  `unresolvedChildren` with the reason (“Parent resolved as a duplicate (INC-08)…”). The other
  codes cascade as before.
- **Why**: tacit decision of 2026-11-09 (tier 6, option B of the file of
  2026-11-04): the cascade never does what the API would refuse directly; INC-08 requires
  a duplicate to be linked to the kept incident, which the cascade cannot do. Same
  treatment as the major children without a linked problem (INC-15, decision of 2026-10-26).
- **Files**: `backend/Modules/IncidentManagement/Controllers/IncidentsController.cs`,
  `tests/SAloha.Api.Tests/IncidentLot3Tests.cs`
- **Documentation**: incident specification (INC-16 and its scenario)
- **Commit**: fix for #245
