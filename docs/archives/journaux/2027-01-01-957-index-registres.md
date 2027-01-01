# 2027-01-01 — Registres : index de la date de création et du périmètre (#957)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `AppDbContext` indexe, sur chaque table d'un enregistrement du socle (`Record` : incidents, demandes,
  changements, problèmes, CI, services, accords, articles, améliorations, projets, évaluations, déclarations,
  exercices), `CreatedAt` et `(PerimeterId, CreatedAt)`. Migration additive `RegisterIndexes` : 26 index créés, aucune
  colonne ni donnée touchée.
- **Pourquoi** : #957 — seule la référence était indexée ; chaque page d'un registre (tri par défaut du plus récent
  au plus ancien, `RecordController.Order`, filtré sur les périmètres de l'utilisateur) triait et filtrait la table
  entière. La revue de performance mesurait, avec des index d'essai, la page 1 des incidents de 19,9 à 2,9 ms.
- **Hors de ce changement** : les index partiels sur les incidents ouverts et l'index de recherche (`pg_trgm`, qui
  demande une extension et son effet sur l'installation) que suggère l'issue.
- **Fichiers** : `AppDbContext.cs`, la migration (trois fichiers), un test.
- **Documentation** : `base-de-donnees.md`, tableau des migrations.
- **Vérifié** : `RegisterIndexesTests` — chaque table d'un `Record` du modèle a un index sur `CreatedAt` et un sur
  `(PerimeterId, CreatedAt)`, lus dans `pg_indexes`. Rouge sur `main` c6018f3 (les 26 manquent), vert avec le
  changement. `MigrationTests` (mise à niveau d'une base ancienne), vert.
- **Commit** : correction de #957.
