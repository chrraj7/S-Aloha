### Ajouté

- **Preuve NIS 2 de la résilience** (F19, étape 4 ; [ADR-0031](docs/decisions/adr-0031-cartographie-et-resilience.md)) : sur une exigence de cartographie, de continuité et reprise d'activité ou d'exercices et de tests, « Joindre l'état de la résilience » ajoute une preuve figée à sa date, calculée dans le périmètre de l'évaluation. Elle compte :
  - les services cartographiés, ceux qui ont un RTO et un RPO cibles, ceux dont la reconstruction tient le RTO ;
  - les composants critiques à fiche complète ;
  - les tests de restauration à jour, échoués ou jamais faits ;
  - les écarts de continuité.

  Elle se joint à côté de celle de la découverte, et l'export l'apporte (CAR-19).
- **Indicateurs de la résilience** dans le reporting de la configuration, pour les gestionnaires, avec leur export (CAR-20).
- **Serveur MCP** : un outil `service_map`, en lecture seule. Pour un service, il donne sa carte, ses écarts de continuité et son ordre de reconstruction ; pour un CI, sa carte. « Mon travail » porte aussi les tests de restauration à refaire (CAR-21).
