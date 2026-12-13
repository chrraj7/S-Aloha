# 2026-12-09 — Service mapping and resilience (F19, step 1): the three tiers, the model and the API

<sub>[← Archives](../readme.md)</sub>

- **What**: step 1 of workstream [F19](../../action-plan.md#cmdb-mapping-and-resilience-f19)
  ([reference](../../reference/mapping-and-resilience.md)):
  - CI type “Data”, with an RTO, an RPO and GDPR sensitivity (CAR-02);
  - relations *Owns*, *Reads* and *Writes*, from an application to data. They propagate
    the loss of the data to the application, and data have a single owner (CAR-03,
    also for the Assisted CMDB);
  - target RTO and RPO of a service (CAR-04);
  - maps of a service, of a CI and of the filtered CMDB, in three tiers, bounded to 500 nodes.
    A CI of another perimeter appears there without being described (CAR-01, CAR-05 to CAR-08);
  - service degraded step by step, with the path on the service's record (CFG-18
    extended, CAR-09);
  - rebuild sheet and restoration tests on the API side (CAR-15, CAR-17).

  The propagation graph, private to the impact view, becomes shared (`ImpactGraph`), without
  changing the impact view. Migration `CartographyResilience`.
- **Why**: prepare the map (step 2) and rebuilding from the model, as decided at
  the opening of the workstream.
- **The maintainer's decision, the same day**: the map keeps the **three tiers** of the
  proposal, without changing them: Tier 2 Business, Tier 1 Applications and data, Tier 0
  Infrastructure and technical components. The four bands specified in the morning are removed
  (CAR-01, ADR-0031, plan, glossary, configuration, interface). The CMDB's three-layer model
  stays as it is; Tier 0 brings together its “Technical infrastructure” and
  “Hardware” layers.
- **Verification**:
  - API tests: 552 green, 6 of them new (`CartographyTests`);
  - contract of the responses: snapshot updated (`rtoHours`, `rpoHours` of the service);
  - interface tests: 444 green, with the degradation path;
  - `scripts/check-docs.py` and `scripts/changelog.py` without errors.
- **Documentation**: `mapping-and-resilience.md` (three tiers; CAR-01 to CAR-09 ✅;
  CAR-15 and CAR-17, API done), `adr-0031`, `practices/service-configuration-management.md` (rights,
  base of the CI, CFG-02, CFG-05, CFG-18), `practices/service-level-management.md`,
  `practices/readme.md` (494 ✅, 13 🔜), `database.md`, `architecture.md`, `frontend.md`,
  `glossary.md`, `docs/readme.md`, `docs/action-plan.md`, note `changelog.d/car-modele-api.md`.
- **Next**: step 2, the interface of the map (React Flow) and the “Rebuild” tab.
- **Commit**: service mapping and resilience, step 1 (CAR-01 to CAR-09; CAR-15, CAR-17 API side)
