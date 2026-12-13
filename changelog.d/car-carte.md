### Ajouté

- **CMDB mapping** (F19, step 2; [ADR-0031](docs/decisions/adr-0031-mapping-and-resilience.md)): Configuration › Service mapping draws the CMDB in three tiers (Tier 2 Business, Tier 1 Applications and data, Tier 0 Infrastructure and technical components), with filters (perimeter, environment, tier, type, criticality, service), searching for an element, zoom, an overview and arrows that follow the spread of a failure (CAR-07, CAR-10). Each map has its table view, exportable as CSV (CAR-11). A service's record gains a “Service mapping” tab (CAR-05); a CI's record, “See on the map” (CAR-06). The drawing library (React Flow) is loaded only when a map is shown.
- **Rebuild**: a CI's record gains a “Rebuild” tab: duration, recovery site, procedure designated by the reference of a knowledge article, automation, confidence level. The record says what is missing for it to be complete. The owner or a manager records the restoration tests there (CAR-15, CAR-17).

### Mise à jour

- **New interface dependency**: `@xyflow/react` (React Flow, MIT licence), in a separate chunk.
