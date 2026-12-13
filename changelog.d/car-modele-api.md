### Ajouté

- **CMDB mapping, API side** (F19, step 1; [ADR-0031](docs/decisions/adr-0031-mapping-and-resilience.md)): maps of a service (`GET /api/services/{id}/map`), of a CI (`GET /api/configuration-items/{id}/map?depth=`) and of the filtered CMDB (`GET /api/configuration-items/map`), in three tiers: Tier 2 Business (the services), Tier 1 Applications and data, Tier 0 Infrastructure and technical components (CAR-01, CAR-05 to CAR-07). A CI of another perimeter appears there without being described, and the map continues beyond it (CAR-08). The drawing follows with step 2.
- **Data**: a “Data” CI type (data set: RTO, RPO, GDPR) and the relations *Owns*, *Reads* and *Writes*, from an application to data; the loss of the data affects the applications that use it, and data have at most one owning application (CAR-02, CAR-03).
- **Continuity of a service**: target RTO and RPO, entered on the service's record (CAR-04).
- **Rebuild, API side**: rebuild sheet of a CI (duration, recovery site, procedure drawn from a knowledge article, automation, confidence) and restoration tests, recorded by the CI's owner or a manager (CAR-15, CAR-17); the tab follows with step 2.

### Modifié

- **Degraded service**: a service is flagged degraded as soon as a CI it depends on, even indirectly, is out of service, and no longer only a CI linked to it; the service's record gives the path (CFG-18, CAR-09).

### Mise à jour

- **Database migration** `CartographyResilience` (target RTO and RPO of services, rebuild sheet of CIs, `RestorationTests` table), applied at API startup or with `--migrate`.
