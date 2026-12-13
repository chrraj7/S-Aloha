# 2026-11-03 — Discovery: a reconciled asset does not follow its CI outside its perimeter (PER-07)

<sub>[← Archives](../readme.md)</sub>

- **What**: at the next scan, a “Reconciled” asset updates its CI only if that CI is
  still in the asset's perimeter; moved elsewhere (PER-07), the asset goes back through
  reconciliation, limited to its perimeter. The staging area (list and asset record) returns the
  reconciled CI only if the user can see it (PER-05). An API test, which fails without the
  fix.
- **Why**: the discovery of one perimeter neither modifies nor describes the CMDB of another
  (PER-05, PER-06), as manual reconciliation already refused.
- **Files**: `backend/Modules/ServiceConfigurationManagement/Discovery/MatchingEngine.cs`,
  `backend/Modules/ServiceConfigurationManagement/Controllers/StagingController.cs`,
  `tests/SAloha.Api.Tests/DiscoveryTests.cs`
- **Documentation**: configuration management (transitions of the staging area), CHANGELOG (§ Security)
- **Commit**: PER-07 (discovery)
