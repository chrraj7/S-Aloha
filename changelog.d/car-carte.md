### Ajouté

- **Cartographie de la CMDB** (F19, étape 2 ; [ADR-0031](docs/decisions/adr-0031-cartographie-et-resilience.md)) : Configuration › Cartographie dessine la CMDB en trois tiers (Tier 2 Métier, Tier 1 Applications et données, Tier 0 Infrastructure et composants techniques), avec des filtres (périmètre, environnement, tier, type, criticité, service), la recherche d'un élément, le zoom, une vue d'ensemble et des flèches qui suivent la propagation d'une panne (CAR-07, CAR-10). Chaque carte a sa vue en tableau, exportable en CSV (CAR-11). La fiche d'un service gagne un onglet « Cartographie » (CAR-05) ; celle d'un CI, « Voir sur la carte » (CAR-06). La bibliothèque de dessin (React Flow) n'est chargée qu'à l'affichage d'une carte.
- **Reconstruction** : la fiche d'un CI gagne un onglet « Reconstruction » : durée, site de secours, procédure désignée par la référence d'un article de connaissance, automatisation, niveau de confiance. La fiche dit ce qui manque pour être complète. Le propriétaire ou un gestionnaire y enregistre les tests de restauration (CAR-15, CAR-17).

### Mise à jour

- **Nouvelle dépendance de l'interface** : `@xyflow/react` (React Flow, licence MIT), dans un morceau à part.
