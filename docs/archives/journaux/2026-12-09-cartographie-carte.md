# 2026-12-09 — Cartographie et résilience (F19, étape 2) : la carte React Flow et l'onglet Reconstruction

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : étape 2 du chantier [F19](../../plan-action.md#cartographie-de-la-cmdb-et-résilience-f19) ([référence](../../reference/cartographie-et-resilience.md)).
  - Page Configuration › Cartographie (`/configuration/map`) : carte de la CMDB filtrée, ou d'un
    CI (`?ci=`), en trois tiers.
  - Onglets « Cartographie » de la fiche d'un service et « Reconstruction » de la fiche d'un CI ;
    lien « Voir sur la carte ».
  - Dessin par React Flow (`@xyflow/react` 13, licence MIT ; dépendances MIT, ISC et
    BSD-3-Clause), dans un morceau chargé au premier affichage d'une carte (environ 86 Ko
    compressés).
  - Mise en page calculée sans la bibliothèque (`map/layout.js`) : une bande par tier ; dans un
    tier, ce dont un nœud dépend se place en dessous de lui ; ordre au barycentre des voisins.
  - Flèches dans le sens de la propagation d'une panne ; libellés d'accessibilité en français.
  - Vue en tableau, avec export CSV.
  - La procédure se désigne par la référence de l'article. Une procédure d'un autre périmètre déjà
    retenue est gardée à l'enregistrement : l'API ne revérifie que la procédure qui change.
- **Pourquoi** : représenter la CMDB autrement qu'un inventaire, et saisir dès maintenant les
  données de reconstruction (décisions du 2026-12-09).
- **Vérification** :
  - tests de l'API : `CartographyTests`, 6 au vert, dont la procédure gardée ;
  - tests de l’interface : 455 au vert, avec la mise en page, la carte (bibliothèque simulée dans
    jsdom), le tableau et la fiche de reconstruction ;
  - carte réelle rendue sur un banc d'essai hors du dépôt, avec des données fictives, et regardée
    en capture sans interface ;
  - `scripts/check-docs.py` sans erreur.
- **Documentation** : `cartographie-et-resilience.md` (CAR-05 à CAR-07, CAR-10, CAR-11, CAR-15 ✅ ;
  CAR-17, saisie faite), `adr-0031` (licences, morceau à part), `frontend.md`, `architecture.md`,
  `processus/readme.md` (497 ✅, 10 🔜), `docs/plan-action.md`, note `changelog.d/car-carte.md`.
- **Suite** : étape 3, la résilience (simulation d'une panne, cohérence, composants critiques,
  ordre et durée de reconstruction, relances des tests).
- **Commit** : cartographie et résilience, étape 2 (CAR-10, CAR-11, CAR-15)
