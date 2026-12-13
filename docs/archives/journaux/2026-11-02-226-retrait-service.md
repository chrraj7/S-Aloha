# 2026-11-02 — Retiring a service under conditions (SLM-16)

<sub>[← Archives](../readme.md)</sub>

- **What**: moving a service to Retired is refused (400, references concerned cited)
  as long as it carries an Active SLA, an open incident (neither Resolved nor Closed) or an open
  request (neither Fulfilled, Closed, Rejected nor Cancelled). The check is done at retirement
  only. An API test (refusal for the SLA, then the incident, then the request, then
  acceptance), which fails without the fix; the SLM-15 test resolves its incident before
  retiring the service.
- **Why**: the condition appeared in the transitions table (§ 4) under the identifier
  SLM-15, which says something else; it was not enforced, and an SLA left Active on a
  retired service kept alerting and proposing improvements (#226). It receives
  the identifier SLM-16; the “open” states take up those of CFG-13 (`Done` of each
  practice).
- **Files**: `backend/Modules/ServiceLevelManagement/Controllers/ServicesController.cs`,
  `tests/SAloha.Api.Tests/ServiceLevelExitMvpTests.cs`
- **Documentation**: service level management (transitions, SLM-16, scenario),
  summary of the practices, CHANGELOG (§ Fixed)
- **Commit**: fix for #226
