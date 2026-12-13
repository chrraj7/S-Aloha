# 2026-12-09 — Service mapping and resilience (F19, step 3): resilience

<sub>[← Archives](../readme.md)</sub>

- **What**: step 3 of workstream [F19](../../action-plan.md#cmdb-mapping-and-resilience-f19) ([reference](../../reference/mapping-and-resilience.md)).
  - **Simulating a failure** on the map (CAR-12). The computation is done in the interface, on the
    edges of the map (`touchedBy`). The failure can also be chosen with the keyboard, through a list.
  - **Continuity gaps** of a service (CAR-13): in the service's map (`coherence`), with
    the nodes marked, and in `GET /api/services/continuity`.
  - **Critical components** (CAR-14), computed from the services and the Vital applications
    by going up their dependencies.
  - **Rebuild plan of a service** (CAR-16, CAR-18):
    - waves by topological sort;
    - earliest finish and critical path;
    - CIs without a duration and cycles flagged;
    - CSV export on the API side (`?format=csv`), protected against formula injection.
  - **Restoration tests to redo** (CAR-17): in the console (My work, Follow-ups) and in
    `GET /api/configuration-items/restoration-due`.
  - **Page Configuration › Resilience** (`/configuration/resilience`) and “Rebuild” tab
    of a service.
  - Computations in `Resilience.cs`. The keys of the CIs of another perimeter are numbered there as
    on the map.
- **The maintainer's decision, the same day** (step 5): service mapping and resilience,
  “pillar of NIS 2”, will be **featured** at delivery. Later will come the **follow-up
  of exercises** and the **steering of the organisation's rebuild capacity** (action
  plan, § F19, “Next step decided”).
- **Verification**:
  - API tests: `ResilienceTests`, 4 new, and `CartographyTests`, 6, green:
    - waves and a duration of 6 h on a graph built for the occasion;
    - CSV export;
    - cycle;
    - RTO and RPO gaps;
    - critical components (High service, Vital application);
    - tests to redo in the console;
  - interface tests: 461 green;
  - simulation and marking of the gaps seen on the test bench outside the repository;
  - `scripts/check-docs.py` without errors.
- **Documentation**:
  - `mapping-and-resilience.md`: CAR-12 to CAR-14 and CAR-16 to CAR-18 ✅; routes
    `restoration-due` and `continuity`;
  - `practices/service-configuration-management.md`: console;
  - `practices/service-level-management.md`;
  - `practices/readme.md`: 503 ✅, 4 🔜;
  - `frontend.md`, `architecture.md`;
  - `docs/action-plan.md`: step 3, step 5 decided, next step decided;
  - note `changelog.d/car-resilience.md`.
- **Next**: step 4, the computed NIS 2 evidence, the indicators and the MCP tool `service_map`.
- **Commit**: service mapping and resilience, step 3 (CAR-12 to CAR-14, CAR-16 to CAR-18)
