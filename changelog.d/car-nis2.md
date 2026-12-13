### Ajouté

- **NIS 2 evidence of resilience** (F19, step 4; [ADR-0031](docs/decisions/adr-0031-mapping-and-resilience.md)): on a requirement about mapping, business continuity and recovery, or exercises and tests, “Attach the state of resilience” adds a piece of evidence frozen at its date, computed in the assessment's perimeter. It counts:
  - the mapped services, those that have a target RTO and RPO, those whose rebuild meets the RTO;
  - the critical components with a complete sheet;
  - the restoration tests up to date, failed or never done;
  - the continuity gaps.

  It is attached next to the discovery one, and the export carries it (CAR-19).
- **Resilience indicators** in the configuration reporting, for managers, with their export (CAR-20).
- **MCP server**: a read-only `service_map` tool. For a service, it gives its map, its continuity gaps and its rebuild order; for a CI, its map. “My work” also carries the restoration tests to redo (CAR-21).
