### Ajouté

- **Resilience** (F19, step 3; [ADR-0031](docs/decisions/adr-0031-mapping-and-resilience.md)):
  - **Simulating a failure** on the map: a chosen element, what it affects step by step up to the services, without changing or notifying anything (CAR-12).
  - **Continuity gaps** of a service, flagged on its map and in Configuration › Resilience, without blocking (CAR-13):
    - an application or data slower to restore than its target RTO, or without an RTO;
    - data with an RPO longer than its target RPO;
    - an estimated rebuild duration beyond the target RTO.
  - **Critical components**: the CIs whose loss affects a service of High criticality or a Vital application, ranked by services affected, with the state of their rebuild sheet (CAR-14).
  - **A service's “Rebuild” tab**: the rebuild order in waves and the duration estimated by the critical path, compared with the target RTO (CAR-16, CAR-18).
    - A CI without a duration makes the estimate incomplete and is named.
    - A dependency cycle is flagged, without an order.
    - CSV export and printing, to attach to the recovery plan.
  - **Restoration tests to redo**: CIs a service depends on, without a successful test for 12 months. They appear in the console (My work for the owner, Follow-ups for the managers) and in Configuration › Resilience (CAR-17).
