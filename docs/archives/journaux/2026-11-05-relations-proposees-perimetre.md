# 2026-11-05 — CFG-55: a proposed relation links only CIs of the proposal's perimeter

<sub>[← Archives](../readme.md)</sub>

- **What**: `GET /api/discovery/relations` and the responses of acceptance and rejection
  return an asset's reconciled CI only if the caller can see it; a proposal
  is ready, and can be accepted, only if its two CIs are in the proposal's perimeter.
- **Why**: an asset's reconciliation is updated only at the next scan; between
  a move of a CI (PER-07) and that scan, the proposal must hold to the perimeter
  rules (PER-05, PER-06) like the staging area of assets.
- **Files**:
  `backend/Modules/ServiceConfigurationManagement/Controllers/RelationProposalsController.cs`,
  `tests/SAloha.Api.Tests/DiscoveryTests.cs`
- **Documentation**: configuration management specification (CFG-55)
- **Commit**: CFG-55, perimeter of the proposed relations
