# 2026-11-23 — Triage settings applied by the container (F14 step 3d, TRI-13)

<sub>[← Archives](../readme.md)</sub>

- **What**: the `features` container reads the assisted triage settings
  (`GET /internal/features/assisted-ticket-triage/settings`, #386) with the reference data, at most
  once a minute, before any search for neighbours.
  - **What applies**: the number of neighbours, the minimum voters and the minimum share of the
    vote (TRI-03), the correlation window, the probable outage threshold and the similarity
    threshold (TRI-05 to TRI-07).
  - **Suggestions switched off**: the category, the service, the group or the impact switched off are no
    longer proposed, while typing as in the background task. The probable outage switched off: no
    group is reported any more, those already reported close, and the impact comes only from the
    criticality.
  - **Without settings** served (older API, 404): default values.
- **Why**: sub-part 3d of step 3 of workstream F14 (#365), after the settings on the
  API side (#386). The administration page follows, with the measurement (TRI-10).
- **Proof**: `TriageRulesTests` (one more test: category or impact switched off, minimum share
  of 80 %, five neighbours, probable outage switched off) and `TicketTriageTests` (one more test: the
  real host against a fake internal port that serves settings, search with five neighbours,
  category absent, no outage reported, impact through the CI). They do not compile on
  the base (Preuve, container).
- **Files**: `features/SAloha.Features/TicketTriage/` (`TicketTriage`, `TriageRules`),
  `features/SAloha.Features/Host/ApiClient.cs`, `tests/SAloha.Features.Tests/`
- **Documentation**: assisted triage (TRI-13 in progress), optional features (§ 7)
- **Commit**: #365
