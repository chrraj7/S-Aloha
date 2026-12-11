### Ajouté

- **Cartographie de la CMDB, côté API** (F19, étape 1 ; [ADR-0031](docs/decisions/adr-0031-cartographie-et-resilience.md)) : cartes d'un service (`GET /api/services/{id}/map`), d'un CI (`GET /api/configuration-items/{id}/map?depth=`) et de la CMDB filtrée (`GET /api/configuration-items/map`), en trois tiers : Tier 2 Métier (les services), Tier 1 Applications et données, Tier 0 Infrastructure et composants techniques (CAR-01, CAR-05 à CAR-07). Un CI d'un autre périmètre y figure sans être décrit, et la carte se poursuit au-delà (CAR-08). Le dessin suit avec l'étape 2.
- **Données** : un type de CI « Données » (jeu de données : RTO, RPO, RGPD) et les relations *Possède*, *Lit* et *Écrit*, d'une application vers des données ; la perte des données touche les applications qui s'en servent, et des données ont au plus une application propriétaire (CAR-02, CAR-03).
- **Continuité d'un service** : RTO et RPO cibles, saisis sur la fiche du service (CAR-04).
- **Reconstruction, côté API** : fiche de reconstruction d'un CI (durée, site de secours, procédure tirée d'un article de connaissance, automatisation, confiance) et tests de restauration, enregistrés par le propriétaire du CI ou un gestionnaire (CAR-15, CAR-17) ; l'onglet suit avec l'étape 2.

### Modifié

- **Service dégradé** : un service est signalé dégradé dès qu'un CI dont il dépend, même indirectement, est hors service, et non plus seulement un CI qui lui est relié ; la fiche du service donne le chemin (CFG-18, CAR-09).

### Mise à jour

- **Migration de la base** `CartographyResilience` (RTO et RPO cibles des services, fiche de reconstruction des CI, table `RestorationTests`), appliquée au démarrage de l'API ou par `--migrate`.
